using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Infrastructure.Data.Mappings;
using Estudaki.Modules.Questions.Infrastructure.Data.Repositories;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>
/// Renders the update definitions without a server: the MongoDB driver translates the expression
/// only when the update is rendered, so a translation error shows up here.
/// </summary>
public class QuestionRepositoryUpdateTests
{
    private static BsonDocument Render(UpdateDefinition<Question> update)
    {
        // The module's own mappings, registered once; never let the driver auto-map Question first.
        MongoDbMappings.RegisterMappings();
        var registry = BsonSerializer.SerializerRegistry;
        return update.Render(new RenderArgs<Question>(registry.GetSerializer<Question>(), registry)).AsBsonDocument;
    }

    [Fact]
    public void Choice_explanation_update_uses_the_positional_operator()
    {
        var rendered = Render(QuestionRepository.ChoiceExplanationUpdate("Segunda"));

        var set = rendered["$set"].AsBsonDocument;
        var field = Assert.Single(set.Names);
        Assert.Contains(".$.", field);
        Assert.Equal("Segunda", set[field].AsString);
    }

    [Fact]
    public void Unchanged_exams_filter_checks_the_id_the_number_of_exams_and_each_exam()
    {
        MongoDbMappings.RegisterMappings();
        var registry = BsonSerializer.SerializerRegistry;
        var id = ObjectId.GenerateNewId().ToString();

        var rendered = QuestionRepository.WithExams(id, ["exam-a", "exam-b"])
            .Render(new RenderArgs<Question>(registry.GetSerializer<Question>(), registry));

        var json = rendered.ToJson();
        Assert.Contains("\"$size\" : 2", json);
        Assert.Contains($"\"{id}\"", json);
        Assert.Contains("exam-a", json);
        Assert.Contains("exam-b", json);
    }
}
