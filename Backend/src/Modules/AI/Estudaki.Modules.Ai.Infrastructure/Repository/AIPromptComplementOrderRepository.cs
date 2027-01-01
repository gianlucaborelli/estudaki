using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.Data.Context;
using Estudaki.Modules.Ai.Application.Interfaces;
using Estudaki.Modules.Ai.Domain.Entities;
using MongoDB.Driver;

namespace Estudaki.Modules.Ai.Infrastructure.Repository;

public sealed class AIPromptComplementOrderRepository(IMongoContext context) : IAIPromptComplementOrderRepository
{
    private readonly IMongoCollection<AIPromptComplementOrder> _orders = context.GetCollection<AIPromptComplementOrder>();

    public async Task<AIPromptComplementOrder> GetAsync(
        AiConsultationType type, string category, CancellationToken cancellationToken = default)
    {
        var key = AIPromptComplementOrder.Key(type, category);
        var result = await _orders.FindAsync(
            Builders<AIPromptComplementOrder>.Filter.Eq(order => order.Id, key), cancellationToken: cancellationToken);
        return await result.FirstOrDefaultAsync(cancellationToken) ?? AIPromptComplementOrder.Empty(type, category);
    }

    public async Task<bool> TrySaveAsync(
        AIPromptComplementOrder order, long expectedRevision, CancellationToken cancellationToken = default)
    {
        if (expectedRevision > 0)
        {
            var result = await _orders.ReplaceOneAsync(
                AtRevision(order.Id, expectedRevision), order, cancellationToken: cancellationToken);
            return result.MatchedCount == 1;
        }

        try
        {
            await _orders.InsertOneAsync(order, cancellationToken: cancellationToken);
            return true;
        }
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            // Somebody else stored the first order of this category.
            return false;
        }
    }

    public static FilterDefinition<AIPromptComplementOrder> AtRevision(string id, long revision)
        => Builders<AIPromptComplementOrder>.Filter.Eq(order => order.Id, id)
           & Builders<AIPromptComplementOrder>.Filter.Eq(order => order.Revision, revision);
}
