using Microsoft.AspNetCore.Builder;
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
        if (string.IsNullOrEmpty(messageQueueConnection)) throw new ArgumentException();

        services.AddSingleton<IMessageBus>(sp =>
            new MessageBus.MessageBus(messageQueueConnection,
                sp.GetRequiredService<ILogger<MessageBus.MessageBus>>()));

        return services;
    }
}
