using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Modules.Ai.Application.Prompts;
using Estudaki.Modules.Ai.Domain.Entities;
using Estudaki.Modules.Ai.Tests.Fakes;

namespace Estudaki.Modules.Ai.Tests;

public class AIPromptAssemblerTests
{
    private const string Default = "# Papel\r\nVocê revisa.  \n";
    private static readonly DateTime Now = new(2027, 1, 1, 10, 0, 0, DateTimeKind.Utc);
    private readonly FakePromptRepository _prompts = new();
    private readonly InMemoryComplementOrderRepository _orders = new();

    private AIPrompt Add(string title, string text, string category = "BarExam", bool active = true)
    {
        var complement = AIPrompt.CreateComplement("review-question", AiConsultationType.QuestionReview, category, title, text,
            active, "ana", Now.AddMinutes(_prompts.Items.Count));
        _prompts.Add(complement);
        return complement;
    }

    private Task<AssembledPrompt?> Assemble(string? category)
        => new AIPromptAssembler(_prompts, _orders).AssembleAsync(AiConsultationType.QuestionReview, category);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Unknown")]
    [InlineData("PublicServiceExam")]
    [InlineData("SchoolExam")]
    public async Task Without_active_complements_the_text_is_exactly_the_default(string? category)
    {
        _prompts.Add(new AIPrompt("review-question", Default));
        Add("OAB", "areas");
        Add("Off", "off", "SchoolExam", active: false);

        var assembled = (await Assemble(category))!;

        Assert.Equal(Default, assembled.Instructions);
        Assert.Equal(Default, assembled.DefaultText);
        Assert.Equal(PromptHash.Compute(Default), assembled.DefaultHash);
        Assert.Equal("review-question", assembled.DefaultName);
        Assert.Empty(assembled.Complements);
    }

    [Fact]
    public async Task Active_complements_follow_the_rule_in_the_defined_order_without_titles()
    {
        _prompts.Add(new AIPrompt("review-question", "default"));
        var first = Add("First title", "first text");
        Add("Off title", "off text", active: false);
        var last = Add("Last title", "last text");
        var order = AIPromptComplementOrder.Empty(AiConsultationType.QuestionReview, "BarExam");
        order.Reorder([last.Name, first.Name]);
        await _orders.TrySaveAsync(order, 0);

        var assembled = (await Assemble("BarExam"))!;

        var rule = AiConsultationPrompts.ComplementRule(AiConsultationType.QuestionReview);
        Assert.Equal(
            $"default\n\n# ORIENTAÇÕES COMPLEMENTARES\n\n{rule}\n\n## Complemento 1\n\nlast text\n\n## Complemento 2\n\nfirst text",
            assembled.Instructions);
        Assert.DoesNotContain("title", assembled.Instructions);
        Assert.Equal(PromptHash.Compute("default"), assembled.DefaultHash);
        Assert.Equal(
            [new AssembledComplement(last.Name, "Last title", last.EffectiveCurrentHash),
             new AssembledComplement(first.Name, "First title", first.EffectiveCurrentHash)],
            assembled.Complements);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Complements_are_never_used_without_the_default(bool registered)
    {
        Add("OAB", "areas");
        if (registered)
        {
            var inactive = new AIPrompt("review-question", "default");
            inactive.Deactivate();
            _prompts.Add(inactive);
        }

        Assert.Null(await Assemble("BarExam"));
    }

    [Fact]
    public void The_rule_names_what_it_overrides_and_what_still_holds()
    {
        var rule = AiConsultationPrompts.ComplementRule(AiConsultationType.QuestionReview);

        Assert.All(["MainArea", "SubAreas", "ReviewNotes", "120", "não remov", "renome", "três"],
            expected => Assert.Contains(expected, rule));
    }
}
