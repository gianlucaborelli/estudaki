namespace Estudaki.Infrastructure.Messaging;

public static class MessageBusHelper
{
    public static string BuildQueueName(string messageTypeName, string messageName, string serviceName)
    {
        return $"[{messageTypeName}] {messageName} subscribed in {serviceName}";
    }

    public static string BuildRpcRequestQueueName(string queueType)
    {
        return $"[RPC-Request] {queueType}";
    }

    public static string BuildRpcResponseQueueName(string queueType)
    {
        return $"[RPC-Response] {queueType}";
    }
}
