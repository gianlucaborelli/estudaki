using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Infrastructure.Messaging.MessageBus;
using Estudaki.Modules.Ai.Application.Consultations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Estudaki.Modules.Ai.WorkerService;

/// <summary>
/// Consumes <see cref="AiConsultationRequested"/> and runs each consultation in its own DI scope.
/// Up to <c>Ai:Consultations:MaxConcurrency</c> consultations run at the same time (broker
/// prefetch plus a semaphore). If RabbitMQ is down the API starts anyway and the subscription is
/// retried every 30 seconds.
/// </summary>
public sealed class AiConsultationWorker(
    IMessageBus bus,
    IServiceScopeFactory scopeFactory,
    IOptions<AiConsultationOptions> options,
    ILogger<AiConsultationWorker> logger,
    TimeSpan? subscribeRetryDelay = null) : BackgroundService
{
    private readonly TimeSpan _subscribeRetryDelay = subscribeRetryDelay ?? TimeSpan.FromSeconds(30);
    private readonly int _maxConcurrency = Math.Clamp(options.Value.MaxConcurrency, 1, ushort.MaxValue);
    private SemaphoreSlim? _throttler;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _throttler ??= new SemaphoreSlim(_maxConcurrency, _maxConcurrency);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await bus.SubscribeAsync<AiConsultationRequested>(
                    nameof(AiConsultationWorker), HandleAsync, stoppingToken, (ushort)_maxConcurrency);
                logger.LogInformation("AI consultation worker subscribed with up to {MaxConcurrency} concurrent consultations.",
                    _maxConcurrency);
                return;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Could not subscribe to the AI consultation queue; retrying in {Delay}.",
                    _subscribeRetryDelay);
                await Task.Delay(_subscribeRetryDelay, stoppingToken);
            }
        }
    }

    internal async Task HandleAsync(AiConsultationRequested request, CancellationToken cancellationToken)
    {
        _throttler ??= new SemaphoreSlim(_maxConcurrency, _maxConcurrency);
        await _throttler.WaitAsync(cancellationToken);
        try
        {
            using var scope = scopeFactory.CreateScope();
            var dispatcher = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();
            await dispatcher.DispatchAsync(RunAiConsultationCommand.From(request), cancellationToken);
        }
        finally
        {
            _throttler.Release();
        }
    }

    public override void Dispose()
    {
        _throttler?.Dispose();
        base.Dispose();
    }
}
