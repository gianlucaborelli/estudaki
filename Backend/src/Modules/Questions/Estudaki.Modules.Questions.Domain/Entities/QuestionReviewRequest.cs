using Estudaki.Commons.Core.AI.Consultations;

namespace Estudaki.Modules.Questions.Domain.Entities;

public enum QuestionReviewStatus
{
    Pending,
    Failed,
    AwaitingDecision,
    Decided
}

/// <summary>Stable failure codes of a question review (the AI ones come from <see cref="AiConsultationErrors"/>).</summary>
public static class QuestionReviewErrors
{
    public const string PublishFailed = "publish_failed";
    public const string Timeout = "timeout";
}

/// <summary>
/// The request to review one question with AI (the "mark"). Its id is the id of the AI consultation.
/// <code>
/// (new) ─▶ Pending ─┬─ PublishFailed ──────────▶ Failed (publish_failed)
///                   ├─ Expire ─────────────────▶ Failed (timeout)
///                   ├─ CompleteFailed(code) ───▶ Failed (code)
///                   ├─ Complete(0 items) ──────▶ Decided
///                   └─ Complete(≥1 item) ──────▶ AwaitingDecision ─ last item decided ─▶ Decided
/// </code>
/// Completion notices on a state other than Pending are ignored. "In progress" means Pending or
/// AwaitingDecision.
/// </summary>
public sealed class QuestionReviewRequest
{
    private readonly List<QuestionReviewDecision> _decisions = [];

    public Guid Id { get; private set; }
    public string QuestionId { get; private set; } = string.Empty;
    public string PublicNoticeId { get; private set; } = string.Empty;
    public AiConsultationType Type { get; private set; }
    public QuestionReviewStatus Status { get; private set; }
    public string? Error { get; private set; }
    public string RequestedBy { get; private set; } = string.Empty;
    public DateTime RequestedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public DateTime? DecidedAt { get; private set; }
    public IReadOnlyList<QuestionReviewDecision> Decisions => _decisions;

    private QuestionReviewRequest()
    {
    }

    public static QuestionReviewRequest Create(string questionId, string publicNoticeId, string requestedBy, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(questionId))
            throw new ArgumentException("The question id is required.", nameof(questionId));

        return new QuestionReviewRequest
        {
            Id = Guid.CreateVersion7(),
            QuestionId = questionId,
            PublicNoticeId = publicNoticeId,
            Type = AiConsultationType.QuestionReview,
            Status = QuestionReviewStatus.Pending,
            RequestedBy = requestedBy,
            RequestedAt = now
        };
    }

    public bool IsInProgress => Status is QuestionReviewStatus.Pending or QuestionReviewStatus.AwaitingDecision;

    /// <summary>The request could not be sent to the AI queue.</summary>
    public bool PublishFailed(DateTime now) => FailPending(QuestionReviewErrors.PublishFailed, now);

    /// <summary>The AI did not answer within the deadline.</summary>
    public bool Expire(DateTime now) => FailPending(QuestionReviewErrors.Timeout, now);

    /// <summary>The AI consultation failed (<paramref name="error"/> is its code).</summary>
    public bool CompleteFailed(string? error, DateTime now)
        => FailPending(string.IsNullOrWhiteSpace(error) ? AiConsultationErrors.ProviderError : error, now);

    /// <summary>
    /// The AI answered. With no suggested change the review is already decided. Returns false (and
    /// changes nothing) when the review is no longer pending.
    /// </summary>
    public bool Complete(int itemCount, DateTime now)
    {
        if (Status != QuestionReviewStatus.Pending)
            return false;

        CompletedAt = now;
        if (itemCount == 0)
        {
            Status = QuestionReviewStatus.Decided;
            DecidedAt = now;
        }
        else
        {
            Status = QuestionReviewStatus.AwaitingDecision;
        }

        return true;
    }

    public bool IsDecided(string field) => _decisions.Any(decision => decision.Field == field);

    /// <summary>
    /// Records the decision on one item and on each of its changes. When every item of
    /// <paramref name="itemFields"/> is decided the review becomes <see cref="QuestionReviewStatus.Decided"/>.
    /// </summary>
    public QuestionReviewDecision Decide(
        string field,
        IReadOnlyCollection<QuestionReviewChangeDecision> changes,
        string decidedBy,
        IReadOnlyCollection<string> itemFields,
        DateTime now)
    {
        if (Status != QuestionReviewStatus.AwaitingDecision)
            throw new InvalidOperationException($"Review {Id} is not awaiting a decision (it is {Status}).");
        if (!itemFields.Contains(field))
            throw new ArgumentException($"Field '{field}' is not an item of review {Id}.", nameof(field));
        if (IsDecided(field))
            throw new InvalidOperationException($"Field '{field}' of review {Id} was already decided.");

        var item = new QuestionReviewDecision(Id, field, QuestionReviewDecision.Outcome(changes), decidedBy, now, changes);
        _decisions.Add(item);

        if (itemFields.All(IsDecided))
        {
            Status = QuestionReviewStatus.Decided;
            DecidedAt = now;
        }

        return item;
    }

    private bool FailPending(string error, DateTime now)
    {
        if (Status != QuestionReviewStatus.Pending)
            return false;

        Status = QuestionReviewStatus.Failed;
        Error = error;
        CompletedAt = now;
        return true;
    }
}
