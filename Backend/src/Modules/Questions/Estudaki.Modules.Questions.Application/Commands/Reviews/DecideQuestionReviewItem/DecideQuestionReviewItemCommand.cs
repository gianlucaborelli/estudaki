using Estudaki.Commons.Core.CQRS;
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

public sealed record DecideQuestionReviewItemResult(QuestionReviewDetail? Detail, DecideQuestionReviewItemError? Error)
{
    public static DecideQuestionReviewItemResult Fail(DecideQuestionReviewItemError error) => new(null, error);
}

public sealed class DecideQuestionReviewItemCommandValidator : AbstractValidator<DecideQuestionReviewItemCommand>
{
    public DecideQuestionReviewItemCommandValidator()
    {
        RuleFor(x => x.ReviewId).NotEmpty().WithMessage("Review id is required.");
        RuleFor(x => x.Field).NotEmpty().MaximumLength(200).WithMessage("Field is required (up to 200 characters).");
        RuleFor(x => x.DecidedBy).NotEmpty().MaximumLength(120).WithMessage("Decider is required.");
        RuleFor(x => x.Changes).NotEmpty().WithMessage("Every change of the item must be decided.");
        RuleForEach(x => x.Changes).ChildRules(change =>
        {
            change.RuleFor(x => x.ChangeId).NotEmpty().MaximumLength(40).WithMessage("Change id is required.");
            change.RuleFor(x => x.Decision)
                .Must(decision => decision is ReviewDecision.Accepted or ReviewDecision.Rejected)
                .WithMessage("Decision must be Accepted or Rejected.");
            change.RuleFor(x => x.Note)
                .Null()
                .When(x => x.Decision == ReviewDecision.Accepted)
                .WithMessage("Only a rejected change can have a note.");
            change.RuleFor(x => x.Note)
                .Must(note => !string.IsNullOrWhiteSpace(note) && note.Trim().Length <= QuestionReviewNote.NoteMaxLength)
                .When(x => x.Note is not null)
                .WithMessage($"The note must have 1 to {QuestionReviewNote.NoteMaxLength} characters.");
        });
    }
}
