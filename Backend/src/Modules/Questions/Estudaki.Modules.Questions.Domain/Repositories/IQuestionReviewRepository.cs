using Estudaki.Modules.Questions.Domain.Entities;

namespace Estudaki.Modules.Questions.Domain.Repositories;

public enum DecisionSaveResult
{
    Saved,
    /// <summary>The item was decided by someone else (primary key of the decision taken).</summary>
    AlreadyDecided,
    /// <summary>The review changed meanwhile (another decision): reload and try again.</summary>
    Conflict
}

/// <summary>Thrown when a review changed since it was read (optimistic concurrency).</summary>
public sealed class QuestionReviewConcurrencyException(Guid reviewId, Exception? innerException = null)
    : Exception($"Question review {reviewId} was changed by another operation.", innerException)
{
    public Guid ReviewId { get; } = reviewId;
}

public interface IQuestionReviewRepository
{
    /// <summary>
    /// Inserts the pending reviews one by one. A review that hits the "one open review per question
    /// and type" unique index is skipped. Returns the reviews actually inserted.
    /// </summary>
    Task<IReadOnlyList<QuestionReviewRequest>> AddPendingAsync(IReadOnlyList<QuestionReviewRequest> reviews,
        CancellationToken cancellationToken = default);

    /// <summary>The review with its decisions, or null.</summary>
    Task<QuestionReviewRequest?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The most recent review of each question that has one (with decisions).</summary>
    Task<IReadOnlyList<QuestionReviewRequest>> GetLatestByQuestionsAsync(IReadOnlyCollection<string> questionIds,
        CancellationToken cancellationToken = default);

    /// <summary>Every review of the question, most recent first (with decisions).</summary>
    Task<IReadOnlyList<QuestionReviewRequest>> GetHistoryAsync(string questionId, CancellationToken cancellationToken = default);

    /// <summary>Pending reviews requested before <paramref name="requestedBefore"/>.</summary>
    Task<IReadOnlyList<QuestionReviewRequest>> GetPendingRequestedBeforeAsync(DateTime requestedBefore,
        CancellationToken cancellationToken = default);

    /// <summary>Saves the review; throws <see cref="QuestionReviewConcurrencyException"/> if it changed meanwhile.</summary>
    Task UpdateAsync(QuestionReviewRequest review, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a new decision (and the review status), with the review notes it created, in one
    /// transaction, without throwing on concurrent decisions.
    /// </summary>
    Task<DecisionSaveResult> SaveDecisionAsync(QuestionReviewRequest review, IReadOnlyCollection<QuestionReviewNote> notes,
        CancellationToken cancellationToken = default);
}
