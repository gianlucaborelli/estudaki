using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Repositories;

namespace Estudaki.Modules.Questions.Application.Queries.Reviews.GetQuestionReviewHistory;

/// <summary>Reviews of a question, most recent first (FR-023); null when the question does not exist.</summary>
public sealed record GetQuestionReviewHistoryQuery(string QuestionId) : IQuery<IReadOnlyList<QuestionReviewHistoryEntry>?>;

public sealed record QuestionReviewHistoryEntry(
    Guid ReviewId,
    string Status,
    string? Error,
    string RequestedBy,
    DateTime RequestedAt,
    DateTime? CompletedAt,
    DateTime? DecidedAt,
    int AcceptedCount,
    int RejectedCount,
    int PartiallyAcceptedCount);

public sealed class GetQuestionReviewHistoryQueryHandler(
    IQuestionRepository questions,
    IQuestionReviewRepository reviews) : IQueryHandler<GetQuestionReviewHistoryQuery, IReadOnlyList<QuestionReviewHistoryEntry>?>
{
    public async Task<IReadOnlyList<QuestionReviewHistoryEntry>?> HandleAsync(GetQuestionReviewHistoryQuery query,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.QuestionId) || await questions.GetById(query.QuestionId) is null)
            return null;

        var history = await reviews.GetHistoryAsync(query.QuestionId, cancellationToken);
        return history
            .Select(review => new QuestionReviewHistoryEntry(
                review.Id, review.Status.ToString(), review.Error, review.RequestedBy, review.RequestedAt,
                review.CompletedAt, review.DecidedAt,
                review.Decisions.Count(decision => decision.Decision == ReviewDecision.Accepted),
                review.Decisions.Count(decision => decision.Decision == ReviewDecision.Rejected),
                review.Decisions.Count(decision => decision.Decision == ReviewDecision.PartiallyAccepted)))
            .ToList();
    }
}
