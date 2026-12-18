using Estudaki.Modules.Questions.Adapter.IndexNow;
using Estudaki.Modules.Questions.Application.Commands;
using Microsoft.Extensions.DependencyInjection;

namespace Estudaki.Modules.Questions.WorkerService;

public static class QuestionsPublicationExtensions
{
    /// <summary>Registra o envio de questões ao IndexNow: publicador de eventos, adapter HTTP e worker.</summary>
    public static IServiceCollection AddQuestionsPublication(this IServiceCollection services)
    {
        services.AddScoped<IPublicationEventPublisher, PublicationEventPublisher>();
        services.AddHttpClient<IndexNowAdapter>(client => client.Timeout = TimeSpan.FromSeconds(30));
        services.AddHostedService<QuestionsPublicationWorker>();
        return services;
    }
}
