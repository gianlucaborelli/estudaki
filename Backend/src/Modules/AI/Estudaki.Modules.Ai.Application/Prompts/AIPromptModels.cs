using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Modules.Ai.Application.Interfaces;
using Estudaki.Modules.Ai.Application.Prompts.Complements;
using Estudaki.Modules.Ai.Domain.Entities;

namespace Estudaki.Modules.Ai.Application.Prompts;

public enum AIPromptStatus
{
    InUse,

    /// <summary>
    /// Used by the code, but inactive: the consultations that need it fail. An inactive complement (#49)
    /// is just not sent.
    /// </summary>
    Inactive,

    /// <summary>Used by the code, but without a text: the consultations that need it fail.</summary>
    NotRegistered,

    /// <summary>Registered, but not used by the code: read only.</summary>
    NotUsed
}

/// <summary>Stable codes of the prompt operations, answered as the <c>code</c> of the Problem Details.</summary>
public static class AIPromptErrors
{
    public const string NotFound = "ai_prompt.not_found";
    public const string VersionNotFound = "ai_prompt.version_not_found";
    public const string ReadOnly = "ai_prompt.read_only";
    public const string AlreadyCurrent = "ai_prompt.already_current";
    public const string Conflict = "ai_prompt.conflict";
}

/// <summary>
/// A prompt and its version in use. <c>InUseSince</c> and <c>InUseBy</c> say when and by whom that
/// version came into use. Enums are text: the API has no global enum converter.
/// </summary>
public record AIPromptSummaryDto(
    string Name,
    string? Description,
    string? ConsultationType,
    string Status,
    string? CurrentHash,
    DateTime? InUseSince,
    string? InUseBy);

public sealed record AIPromptDetailDto(
    string Name,
    string? Description,
    string? ConsultationType,
    string Status,
    string? CurrentHash,
    DateTime? InUseSince,
    string? InUseBy,
    string? Content,
    long Revision,
    bool Editable,
    int MaxLength,
    AIPromptComplementInfoDto? Complement = null)
    : AIPromptSummaryDto(Name, Description, ConsultationType, Status, CurrentHash, InUseSince, InUseBy);

/// <summary>Crosses the prompts used by the code with the registered ones (research R6).</summary>
internal static class AIPromptCatalog
{
    public static AIPromptSummaryDto Summary(string name, AIPrompt? prompt) => new(
        name, prompt?.Description, ConsultationType(name), Status(name, prompt).ToString(),
        prompt?.EffectiveCurrentHash, prompt?.InUseSince, prompt?.InUseBy);

    public static AIPromptDetailDto Detail(string name, AIPrompt? prompt) => new(
        name, prompt?.Description, ConsultationType(name), Status(name, prompt).ToString(),
        prompt?.EffectiveCurrentHash, prompt?.InUseSince, prompt?.InUseBy,
        prompt?.Content, prompt?.Revision ?? 0, AiConsultationPrompts.IsKnown(name), AIPrompt.MaxContentLength);

    /// <summary>Detail of a default prompt or of a complement, which needs to know if it was ever used.</summary>
    public static async Task<AIPromptDetailDto> DetailAsync(
        AIPrompt prompt, IAiConsultationRepository consultations, CancellationToken cancellationToken)
        => prompt.Complement is null
            ? Detail(prompt.Name, prompt)
            : ComplementDetail(prompt, canDelete: !await consultations.WasUsedAsync(prompt, cancellationToken));

    public static AIPromptDetailDto ComplementDetail(AIPrompt prompt, bool canDelete)
    {
        var complement = prompt.Complement!;
        return Detail(prompt.Name, prompt) with
        {
            ConsultationType = complement.ConsultationType.ToString(),
            Status = (prompt.IsActive ? AIPromptStatus.InUse : AIPromptStatus.Inactive).ToString(),
            Editable = true,
            Complement = new AIPromptComplementInfoDto(
                AiConsultationPrompts.PromptName(complement.ConsultationType), complement.Category, complement.Title, canDelete)
        };
    }

    /// <summary>Consultation type of a default prompt; null for any other name.</summary>
    public static AiConsultationType? TypeOf(string? name) => AiConsultationPrompts.KnownPrompts
        .Where(known => known.PromptName == name)
        .Select(known => (AiConsultationType?)known.Type)
        .FirstOrDefault();

    private static AIPromptStatus Status(string name, AIPrompt? prompt)
    {
        if (!AiConsultationPrompts.IsKnown(name))
            return AIPromptStatus.NotUsed;
        if (prompt is null)
            return AIPromptStatus.NotRegistered;
        return prompt.IsActive ? AIPromptStatus.InUse : AIPromptStatus.Inactive;
    }

    private static string? ConsultationType(string name) => TypeOf(name)?.ToString();
}
