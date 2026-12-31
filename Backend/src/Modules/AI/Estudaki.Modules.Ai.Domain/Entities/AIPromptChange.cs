namespace Estudaki.Modules.Ai.Domain.Entities;

/// <summary>Why the version in use changed.</summary>
public enum AIPromptChangeReason
{
    /// <summary>Text already registered when the history started.</summary>
    HistoryStart,
    NewVersion,
    Revert,

    /// <summary>A saved text equal to an old version: that version is used again.</summary>
    ReusedText
}

/// <summary>Record of a change of the version in use.</summary>
public sealed class AIPromptChange
{
    public string? FromHash { get; private set; }
    public string ToHash { get; private set; } = string.Empty;
    public AIPromptChangeReason Reason { get; private set; }
    public DateTime ChangedAt { get; private set; }
    public string? ChangedBy { get; private set; }

    private AIPromptChange() { }

    internal static AIPromptChange Create(
        string? fromHash, string toHash, AIPromptChangeReason reason, DateTime changedAt, string? changedBy) => new()
    {
        FromHash = fromHash,
        ToHash = toHash,
        Reason = reason,
        ChangedAt = changedAt,
        ChangedBy = changedBy
    };
}
