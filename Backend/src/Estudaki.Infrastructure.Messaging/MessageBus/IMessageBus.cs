using Estudaki.Commons.Core.Models;

namespace Estudaki.Infrastructure.Messaging.MessageBus;

public interface IMessageBus
{
    bool IsConnected { get; }

    /// <summary>
    /// Publica um evento de integração (exchange fanout durável, mensagem persistente e confirmada pelo broker).
    /// Lança exceção se o broker estiver indisponível ou recusar a mensagem.
    /// </summary>
    Task PublishAsync<T>(T message, CancellationToken cancellationToken = default) where T : Event;

    /// <summary>
    /// Assina um evento de integração numa fila durável própria do assinante. Mensagens cujo
    /// processamento lança exceção são movidas para a fila "[Error] {fila}".
    /// Até <paramref name="prefetchCount"/> mensagens são entregues e processadas ao mesmo tempo
    /// (com 1, uma por vez e na ordem de chegada).
    /// </summary>
    Task SubscribeAsync<T>(string subscriberName, Func<T, CancellationToken, Task> onMessage,
        CancellationToken cancellationToken = default, ushort prefetchCount = 1) where T : Event;
}
