using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Modules.Ai.Application.Prompts;
using Estudaki.Modules.Ai.Application.Prompts.Complements;
using Estudaki.Modules.Ai.Domain.Entities;
using FluentValidation;

namespace Estudaki.Modules.Ai.Tests;

public class AIPromptComplementCommandsTests
{
    private readonly ComplementTestContext _context = new();

    private static async Task<IEnumerable<string>> InvalidFields(Func<Task> action)
        => (await Assert.ThrowsAsync<ValidationException>(action)).Errors.Select(error => error.PropertyName).Order();

    // ---- Save ----

    [Fact]
    public async Task Saves_the_title_and_the_text_without_activating()
    {
        var complement = _context.Add("OAB", "one", active: false);

        var saved = await _context.Save(complement.Name, "Áreas", "two");

        Assert.Equal((null, "Created", "Inactive", 2L), (saved.Error, saved.Outcome, saved.Prompt!.Status, saved.Prompt.Revision));
        Assert.Equal("Áreas", saved.Prompt.Complement!.Title);
        Assert.Equal("TitleUpdated", (await _context.Save(complement.Name, "OAB", "two", 2)).Outcome);
        Assert.Equal("Unchanged", (await _context.Save(complement.Name, "OAB", "two", 3)).Outcome);
        Assert.Equal(2, _context.Prompts.Replacements);
    }

    [Fact]
    public async Task Saving_refuses_a_repeated_title_but_accepts_its_own()
    {
        var complement = _context.Add("OAB");
        _context.Add("Other");

        Assert.Equal(AIPromptComplementErrors.TitleTaken, (await _context.Save(complement.Name, "OTHER", "two")).Error);
        Assert.Equal("TitleUpdated", (await _context.Save(complement.Name, "oab", "text")).Outcome);
    }

    [Fact]
    public async Task Saving_over_another_change_is_a_conflict()
    {
        var complement = _context.Add("OAB");

        Assert.Equal(AIPromptErrors.Conflict, (await _context.Save(complement.Name, "OAB", "two", 7)).Error);
        _context.Prompts.LoseNextRace = true;
        Assert.Equal(AIPromptErrors.Conflict, (await _context.Save(complement.Name, "OAB", "two")).Error);
    }

    [Fact]
    public async Task Saving_checks_the_fields()
        => Assert.Equal(["content", "expectedRevision", "title"],
            await InvalidFields(() => _context.Save("any", null, null, null)));

    // ---- Active ----

    [Fact]
    public async Task Turns_a_complement_off_and_on()
    {
        var complement = _context.Add("OAB");
        _context.Use(complement);

        var off = await _context.SetActive(complement.Name, false);
        Assert.Equal(("Inactive", 2L, false), (off.Prompt!.Status, off.Prompt.Revision, off.Prompt.Complement!.CanDelete));
        Assert.Equal(2, (await _context.SetActive(complement.Name, false, 2)).Prompt!.Revision);
        Assert.Equal(1, _context.Prompts.Replacements);
        Assert.Equal("InUse", (await _context.SetActive(complement.Name, true, 2)).Prompt!.Status);

        Assert.Equal(AIPromptErrors.Conflict, (await _context.SetActive(complement.Name, false, 1)).Error);
        _context.Prompts.LoseNextRace = true;
        Assert.Equal(AIPromptErrors.Conflict, (await _context.SetActive(complement.Name, false, 3)).Error);
        Assert.Equal(["expectedRevision", "isActive"], await InvalidFields(() => _context.SetActive(complement.Name, null, null)));
    }

    // ---- Delete ----

    [Fact]
    public async Task Deletes_only_what_was_never_used()
    {
        var unused = _context.Add("Unused");
        var used = _context.Add("Used");
        _context.Use(used);

        Assert.Equal(AIPromptComplementErrors.AlreadyUsed, await _context.Delete(used.Name));
        Assert.Equal(AIPromptErrors.Conflict, await _context.Delete(unused.Name, 9));
        Assert.Null(await _context.Delete(unused.Name));
        Assert.Equal(used, Assert.Single(_context.Prompts.Items));
        Assert.Equal(["expectedRevision"], await InvalidFields(() => _context.Delete(unused.Name, null)));
    }

    [Fact]
    public async Task Deleting_over_another_change_is_a_conflict()
    {
        var complement = _context.Add("OAB");
        _context.Prompts.LoseNextRace = true;

        Assert.Equal(AIPromptErrors.Conflict, await _context.Delete(complement.Name));
        Assert.Single(_context.Prompts.Items);
    }

    [Theory]
    [InlineData("nothing")]
    [InlineData("review-question")]
    public async Task Default_and_unknown_prompts_are_not_complements(string name)
    {
        _context.Prompts.Add(AIPrompt.Create("review-question", "text", null, "ana", DateTime.UtcNow));

        Assert.Equal(AIPromptErrors.NotFound, await _context.Delete(name));
        Assert.Equal(AIPromptErrors.NotFound, (await _context.Save(name, "title", "text")).Error);
        Assert.Equal(AIPromptErrors.NotFound, (await _context.SetActive(name, false)).Error);
        Assert.Single(_context.Prompts.Items);
    }

    // ---- Order ----

    [Fact]
    public async Task Reorders_without_touching_the_complements()
    {
        var first = _context.Add("First");
        var second = _context.Add("Second", active: false);

        var result = await _context.Reorder([second.Name, first.Name]);

        Assert.Null(result.Error);
        Assert.Equal(("BarExam", 1L), (result.Category!.Category, result.Category.OrderRevision));
        Assert.Equal(["Second", "First"], result.Category.Complements.Select(item => item.Title));
        Assert.Equal(0, _context.Prompts.Replacements);
        Assert.Equal([1L, 1L], new[] { first.Revision, second.Revision });
    }

    [Fact]
    public async Task Order_must_have_exactly_the_current_complements_and_the_current_revision()
    {
        var first = _context.Add("First").Name;
        var second = _context.Add("Second").Name;
        var other = _context.Add("Other", category: "SchoolExam").Name;

        foreach (var names in new string[][] { [first], [first, second, other], [first, first], [first, other], [] })
            Assert.Equal(AIPromptComplementErrors.OrderConflict, (await _context.Reorder(names)).Error);
        Assert.Equal(AIPromptComplementErrors.OrderConflict, (await _context.Reorder([second, first], 1)).Error);

        _context.Orders.LoseNextRace = true;
        Assert.Equal(AIPromptComplementErrors.OrderConflict, (await _context.Reorder([second, first])).Error);
    }

    [Fact]
    public async Task Order_checks_the_fields_and_the_prompt()
    {
        Assert.Equal(["category", "expectedRevision", "names"], await InvalidFields(() => _context.Reorder(null, null, "Unknown")));
        Assert.Equal(AIPromptErrors.NotFound, (await _context.Reorder([], prompt: "nothing")).Error);
    }

    // ---- Revert ----

    [Fact]
    public async Task Reverting_an_inactive_complement_keeps_it_inactive()
    {
        var complement = _context.Add("OAB", "one", active: false);
        var first = complement.EffectiveCurrentHash;
        await _context.Save(complement.Name, "OAB", "two");

        var result = await _context.Revert(complement.Name, first, 2);

        Assert.Equal((null, "one", "Inactive"), (result.Error, result.Prompt!.Content, result.Prompt.Status));
        Assert.True(result.Prompt.Complement!.CanDelete);
    }
}
