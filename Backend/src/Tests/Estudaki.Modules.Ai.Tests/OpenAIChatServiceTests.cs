using Estudaki.Commons.Core.AI;
using Estudaki.Modules.Ai.Adapter.Services;
using Estudaki.Modules.Ai.Domain.Entities;
using Estudaki.Modules.Ai.Tests.Fakes;

namespace Estudaki.Modules.Ai.Tests;

public class OpenAIChatServiceTests
{
    public sealed class Answer
    {
        public string Summary { get; set; } = string.Empty;
        public int Score { get; set; }
    }

    private readonly FakeChatClient _client = new();
    private readonly FakePromptRepository _prompts = new();
    private readonly OpenAIChatService _service;

    public OpenAIChatServiceTests()
    {
        _service = new OpenAIChatService(_client, _prompts);
    }

    [Fact]
    public async Task RunAgentWithUsage_returns_result_raw_text_model_and_tokens()
    {
        _client.Text = """{"summary":"ok","score":7}""";

        var result = await _service.RunAgentWithUsageAsync<Answer>("instructions", [AIChatMessage.FromUser("input")]);

        Assert.Equal("ok", result.Result.Summary);
        Assert.Equal(7, result.Result.Score);
        Assert.Equal(_client.Text, result.RawText);
        Assert.Equal("gpt-test", result.ModelId);
        Assert.Equal(120, result.InputTokens);
        Assert.Equal(30, result.OutputTokens);
        Assert.Contains(_client.LastMessages, message => message.Text == "instructions");
        Assert.Contains(_client.LastMessages, message => message.Text == "input");
    }

    [Theory]
    [InlineData("not json at all")]
    [InlineData("""{"score":"seven"}""")]
    [InlineData("")]
    public async Task RunAgentWithUsage_throws_format_exception_on_invalid_answer(string text)
    {
        _client.Text = text;

        var exception = await Assert.ThrowsAsync<AIResponseFormatException>(
            () => _service.RunAgentWithUsageAsync<Answer>("instructions"));

        Assert.Equal(text, exception.RawText);
    }

    [Fact]
    public async Task RunAgentWithUsage_propagates_provider_errors()
    {
        _client.Error = new HttpRequestException("provider down");

        await Assert.ThrowsAsync<HttpRequestException>(() => _service.RunAgentWithUsageAsync<Answer>("instructions"));
    }

    [Fact]
    public async Task RunAgent_delegates_and_returns_only_the_result()
    {
        _client.Text = """{"summary":"fine","score":1}""";

        var result = await _service.RunAgentAsync<Answer>("instructions");

        Assert.Equal("fine", result.Summary);
    }

    [Fact]
    public async Task GetPromptOrDefault_returns_null_when_the_prompt_does_not_exist()
    {
        _prompts.Add(new AIPrompt("other", "text"));

        Assert.Null(await _service.GetPromptOrDefaultAsync("review-question"));
        Assert.Equal("text", await _service.GetPromptOrDefaultAsync("other"));
    }
}
