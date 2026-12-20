using Microsoft.Extensions.AI;

namespace Estudaki.Modules.Ai.Tests.Fakes;

/// <summary>Chat client that answers with a fixed text and usage, or throws.</summary>
public sealed class FakeChatClient : IChatClient
{
    public string Text { get; set; } = "{}";
    public string? ModelId { get; set; } = "gpt-test";
    public long? InputTokens { get; set; } = 120;
    public long? OutputTokens { get; set; } = 30;
    public Exception? Error { get; set; }
    public List<ChatMessage> LastMessages { get; } = [];

    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        LastMessages.Clear();
        LastMessages.AddRange(messages);
        if (Error is not null)
            throw Error;

        var response = new ChatResponse(new ChatMessage(ChatRole.Assistant, Text))
        {
            ModelId = ModelId,
            Usage = new UsageDetails { InputTokenCount = InputTokens, OutputTokenCount = OutputTokens }
        };
        return Task.FromResult(response);
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}
