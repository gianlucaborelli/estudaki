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
