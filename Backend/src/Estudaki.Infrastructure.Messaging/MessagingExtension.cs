using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Estudaki.Infrastructure.Messaging.MessageBus;
using Microsoft.Extensions.Configuration;

namespace Estudaki.Infrastructure.Messaging;

public static class MessagingExtension
{
    public static IServiceCollection AddMessageBus(this IServiceCollection services, IConfiguration configuration)
    {
        var messageQueueConnection = configuration["ConnectionStrings:MessagingConnection"];
        if (!Uri.TryCreate(messageQueueConnection, UriKind.Absolute, out var uri) ||
            (uri.Scheme != "amqp" && uri.Scheme != "amqps"))
            throw new InvalidOperationException(
                "ConnectionStrings:MessagingConnection deve ser uma URI AMQP (ex.: amqp://usuario:senha@host:5672/vhost).");

        services.AddSingleton<IMessageBus>(sp =>
            new MessageBus.MessageBus(messageQueueConnection!,
                sp.GetRequiredService<ILogger<MessageBus.MessageBus>>()));

        return services;
    }
}
