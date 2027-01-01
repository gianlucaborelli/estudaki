using Estudaki.Modules.Ai.Application.Prompts;
using Estudaki.Modules.Ai.Application.Prompts.Complements;
using FluentValidation;

namespace Estudaki.Modules.Ai.Tests;

public class CreateAIPromptComplementCommandHandlerTests
{
    private readonly ComplementTestContext _context = new();

    private async Task<IEnumerable<string>> InvalidFields(Func<Task> action)
        => (await Assert.ThrowsAsync<ValidationException>(action)).Errors.Select(error => error.PropertyName).Order();

    [Fact]
    public async Task Creates_the_complement_even_without_a_registered_default()
    {
        var result = await _context.Create(" Áreas da OAB ", "areas", active: false);

        Assert.Null(result.Error);
        var stored = Assert.Single(_context.Prompts.Items);
        Assert.Equal(ComplementTestContext.By, stored.InUseBy);
        Assert.Equal(new AIPromptComplementInfoDto("review-question", "BarExam", "Áreas da OAB", true), result.Prompt!.Complement);
        Assert.Equal((stored.Name, "Inactive", true, "areas", "QuestionReview"),
            (result.Prompt.Name, result.Prompt.Status, result.Prompt.Editable, result.Prompt.Content, result.Prompt.ConsultationType));
    }

    [Fact]
    public async Task Title_is_unique_in_the_category_ignoring_case()
    {
        _context.Add("Áreas", active: false);

        Assert.Equal(AIPromptComplementErrors.TitleTaken, (await _context.Create(" áreas ")).Error);
        Assert.Single(_context.Prompts.Items);
        Assert.Null((await _context.Create("áreas", category: "SchoolExam")).Error);
    }

    [Theory]
    [InlineData("nothing")]
    [InlineData(null)]
    public async Task Unknown_default_prompt_is_not_found(string? prompt)
        => Assert.Equal(AIPromptErrors.NotFound, (await _context.Create(prompt: prompt)).Error);

    [Fact]
    public async Task Invalid_fields_are_reported_with_the_json_names()
    {
        Assert.Equal(["category", "content", "isActive", "title"],
            await InvalidFields(() => _context.Create(" ", " ", "Unknown", null)));
        Assert.Equal(["category"], await InvalidFields(() => _context.Create(category: null)));
        Assert.Equal(["content", "title"],
            await InvalidFields(() => _context.Create(new string('a', 101), new string('b', 50_001))));
        Assert.Empty(_context.Prompts.Items);
    }
}
