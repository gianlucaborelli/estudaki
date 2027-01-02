using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.Errors;
using Estudaki.Modules.Questions.Application.Validation;
using Estudaki.Modules.Questions.Application.Reviews;
using Estudaki.Modules.Questions.Domain.Entities;
using FluentValidation;

namespace Estudaki.Modules.Questions.Application.Commands.Reviews.DecideQuestionReviewItem;

/// <summary>
/// Decision on one change of the item: accepted, rejected, or rejected with a <see cref="Note"/>
/// (FR-016, FR-034).
/// </summary>
public sealed record ReviewChangeDecision(string ChangeId, ReviewDecision Decision, string? Note);

/// <summary>
/// Confirms one item of a review, with every visible change decided (FR-016). There is no
/// "accept/reject all": each change carries its own decision.
/// </summary>
public sealed record DecideQuestionReviewItemCommand(
    Guid ReviewId,
    string Field,
    IReadOnlyList<ReviewChangeDecision> Changes,
    string DecidedBy) : ICommand<DecideQuestionReviewItemResult>;

public enum DecideQuestionReviewItemError
{
    ReviewNotFound,
    ItemNotFound,
    QuestionNotFound,
    NotAwaitingDecision,
    ItemAlreadyDecided,
    ItemOutdated,
    InvalidClassification,
    /// <summary>The changes sent are not exactly the visible changes of the item.</summary>
    ChangesMismatch,
    RecordUnavailable
}

public static class DecideQuestionReviewItemErrorExtensions
{
    public static ErrorDefinition ToError(this DecideQuestionReviewItemError error) => error switch
    {
        DecideQuestionReviewItemError.ReviewNotFound => QuestionErrors.ReviewNotFound,
        DecideQuestionReviewItemError.ItemNotFound => QuestionErrors.ReviewItemNotFound,
        DecideQuestionReviewItemError.QuestionNotFound => QuestionErrors.QuestionNotFound,
        DecideQuestionReviewItemError.NotAwaitingDecision => QuestionErrors.ReviewNotAwaitingDecision,
        DecideQuestionReviewItemError.ItemAlreadyDecided => QuestionErrors.ReviewItemAlreadyDecided,
        DecideQuestionReviewItemError.ItemOutdated => QuestionErrors.ReviewItemOutdated,
        DecideQuestionReviewItemError.InvalidClassification => QuestionErrors.ReviewInvalidClassification,
        DecideQuestionReviewItemError.ChangesMismatch => QuestionErrors.ReviewChangesMismatch,
        DecideQuestionReviewItemError.RecordUnavailable => QuestionErrors.ReviewRecordUnavailable,
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, null)
    };
}

public sealed record DecideQuestionReviewItemResult(QuestionReviewDetail? Detail, DecideQuestionReviewItemError? Error)
{
    public static DecideQuestionReviewItemResult Fail(DecideQuestionReviewItemError error) => new(null, error);
}

public sealed class DecideQuestionReviewItemCommandValidator : AbstractValidator<DecideQuestionReviewItemCommand>
{
    public DecideQuestionReviewItemCommandValidator()
    {
        RuleFor(x => x.ReviewId).NotEmpty().WithLocalizedMessage(QuestionMessages.ReviewRequired);
        RuleFor(x => x.Field).Must(value => value.IsFilled(200)).WithLocalizedMessage(QuestionMessages.ReviewItemInvalid);
        RuleFor(x => x.DecidedBy).Must(value => value.IsFilled(120)).WithLocalizedMessage(QuestionMessages.RequesterInvalid);
        RuleFor(x => x.Changes).NotEmpty().WithLocalizedMessage(QuestionMessages.ReviewChangesRequired);
        RuleForEach(x => x.Changes).ChildRules(change =>
        {
            change.RuleFor(x => x.ChangeId).Must(value => value.IsFilled(40)).WithLocalizedMessage(QuestionMessages.ReviewChangeInvalid);
            change.RuleFor(x => x.Decision)
                .Must(decision => decision is ReviewDecision.Accepted or ReviewDecision.Rejected)
                .WithLocalizedMessage(QuestionMessages.ReviewDecisionInvalid);
            change.RuleFor(x => x.Note)
                .Null()
                .When(x => x.Decision == ReviewDecision.Accepted)
                .WithLocalizedMessage(QuestionMessages.ReviewNoteNotAllowed);
            change.RuleFor(x => x.Note)
                .Must(note => !string.IsNullOrWhiteSpace(note) && note.Trim().Length <= QuestionReviewNote.NoteMaxLength)
                .When(x => x.Note is not null)
                .WithLocalizedMessage(QuestionMessages.ReviewNoteInvalid, QuestionReviewNote.NoteMaxLength);
        });
    }
}
