using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Infrastructure.Messaging.MessageBus;
using Estudaki.Modules.Questions.Application.Commands.Reviews.CompleteQuestionReview;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Estudaki.Modules.Questions.WorkerService;

/// <summary>
/// Consumes <see cref="AiConsultationCompleted"/> and applies it to the question review, one DI scope
/// per message. If RabbitMQ is down the API starts anyway and the subscription is retried every 30 seconds.
/// </summary>
public sealed class QuestionReviewCompletionWorker(
    IMessageBus bus,
    IServiceScopeFactory scopeFactory,
    ILogger<QuestionReviewCompletionWorker> logger,
    TimeSpan? subscribeRetryDelay = null) : BackgroundService
{
    private readonly TimeSpan _subscribeRetryDelay = subscribeRetryDelay ?? TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await bus.SubscribeAsync<AiConsultationCompleted>(
                    nameof(QuestionReviewCompletionWorker), HandleAsync, stoppingToken);
                return;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Could not subscribe to the AI completion queue; retrying in {Delay}.",
                    _subscribeRetryDelay);
                await Task.Delay(_subscribeRetryDelay, stoppingToken);
            }
        }
    }

    internal async Task HandleAsync(AiConsultationCompleted completed, CancellationToken cancellationToken)
    {
        if (completed.Type != AiConsultationType.QuestionReview)
            return;

        using var scope = scopeFactory.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();
        await dispatcher.DispatchAsync(CompleteQuestionReviewCommand.From(completed), cancellationToken);
    }
}
