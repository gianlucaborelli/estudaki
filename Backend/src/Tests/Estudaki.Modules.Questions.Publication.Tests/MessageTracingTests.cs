using System.Diagnostics;
using System.Text;
using Estudaki.Infrastructure.Messaging.MessageBus;
using Xunit;

namespace Estudaki.Modules.Questions.Publication.Tests;

public sealed class MessageTracingTests : IDisposable
{
    private readonly ActivityListener _listener = new()
    {
        ShouldListenTo = source => source.Name == MessageTracing.SourceName || source.Name == "Tests",
        Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded
    };

    private static readonly ActivitySource TestSource = new("Tests");

    public MessageTracingTests() => ActivitySource.AddActivityListener(_listener);

    public void Dispose() => _listener.Dispose();

    [Fact]
    public void ConsumerContinuesThePublisherTrace()
    {
        using var request = TestSource.StartActivity("http request")!;
        var headers = new Dictionary<string, object?>();

        string publishSpanId;
        using (var publish = MessageTracing.StartPublish("[Event] Sample", headers))
        {
            Assert.NotNull(publish);
            Assert.Equal(request.TraceId, publish.TraceId);
            publishSpanId = publish.SpanId.ToString();
        }
        request.Stop();

        // RabbitMQ delivers header values as byte arrays.
        var delivered = headers.ToDictionary(h => h.Key, h => (object?)Encoding.UTF8.GetBytes((string)h.Value!));

        using var process = MessageTracing.StartProcess("[Event] Sample through the Worker", delivered);

        Assert.NotNull(process);
        Assert.Equal(ActivityKind.Consumer, process.Kind);
        Assert.Equal(request.TraceId, process.TraceId);
        Assert.Equal(publishSpanId, process.ParentSpanId.ToString());
    }

    [Fact]
    public void MessageWithoutTraceHeadersStartsANewTrace()
    {
        using var process = MessageTracing.StartProcess("queue", headers: null);

        Assert.NotNull(process);
        Assert.Equal(default, process.ParentSpanId);
    }
}
