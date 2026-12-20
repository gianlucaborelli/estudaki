namespace Estudaki.Modules.Questions.Domain.Entities;

/// <summary>
/// Decision on a change, or the outcome of an item: <see cref="PartiallyAccepted"/> only for an item
/// with accepted and rejected changes.
/// </summary>
public enum ReviewDecision
{
    Accepted,
    Rejected,
    PartiallyAccepted
}

/// <summary>
/// Decision on one item (field) of a review, with the decision on each of its changes. The full before
/// and after values are not copied here: they come from the consultation record.
/// </summary>
public sealed class QuestionReviewDecision
{
    private readonly List<QuestionReviewChangeDecision> _changes = [];

    public Guid ConsultationId { get; private set; }

    /// <summary><c>statement</c>, <c>alternative:{letter}</c>, <c>support:{id}</c>, <c>mainArea</c> or <c>subAreas</c>.</summary>
    public string Field { get; private set; } = string.Empty;

    /// <summary>Outcome of the item: accepted, rejected or partially accepted.</summary>
    public ReviewDecision Decision { get; private set; }
    public string DecidedBy { get; private set; } = string.Empty;
    public DateTime DecidedAt { get; private set; }
    public IReadOnlyList<QuestionReviewChangeDecision> Changes => _changes;

    private QuestionReviewDecision()
    {
    }

    public QuestionReviewDecision(Guid consultationId, string field, ReviewDecision decision, string decidedBy, DateTime decidedAt,
        IEnumerable<QuestionReviewChangeDecision>? changes = null)
    {
        ConsultationId = consultationId;
        Field = field;
        Decision = decision;
        DecidedBy = decidedBy;
        DecidedAt = decidedAt;
        _changes.AddRange(changes ?? []);
    }

    /// <summary>The outcome of an item from the decisions on its changes.</summary>
    public static ReviewDecision Outcome(IReadOnlyCollection<QuestionReviewChangeDecision> changes)
    {
        if (changes.Count == 0)
            throw new ArgumentException("An item has at least one change.", nameof(changes));
        if (changes.All(change => change.Decision == ReviewDecision.Accepted))
            return ReviewDecision.Accepted;
        return changes.All(change => change.Decision == ReviewDecision.Rejected)
            ? ReviewDecision.Rejected
            : ReviewDecision.PartiallyAccepted;
    }
}

/// <summary>Decision on one change of an item, with the texts it removed and inserted.</summary>
public sealed class QuestionReviewChangeDecision
{
    public string ChangeId { get; private set; } = string.Empty;

    /// <summary><see cref="ReviewDecision.Accepted"/> or <see cref="ReviewDecision.Rejected"/>.</summary>
    public ReviewDecision Decision { get; private set; }
    public string Removed { get; private set; } = string.Empty;
    public string Inserted { get; private set; } = string.Empty;

    private QuestionReviewChangeDecision()
    {
    }

    public QuestionReviewChangeDecision(string changeId, ReviewDecision decision, string removed, string inserted)
    {
        if (decision == ReviewDecision.PartiallyAccepted)
            throw new ArgumentException("A change is either accepted or rejected.", nameof(decision));

        ChangeId = changeId;
        Decision = decision;
        Removed = removed;
        Inserted = inserted;
    }
}
