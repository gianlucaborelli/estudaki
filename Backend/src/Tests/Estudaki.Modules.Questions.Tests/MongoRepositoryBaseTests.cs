using Estudaki.Commons.Core.Data.Context;
using Estudaki.Commons.Core.Data.Repository;
using Estudaki.Commons.Core.Models;
using MongoDB.Driver;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>
/// Issue #18: an id that is not a valid ObjectId must be treated as "not found"
/// instead of reaching MongoDB and failing with a FormatException (HTTP 500).
/// </summary>
public class MongoRepositoryBaseTests
{
    private sealed class SampleEntity : Entity;

    private sealed class SampleRepository(IMongoContext context) : MongoRepositoryBase<SampleEntity>(context);

    /// <summary>
    /// Context without a real collection: any database access fails the test.
    /// </summary>
    private sealed class UnreachableMongoContext : IMongoContext
    {
        public IMongoCollection<T> GetCollection<T>() => null!;
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("6760f0b5c8a1d2e3f4a5b6c")]
    [InlineData("zz60f0b5c8a1d2e3f4a5b6c7")]
    public async Task GetById_with_invalid_object_id_returns_null_without_querying(string id)
    {
        var repository = new SampleRepository(new UnreachableMongoContext());

        var result = await repository.GetById(id);

        Assert.Null(result);
    }
}
