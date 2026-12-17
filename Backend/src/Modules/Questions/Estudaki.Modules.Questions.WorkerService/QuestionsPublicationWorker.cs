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

public class QuestionsPublicationWorker(
    IMessageBus bus,
    IServiceScopeFactory scopeFactory,
    ILogger<QuestionsPublicationWorker> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await bus.SubscribeAsync<QuestionSubmittedToIndexNow>(
            nameof(QuestionsPublicationWorker), PublishQuestionAsync, cancellationToken);
        await bus.SubscribeAsync<QuestionPublicationRequested>(
            nameof(QuestionsPublicationWorker), SubmitQuestionAsync, cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task SubmitQuestionAsync(QuestionPublicationRequested publication, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var adapter = scope.ServiceProvider.GetRequiredService<IndexNowAdapter>();
        HttpStatusCode status;
        try
        {
            status = await adapter.SubmitAsync(publication.QuestionId, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Falha ao enviar questão {QuestionId} do edital {PublicNoticeId} ao IndexNow.",
                publication.QuestionId, publication.PublicNoticeId);
            return;
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Tempo esgotado ao enviar questão {QuestionId} ao IndexNow.", publication.QuestionId);
            return;
        }
        catch (InvalidOperationException ex)
        {
            logger.LogError(ex, "Falha na configuração do IndexNow para questão {QuestionId}.", publication.QuestionId);
            return;
        }

        if (status != HttpStatusCode.OK)
        {
            logger.LogWarning("IndexNow não confirmou questão {QuestionId}. Status HTTP: {StatusCode}",
                publication.QuestionId, status);
            return;
        }

        await bus.PublishAsync(new QuestionSubmittedToIndexNow { QuestionId = publication.QuestionId });
    }

    private async Task PublishQuestionAsync(QuestionSubmittedToIndexNow publication, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();
        await dispatcher.DispatchAsync(new PublishQuestionCommand(publication.QuestionId), cancellationToken);
    }
}
