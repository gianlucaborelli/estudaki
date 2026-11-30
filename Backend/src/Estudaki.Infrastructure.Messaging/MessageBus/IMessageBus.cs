using EasyNetQ;
using Estudaki.Commons.Core.Models;

namespace Estudaki.Infrastructure.Messaging.MessageBus;

public interface IMessageBus
{
    bool IsConnected { get; }
    IAdvancedBus AdvancedBus { get; }

    // Event - Puiblish on a integration event.
    Task PublishAsync<T>(T message) where T : Event;

    // Event - Subscribe on a integration event.
    Task SubscribeAsync<T>(string handlerName, Func<T, CancellationToken, Task> onMessage,
        CancellationToken cancellationToken, ushort refetchCount = 1) where T : Event;

    // Error - Subscribe on a queue error event.
    Task SubscribeOnErrorQueueAsync<T>(Func<T, CancellationToken, Task> onMessage,
        CancellationToken cancellationToken, ushort refetchCount = 1) where T : EasyNetQ.SystemMessages.Error;    
}
