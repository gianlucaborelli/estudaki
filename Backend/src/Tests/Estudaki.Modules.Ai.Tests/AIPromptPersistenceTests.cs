using Estudaki.Commons.Core.AI.Consultations;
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

    // ---- Complements (#49) ----

    private static BsonDocument Render<T>(FilterDefinition<T> filter)
    {
        var registry = BsonSerializer.SerializerRegistry;
        return filter.Render(new RenderArgs<T>(registry.GetSerializer<T>(), registry));
    }

    [Fact]
    public void Default_prompt_has_no_complement_field()
    {
        var prompt = BsonSerializer.Deserialize<AIPrompt>(LegacyDocument());

        Assert.Null(prompt.Complement);
        Assert.False(prompt.ToBsonDocument().Contains("Complement"));
    }

    [Fact]
    public void Complement_survives_a_round_trip_with_the_type_as_text()
    {
        var prompt = AIPrompt.CreateComplement(
            "review-question", AiConsultationType.QuestionReview, "BarExam", "OAB", "text", false, "ana", Now);

        var document = prompt.ToBsonDocument();
        var read = BsonSerializer.Deserialize<AIPrompt>(document);

        Assert.Equal("QuestionReview", document["Complement"]["ConsultationType"].AsString);
        Assert.Equal(("BarExam", "OAB", false), (read.Complement!.Category, read.Complement.Title, read.IsActive));
    }

    [Fact]
    public void Order_uses_its_key_as_the_document_id()
    {
        var order = AIPromptComplementOrder.Empty(AiConsultationType.QuestionReview, "BarExam");
        order.Reorder(["b", "a"]);

        var document = order.ToBsonDocument();
        document["FromANewerVersion"] = "x";
        var read = BsonSerializer.Deserialize<AIPromptComplementOrder>(document);

        Assert.Equal("QuestionReview:BarExam", document["_id"].AsString);
        Assert.Equal(["b", "a"], read.Names);
        Assert.Equal(1, read.Revision);
        Assert.Equal(new BsonDocument { ["_id"] = "QuestionReview:BarExam", ["Revision"] = 1L },
            Render(AIPromptComplementOrderRepository.AtRevision(order.Id, 1)));
    }

    [Fact]
    public void Complements_are_filtered_by_type_and_category()
    {
        Assert.Equal(new BsonDocument { ["Complement.ConsultationType"] = "QuestionReview", ["Complement.Category"] = "BarExam" },
            Render(AIRepository.ComplementsOf(AiConsultationType.QuestionReview, "BarExam")));
        Assert.Equal(new BsonDocument { ["Complement.ConsultationType"] = "QuestionReview" },
            Render(AIRepository.ComplementsOf(AiConsultationType.QuestionReview, null)));
    }
}
