using System.Diagnostics;
using System.Text;

namespace Estudaki.Infrastructure.Messaging.MessageBus;

/// <summary>
/// Propaga o contexto de trace (W3C traceparent/tracestate) pelos headers das mensagens, para que o
/// processamento no worker apareça no mesmo trace da requisição que publicou o evento.
/// </summary>
public static class MessageTracing
{
    public const string SourceName = "Estudaki.Infrastructure.Messaging";

    private static readonly ActivitySource Source = new(SourceName);

    /// <summary>Inicia o span de publicação e grava o contexto de trace nos headers da mensagem.</summary>
    public static Activity? StartPublish(string exchange, IDictionary<string, object?> headers)
    {
        var activity = Source.StartActivity($"{exchange} publish", ActivityKind.Producer);
        activity?.SetTag("messaging.system", "rabbitmq");
        activity?.SetTag("messaging.operation.type", "send");
        activity?.SetTag("messaging.destination.name", exchange);

        DistributedContextPropagator.Current.Inject(activity ?? Activity.Current, headers,
            static (carrier, name, value) => ((IDictionary<string, object?>)carrier!)[name] = value);
        return activity;
    }

    /// <summary>Inicia o span de processamento, filho do span de publicação quando os headers o trazem.</summary>
    public static Activity? StartProcess(string queue, IDictionary<string, object?>? headers)
    {
        DistributedContextPropagator.Current.ExtractTraceIdAndState(headers,
            static (object? carrier, string name, out string? value, out IEnumerable<string>? values) =>
            {
                values = null;
                value = carrier is IDictionary<string, object?> map && map.TryGetValue(name, out var raw)
                    ? raw switch
                    {
                        byte[] bytes => Encoding.UTF8.GetString(bytes),
                        string text => text,
                        _ => null
                    }
                    : null;
            },
            out var traceParent, out var traceState);

        ActivityContext.TryParse(traceParent, traceState, isRemote: true, out var parent);

        var activity = Source.StartActivity($"{queue} process", ActivityKind.Consumer, parent);
        activity?.SetTag("messaging.system", "rabbitmq");
        activity?.SetTag("messaging.operation.type", "process");
        activity?.SetTag("messaging.destination.name", queue);
        return activity;
    }
}
