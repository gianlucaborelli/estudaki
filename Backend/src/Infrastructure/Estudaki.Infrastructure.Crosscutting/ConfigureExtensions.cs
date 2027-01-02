using Estudaki.Commons.Core.CQRS.Extensions;
using Estudaki.Commons.Core.Data.Context;
using Estudaki.Modules.Ai.Infrastructure;
using Estudaki.Modules.Ai.WorkerService;
using Estudaki.Modules.Analytics.Infrastructure.Extensions;
using Estudaki.Modules.Comunications.Infrastructure.Extensions;
using Estudaki.Modules.Identity.Infrastructure;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Estudaki.Infrastructure.Messaging;
using Estudaki.Infrastructure.Observability;
using Estudaki.Modules.Questions.Infrastructure.Extensions;
using Estudaki.Modules.Questions.WorkerService;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Driver;

namespace Estudaki.Infrastructure.Crosscutting;

public static class ConfigureExtensions
{
    /// <summary>
    /// Ponto único de composição do backend: observabilidade, infraestrutura e módulos.
    /// A aplicação Web referencia apenas este projeto.
    /// </summary>
    public static WebApplicationBuilder AddCrosscutting(this WebApplicationBuilder builder)
    {
        builder.AddObservability();
        builder.Services.AddApiErrors();
        builder.Services.AddInfrastructure(builder.Configuration);
        return builder;
    }

    public static WebApplication UseCrosscutting(this WebApplication app)
    {
        app.UseApiErrors();
        app.UseObservability();
        return app;
    }

    public static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IMongoClient>(sp =>
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");

            var settings = MongoClientSettings.FromConnectionString(connectionString);
            settings.RetryReads = true;
            settings.RetryWrites = true;

            return new MongoClient(settings);
        });


        // MongoDB conventions
        var conventionPack = new ConventionPack
        {
            new IgnoreIfNullConvention(true)
        };

        ConventionRegistry.Register(
            "IgnoreIfNull",
            conventionPack,
            _ => true
        );

        services.AddScoped<IMongoContext, MongoContext>();
        services.AddCQRS();

        services.AddMessageBus(configuration);

        // Modules
        services.AddQuestionsModule(configuration);
        services.AddAnalyticsModule(configuration);
        services.AddComunicationsInfrastructure();
        services.AddAiModule(configuration);
        services.AddIdentityModule(configuration);
        services.AddQuestionsPublication();
        services.AddQuestionReviews();
        services.AddAiConsultations();
    }
}
