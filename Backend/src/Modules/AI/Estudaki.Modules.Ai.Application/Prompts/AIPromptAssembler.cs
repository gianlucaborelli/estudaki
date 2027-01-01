using System.Text;
using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Modules.Ai.Application.Interfaces;
using Estudaki.Modules.Ai.Domain.Entities;

namespace Estudaki.Modules.Ai.Application.Prompts;

/// <summary>
/// What a consultation sends to the AI. <c>DefaultHash</c> identifies only the default text, never the
/// combined one; <c>Instructions</c> is the exact text sent.
/// </summary>
public sealed record AssembledPrompt(
    string DefaultName,
    string DefaultHash,
    string DefaultText,
    IReadOnlyList<AssembledComplement> Complements,
    string Instructions);

public sealed record AssembledComplement(string Name, string Title, string Hash);

/// <summary>
/// Joins the default prompt and the active complements of a category (#49, research R6). Both the
/// consultation and the preview use it, so the preview is what the AI receives.
/// </summary>
public sealed class AIPromptAssembler(IAiRepository prompts, IAIPromptComplementOrderRepository orders)
{
    /// <summary>
    /// Null when the default prompt is not in use: complements are never sent alone. Without active
    /// complements, or with an unknown category, the text is exactly the one of the default prompt.
    /// </summary>
    public async Task<AssembledPrompt?> AssembleAsync(
        AiConsultationType type, string? category, CancellationToken cancellationToken = default)
    {
        var name = AiConsultationPrompts.PromptName(type);
        var text = (await prompts.GetByNameAsync(name))?.Content;
        if (text is null)
            return null;

        var complements = await ActiveComplementsAsync(type, category, cancellationToken);
        return new AssembledPrompt(name, PromptHash.Compute(text), text,
            [.. complements.Select(complement => new AssembledComplement(
                complement.Name, complement.Complement!.Title, complement.EffectiveCurrentHash))],
            Join(type, text, complements));
    }

    private async Task<IReadOnlyList<AIPrompt>> ActiveComplementsAsync(
        AiConsultationType type, string? category, CancellationToken cancellationToken)
    {
        if (category is null || !AiConsultationPrompts.Categories(type).Contains(category))
            return [];

        var active = (await prompts.GetComplementsAsync(type, category, cancellationToken))
            .Where(complement => complement.IsActive)
            .ToList();
        return active.Count < 2 ? active : (await orders.GetAsync(type, category, cancellationToken)).Sort(active);
    }

    private static string Join(AiConsultationType type, string text, IReadOnlyList<AIPrompt> complements)
    {
        if (complements.Count == 0)
            return text;

        // The titles are labels for people: sending them would let a rename change the answers without a version.
        var builder = new StringBuilder(text)
            .Append("\n\n# ORIENTAÇÕES COMPLEMENTARES\n\n")
            .Append(AiConsultationPrompts.ComplementRule(type));
        foreach (var (index, complement) in complements.Index())
            builder.Append($"\n\n## Complemento {index + 1}\n\n").Append(complement.Content);
        return builder.ToString();
    }
}
