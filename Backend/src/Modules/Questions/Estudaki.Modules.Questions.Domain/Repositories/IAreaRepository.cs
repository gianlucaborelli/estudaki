using Estudaki.Commons.Core.Data.Repository;
using Estudaki.Modules.Questions.Domain.Common;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.ValueObjects;

namespace Estudaki.Modules.Questions.Domain.Repositories;

public interface IAreaRepository : IRepository<Area>
{
    Task AddAsync(Area area);
    Task UpdateAsync(Area area);
    Task<Area?> GetByIdAsync(string id);
    Task<PagedResult<Area>> GetPaginatedAsync(AreaType type, string? name, int pageNumber, int pageSize);
    /// <summary>The names, among <paramref name="names"/>, registered with <paramref name="type"/> (exact match).</summary>
    Task<IReadOnlyCollection<string>> GetExistingNamesAsync(AreaType type, IReadOnlyCollection<string> names, CancellationToken cancellationToken = default);
    /// <summary>Registers, with <paramref name="type"/>, the names among <paramref name="names"/> not registered yet (exact match).</summary>
    Task AddMissingAsync(AreaType type, IReadOnlyCollection<string> names, CancellationToken cancellationToken = default);
}
