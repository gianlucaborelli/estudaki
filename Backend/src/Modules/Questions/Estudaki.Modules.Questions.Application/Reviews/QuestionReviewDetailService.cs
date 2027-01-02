using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.AI.Consultations.QuestionReview;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.Errors;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;
using Estudaki.Modules.Questions.Domain.Reviews;

namespace Estudaki.Modules.Questions.Application.Reviews;

/// <summary>Detail of a review: what the AI suggested, item by item, with the state of each one.</summary>
public sealed record QuestionReviewDetail(
    Guid ReviewId,
    string QuestionId,
    string PublicNoticeId,
    string Status,
    string? Error,
    string RequestedBy,
    DateTime RequestedAt,
    DateTime? CompletedAt,
    DateTime? DecidedAt,
    string Summary,
    IReadOnlyList<QuestionDefect> Defects,
    IReadOnlyList<QuestionReviewItem> Items,
    QuestionReviewPrompts? Prompts = null);

/// <summary>
/// Prompts used by the review, as they were at that moment (#49): the default one and its complements in
/// the order sent. There are none while the review has no record.
/// </summary>
public sealed record QuestionReviewPrompts(string Name, string Hash, IReadOnlyList<QuestionReviewPromptComplement> Complements);

public sealed record QuestionReviewPromptComplement(string Title, string Hash);

public enum QuestionReviewDetailError
{
    ReviewNotFound,
    QuestionNotFound,
    RecordUnavailable
}

public static class QuestionReviewDetailErrorExtensions
{
    public static ErrorDefinition ToError(this QuestionReviewDetailError error) => error switch
    {
        QuestionReviewDetailError.ReviewNotFound => QuestionErrors.ReviewNotFound,
        QuestionReviewDetailError.QuestionNotFound => QuestionErrors.QuestionNotFound,
        QuestionReviewDetailError.RecordUnavailable => QuestionErrors.ReviewRecordUnavailable,
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, null)
    };
}

public sealed record QuestionReviewDetailResult(QuestionReviewDetail? Detail, QuestionReviewDetailError? Error)
{
    public static QuestionReviewDetailResult Fail(QuestionReviewDetailError error) => new(null, error);
}

/// <summary>Everything needed to show or decide a review: the record, the current question and the items.</summary>
public sealed record QuestionReviewContext(
    QuestionReviewRequest Review,
    Question Question,
    IReadOnlyList<QuestionSupport> Supports,
    AiConsultationRecord<ReviewQuestionInput, QuestionReview>? Record,
    IReadOnlyList<QuestionReviewItem> Items)
{
    public ReviewQuestionInput Current => ReviewQuestionInputMapper.Map(Question, Supports);
}

/// <summary>
/// Builds the review items from the comparison of the record (FR-013) and computes their state:
/// <c>Accepted</c>/<c>Rejected</c>/<c>PartiallyAccepted</c> from the decisions (with the decision on each change), <c>Outdated</c> when the current form of the
/// field is no longer the one sent to the AI (FR-017), otherwise <c>Pending</c>.
/// </summary>
public sealed class QuestionReviewDetailService(
    IQuestionRepository questions,
    IQuestionSupportRepository supports,
    QuestionReviewRecordReader records)
{
    public async Task<(QuestionReviewContext? Context, QuestionReviewDetailError? Error)> LoadAsync(
        QuestionReviewRequest review,
        AiConsultationRecord<ReviewQuestionInput, QuestionReview>? knownRecord = null,
        CancellationToken cancellationToken = default)
    {
        var question = await questions.GetById(review.QuestionId);
        if (question is null)
            return (null, QuestionReviewDetailError.QuestionNotFound);

        var hasRecord = review.Status is QuestionReviewStatus.AwaitingDecision or QuestionReviewStatus.Decided;
        var record = knownRecord;
        if (hasRecord && record is null)
        {
            record = await records.ReadAsync(review, cancellationToken);
            if (record is null)
                return (null, QuestionReviewDetailError.RecordUnavailable);
        }

        var items = hasRecord ? QuestionReviewComparer.Compare(record!.Input!, record.Output?.Question) : [];
        var supportIds = (question.QuestionSupports ?? [])
            .Concat(items.Where(item => item.Kind == QuestionReviewItemKind.Support).Select(item => SupportId(item.Field)))
            .Distinct()
            .ToList();
        var currentSupports = supportIds.Count == 0 ? [] : await supports.GetByIds(supportIds);

        return (new QuestionReviewContext(review, question, currentSupports, record, items), null);
    }

    public async Task<QuestionReviewDetail> BuildAsync(QuestionReviewContext context, CancellationToken cancellationToken = default)
    {
        var review = context.Review;
        var current = context.Current;
        var items = new List<QuestionReviewItem>(context.Items.Count);

        foreach (var item in context.Items)
        {
            var decision = review.Decisions.FirstOrDefault(decision => decision.Field == item.Field);
            int? usage = item.Kind == QuestionReviewItemKind.Support
                ? (int)await questions.CountByQuestionSupportAsync(SupportId(item.Field), cancellationToken)
                : null;

            items.Add(decision is not null
                ? item with
                {
                    State = decision.Decision switch
                    {
                        ReviewDecision.Accepted => QuestionReviewItemState.Accepted,
                        ReviewDecision.PartiallyAccepted => QuestionReviewItemState.PartiallyAccepted,
                        _ => QuestionReviewItemState.Rejected
                    },
                    Changes = item.Changes
                        .Select(change => change with
                        {
                            Decision = decision.Changes.FirstOrDefault(candidate => candidate.ChangeId == change.Id)?.Decision
                        })
                        .ToList(),
                    SupportUsageCount = usage,
                    DecidedBy = decision.DecidedBy,
                    DecidedAt = decision.DecidedAt
                }
                : item with
                {
                    State = IsOutdated(context, current, item.Field)
                        ? QuestionReviewItemState.Outdated
                        : QuestionReviewItemState.Pending,
                    SupportUsageCount = usage
                });
        }

        var output = context.Record?.Output;
        return new QuestionReviewDetail(
            review.Id, review.QuestionId, review.PublicNoticeId, review.Status.ToString(), review.Error,
            review.RequestedBy, review.RequestedAt, review.CompletedAt, review.DecidedAt,
            output?.Summary ?? string.Empty, output?.Defects ?? [], items, Prompts(context.Record));
    }

    private static QuestionReviewPrompts? Prompts(AiConsultationRecord<ReviewQuestionInput, QuestionReview>? record)
        => record is null
            ? null
            : new QuestionReviewPrompts(record.PromptName, record.PromptHash,
                [.. record.Complements.Select(complement => new QuestionReviewPromptComplement(complement.Title, complement.PromptHash))]);

    /// <summary>The current form of the field differs from the one sent to the AI.</summary>
    public static bool IsOutdated(QuestionReviewContext context, ReviewQuestionInput current, string field)
        => !ReviewQuestionInputMapper.SameValue(
            ReviewQuestionInputMapper.FieldValue(context.Record!.Input!, field),
            ReviewQuestionInputMapper.FieldValue(current, field));

    public static string SupportId(string field) => field[ReviewContent.SupportPrefix.Length..];

    public static string AlternativeLetter(string field) => field[ReviewContent.AlternativePrefix.Length..];
}
