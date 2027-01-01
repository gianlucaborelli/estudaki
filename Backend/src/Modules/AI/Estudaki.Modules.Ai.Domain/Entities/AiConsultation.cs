using Estudaki.Commons.Core.AI.Consultations;

namespace Estudaki.Modules.Ai.Domain.Entities;

public enum AiConsultationStatus
{
    Processing,
    Completed,
    Failed
}

/// <summary>
/// One call to the AI provider, with what is needed to bill and audit it. The id comes from the
/// request (the caller generates it), which makes a redelivered request idempotent.
/// <code>
/// (new) ─Start─▶ Processing ─Complete─▶ Completed
///                   │  ▲
///                   │  └─Resume (redelivery): Attempts + 1
///                   └─Fail(code)─▶ Failed
/// </code>
/// Completed and Failed are final.
/// </summary>
public sealed class AiConsultation
{
    public const int ErrorDetailMaxLength = 2000;

    public Guid Id { get; private set; }
    public AiConsultationType Type { get; private set; }
    public string? Reference { get; private set; }
    public string PromptName { get; private set; } = string.Empty;
    public string? PromptHash { get; private set; }
    public string? Model { get; private set; }
    public long? InputTokens { get; private set; }
    public long? OutputTokens { get; private set; }
    public AiConsultationStatus Status { get; private set; }
    public string? Error { get; private set; }
    public string? ErrorDetail { get; private set; }
    public int Attempts { get; private set; }
    public string RequestedBy { get; private set; } = string.Empty;
    public DateTime RequestedAt { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public long? DurationMs { get; private set; }

    /// <summary>Complementary prompts of the last attempt, in the order sent (#49).</summary>
    public IReadOnlyList<AiConsultationComplement> Complements => _complements;

    private readonly List<AiConsultationComplement> _complements = [];

    private AiConsultation()
    {
    }

    public static AiConsultation Start(
        Guid id,
        AiConsultationType type,
        string? reference,
        string promptName,
        string requestedBy,
        DateTime requestedAt,
        DateTime now)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("The consultation id is required.", nameof(id));

        return new AiConsultation
        {
            Id = id,
            Type = type,
            Reference = reference,
            PromptName = promptName,
            RequestedBy = requestedBy,
            RequestedAt = requestedAt,
            StartedAt = now,
            Status = AiConsultationStatus.Processing,
            Attempts = 1
        };
    }

    public bool IsFinal => Status is AiConsultationStatus.Completed or AiConsultationStatus.Failed;

    /// <summary>A redelivered request found the consultation still processing: try again.</summary>
    public void Resume()
    {
        EnsureProcessing(nameof(Resume));
        Attempts++;
    }

    /// <summary>
    /// Prompts used in this attempt: the hash (SHA-256, hex) of the default text and the complements,
    /// which replace the ones of a previous attempt.
    /// </summary>
    public void UsePrompt(string promptHash, IReadOnlyList<UsedComplement> complements)
    {
        EnsureProcessing(nameof(UsePrompt));
        PromptHash = promptHash;

        // Positions are part of the key: the existing rows are updated instead of being exchanged.
        if (_complements.Count > complements.Count)
            _complements.RemoveRange(complements.Count, _complements.Count - complements.Count);
        for (var index = 0; index < complements.Count; index++)
        {
            if (index == _complements.Count)
                _complements.Add(new AiConsultationComplement(Id, index + 1));
            _complements[index].Set(complements[index]);
        }
    }

    public void Complete(string? model, long? inputTokens, long? outputTokens, long durationMs, DateTime now)
    {
        EnsureProcessing(nameof(Complete));
        Model = model;
        InputTokens = inputTokens;
        OutputTokens = outputTokens;
        DurationMs = durationMs;
        CompletedAt = now;
        Error = null;
        ErrorDetail = null;
        Status = AiConsultationStatus.Completed;
    }

    public void Fail(string error, string? detail, long durationMs, DateTime now)
    {
        EnsureProcessing(nameof(Fail));
        if (string.IsNullOrWhiteSpace(error))
            throw new ArgumentException("The failure code is required.", nameof(error));

        Error = error;
        ErrorDetail = detail is { Length: > ErrorDetailMaxLength } ? detail[..ErrorDetailMaxLength] : detail;
        DurationMs = durationMs;
        CompletedAt = now;
        Status = AiConsultationStatus.Failed;
    }

    private void EnsureProcessing(string operation)
    {
        if (Status != AiConsultationStatus.Processing)
            throw new InvalidOperationException(
                $"Cannot {operation} AI consultation {Id}: it is already {Status}.");
    }
}
