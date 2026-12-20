using Estudaki.Commons.Core.Models;

namespace Estudaki.Commons.Core.AI.Consultations;

/// <summary>
/// Published by the AI module when a consultation reaches a final state. The full record is in
/// storage, under <see cref="AiConsultationStorage"/>.
/// </summary>
public sealed class AiConsultationCompleted : IntegrationEvent
{
    public Guid ConsultationId { get; init; }

    public AiConsultationType Type { get; init; }

    public AiConsultationOutcome Status { get; init; }

    /// <summary>Failure code (<see cref="AiConsultationErrors"/>); null when completed.</summary>
    public string? Error { get; init; }

    public DateTime CompletedAt { get; init; }
}

/// <summary>Stable failure codes of an AI consultation.</summary>
public static class AiConsultationErrors
{
    public const string ProviderError = "provider_error";
    public const string InvalidResponse = "invalid_response";
    public const string PromptNotFound = "prompt_not_found";
}
