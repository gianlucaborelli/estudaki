using Estudaki.Modules.Ai.Application.Interfaces;
using Estudaki.Modules.Ai.Domain.Entities;

namespace Estudaki.Modules.Ai.Tests.Fakes;

public sealed class FakePromptRepository : IAiRepository
{
    public List<AIPrompt> Items { get; } = [];

    public Task<AIPrompt?> GetByNameAsync(string name)
        => Task.FromResult(Items.FirstOrDefault(prompt => prompt.Name == name && prompt.IsActive));

    public void Add(AIPrompt obj) => Items.Add(obj);
    public Task<AIPrompt> GetById(string id) => Task.FromResult(Items.First(prompt => prompt.Id == id));
    public Task<IEnumerable<AIPrompt>> GetAll() => Task.FromResult<IEnumerable<AIPrompt>>(Items);
    public Task Update(AIPrompt obj) => Task.CompletedTask;
    public Task Remove(string id) => Task.CompletedTask;
}
