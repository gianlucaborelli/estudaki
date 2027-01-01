using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Modules.Ai.Application.Interfaces;
using Estudaki.Modules.Ai.Domain.Entities;

namespace Estudaki.Modules.Ai.Application.Prompts.Complements;

/// <summary>Codes of the complements; the ones shared with the prompts are in <see cref="AIPromptErrors"/>.</summary>
public static class AIPromptComplementErrors
{
    public const string TitleTaken = "ai_prompt_complement.title_taken";
    public const string AlreadyUsed = "ai_prompt_complement.already_used";
    public const string OrderConflict = "ai_prompt_complement.order_conflict";
}

/// <summary>What a prompt detail has only when it is a complement. <c>Prompt</c> is the default one it follows.</summary>
public sealed record AIPromptComplementInfoDto(string Prompt, string Category, string Title, bool CanDelete);

/// <summary>A category and its complements, active or not, in the order they are sent to the AI.</summary>
public sealed record AIPromptComplementCategoryDto(
    string Category, long OrderRevision, IReadOnlyList<AIPromptComplementItemDto> Complements);

public sealed record AIPromptComplementItemDto(
    string Name, string Title, bool IsActive, string CurrentHash, DateTime InUseSince, string? InUseBy, long Revision);

/// <summary><c>Error</c> is one of the codes above; otherwise there is the complement after the change.</summary>
public sealed record AIPromptComplementResult(string? Error, AIPromptDetailDto? Prompt)
{
    public static AIPromptComplementResult Fail(string error) => new(error, null);
}

internal static class AIPromptComplements
{
    public static AIPromptComplementCategoryDto ToCategory(
        string category, AIPromptComplementOrder order, IEnumerable<AIPrompt> complements) => new(
        category, order.Revision,
        [.. order.Sort(complements).Select(complement => new AIPromptComplementItemDto(
            complement.Name, complement.Complement!.Title, complement.IsActive, complement.EffectiveCurrentHash,
            complement.InUseSince, complement.InUseBy, complement.Revision))]);

    /// <summary>A default prompt or an unknown name is not a complement: null.</summary>
    public static async Task<AIPrompt?> FindComplementAsync(
        this IAiRepository prompts, string name, CancellationToken cancellationToken)
        => await prompts.FindByNameAsync(name, cancellationToken) is { Complement: not null } complement ? complement : null;

    /// <summary>
    /// Titles are unique in the category, ignoring case. Two people creating the same title at the same
    /// instant could repeat it, which is harmless: the key is the name (research R15).
    /// </summary>
    public static async Task<bool> IsTitleTakenAsync(this IAiRepository prompts, AiConsultationType type, string category,
        string title, string? exceptName, CancellationToken cancellationToken)
        => (await prompts.GetComplementsAsync(type, category, cancellationToken)).Any(other =>
            other.Name != exceptName && string.Equals(other.Complement!.Title, title.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Any consultation counts, including the ones in progress and the failed ones.</summary>
    public static async Task<bool> WasUsedAsync(
        this IAiConsultationRepository consultations, AIPrompt complement, CancellationToken cancellationToken)
        => (await consultations.CountComplementByPromptHashAsync(complement.Name, cancellationToken)).Count > 0;

    /// <summary>An unknown default prompt is answered as not found, not as an invalid category.</summary>
    public static bool IsValidCategory(string? prompt, string? category)
        => AIPromptCatalog.TypeOf(prompt) is not { } type
           || (category is not null && AiConsultationPrompts.Categories(type).Contains(category));
}
