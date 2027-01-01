using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Ai.Application.Interfaces;

namespace Estudaki.Modules.Ai.Application.Prompts;

/// <summary>
/// Every prompt used by the code, registered or not, followed by the registered ones it no longer uses.
/// Complements (#49) are listed with the default prompt they belong to, not here.
/// </summary>
public sealed record GetAIPromptsQuery : IQuery<IReadOnlyList<AIPromptSummaryDto>>;

public sealed class GetAIPromptsQueryHandler(IAiRepository prompts)
    : IQueryHandler<GetAIPromptsQuery, IReadOnlyList<AIPromptSummaryDto>>
{
    public async Task<IReadOnlyList<AIPromptSummaryDto>> HandleAsync(
        GetAIPromptsQuery query, CancellationToken cancellationToken = default)
    {
        // The first document of a name is the one the consultations read (research R5).
        var registered = (await prompts.GetAll()).Where(prompt => prompt.Complement is null).GroupBy(prompt => prompt.Name)
            .ToDictionary(group => group.Key, group => group.First());

        var known = AiConsultationPrompts.KnownPrompts.Select(prompt => prompt.PromptName).Order(StringComparer.Ordinal);
        var notUsed = registered.Keys.Where(name => !AiConsultationPrompts.IsKnown(name)).Order(StringComparer.Ordinal);

        return [.. known.Concat(notUsed).Select(name => AIPromptCatalog.Summary(name, registered.GetValueOrDefault(name)))];
    }
}
