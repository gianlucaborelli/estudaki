using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Modules.Ai.Application.Prompts;
using Estudaki.Modules.Ai.Domain.Entities;
using FluentValidation;

namespace Estudaki.Modules.Ai.Tests;

public class PreviewAIPromptQueryHandlerTests
{
    private readonly ComplementTestContext _context = new();

    [Fact]
    public async Task Shows_exactly_what_a_consultation_would_send()
    {
        _context.Prompts.Add(new AIPrompt("review-question", "default"));
        var complement = _context.Add("OAB", "areas");
        _context.Add("Off", "off", active: false);

        var preview = (await _context.Preview()).Preview!;

        var sent = await new AIPromptAssembler(_context.Prompts, _context.Orders)
            .AssembleAsync(AiConsultationType.QuestionReview, "BarExam");
        Assert.True(preview.Available);
        Assert.Equal(sent!.Instructions, preview.Instructions);
        Assert.Equal(new AssembledComplement(complement.Name, "OAB", complement.EffectiveCurrentHash), Assert.Single(preview.Complements));
        Assert.Equal("default", (await _context.Preview("SchoolExam")).Preview!.Instructions);
    }

    [Fact]
    public async Task Says_when_the_default_prompt_is_not_in_use()
    {
        _context.Add("OAB", "areas");

        var preview = (await _context.Preview()).Preview!;

        Assert.False(preview.Available);
        Assert.Null(preview.Instructions);
        Assert.Empty(preview.Complements);
    }

    [Fact]
    public async Task Refuses_unknown_prompts_and_categories()
    {
        Assert.Equal(AIPromptErrors.NotFound, (await _context.Preview(prompt: "nothing")).Error);
        var error = await Assert.ThrowsAsync<ValidationException>(() => _context.Preview("Unknown"));
        Assert.Equal("category", Assert.Single(error.Errors).PropertyName);
    }
}
