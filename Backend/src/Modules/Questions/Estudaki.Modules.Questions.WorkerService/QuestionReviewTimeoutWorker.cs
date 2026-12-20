using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.Commands.Reviews.ExpirePendingQuestionReviews;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Estudaki.Modules.Questions.WorkerService;

/// <summary>
/// Every minute fails the reviews pending for longer than the deadline (research R8). Errors are
/// logged and the next tick tries again; the worker never stops the API.
/// </summary>
public sealed class QuestionReviewTimeoutWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<QuestionReviewTimeoutWorker> logger,
    TimeSpan? interval = null) : BackgroundService
{
    private readonly TimeSpan _interval = interval ?? TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
                await ExpireAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    internal async Task ExpireAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var dispatcher = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();
            await dispatcher.DispatchAsync<ExpirePendingQuestionReviewsCommand, int>(
                new ExpirePendingQuestionReviewsCommand(), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Could not expire the pending question reviews; trying again on the next tick.");
        }
    }
}
