using Estudaki.Modules.Ai.Domain.Entities;
using Estudaki.Modules.Ai.Infrastructure.Data.Mappings;
using Estudaki.Modules.Ai.Infrastructure.Repository;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace Estudaki.Modules.Ai.Tests;

/// <summary>What the MongoDB driver reads, writes and filters, without a server (research R5, R14, R16).</summary>
public class AIPromptPersistenceTests
{
    private static readonly DateTime Now = new(2026, 12, 30, 10, 0, 0, DateTimeKind.Utc);
    private static readonly string Id = ObjectId.GenerateNewId().ToString();

    public AIPromptPersistenceTests() => AiMongoMappings.RegisterMappings();

    private static BsonDocument LegacyDocument() => new()
    {
        ["_id"] = ObjectId.Parse(Id),
        ["Name"] = "review-question",
        ["Content"] = "text",
        ["IsActive"] = true,
        ["CreatedAt"] = Now
    };

    private static BsonDocument Render(long expectedRevision)
    {
        var registry = BsonSerializer.SerializerRegistry;
        return AIRepository.AtRevision(Id, expectedRevision)
            .Render(new RenderArgs<AIPrompt>(registry.GetSerializer<AIPrompt>(), registry));
    }

    [Fact]
    public void Revision_zero_also_matches_a_document_without_the_field()
    {
        var alternatives = Render(0)["$or"].AsBsonArray;

        Assert.Contains(BsonDocument.Parse("{ Revision: { $exists: false } }"), alternatives);
        Assert.Contains(new BsonDocument("Revision", 0L), alternatives);
        Assert.Contains(Id, Render(0).ToJson());
    }

    [Fact]
    public void Other_revisions_must_match_exactly()
    {
        var filter = Render(4);

        Assert.False(filter.Contains("$or"));
        Assert.Equal(4, filter["Revision"].ToInt64());
        Assert.Equal(ObjectId.Parse(Id), filter["_id"].AsObjectId);
    }

    [Fact]
    public void Legacy_document_is_read_with_its_text_as_the_first_version()
    {
        var prompt = BsonSerializer.Deserialize<AIPrompt>(LegacyDocument());

        Assert.Equal(0, prompt.Revision);
        Assert.Empty(prompt.Versions);
        Assert.Equal(PromptHash.Compute("text"), Assert.Single(prompt.History).Hash);
        Assert.Equal(Now, prompt.InUseSince);
    }

    [Fact]
    public void Unknown_fields_do_not_prevent_reading()
    {
        var document = LegacyDocument();
        document["FromANewerVersion"] = "x";

        Assert.Equal("text", BsonSerializer.Deserialize<AIPrompt>(document).Content);
    }

    [Fact]
    public void Versions_and_changes_survive_a_round_trip()
    {
        var prompt = BsonSerializer.Deserialize<AIPrompt>(LegacyDocument());
        prompt.Save("second", "description", "ana@example.com", Now.AddHours(1));

        var document = prompt.ToBsonDocument();
        var read = BsonSerializer.Deserialize<AIPrompt>(document);

        Assert.Equal(["HistoryStart", "NewVersion"], document["Changes"].AsBsonArray.Select(change => change["Reason"].AsString));
        Assert.Equal(
            ["_id", "Name", "Content", "Description", "IsActive", "CreatedAt", "UpdatedAt", "CurrentHash", "Revision", "Versions", "Changes"],
            document.Names);
        Assert.Equal(1, read.Revision);
        Assert.Equal(prompt.CurrentHash, read.CurrentHash);
        Assert.Equal(["text", "second"], read.Versions.Select(version => version.Text));
        Assert.Equal("ana@example.com", read.InUseBy);
        Assert.Equal(Now.AddHours(1), read.InUseSince);

        // A prompt read back keeps accepting versions.
        read.Save("third", null, "ana@example.com", Now.AddHours(2));
        Assert.Equal(3, read.Versions.Count);
    }
}
