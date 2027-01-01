using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Modules.Ai.Application.Prompts;
using Estudaki.Modules.Ai.Application.Prompts.Complements;
using Estudaki.Modules.Ai.Domain.Entities;
using Estudaki.Modules.Ai.Tests.Fakes;

namespace Estudaki.Modules.Ai.Tests;

public class AIPromptQueriesTests
{
    private static readonly DateTime Now = new(2026, 12, 30, 10, 0, 0, DateTimeKind.Utc);
    private readonly FakePromptRepository _prompts = new();
    private readonly InMemoryAiConsultationRepository _consultations = new();

    private Task<IReadOnlyList<AIPromptSummaryDto>> List() => new GetAIPromptsQueryHandler(_prompts).HandleAsync(new GetAIPromptsQuery());

    private Task<AIPromptDetailDto?> Get(string name) => new GetAIPromptQueryHandler(_prompts, _consultations).HandleAsync(new GetAIPromptQuery(name));

    [Fact]
    public async Task Prompt_used_by_the_code_is_listed_even_when_not_registered()
    {
        var prompt = Assert.Single(await List());

        Assert.Equal("review-question", prompt.Name);
        Assert.Equal("NotRegistered", prompt.Status);
        Assert.Equal("QuestionReview", prompt.ConsultationType);
        Assert.Null(prompt.Description);
        Assert.Null(prompt.CurrentHash);
        Assert.Null(prompt.InUseSince);
        Assert.Null(prompt.InUseBy);
    }

    [Fact]
    public async Task Shows_when_and_by_whom_the_version_came_into_use()
    {
        var prompt = AIPrompt.Create("review-question", "text", null, "ana@example.com", Now);
        prompt.Save("text", "only the description", "bia@example.com", Now.AddDays(1));
        _prompts.Add(prompt);

        var listed = Assert.Single(await List());

        Assert.Equal("InUse", listed.Status);
        Assert.Equal(PromptHash.Compute("text"), listed.CurrentHash);
        Assert.Equal(Now, listed.InUseSince);
        Assert.Equal("ana@example.com", listed.InUseBy);
    }

    [Fact]
    public async Task Known_prompts_come_first_and_unused_ones_are_read_only()
    {
        _prompts.Add(new AIPrompt("z-old", "z"));
        _prompts.Add(new AIPrompt("a-old", "a"));
        var inactive = new AIPrompt("review-question", "text");
        inactive.Deactivate();
        _prompts.Add(inactive);

        var listed = await List();

        Assert.Equal(["review-question", "a-old", "z-old"], listed.Select(prompt => prompt.Name));
        Assert.Equal(["Inactive", "NotUsed", "NotUsed"], listed.Select(prompt => prompt.Status));
        Assert.Null(listed[1].ConsultationType);
        Assert.False((await Get("a-old"))!.Editable);
        Assert.True((await Get("review-question"))!.Editable);
    }

    [Fact]
    public async Task Detail_has_the_text_in_use()
    {
        _prompts.Add(new AIPrompt("review-question", "# Title", "description"));

        var prompt = (await Get("review-question"))!;

        Assert.Equal("# Title", prompt.Content);
        Assert.Equal(0, prompt.Revision);
        Assert.Equal(50_000, prompt.MaxLength);
        Assert.Null(prompt.InUseBy);
    }

    [Fact]
    public async Task Detail_of_a_prompt_not_registered_yet_is_empty_and_editable()
    {
        var prompt = (await Get("review-question"))!;

        Assert.Equal("NotRegistered", prompt.Status);
        Assert.Null(prompt.Content);
        Assert.Equal(0, prompt.Revision);
        Assert.True(prompt.Editable);
    }

    [Fact]
    public async Task Unknown_name_has_no_detail() => Assert.Null(await Get("nothing"));

    // ---- Complements (#49) ----

    private AIPrompt AddComplement(bool active = true)
    {
        var complement = AIPrompt.CreateComplement(
            "review-question", AiConsultationType.QuestionReview, "BarExam", "OAB", "areas", active, "ana@example.com", Now);
        _prompts.Add(complement);
        return complement;
    }

    [Fact]
    public async Task Complements_are_not_in_the_list()
    {
        AddComplement();

        Assert.Equal("review-question", Assert.Single(await List()).Name);
    }

    [Theory]
    [InlineData(true, "InUse")]
    [InlineData(false, "Inactive")]
    public async Task Detail_of_a_complement_says_where_it_applies(bool active, string status)
    {
        var complement = AddComplement(active);

        var detail = (await Get(complement.Name))!;

        Assert.Equal((status, true, "areas", "QuestionReview"), (detail.Status, detail.Editable, detail.Content, detail.ConsultationType));
        Assert.Equal(new AIPromptComplementInfoDto("review-question", "BarExam", "OAB", true), detail.Complement);

        _consultations.ComplementCountsByHash[complement.Name] = new() { ["any"] = 1 };
        Assert.False((await Get(complement.Name))!.Complement!.CanDelete);
    }

    [Fact]
    public async Task Default_prompts_have_no_complement_data() => Assert.Null((await Get("review-question"))!.Complement);
}
