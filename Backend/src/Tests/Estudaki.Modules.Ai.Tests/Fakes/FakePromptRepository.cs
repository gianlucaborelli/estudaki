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

    public void Add(AIPrompt obj) => Items.Add(obj);
    public Task<AIPrompt> GetById(string id) => Task.FromResult(Items.First(prompt => prompt.Id == id));
    public Task<IEnumerable<AIPrompt>> GetAll() => Task.FromResult<IEnumerable<AIPrompt>>(Items);
    public Task Update(AIPrompt obj) => Task.CompletedTask;
    public Task Remove(string id) => Task.CompletedTask;
}
