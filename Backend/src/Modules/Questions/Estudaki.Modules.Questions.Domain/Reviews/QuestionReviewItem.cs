namespace Estudaki.Modules.Questions.Domain.Reviews;

public enum QuestionReviewItemKind
{
    Statement,
    Alternative,
    Support,
    MainArea,
    SubAreas
}

public enum QuestionReviewItemState
{
    Pending,
    Accepted,
    Rejected,
    PartiallyAccepted,
    Outdated
}

/// <summary>Item fields of a review that are not tied to a content id.</summary>
public static class QuestionReviewFields
{
    public const string MainArea = "mainArea";
    public const string SubAreas = "subAreas";
}

/// <summary>
/// One suggested change, computed from the consultation record (never persisted).
/// <see cref="Before"/> and <see cref="After"/> are text (with image markers) or, for
/// <see cref="QuestionReviewItemKind.SubAreas"/>, a list of names.
/// </summary>
public sealed record QuestionReviewItem(
    string Field,
    QuestionReviewItemKind Kind,
    object Before,
    object After,
    QuestionReviewItemState State = QuestionReviewItemState.Pending,
    int? SupportUsageCount = null,
    string? DecidedBy = null,
    DateTime? DecidedAt = null)
{
    public string BeforeText => Before as string ?? string.Empty;
    public string AfterText => After as string ?? string.Empty;
    public IReadOnlyList<string> BeforeList => Before as IReadOnlyList<string> ?? [];
    public IReadOnlyList<string> AfterList => After as IReadOnlyList<string> ?? [];

    /// <summary>Visible changes, in text order (FR-013a). Main area and sub-areas have one.</summary>
    public IReadOnlyList<QuestionReviewChange> Changes { get; init; } = [];

    /// <summary>Changes hidden by a review note of the consultation input (FR-036).</summary>
    public IReadOnlyList<QuestionReviewHiddenChange> HiddenChanges { get; init; } = [];

    /// <summary>Before and after differ only in quotes, dashes, whitespace or Unicode form (FR-014a).</summary>
    public bool TypographyOnly { get; init; }
}
