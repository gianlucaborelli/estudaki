using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.Duplicates;
using Estudaki.Modules.Questions.Domain.Duplicates;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace Estudaki.Modules.Questions.Application.Commands;

/// <summary>
/// There is no transaction: everything is validated first, then the kept question receives every exam
/// and only then the copies are removed. If a removal fails, no exam loses the question, and repeating
/// the command with the kept question and the remaining ones finishes the work (research R6).
/// </summary>
public sealed class UnifyQuestionCommandHandler(
    IValidator<UnifyQuestionCommand> validator,
    IQuestionRepository questions,
    IPublicNoticeRepository publicNotices,
    ILogger<UnifyQuestionCommandHandler> logger)
    : ICommandHandler<UnifyQuestionCommand, UnifyQuestionResult>
{
    // One unification at a time (the API runs as a single instance): two people keeping different
    // versions of the same group must not remove each other's.
    private static readonly SemaphoreSlim Gate = new(1, 1);

    public async Task<UnifyQuestionResult> HandleAsync(UnifyQuestionCommand command, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        await Gate.WaitAsync(cancellationToken);
        try
        {
            return await UnifyAsync(command, cancellationToken);
        }
        finally
        {
            Gate.Release();
        }
    }

    private async Task<UnifyQuestionResult> UnifyAsync(UnifyQuestionCommand command, CancellationToken cancellationToken)
    {
        if (await publicNotices.GetById(command.PublicNoticeId) is null)
            return UnifyQuestionResult.Fail(QuestionUnificationError.PublicNoticeNotFound);

        var ids = command.Questions.Select(question => question.QuestionId).ToList();
        var found = await questions.GetManyById(ids);
        if (QuestionGroupRules.Check(ids, found, command.PublicNoticeId) is { } problem)
            return UnifyQuestionResult.Fail(problem.Error, problem.QuestionIds);

        var hashes = command.Questions.ToDictionary(question => question.QuestionId, question => question.ContentHash);
        var changed = found.Where(question => QuestionContentHash.Of(question) != hashes[question.Id]).Select(question => question.Id).ToList();
        if (changed.Count > 0)
            return UnifyQuestionResult.Fail(QuestionUnificationError.ContentChanged, changed);

        var kept = found.Single(question => question.Id == command.KeptQuestionId);
        var copies = found.Where(question => question.Id != kept.Id).ToList();
        var notConfirmed = copies
            .Where(question => question.IsPublished && !command.ConfirmedPublishedQuestionIds.Contains(question.Id))
            .Select(question => question.Id)
            .ToList();
        if (notConfirmed.Count > 0)
            return UnifyQuestionResult.Fail(QuestionUnificationError.PublishedNotConfirmed, notConfirmed);

        var exams = QuestionUnification.MergeExams(kept, copies);
        // From here on the work is not cancelled halfway.
        if (!await questions.SetExamsIfUnchangedAsync(kept.Id, ExamIds(kept), exams, CancellationToken.None))
            return UnifyQuestionResult.Fail(QuestionUnificationError.Outdated);

        var remaining = await RemoveAsync(copies);
        if (remaining.Count > 0)
        {
            logger.LogWarning(
                "Unification in public notice {PublicNoticeId} by {RequestedBy} is incomplete: {KeptQuestionId} has every exam, but {RemainingQuestionIds} were not removed",
                command.PublicNoticeId, command.RequestedBy, kept.Id, remaining);
            return UnifyQuestionResult.Fail(QuestionUnificationError.Incomplete, remaining);
        }

        logger.LogInformation(
            "Questions unified in public notice {PublicNoticeId} by {RequestedBy}: kept {KeptQuestionId}, removed {RemovedQuestionIds}",
            command.PublicNoticeId, command.RequestedBy, kept.Id, copies.Select(question => question.Id).ToList());
        return UnifyQuestionResult.Unified(kept.Id, exams.Count, copies.Count);
    }

    /// <summary>Removes the copies and returns the ones that still exist.</summary>
    private async Task<IReadOnlyList<string>> RemoveAsync(List<Question> copies)
    {
        var pending = new List<string>();
        foreach (var copy in copies)
        {
            try
            {
                if (!await questions.RemoveIfUnchangedAsync(copy.Id, ExamIds(copy), CancellationToken.None))
                    pending.Add(copy.Id);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to remove question {QuestionId} during a unification", copy.Id);
                pending.Add(copy.Id);
            }
        }

        if (pending.Count == 0)
            return pending;

        try
        {
            // A copy someone else already removed counts as done.
            return (await questions.GetManyById(pending)).Select(question => question.Id).ToList();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to check the questions left by a unification");
            return pending;
        }
    }

    private static List<string> ExamIds(Question question) => question.Exams.Select(exam => exam.ExamId).ToList();
}
