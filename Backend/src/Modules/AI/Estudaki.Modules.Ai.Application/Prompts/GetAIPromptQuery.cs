using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Ai.Application.Interfaces;

namespace Estudaki.Modules.Ai.Application.Prompts;

/// <summary>A prompt with its text in use; null when the name is neither used by the code nor registered.</summary>
public sealed record GetAIPromptQuery(string Name) : IQuery<AIPromptDetailDto?>;

public sealed class GetAIPromptQueryHandler(IAiRepository prompts, IAiConsultationRepository consultations)
    : IQueryHandler<GetAIPromptQuery, AIPromptDetailDto?>
{
    public async Task<AIPromptDetailDto?> HandleAsync(GetAIPromptQuery query, CancellationToken cancellationToken = default)
    {
        var prompt = await prompts.FindByNameAsync(query.Name, cancellationToken);
        if (prompt is not null)
            return await AIPromptCatalog.DetailAsync(prompt, consultations, cancellationToken);
        return AiConsultationPrompts.IsKnown(query.Name) ? AIPromptCatalog.Detail(query.Name, null) : null;
    }
}
