using Amazon.Runtime;
using Amazon.S3;
using Estudaki.Commons.Core.CQRS.Extensions;
using Estudaki.Commons.Core.Data.Context;
using Estudaki.Commons.Core.Storage;
using Estudaki.Infrastructure.Crosscutting.Storage;
using Estudaki.Modules.Ai.Infrastructure;
using Estudaki.Modules.Analytics.Infrastructure.Extensions;
using Estudaki.Modules.Comunications.Infrastructure.Extensions;
using Estudaki.Modules.Identity.Infrastructure;
using Estudaki.Infrastructure.Messaging;
using Estudaki.Infrastructure.Observability;
using Estudaki.Modules.Questions.Infrastructure.Extensions;
using Estudaki.Modules.Questions.WorkerService;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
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
        builder.Services.AddInfrastructure(builder.Configuration);
        return builder;
    }

    public static WebApplication UseCrosscutting(this WebApplication app)
    {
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

        // Storage S3
        services.Configure<StorageSettings>(configuration.GetSection(StorageSettings.SectionName));
        services.AddSingleton(sp =>
            sp.GetRequiredService<IOptions<StorageSettings>>().Value);

        services.AddSingleton<IAmazonS3>(sp =>
        {
            var storageSettings = configuration.GetSection("AwsS3").Get<StorageSettings>();
            if (storageSettings == null)
                throw new InvalidOperationException("AWS S3 configuration not found in appsettings.json");

            var credentials = new BasicAWSCredentials(storageSettings.AccessKey, storageSettings.SecretKey);
            // Resilience (principle III): explicit timeout and the AWS SDK's standard retry
            // mode (exponential backoff with jitter on throttling, 5xx and network errors).
            var config = new AmazonS3Config
            {
                ServiceURL = storageSettings.Region,
                ForcePathStyle = true,
                UseHttp = false,
                Timeout = TimeSpan.FromMinutes(10),
                RetryMode = RequestRetryMode.Standard,
                MaxErrorRetry = 3
            };

            return new AmazonS3Client(credentials, config);
        });
        services.AddScoped<IStorageService, S3StorageService>();
        services.AddScoped<IJsonArtifactStorage, JsonArtifactStorage>();

        // Modules
        services.AddQuestionsModule(configuration);
        services.AddAnalyticsModule(configuration);
        services.AddComunicationsInfrastructure();
        services.AddAiModule(configuration);
        services.AddIdentityModule(configuration);
        services.AddQuestionsPublication();
    }
}
