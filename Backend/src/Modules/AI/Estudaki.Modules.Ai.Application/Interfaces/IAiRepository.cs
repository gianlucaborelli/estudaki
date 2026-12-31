using Estudaki.Commons.Core.Data.Repository;
using Estudaki.Modules.Ai.Domain.Entities;

namespace Estudaki.Modules.Ai.Application.Interfaces;

public interface IAiRepository : IRepository<AIPrompt>
{
    /// <summary>
    /// Busca um prompt ativo pelo seu nome único (ver <see cref="AIPromptNames"/>).
    /// </summary>
    Task<AIPrompt?> GetByNameAsync(string name);

    /// <summary>Finds a prompt by name, active or not.</summary>
    Task<AIPrompt?> FindByNameAsync(string name, CancellationToken cancellationToken = default);

    Task AddAsync(AIPrompt prompt, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces the prompt only if the stored one is still at <paramref name="expectedRevision"/>.
    /// Returns false when somebody else changed it.
    /// </summary>
    Task<bool> TryReplaceAsync(AIPrompt prompt, long expectedRevision, CancellationToken cancellationToken = default);
}
