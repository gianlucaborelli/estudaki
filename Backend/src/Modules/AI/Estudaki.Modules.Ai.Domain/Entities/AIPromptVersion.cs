namespace Estudaki.Modules.Ai.Domain.Entities;

/// <summary>Immutable text of a prompt, identified by its hash.</summary>
public sealed class AIPromptVersion
{
    public string Hash { get; private set; } = string.Empty;
    public string Text { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    /// <summary>Null in the version that started the history (unknown author).</summary>
    public string? CreatedBy { get; private set; }

    private AIPromptVersion() { }

    internal static AIPromptVersion Create(string text, DateTime createdAt, string? createdBy) => new()
    {
        Hash = PromptHash.Compute(text),
        Text = text,
        CreatedAt = createdAt,
        CreatedBy = createdBy
    };
}
