using Estudaki.Commons.Core.AI.Consultations.QuestionReview;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.Reviews;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;
using Estudaki.Modules.Questions.Domain.Reviews;
using Estudaki.Modules.Questions.Domain.ValueObjects;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace Estudaki.Modules.Questions.Application.Commands.Reviews.DecideQuestionReviewItem;

/// <summary>
/// Confirms one review item with every visible change decided (FR-016). The accepted changes are
/// applied together on the original value, with the original images back in place (FR-007b, FR-016a),
/// through one conditional write that fails if the field changed since the review (FR-017); it never
/// touches type, letters or answer key (FR-015). With no accepted change the question is not written.
/// Then the decision (with one row per change) and the notes of the changes rejected with a note
/// (FR-034) are saved in Postgres, in one transaction; a concurrent decision of another item is
/// retried, of the same item answers "already decided". Order on partial failure (research R4): the
/// question is changed first; if the decision cannot be saved, the item stays pending and shows as
/// outdated (the change is kept).
/// </summary>
public sealed class DecideQuestionReviewItemCommandHandler(
    IValidator<DecideQuestionReviewItemCommand> validator,
    IQuestionReviewRepository reviews,
    IQuestionRepository questions,
    IQuestionSupportRepository supports,
    IAreaRepository areas,
    QuestionReviewDetailService details,
    QuestionReviewProgressService progress,
    ILogger<DecideQuestionReviewItemCommandHandler> logger)
    : ICommandHandler<DecideQuestionReviewItemCommand, DecideQuestionReviewItemResult>
{
    private const int MaxSaveAttempts = 3;

    public async Task<DecideQuestionReviewItemResult> HandleAsync(DecideQuestionReviewItemCommand command,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        var review = await reviews.GetAsync(command.ReviewId, cancellationToken);
        if (review is null)
            return DecideQuestionReviewItemResult.Fail(DecideQuestionReviewItemError.ReviewNotFound);
        if (review.Status != QuestionReviewStatus.AwaitingDecision)
            return DecideQuestionReviewItemResult.Fail(DecideQuestionReviewItemError.NotAwaitingDecision);

        var (context, loadError) = await details.LoadAsync(review, cancellationToken: cancellationToken);
        if (context is null)
            return DecideQuestionReviewItemResult.Fail(loadError == QuestionReviewDetailError.QuestionNotFound
                ? DecideQuestionReviewItemError.QuestionNotFound
                : DecideQuestionReviewItemError.RecordUnavailable);

        var item = context.Items.FirstOrDefault(candidate => candidate.Field == command.Field);
        if (item is null)
            return DecideQuestionReviewItemResult.Fail(DecideQuestionReviewItemError.ItemNotFound);
        if (review.IsDecided(item.Field))
            return DecideQuestionReviewItemResult.Fail(DecideQuestionReviewItemError.ItemAlreadyDecided);

        // Exactly the visible changes of the item, each one once.
        if (command.Changes.Select(change => change.ChangeId).Distinct(StringComparer.Ordinal).Count() != command.Changes.Count
            || command.Changes.Count != item.Changes.Count
            || item.Changes.Any(change => command.Changes.All(candidate => candidate.ChangeId != change.Id)))
            return DecideQuestionReviewItemResult.Fail(DecideQuestionReviewItemError.ChangesMismatch);
        var decisions = command.Changes.ToDictionary(change => change.ChangeId, StringComparer.Ordinal);

        var accepted = item.Changes
            .Where(change => decisions[change.Id].Decision == ReviewDecision.Accepted)
            .Select(change => change.Id)
            .ToHashSet(StringComparer.Ordinal);
        if (accepted.Count > 0)
        {
            var applyError = await ApplyAsync(context, item, accepted, cancellationToken);
            if (applyError is not null)
                return DecideQuestionReviewItemResult.Fail(applyError.Value);
        }

        var now = DateTime.UtcNow;
        var changeDecisions = item.Changes
            .Select(change => new QuestionReviewChangeDecision(change.Id, decisions[change.Id].Decision, change.Removed, change.Inserted))
            .ToList();
        var notes = item.Changes
            .Where(change => decisions[change.Id].Note is not null)
            .Select(change => NoteFor(context, item, change, decisions[change.Id].Note!, command.DecidedBy, now))
            .ToList();

        var itemFields = context.Items.Select(candidate => candidate.Field).ToList();
        var (saved, saveError) = await SaveDecisionAsync(review, command, changeDecisions, notes, itemFields, cancellationToken);
        if (saveError is not null)
            return DecideQuestionReviewItemResult.Fail(saveError.Value);
        review = saved;

        logger.LogInformation(
            "Item {Field} of question review {ReviewId} was decided: {Accepted} of {Changes} changes accepted, {Notes} notes; the review is {Status}.",
            command.Field, review.Id, accepted.Count, item.Changes.Count, notes.Count, review.Status);

        if (review.Status == QuestionReviewStatus.Decided)
            await progress.NotifyAsync(review, cancellationToken);

        var (updated, _) = await details.LoadAsync(review, context.Record, cancellationToken);
        return new DecideQuestionReviewItemResult(
            await details.BuildAsync(updated ?? context with { Review = review }, cancellationToken), null);
    }

    private static QuestionReviewNote NoteFor(QuestionReviewContext context, QuestionReviewItem item,
        QuestionReviewChange change, string note, string createdBy, DateTime now)
    {
        var (targetType, targetId) = item.Kind == QuestionReviewItemKind.Support
            ? (ReviewNoteTarget.QuestionSupport, QuestionReviewDetailService.SupportId(item.Field))
            : (ReviewNoteTarget.Question, context.Question.Id);
        return QuestionReviewNote.Create(targetType, targetId, item.Field, change.Removed, change.Inserted,
            change.ContextBefore, change.ContextAfter, note, context.Review.Id, createdBy, now);
    }

    private async Task<DecideQuestionReviewItemError?> ApplyAsync(QuestionReviewContext context, QuestionReviewItem item,
        IReadOnlySet<string> accepted, CancellationToken cancellationToken)
    {
        var current = context.Current;
        if (QuestionReviewDetailService.IsOutdated(context, current, item.Field))
            return DecideQuestionReviewItemError.ItemOutdated;

        var question = context.Question;
        bool changed;
        switch (item.Kind)
        {
            case QuestionReviewItemKind.Statement:
            {
                var html = Restore(question.Statement, Composed(item, accepted));
                if (html is null)
                    return DecideQuestionReviewItemError.ItemOutdated;
                changed = await questions.UpdateStatementIfUnchangedAsync(question.Id, question.Statement, html, cancellationToken);
                break;
            }
            case QuestionReviewItemKind.Alternative:
            {
                var letter = QuestionReviewDetailService.AlternativeLetter(item.Field);
                var choice = (question.Choices ?? []).Where(candidate => candidate.Option == letter).ToList();
                if (choice.Count != 1)
                    return DecideQuestionReviewItemError.ItemOutdated;
                var html = Restore(choice[0].Explanation, Composed(item, accepted));
                if (html is null)
                    return DecideQuestionReviewItemError.ItemOutdated;
                changed = await questions.UpdateChoiceExplanationIfUnchangedAsync(
                    question.Id, letter, choice[0].Explanation, html, cancellationToken);
                break;
            }
            case QuestionReviewItemKind.Support:
            {
                var supportId = QuestionReviewDetailService.SupportId(item.Field);
                var support = context.Supports.FirstOrDefault(candidate => candidate.Id == supportId);
                if (support is null)
                    return DecideQuestionReviewItemError.QuestionNotFound;
                var html = Restore(support.Content, Composed(item, accepted));
                if (html is null)
                    return DecideQuestionReviewItemError.ItemOutdated;
                changed = await supports.UpdateContentIfUnchangedAsync(support.Id, support.Content, html, cancellationToken);
                break;
            }
            case QuestionReviewItemKind.MainArea:
            {
                var name = item.AfterText;
                if (!IsValidAreaName(name))
                    return DecideQuestionReviewItemError.InvalidClassification;
                await areas.AddMissingAsync(AreaType.Area, [name], cancellationToken);
                changed = await questions.UpdateMainAreaIfUnchangedAsync(question.Id, question.MainArea, name, cancellationToken);
                break;
            }
            case QuestionReviewItemKind.SubAreas:
            {
                var names = item.AfterList.ToArray();
                if (!names.All(IsValidAreaName))
                    return DecideQuestionReviewItemError.InvalidClassification;
                await areas.AddMissingAsync(AreaType.SubArea, names, cancellationToken);
                changed = await questions.UpdateSubAreasIfUnchangedAsync(question.Id, question.SubAreas ?? [], names, cancellationToken);
                break;
            }
            default:
                return DecideQuestionReviewItemError.ItemNotFound;
        }

        return changed ? null : DecideQuestionReviewItemError.ItemOutdated;
    }

    /// <summary>The text before with only the accepted changes applied.</summary>
    private static string Composed(QuestionReviewItem item, IReadOnlySet<string> accepted)
        => QuestionReviewChanges.Apply(item.BeforeText, item.Changes, accepted);

    /// <summary>A name that fits the area registry; names not registered yet are registered on accept.</summary>
    private static bool IsValidAreaName(string name)
        => !string.IsNullOrWhiteSpace(name) && name.Length <= Area.NameMaxLength;

    /// <summary>The corrected text with the current images back in the markers; null if they do not match.</summary>
    private static string? Restore(string? currentHtml, string correctedText)
        => ReviewContentFormatter.RestoreImages(correctedText, ReviewContentFormatter.Format(currentHtml).Images);

    private async Task<(QuestionReviewRequest Review, DecideQuestionReviewItemError? Error)> SaveDecisionAsync(
        QuestionReviewRequest review,
        DecideQuestionReviewItemCommand command,
        IReadOnlyCollection<QuestionReviewChangeDecision> changes,
        IReadOnlyCollection<QuestionReviewNote> notes,
        IReadOnlyCollection<string> itemFields,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            review.Decide(command.Field, changes, command.DecidedBy, itemFields, DateTime.UtcNow);
            var result = await reviews.SaveDecisionAsync(review, notes, cancellationToken);
            if (result == DecisionSaveResult.Saved)
                return (review, null);
            if (result == DecisionSaveResult.AlreadyDecided || attempt >= MaxSaveAttempts)
                return (review, DecideQuestionReviewItemError.ItemAlreadyDecided);

            // Another item of the same review was decided meanwhile: reload and try again.
            var reloaded = await reviews.GetAsync(command.ReviewId, cancellationToken);
            if (reloaded is null)
                return (review, DecideQuestionReviewItemError.ReviewNotFound);
            if (reloaded.IsDecided(command.Field))
                return (reloaded, DecideQuestionReviewItemError.ItemAlreadyDecided);
            if (reloaded.Status != QuestionReviewStatus.AwaitingDecision)
                return (reloaded, DecideQuestionReviewItemError.NotAwaitingDecision);
            review = reloaded;
        }
    }
}
