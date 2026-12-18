using System.Net;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Infrastructure.Messaging.MessageBus;
using Estudaki.Modules.Questions.Adapter.IndexNow;
using Estudaki.Modules.Questions.Application.Commands;
using Estudaki.Modules.Questions.Domain.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Estudaki.Modules.Questions.WorkerService;

/// <summary>
/// Consome os pedidos de aviso ao IndexNow. Roda em segundo plano: se o RabbitMQ estiver fora do ar,
/// a API sobe normalmente e a assinatura é tentada de novo a cada 30 segundos.
/// </summary>
public class QuestionsPublicationWorker(
    IMessageBus bus,
    IServiceScopeFactory scopeFactory,
    ILogger<QuestionsPublicationWorker> logger,
    IReadOnlyList<TimeSpan>? retryDelays = null,
    TimeSpan? subscribeRetryDelay = null) : BackgroundService
{
    private readonly TimeSpan _subscribeRetryDelay = subscribeRetryDelay ?? TimeSpan.FromSeconds(30);

    /// <summary>Esperas entre tentativas em falhas transitórias (rede, 429, 5xx).</summary>
    private readonly IReadOnlyList<TimeSpan> _retryDelays = retryDelays ?? [TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(1)];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await bus.SubscribeAsync<QuestionsIndexNowRequested>(
                    nameof(QuestionsPublicationWorker), SubmitAsync, stoppingToken);
                return;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Could not subscribe to the IndexNow queue; retrying in {Delay}.",
                    _subscribeRetryDelay);
                await Task.Delay(_subscribeRetryDelay, stoppingToken);
            }
        }
    }

    private async Task SubmitAsync(QuestionsIndexNowRequested request, CancellationToken cancellationToken)
    {
        if (request.QuestionIds.Count == 0)
            return;

        using var scope = scopeFactory.CreateScope();
        var adapter = scope.ServiceProvider.GetRequiredService<IndexNowAdapter>();
        HttpStatusCode? status = null;

        for (var attempt = 0; ; attempt++)
        {
            var transient = false;
            try
            {
                status = await adapter.SubmitAsync(request.QuestionIds, cancellationToken);
                transient = status == HttpStatusCode.TooManyRequests || (int)status >= 500;
            }
            catch (HttpRequestException ex)
            {
                logger.LogWarning(ex, "Network failure while notifying IndexNow ({Count} questions).", request.QuestionIds.Count);
                status = null;
                transient = true;
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Timed out while notifying IndexNow ({Count} questions).", request.QuestionIds.Count);
                status = null;
                transient = true;
            }
            catch (InvalidOperationException ex)
            {
                logger.LogError(ex, "IndexNow is not configured; {Count} questions are marked as failed.",
                    request.QuestionIds.Count);
                status = null;
            }

            if (!transient || attempt >= _retryDelays.Count)
                break;
            await Task.Delay(_retryDelays[attempt], cancellationToken);
        }

        var submitted = status is HttpStatusCode.OK or HttpStatusCode.Accepted;
        if (!submitted)
            logger.LogWarning("IndexNow rejected the batch of {Count} questions. HTTP status: {StatusCode}",
                request.QuestionIds.Count, status);

        var dispatcher = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();
        await dispatcher.DispatchAsync(
            new RegisterIndexNowResultCommand(request.QuestionIds, submitted, (int?)status), cancellationToken);
    }
}
