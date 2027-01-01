namespace Estudaki.Modules.Ai.Domain.Entities;

/// <summary>A complementary prompt used by a consultation, as it was at that moment (#49).</summary>
public sealed class AiConsultationComplement
{
    public Guid ConsultationId { get; private set; }

    /// <summary>Order in which it was sent, from 1.</summary>
    public int Position { get; private set; }

    public string PromptName { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string PromptHash { get; private set; } = string.Empty;

    private AiConsultationComplement() { }

    internal AiConsultationComplement(Guid consultationId, int position)
    {
        ConsultationId = consultationId;
        Position = position;
    }

    internal void Set(UsedComplement used)
    {
        PromptName = used.PromptName;
        Title = used.Title;
        PromptHash = used.PromptHash;
    }
}

/// <summary>A complement that is about to be sent to the AI.</summary>
public sealed record UsedComplement(string PromptName, string Title, string PromptHash);
