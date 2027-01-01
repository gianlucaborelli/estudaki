using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Ai.Application.Interfaces;

namespace Estudaki.Modules.Ai.Application.Prompts;

/// <summary>Versions and changes of a prompt, from the newest; null when the prompt does not exist.</summary>
public sealed record GetAIPromptHistoryQuery(string Name) : IQuery<AIPromptHistoryDto?>;

/// <summary><c>PreHistory</c>: texts used by consultations before the history started (their hash is all we have here).</summary>
public sealed record AIPromptHistoryDto(
    string? CurrentHash,
    long Revision,
    IReadOnlyList<AIPromptHistoryVersionDto> Versions,
    IReadOnlyList<AIPromptChangeDto> Changes,
    IReadOnlyList<AIPromptPreHistoryDto> PreHistory);

public sealed record AIPromptHistoryVersionDto(string Hash, DateTime CreatedAt, string? CreatedBy, bool IsCurrent, long Consultations);

public sealed record AIPromptChangeDto(string? FromHash, string ToHash, string Reason, DateTime ChangedAt, string? ChangedBy);

public sealed record AIPromptPreHistoryDto(string Hash, long Consultations);

public sealed class GetAIPromptHistoryQueryHandler(IAiRepository prompts, IAiConsultationRepository consultations)
    : IQueryHandler<GetAIPromptHistoryQuery, AIPromptHistoryDto?>
{
    public async Task<AIPromptHistoryDto?> HandleAsync(GetAIPromptHistoryQuery query, CancellationToken cancellationToken = default)
    {
        var prompt = await prompts.FindByNameAsync(query.Name, cancellationToken);
        if (prompt is null && !AiConsultationPrompts.IsKnown(query.Name))
            return null;

        var counts = prompt?.Complement is null
            ? await consultations.CountByPromptHashAsync(query.Name, cancellationToken)
            : await consultations.CountComplementByPromptHashAsync(query.Name, cancellationToken);
        var currentHash = prompt?.EffectiveCurrentHash;
        var versions = prompt?.History ?? [];
        var known = versions.Select(version => version.Hash).ToHashSet();

        return new AIPromptHistoryDto(
            currentHash,
            prompt?.Revision ?? 0,
            [.. versions.Reverse().Select(version => new AIPromptHistoryVersionDto(
                version.Hash, version.CreatedAt, version.CreatedBy, version.Hash == currentHash, counts.GetValueOrDefault(version.Hash)))],
            [.. (prompt?.ChangeHistory ?? []).Reverse().Select(change => new AIPromptChangeDto(
                change.FromHash, change.ToHash, change.Reason.ToString(), change.ChangedAt, change.ChangedBy))],
            [.. counts.Where(count => !known.Contains(count.Key))
                .OrderByDescending(count => count.Value).ThenBy(count => count.Key, StringComparer.Ordinal)
                .Select(count => new AIPromptPreHistoryDto(count.Key, count.Value))]);
    }
}
