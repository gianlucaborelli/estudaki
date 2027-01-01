using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Modules.Ai.Application.Prompts;
using Estudaki.Modules.Ai.Domain.Entities;
using Estudaki.Modules.Ai.Tests.Fakes;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;

namespace Estudaki.Modules.Ai.Tests;

public class AIPromptHistoryTests
{
    private const string Name = "review-question";
    private static readonly DateTime Now = new(2026, 12, 30, 10, 0, 0, DateTimeKind.Utc);
    private static readonly string One = PromptHash.Compute("one");
    private static readonly string Two = PromptHash.Compute("two");
    private readonly FakePromptRepository _prompts = new();
    private readonly InMemoryAiConsultationRepository _consultations = new();

    private AIPrompt AddPromptWithTwoVersions()
    {
        var prompt = AIPrompt.Create(Name, "one", null, "ana@example.com", Now);
        prompt.Save("two", null, "bia@example.com", Now.AddHours(1));
        _prompts.Add(prompt);
        return prompt;
    }

    private Task<AIPromptHistoryDto?> History(string name = Name)
        => new GetAIPromptHistoryQueryHandler(_prompts, _consultations).HandleAsync(new GetAIPromptHistoryQuery(name));

    private Task<AIPromptVersionResult> Version(string hash, string name = Name)
        => new GetAIPromptVersionQueryHandler(_prompts).HandleAsync(new GetAIPromptVersionQuery(name, hash));

    private Task<RevertAIPromptResult> Revert(string? hash, long? expectedRevision = 2, string name = Name)
        => new RevertAIPromptCommandHandler(new RevertAIPromptCommandValidator(), _prompts, _consultations, NullLogger<RevertAIPromptCommandHandler>.Instance)
            .HandleAsync(new RevertAIPromptCommand(name, hash, expectedRevision, "caio@example.com"));

    [Fact]
    public async Task Lists_versions_and_changes_from_the_newest_with_their_use()
    {
        AddPromptWithTwoVersions();
        var before = PromptHash.Compute("before the history");
        _consultations.CountsByHash[Name] = new() { [One] = 230, [before] = 40 };

        var history = (await History())!;

        Assert.Equal(Two, history.CurrentHash);
        Assert.Equal(2, history.Revision);
        Assert.Equal([Two, One], history.Versions.Select(version => version.Hash));
        Assert.Equal([true, false], history.Versions.Select(version => version.IsCurrent));
        Assert.Equal([0L, 230L], history.Versions.Select(version => version.Consultations));
        Assert.Equal("bia@example.com", history.Versions[0].CreatedBy);
        Assert.Equal(["NewVersion", "NewVersion"], history.Changes.Select(change => change.Reason));
        Assert.Equal(One, history.Changes[0].FromHash);
        Assert.Equal(new AIPromptPreHistoryDto(before, 40), Assert.Single(history.PreHistory));
    }

    [Fact]
    public async Task Legacy_prompt_has_the_history_start()
    {
        _prompts.Add(new AIPrompt(Name, "one"));

        var history = (await History())!;

        Assert.Equal(One, Assert.Single(history.Versions).Hash);
        Assert.Equal("HistoryStart", Assert.Single(history.Changes).Reason);
    }

    [Fact]
    public async Task Prompt_not_registered_has_an_empty_history_and_an_unknown_one_has_none()
    {
        _consultations.CountsByHash[Name] = new() { [One] = 1 };

        var history = (await History())!;

        Assert.Null(history.CurrentHash);
        Assert.Empty(history.Versions);
        Assert.Empty(history.Changes);
        Assert.Single(history.PreHistory);
        Assert.Null(await History("nothing"));
    }

    [Fact]
    public async Task Reads_the_text_of_any_version()
    {
        AddPromptWithTwoVersions();

        var version = (await Version(One)).Version!;

        Assert.Equal("one", version.Content);
        Assert.False(version.IsCurrent);
        Assert.True((await Version(Two)).Version!.IsCurrent);
        Assert.Equal(AIPromptErrors.VersionNotFound, (await Version(PromptHash.Compute("x"))).Error);
        Assert.Equal(AIPromptErrors.NotFound, (await Version(One, "nothing")).Error);
    }

    [Fact]
    public async Task Reverts_to_an_old_version()
    {
        AddPromptWithTwoVersions();

        var result = await Revert(One);

        Assert.Null(result.Error);
        Assert.Equal("one", result.Prompt!.Content);
        Assert.Equal(3, result.Prompt.Revision);
        Assert.Equal("caio@example.com", result.Prompt.InUseBy);
        Assert.Equal(1, _prompts.Replacements);
    }

    [Fact]
    public async Task Refuses_what_cannot_be_reverted()
    {
        AddPromptWithTwoVersions();
        _prompts.Add(new AIPrompt("old-prompt", "old"));

        Assert.Equal(AIPromptErrors.AlreadyCurrent, (await Revert(Two)).Error);
        Assert.Equal(AIPromptErrors.VersionNotFound, (await Revert(PromptHash.Compute("x"))).Error);
        Assert.Equal(AIPromptErrors.Conflict, (await Revert(One, 1)).Error);
        Assert.Equal(AIPromptErrors.ReadOnly, (await Revert(One, 0, "old-prompt")).Error);
        Assert.Equal(AIPromptErrors.NotFound, (await Revert(One, 0, "nothing")).Error);
        Assert.Equal(0, _prompts.Replacements);

        _prompts.LoseNextRace = true;
        Assert.Equal(AIPromptErrors.Conflict, (await Revert(One)).Error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("abc")]
    public async Task Malformed_hash_is_a_validation_error(string? hash)
    {
        var error = await Assert.ThrowsAsync<ValidationException>(() => Revert(hash));

        Assert.Equal("hash", Assert.Single(error.Errors).PropertyName);
    }

    [Fact]
    public async Task History_of_a_complement_counts_its_own_use()
    {
        var complement = AIPrompt.CreateComplement(
            Name, AiConsultationType.QuestionReview, "BarExam", "OAB", "one", true, "ana@example.com", Now);
        _prompts.Add(complement);
        _consultations.CountsByHash[complement.Name] = new() { [One] = 99 };
        _consultations.ComplementCountsByHash[complement.Name] = new() { [One] = 3 };

        Assert.Equal(3, Assert.Single((await History(complement.Name))!.Versions).Consultations);
        Assert.Equal("one", (await Version(One, complement.Name)).Version!.Content);
    }
}
