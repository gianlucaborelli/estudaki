using System.Reflection;
using EasyNetQ;
using Microsoft.Extensions.DependencyInjection;
using Estudaki.Commons.Core.Models;
using Microsoft.Extensions.Logging;
using Polly;
using RabbitMQ.Client.Exceptions;

namespace Estudaki.Infrastructure.Messaging.MessageBus;

public class MessageBus : IMessageBus, IDisposable
{
    private IBus _bus;
    private ServiceProvider _serviceProvider;
    private readonly string _connectionString;

    private readonly ILogger<MessageBus> _logger;

    public MessageBus(string connectionString, ILogger<MessageBus> logger)
    {
        _logger = logger;
        try
        {
            _connectionString = connectionString;          
            TryConnect();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while trying to create MessageBus");
            throw;
        }
    }

    public bool IsConnected => CheckConnection();
    public IAdvancedBus AdvancedBus => _bus?.Advanced!;

    public async Task PublishAsync<T>(T message) where T : Event
    {
        TryConnect();

        // Recovery type of message and message name
        var messageType = typeof(T);
        var messageTypeName = messageType.BaseType!.Name;
        var messageName = messageType.Name;

        // Declare exchange
        var exchangeName = $"[{messageTypeName}] {messageName}";
        var exchange = await _bus.Advanced.ExchangeDeclareAsync(exchangeName, ExchangeType.Fanout);

        // Send message passing the exchange
        var messageTosent = new EasyNetQ.Message<T>(message);
        var serializationStrategy = _serviceProvider.GetRequiredService<IMessageSerializationStrategy>();
        var serializedMessage = serializationStrategy.SerializeMessage(messageTosent);
        await _bus.Advanced.PublishAsync(exchange, string.Empty, false, serializedMessage.Properties, serializedMessage.Body);
    }

    public async Task SubscribeAsync<T>(string handlerName, Func<T, CancellationToken, Task> onMessage,
        CancellationToken cancellationToken, ushort refetchCount = 1) where T : Event
    {
        TryConnect();

        // Recovery type of message, message name and service name
        var messageType = typeof(T);
        var messageTypeName = messageType.BaseType!.Name;
        var messageName = messageType.Name;
        var serviceName = Assembly.GetEntryAssembly()?.GetName().Name;

        // Declare queue
        var queueName = $"[{messageTypeName}] {messageName} through the {serviceName}";
        var queue = await _bus.Advanced.QueueDeclareAsync(queueName, true, false, false);

        // Declare exchange
        var exchangeName = $"[{messageTypeName}] {messageName}";
        var exchange = await _bus.Advanced.ExchangeDeclareAsync(exchangeName, ExchangeType.Fanout);

        // Bind exchange with queue
        await _bus.Advanced.BindAsync(exchange, queue, string.Empty);

        _logger.LogInformation("Subscribed to {queueName} and the exchange {exchangeName}", queueName, exchangeName);

        // Consume message
        var consumer = _bus.Advanced.ConsumeAsync<T>(queue, async (message, info, token) =>
        {
            // Call the passed handler
            await onMessage(message.Body, token).ConfigureAwait(false);
            // Dont need to ack the message, the easynetq bus will do it for us
        }, config =>
        {
            config.WithPrefetchCount(refetchCount);
        });
    }

    public async Task SubscribeOnErrorQueueAsync<T>(Func<T, CancellationToken, Task> onMessage,
        CancellationToken cancellationToken, ushort refetchCount = 1) where T : EasyNetQ.SystemMessages.Error
    {
        TryConnect();

        // Declare queue
        var queueName = _serviceProvider.GetRequiredService<IConventions>()
            .ErrorQueueNamingConvention(new MessageReceivedInfo(string.Empty, 0, false, string.Empty, string.Empty, string.Empty));
        var queue = await _bus.Advanced.QueueDeclareAsync(queueName, true, false, false);

        _logger.LogInformation("Subscribed to {queueName}", queueName);

        // Consume message
        var consumer = _bus.Advanced.ConsumeAsync<T>(queue, async (message, info, token) =>
        {
            if (message.MessageType == typeof(EasyNetQ.SystemMessages.Error))
            {
                // Call the passed handler
                await onMessage(message.Body, cancellationToken).ConfigureAwait(false);
            }
        }, config =>
        {
            config.WithPrefetchCount(refetchCount);
        });
    }    
    
    // ############
    // # Privates #
    // ############
    private void TryConnect()
    {
        try
        {
            if (IsConnected) return;

            var policy = Policy
                .Handle<EasyNetQException>()
                .Or<BrokerUnreachableException>()
                .Or<Exception>()
                .WaitAndRetryForever(sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(10),
                    onRetry: (exception, retryAttempt, timeSpan) =>
                    {
                        _logger.LogWarning(
                            "Message bus connection attempt error. Waiting {TimeSpan} before next retry. Retry attempt {RetryCount}.",
                            timeSpan, retryAttempt);
                    });

            policy.Execute(() =>
            {
                // Create bus
                var services = new ServiceCollection();
                services.AddEasyNetQ(_connectionString).UseNewtonsoftJson();
                _serviceProvider = services.BuildServiceProvider();
                _bus = _serviceProvider.GetRequiredService<IBus>();

                // Define events
                _bus.Advanced.Disconnected += OnDisconnect;
                _bus.Advanced.Connected += OnConnect;
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not connect to the message bus");
            throw;

        }
    }

    private bool CheckConnection()
    {
        try
        {
            if (_bus == null) return false;

            _bus.Advanced.QueueDeclareAsync(nameof(CheckConnection), false, false, true);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void OnConnect(object s, EventArgs e)
    {
        _logger.LogInformation("[MessageBus] Connected");
    }

    private void OnDisconnect(object s, EventArgs e)
    {
        _logger.LogWarning("[MessageBus] Disconnected");

        var policy = Policy.Handle<EasyNetQException>()
            .Or<BrokerUnreachableException>()
            .Or<Exception>()
            .RetryForever();

        policy.Execute(TryConnect);
    }

    public void Dispose()
    {
        _serviceProvider?.Dispose();
    }
}
