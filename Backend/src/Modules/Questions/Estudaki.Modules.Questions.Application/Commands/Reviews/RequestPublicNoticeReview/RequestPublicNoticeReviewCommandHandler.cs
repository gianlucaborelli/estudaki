using System.Text.Json;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.Reviews;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace Estudaki.Modules.Questions.Application.Commands.Reviews.RequestPublicNoticeReview;

/// <summary>
/// Creates one pending review per question without a review in progress and publishes one AI
/// request per review, without waiting for the AI (FR-003). Each publication has its own
/// try/catch: a failure marks only that review as <c>publish_failed</c> (FR-005). The unique index
/// on open reviews resolves two concurrent requests: the loser counts as "already in progress".
/// </summary>
public sealed class RequestPublicNoticeReviewCommandHandler(
    IValidator<RequestPublicNoticeReviewCommand> validator,
    IPublicNoticeRepository publicNotices,
    IQuestionRepository questions,
    IQuestionSupportRepository supports,
    IQuestionReviewNoteRepository notes,
    IQuestionReviewRepository reviews,
    IAiConsultationRequester requester,
    QuestionReviewProgressService progress,
    ILogger<RequestPublicNoticeReviewCommandHandler> logger)
    : ICommandHandler<RequestPublicNoticeReviewCommand, RequestPublicNoticeReviewResult>
{
    private static readonly JsonSerializerOptions WebOptions = new(JsonSerializerDefaults.Web);

    public async Task<RequestPublicNoticeReviewResult> HandleAsync(
        RequestPublicNoticeReviewCommand command,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        var publicNotice = await publicNotices.GetById(command.PublicNoticeId);
        if (publicNotice is null)
            return RequestPublicNoticeReviewResult.NotFound;

        var noticeQuestions = (await questions.GetByPublicNoticeId(publicNotice.Id))
            .GroupBy(question => question.Id)
            .Select(group => group.First())
            .ToList();
        if (noticeQuestions.Count == 0)
            return new RequestPublicNoticeReviewResult(true, 0, 0, 0, 0);

        var latest = await reviews.GetLatestByQuestionsAsync(
            noticeQuestions.Select(question => question.Id).ToList(), cancellationToken);
        var inProgress = latest.Where(review => review.IsInProgress).Select(review => review.QuestionId).ToHashSet();
        var candidates = noticeQuestions.Where(question => !inProgress.Contains(question.Id)).ToList();

        if (command.DryRun)
            return new RequestPublicNoticeReviewResult(true, noticeQuestions.Count, candidates.Count, inProgress.Count, 0);

        var supportIds = candidates.SelectMany(question => question.QuestionSupports ?? []).Distinct().ToList();
        var availableSupports = await supports.GetByIds(supportIds);
        var reviewNotes = await notes.GetByTargetsAsync(candidates.Select(question => question.Id).ToList(), supportIds, cancellationToken);

        var now = DateTime.UtcNow;
        var created = candidates
            .Select(question => QuestionReviewRequest.Create(question.Id, publicNotice.Id, command.RequestedBy, now))
            .ToList();
        var inserted = await reviews.AddPendingAsync(created, cancellationToken);
        var questionsById = candidates.ToDictionary(question => question.Id);

        var failed = new List<QuestionReviewRequest>();
        foreach (var review in inserted)
        {
            var input = JsonSerializer.Serialize(
                ReviewQuestionInputMapper.Map(questionsById[review.QuestionId], availableSupports, reviewNotes), WebOptions);
            try
            {
                await requester.RequestAsync(QuestionReviewProgressService.Request(review, input, publicNotice.ExamCategory), cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Could not publish the AI review {ReviewId} of question {QuestionId}.",
                    review.Id, review.QuestionId);
                review.PublishFailed(DateTime.UtcNow);
                await reviews.UpdateAsync(review, cancellationToken);
                failed.Add(review);
            }
        }

        if (failed.Count > 0)
            await progress.NotifyAsync(failed, cancellationToken);

        var skipped = inProgress.Count + (created.Count - inserted.Count);
        logger.LogInformation(
            "AI review of public notice {PublicNoticeId} requested: {Total} questions, {Sent} sent, {Skipped} skipped, {Failed} failed to send.",
            publicNotice.Id, noticeQuestions.Count, inserted.Count - failed.Count, skipped, failed.Count);

        return new RequestPublicNoticeReviewResult(true, noticeQuestions.Count, inserted.Count - failed.Count, skipped, failed.Count);
    }
}
