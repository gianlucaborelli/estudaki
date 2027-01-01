namespace Estudaki.Commons.Core.AI.Consultations;

/// <summary>
/// Full record of a completed consultation, stored once in the bucket. The AI module writes it
/// with <c>JsonElement</c> input and output (it does not know the types); the caller reads it
/// with its own types.
/// </summary>
public sealed class AiConsultationRecord<TInput, TOutput>
{
    public Guid ConsultationId { get; set; }
    public AiConsultationType Type { get; set; }
    public string? Reference { get; set; }
    public string PromptName { get; set; } = string.Empty;
    public string PromptHash { get; set; } = string.Empty;
    public string PromptText { get; set; } = string.Empty;

    /// <summary>Exact instructions sent to the AI; null when they are <see cref="PromptText"/> (no complements).</summary>
    public string? Instructions { get; set; }

    /// <summary>Complementary prompts used, in the order sent; empty in the records older than them (#49).</summary>
    public List<AiConsultationRecordComplement> Complements { get; set; } = [];

    public string? Model { get; set; }
    public TInput? Input { get; set; }
    public string RawResponse { get; set; } = string.Empty;
    public TOutput? Output { get; set; }
    public long? InputTokens { get; set; }
    public long? OutputTokens { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime CompletedAt { get; set; }
}

/// <summary>A complementary prompt as it was when the consultation used it.</summary>
public sealed class AiConsultationRecordComplement
{
    public string PromptName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string PromptHash { get; set; } = string.Empty;
}
