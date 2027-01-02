using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Modules.Ai.Application.Prompts;
using Estudaki.Modules.Ai.Domain.Entities;
using Estudaki.Modules.Ai.Tests.Fakes;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;

namespace Estudaki.Modules.Ai.Tests;

public class SaveAIPromptCommandHandlerTests
{
    private const string Name = "review-question";
    private readonly FakePromptRepository _prompts = new();

    private Task<SaveAIPromptResult> Save(string? content, long? expectedRevision = 0, string? description = null, string name = Name)
        => new SaveAIPromptCommandHandler(new SaveAIPromptCommandValidator(), _prompts, NullLogger<SaveAIPromptCommandHandler>.Instance)
            .HandleAsync(new SaveAIPromptCommand(name, content, description, expectedRevision, "ana@example.com"));

    [Theory]
    [InlineData(null, "content")]
    [InlineData("   ", "content")]
    public async Task Blank_text_is_refused(string? content, string field)
    {
        var error = await Assert.ThrowsAsync<ValidationException>(() => Save(content));

        Assert.Equal(field, Assert.Single(error.Errors).PropertyName);
        Assert.Equal("O texto do prompt não pode ficar vazio.", error.Errors.Single().ErrorMessage);
        Assert.Empty(_prompts.Items);
    }

    [Fact]
    public async Task Limits_are_checked_with_the_json_field_names()
    {
        var error = await Assert.ThrowsAsync<ValidationException>(
            () => Save(new string('a', 50_001), -1, new string('b', 501)));

        Assert.Equal(["content", "description", "expectedRevision"], error.Errors.Select(failure => failure.PropertyName).Order());
        Assert.Equal("expectedRevision",
            Assert.Single((await Assert.ThrowsAsync<ValidationException>(() => Save("ok", null))).Errors).PropertyName);
    }

    [Fact]
    public async Task First_version_of_a_known_prompt_is_created()
    {
        var result = await Save("text", description: "what it is for");

        Assert.Null(result.Error);
        Assert.Equal("Created", result.Outcome);
        Assert.Equal("InUse", result.Prompt!.Status);
        Assert.Equal(1, result.Prompt.Revision);
        var stored = Assert.Single(_prompts.Items);
        Assert.Equal("ana@example.com", stored.Versions[0].CreatedBy);
        Assert.Equal("ana@example.com", stored.Changes[0].ChangedBy);
    }

    [Fact]
    public async Task New_text_replaces_the_one_in_use()
    {
        _prompts.Add(new AIPrompt(Name, "old"));

        var result = await Save("new");

        Assert.Equal("Created", result.Outcome);
        Assert.Equal("new", result.Prompt!.Content);
        Assert.Equal(1, _prompts.Replacements);
        Assert.Equal("new", (await _prompts.GetByNameAsync(Name))!.Content);
    }

    [Fact]
    public async Task Unchanged_text_writes_nothing()
    {
        _prompts.Add(new AIPrompt(Name, "old"));

        var result = await Save("old");

        Assert.Equal("Unchanged", result.Outcome);
        Assert.Equal(0, result.Prompt!.Revision);
        Assert.Equal(0, _prompts.Replacements);
    }

    [Fact]
    public async Task Inactive_prompt_is_reactivated_with_the_same_text()
    {
        var prompt = new AIPrompt(Name, "old");
        prompt.Deactivate();
        _prompts.Add(prompt);

        var result = await Save("old");

        Assert.Equal("Reactivated", result.Outcome);
        Assert.Equal("InUse", result.Prompt!.Status);
        Assert.Equal(1, _prompts.Replacements);
    }

    [Fact]
    public async Task Unknown_and_unused_prompts_are_refused()
    {
        _prompts.Add(new AIPrompt("old-prompt", "old"));

        Assert.Equal(AIPromptErrors.NotFound, (await Save("text", name: "nothing")).Error);
        Assert.Equal(AIPromptErrors.ReadOnly, (await Save("text", name: "old-prompt")).Error);
        var complement = AIPrompt.CreateComplement(
            Name, AiConsultationType.QuestionReview, "BarExam", "OAB", "one", true, "ana", DateTime.UtcNow);
        _prompts.Add(complement);
        Assert.Equal(AIPromptErrors.ReadOnly, (await Save("text", 1, name: complement.Name)).Error);
        Assert.Equal(0, _prompts.Replacements);
    }

    [Theory]
    [InlineData(true, 3)]
    [InlineData(false, 1)]
    public async Task Another_revision_is_a_conflict(bool registered, long expectedRevision)
    {
        if (registered)
            _prompts.Add(new AIPrompt(Name, "old"));

        Assert.Equal(AIPromptErrors.Conflict, (await Save("new", expectedRevision)).Error);
        Assert.Equal(0, _prompts.Replacements);
        Assert.All(_prompts.Items, prompt => Assert.Equal("old", prompt.Content));
    }

    [Fact]
    public async Task A_write_between_the_read_and_the_save_is_a_conflict()
    {
        _prompts.Add(new AIPrompt(Name, "old"));
        _prompts.LoseNextRace = true;

        Assert.Equal(AIPromptErrors.Conflict, (await Save("new")).Error);
    }
}
