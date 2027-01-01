using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Modules.Ai.Domain.Entities;

namespace Estudaki.Modules.Ai.Application.Interfaces;

public interface IAIPromptComplementOrderRepository
{
    /// <summary>The stored order, or an empty one (revision 0) when the category was never reordered.</summary>
    Task<AIPromptComplementOrder> GetAsync(AiConsultationType type, string category, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores the order only if the stored one is still at <paramref name="expectedRevision"/>. Returns
    /// false when somebody else changed it, including on the first write.
    /// </summary>
    Task<bool> TrySaveAsync(AIPromptComplementOrder order, long expectedRevision, CancellationToken cancellationToken = default);
}
