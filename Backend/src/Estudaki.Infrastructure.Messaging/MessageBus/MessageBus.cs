using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Estudaki.Commons.Core.Models;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Estudaki.Infrastructure.Messaging.MessageBus;

/// <summary>
/// Barramento de eventos sobre RabbitMQ.Client. A conexão é aberta sob demanda (nunca no construtor),
/// então a API sobe mesmo com o broker fora do ar; a biblioteca recupera conexão, canais e consumidores
/// automaticamente depois de uma queda.
/// </summary>
public sealed class MessageBus : IMessageBus, IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ConnectionFactory _factory;
    private readonly ILogger<MessageBus> _logger;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private readonly SemaphoreSlim _publishLock = new(1, 1);
    private readonly List<IChannel> _consumerChannels = [];
    private IConnection? _connection;
    private IChannel? _publishChannel;

    public MessageBus(string connectionString, ILogger<MessageBus> logger)
    {
        _logger = logger;
        _factory = new ConnectionFactory
        {
            Uri = new Uri(connectionString),
            AutomaticRecoveryEnabled = true,
            TopologyRecoveryEnabled = true,
            ClientProvidedName = "estudaki-api"
        };
    }

    public bool IsConnected => _connection is { IsOpen: true };

    public async Task PublishAsync<T>(T message, CancellationToken cancellationToken = default) where T : Event
    {
        var exchange = ExchangeName(typeof(T));
        var body = JsonSerializer.SerializeToUtf8Bytes(message, JsonOptions);
        var headers = new Dictionary<string, object?>();
        using var activity = MessageTracing.StartPublish(exchange, headers);
        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            Type = typeof(T).Name,
            Headers = headers
        };

        await _publishLock.WaitAsync(cancellationToken);
        try
        {
            var channel = await GetPublishChannelAsync(cancellationToken);
            await channel.ExchangeDeclareAsync(exchange, ExchangeType.Fanout, durable: true, autoDelete: false,
                cancellationToken: cancellationToken);
            await channel.BasicPublishAsync(exchange, routingKey: string.Empty, mandatory: false,
                basicProperties: properties, body: body, cancellationToken: cancellationToken);
        }
        finally
        {
            _publishLock.Release();
        }
    }

    public async Task SubscribeAsync<T>(string subscriberName, Func<T, CancellationToken, Task> onMessage,
        CancellationToken cancellationToken = default, ushort prefetchCount = 1) where T : Event
    {
        var exchange = ExchangeName(typeof(T));
        var queue = $"{exchange} through the {subscriberName}";
        var errorQueue = $"[Error] {queue}";

        var connection = await GetConnectionAsync(cancellationToken);
        // Up to prefetchCount messages are handled at the same time (1 keeps the previous, ordered behavior).
        var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: false, publisherConfirmationTrackingEnabled: false,
                consumerDispatchConcurrency: Math.Max(prefetchCount, (ushort)1)),
            cancellationToken);
        await channel.ExchangeDeclareAsync(exchange, ExchangeType.Fanout, durable: true, autoDelete: false,
            cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(errorQueue, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: cancellationToken);
        await channel.QueueBindAsync(queue, exchange, routingKey: string.Empty, cancellationToken: cancellationToken);
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: prefetchCount, global: false, cancellationToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            using var activity = MessageTracing.StartProcess(queue, delivery.BasicProperties.Headers);
            try
            {
                var message = JsonSerializer.Deserialize<T>(delivery.Body.Span, JsonOptions)
                    ?? throw new JsonException($"Mensagem vazia na fila {queue}.");
                await onMessage(message, delivery.CancellationToken);
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, delivery.CancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !delivery.CancellationToken.IsCancellationRequested)
            {
                activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
                _logger.LogError(ex, "Failed to process a message from queue {Queue}; moving it to {ErrorQueue}.",
                    queue, errorQueue);
                await MoveToErrorQueueAsync(channel, delivery, errorQueue, ex);
            }
        };

        await channel.BasicConsumeAsync(queue, autoAck: false, consumer, cancellationToken);
        lock (_consumerChannels) _consumerChannels.Add(channel);
        _logger.LogInformation("Subscribing to queue {Queue} (exchange {Exchange}).", queue, exchange);
    }

    private async Task MoveToErrorQueueAsync(IChannel channel, BasicDeliverEventArgs delivery, string errorQueue,
        Exception exception)
    {
        try
        {
            var properties = new BasicProperties
            {
                Persistent = true,
                ContentType = delivery.BasicProperties.ContentType,
                Type = delivery.BasicProperties.Type,
                Headers = new Dictionary<string, object?>
                {
                    ["x-exception"] = Encoding.UTF8.GetBytes(exception.GetType().FullName + ": " + exception.Message)
                }
            };
            await channel.BasicPublishAsync(string.Empty, errorQueue, mandatory: false, properties, delivery.Body);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        }
        catch (Exception ex)
        {
            // Sem fila de erro disponível: devolve a mensagem para não perdê-la.
            _logger.LogError(ex, "Could not move the message to {ErrorQueue}; requeueing it.", errorQueue);
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true);
        }
    }

    private async Task<IChannel> GetPublishChannelAsync(CancellationToken cancellationToken)
    {
        if (_publishChannel is { IsOpen: true })
            return _publishChannel;

        var connection = await GetConnectionAsync(cancellationToken);
        _publishChannel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            cancellationToken);
        return _publishChannel;
    }

    private async Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken)
    {
        if (_connection is not null)
            return _connection;

        await _connectionLock.WaitAsync(cancellationToken);
        try
        {
            _connection ??= await _factory.CreateConnectionAsync(cancellationToken);
            return _connection;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    private static string ExchangeName(Type messageType)
        => $"[{messageType.BaseType!.Name}] {messageType.Name}";

    public async ValueTask DisposeAsync()
    {
        List<IChannel> channels;
        lock (_consumerChannels) channels = [.. _consumerChannels];
        foreach (var channel in channels)
            await channel.DisposeAsync();
        if (_publishChannel is not null)
            await _publishChannel.DisposeAsync();
        if (_connection is not null)
            await _connection.DisposeAsync();
        _connectionLock.Dispose();
        _publishLock.Dispose();
    }
}
