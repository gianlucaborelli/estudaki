using Estudaki.Modules.Ai.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace Estudaki.Modules.Ai.WorkerService;

public static class AiConsultationsExtensions
{
    /// <summary>Registers the AI consultation worker and the publisher of its completion events.</summary>
    public static IServiceCollection AddAiConsultations(this IServiceCollection services)
    {
        services.AddScoped<IAiConsultationEventPublisher, AiConsultationEventPublisher>();
        services.AddHostedService<AiConsultationWorker>();
        return services;
    }
}
