using System.Reflection;
using EasyNetQ;

namespace Estudaki.Infrastructure.Messaging;

public class CustomConventions : Conventions
{
    public CustomConventions(ITypeNameSerializer typeNameSerializer, IMessageTypeRegistry messageTypeRegistry) : base(typeNameSerializer, messageTypeRegistry)
    {
        QueueNamingConvention = (messageType, _) =>
        {
            var messageTypeName = messageType.BaseType.Name;
            var messageName = messageType.Name;
            var serviceName = Assembly.GetEntryAssembly()?.GetName().Name;

            return MessageBusHelper.BuildQueueName(messageTypeName, messageName, serviceName);
        };

        ExchangeNamingConvention = (messageType) =>
        {
            var messageTypeName = messageType.BaseType.Name;
            var messageName = messageType.Name;
            var serviceName = Assembly.GetEntryAssembly()?.GetName().Name;

            var exchangeName = $"[{messageTypeName}] {messageName}";

            return exchangeName;
        };

        ErrorQueueNamingConvention = (receivedInfo) =>
        {
            var queueName = receivedInfo.Queue;

            if (string.IsNullOrEmpty(queueName))
                queueName = "default";

            var exchangeName = $"[Error] {queueName}";
            return exchangeName;
        };
    }
}
