using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Modules.Ai.Application.Interfaces;
using Estudaki.Modules.Ai.Domain.Entities;

namespace Estudaki.Modules.Ai.Tests.Fakes;

public sealed class FakePromptRepository : IAiRepository
{
    public List<AIPrompt> Items { get; } = [];

    public Task<AIPrompt?> GetByNameAsync(string name)
        => Task.FromResult(Items.FirstOrDefault(prompt => prompt.Name == name && prompt.IsActive));

    public int Replacements { get; private set; }

    /// <summary>Simulates a write by somebody else between the read and the replacement.</summary>
    public bool LoseNextRace { get; set; }

    public Task<AIPrompt?> FindByNameAsync(string name, CancellationToken cancellationToken = default)
        => Task.FromResult(Items.FirstOrDefault(prompt => prompt.Name == name));

    public Task AddAsync(AIPrompt prompt, CancellationToken cancellationToken = default)
    {
        Add(prompt);
        return Task.CompletedTask;
    }

    public Task<bool> TryReplaceAsync(AIPrompt prompt, long expectedRevision, CancellationToken cancellationToken = default)
    {
        if (LoseNextRace)
            return Task.FromResult(false);

        Assert.Equal(prompt.Revision, expectedRevision + 1);
        Replacements++;
        return Task.FromResult(true);
    }

    public Task<IReadOnlyList<AIPrompt>> GetComplementsAsync(
        AiConsultationType type, string? category = null, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<AIPrompt>>([.. Items.Where(prompt => prompt.Complement is { } complement
            && complement.ConsultationType == type && (category is null || complement.Category == category))]);

    public Task<bool> TryDeleteAsync(string id, long expectedRevision, CancellationToken cancellationToken = default)
        => Task.FromResult(!LoseNextRace && Items.RemoveAll(prompt => prompt.Id == id && prompt.Revision == expectedRevision) == 1);

    public void Add(AIPrompt obj)
    {
        // The database generates the id on insert.
        if (string.IsNullOrEmpty(obj.Id))
            obj.Id = MongoDB.Bson.ObjectId.GenerateNewId().ToString();
        Items.Add(obj);
    }

    public Task<AIPrompt> GetById(string id) => Task.FromResult(Items.First(prompt => prompt.Id == id));
    public Task<IEnumerable<AIPrompt>> GetAll() => Task.FromResult<IEnumerable<AIPrompt>>(Items);
    public Task Update(AIPrompt obj) => Task.CompletedTask;
    public Task Remove(string id) => Task.CompletedTask;
}

public sealed class InMemoryComplementOrderRepository : IAIPromptComplementOrderRepository
{
    private readonly Dictionary<string, (IReadOnlyList<string> Names, long Revision)> _stored = [];

    /// <summary>Simulates a write by somebody else between the read and the save.</summary>
    public bool LoseNextRace { get; set; }

    public Task<AIPromptComplementOrder> GetAsync(
        AiConsultationType type, string category, CancellationToken cancellationToken = default)
    {
        // A new instance each time, as the database does.
        var order = AIPromptComplementOrder.Empty(type, category);
        if (_stored.TryGetValue(order.Id, out var stored))
            while (order.Revision < stored.Revision)
                order.Reorder(stored.Names);
        return Task.FromResult(order);
    }

    public Task<bool> TrySaveAsync(AIPromptComplementOrder order, long expectedRevision, CancellationToken cancellationToken = default)
    {
        var current = _stored.TryGetValue(order.Id, out var stored) ? stored.Revision : 0;
        if (LoseNextRace || current != expectedRevision)
            return Task.FromResult(false);
        _stored[order.Id] = (order.Names, order.Revision);
        return Task.FromResult(true);
    }
}
