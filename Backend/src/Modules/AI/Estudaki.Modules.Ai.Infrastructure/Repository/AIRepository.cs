using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.Data.Context;
using Estudaki.Commons.Core.Data.Repository;
using Estudaki.Modules.Ai.Application.Interfaces;
using Estudaki.Modules.Ai.Domain.Entities;
using MongoDB.Driver;

namespace Estudaki.Modules.Ai.Infrastructure.Repository;

public class AIRepository : MongoRepositoryBase<AIPrompt>, IAiRepository
{
    public AIRepository(IMongoContext context) : base(context)
    {
    }

    public async Task<AIPrompt?> GetByNameAsync(string name)
    {
        var filter = Builders<AIPrompt>.Filter.And(
            Builders<AIPrompt>.Filter.Eq(x => x.Name, name),
            Builders<AIPrompt>.Filter.Eq(x => x.IsActive, true));

        var result = await DbSet.FindAsync(filter);
        return await result.FirstOrDefaultAsync();
    }

    public async Task<AIPrompt?> FindByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        var result = await DbSet.FindAsync(Builders<AIPrompt>.Filter.Eq(x => x.Name, name), cancellationToken: cancellationToken);
        return await result.FirstOrDefaultAsync(cancellationToken);
    }

    public Task AddAsync(AIPrompt prompt, CancellationToken cancellationToken = default)
        => DbSet.InsertOneAsync(prompt, cancellationToken: cancellationToken);

    public async Task<bool> TryReplaceAsync(AIPrompt prompt, long expectedRevision, CancellationToken cancellationToken = default)
    {
        var result = await DbSet.ReplaceOneAsync(AtRevision(prompt.Id, expectedRevision), prompt, cancellationToken: cancellationToken);
        return result.MatchedCount == 1;
    }

    public async Task<IReadOnlyList<AIPrompt>> GetComplementsAsync(
        AiConsultationType type, string? category = null, CancellationToken cancellationToken = default)
    {
        var result = await DbSet.FindAsync(ComplementsOf(type, category), cancellationToken: cancellationToken);
        return await result.ToListAsync(cancellationToken);
    }

    public async Task<bool> TryDeleteAsync(string id, long expectedRevision, CancellationToken cancellationToken = default)
    {
        var result = await DbSet.DeleteOneAsync(AtRevision(id, expectedRevision), cancellationToken);
        return result.DeletedCount == 1;
    }

    /// <summary>Default prompts have no <c>Complement</c>, so they never match.</summary>
    public static FilterDefinition<AIPrompt> ComplementsOf(AiConsultationType type, string? category)
    {
        var filter = Builders<AIPrompt>.Filter;
        var ofType = filter.Eq(x => x.Complement!.ConsultationType, type);
        return category is null ? ofType : ofType & filter.Eq(x => x.Complement!.Category, category);
    }

    /// <summary>
    /// The prompt at a revision. Documents older than the versions (#42) have no <c>Revision</c>, and
    /// MongoDB does not match a missing field with 0: revision 0 must accept both.
    /// </summary>
    public static FilterDefinition<AIPrompt> AtRevision(string id, long expectedRevision)
    {
        var filter = Builders<AIPrompt>.Filter;
        var revision = filter.Eq(x => x.Revision, expectedRevision);
        if (expectedRevision == 0)
            revision = filter.Or(filter.Exists(x => x.Revision, false), revision);

        return filter.And(filter.Eq(x => x.Id, id), revision);
    }
}
