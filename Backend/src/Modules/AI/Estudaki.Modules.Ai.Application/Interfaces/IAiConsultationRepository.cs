using Estudaki.Modules.Ai.Application.Usage;
using Estudaki.Modules.Ai.Domain.Entities;

namespace Estudaki.Modules.Ai.Application.Interfaces;

public interface IAiConsultationRepository
{
    /// <summary>
    /// Inserts the consultation. When a row with the same id already exists (redelivered request),
    /// nothing is inserted and the existing row is returned with <c>Created = false</c>.
    /// </summary>
    Task<(bool Created, AiConsultation Consultation)> TryAddAsync(AiConsultation consultation, CancellationToken cancellationToken = default);

    Task UpdateAsync(AiConsultation consultation, CancellationToken cancellationToken = default);

    Task<AiConsultation?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Aggregates the token usage of the period (see <see cref="AiUsageFilter"/>).</summary>
    Task<AiUsageReport> GetUsageAsync(AiUsageFilter filter, CancellationToken cancellationToken = default);

    /// <summary>Consultations (any status) of a prompt, by the hash of the text they used.</summary>
    Task<IReadOnlyDictionary<string, long>> CountByPromptHashAsync(string promptName, CancellationToken cancellationToken = default);

    /// <summary>Consultations (any status) that used a complement (#49), by the hash of its text.</summary>
    Task<IReadOnlyDictionary<string, long>> CountComplementByPromptHashAsync(string promptName, CancellationToken cancellationToken = default);
}
