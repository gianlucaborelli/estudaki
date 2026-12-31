using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Ai.Application.Interfaces;

namespace Estudaki.Modules.Ai.Application.Prompts;

/// <summary>The text of one version of a prompt.</summary>
public sealed record GetAIPromptVersionQuery(string Name, string Hash) : IQuery<AIPromptVersionResult>;

public sealed record AIPromptVersionDto(string Hash, string Content, DateTime CreatedAt, string? CreatedBy, bool IsCurrent);

/// <summary><c>Error</c> is one of <see cref="AIPromptErrors"/>.</summary>
public sealed record AIPromptVersionResult(string? Error, AIPromptVersionDto? Version);

public sealed class GetAIPromptVersionQueryHandler(IAiRepository prompts)
    : IQueryHandler<GetAIPromptVersionQuery, AIPromptVersionResult>
{
    public async Task<AIPromptVersionResult> HandleAsync(GetAIPromptVersionQuery query, CancellationToken cancellationToken = default)
    {
        var prompt = await prompts.FindByNameAsync(query.Name, cancellationToken);
        if (prompt is null && !AiConsultationPrompts.IsKnown(query.Name))
            return new AIPromptVersionResult(AIPromptErrors.NotFound, null);

        var version = prompt?.History.FirstOrDefault(version => version.Hash == query.Hash);
        return version is null
            ? new AIPromptVersionResult(AIPromptErrors.VersionNotFound, null)
            : new AIPromptVersionResult(null, new AIPromptVersionDto(
                version.Hash, version.Text, version.CreatedAt, version.CreatedBy, version.Hash == prompt!.EffectiveCurrentHash));
    }
}
