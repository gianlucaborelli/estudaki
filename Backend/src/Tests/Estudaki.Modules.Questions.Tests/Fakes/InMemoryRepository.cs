using Estudaki.Commons.Core.Data.Repository;
using Estudaki.Commons.Core.Models;

namespace Estudaki.Modules.Questions.Tests.Fakes;

/// <summary>
/// In-memory repository used to isolate handlers from MongoDB in unit tests.
/// </summary>
public class InMemoryRepository<TEntity> : IRepository<TEntity> where TEntity : Entity
{
    public List<TEntity> Items { get; } = [];

    public void Add(TEntity obj) => Items.Add(obj);

    public Task<TEntity> GetById(string id) =>
        Task.FromResult(Items.FirstOrDefault(item => item.Id == id)!);

    public Task<IEnumerable<TEntity>> GetAll() => Task.FromResult<IEnumerable<TEntity>>(Items);

    public Task Update(TEntity obj)
    {
        Items.RemoveAll(item => item.Id == obj.Id);
        Items.Add(obj);
        return Task.CompletedTask;
    }

    public Task Remove(string id)
    {
        Items.RemoveAll(item => item.Id == id);
        return Task.CompletedTask;
    }
}
