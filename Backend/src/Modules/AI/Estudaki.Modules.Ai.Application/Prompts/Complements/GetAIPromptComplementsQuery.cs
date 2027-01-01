using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Ai.Application.Interfaces;

namespace Estudaki.Modules.Ai.Application.Prompts.Complements;

/// <summary>Every category of a default prompt with its complements; null when the prompt is not a default one.</summary>
public sealed record GetAIPromptComplementsQuery(string Prompt) : IQuery<IReadOnlyList<AIPromptComplementCategoryDto>?>;

public sealed class GetAIPromptComplementsQueryHandler(IAiRepository prompts, IAIPromptComplementOrderRepository orders)
    : IQueryHandler<GetAIPromptComplementsQuery, IReadOnlyList<AIPromptComplementCategoryDto>?>
{
    public async Task<IReadOnlyList<AIPromptComplementCategoryDto>?> HandleAsync(
        GetAIPromptComplementsQuery query, CancellationToken cancellationToken = default)
    {
        if (AIPromptCatalog.TypeOf(query.Prompt) is not { } type)
            return null;

        var complements = (await prompts.GetComplementsAsync(type, cancellationToken: cancellationToken))
            .ToLookup(complement => complement.Complement!.Category);
        var categories = new List<AIPromptComplementCategoryDto>();
        foreach (var category in AiConsultationPrompts.Categories(type))
            categories.Add(AIPromptComplements.ToCategory(
                category, await orders.GetAsync(type, category, cancellationToken), complements[category]));
        return categories;
    }
}
