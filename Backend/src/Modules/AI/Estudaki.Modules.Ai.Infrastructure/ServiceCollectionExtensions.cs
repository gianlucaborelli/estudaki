using System.ClientModel;
using System.ClientModel.Primitives;
using Estudaki.Commons.Core.AI;
using Estudaki.Commons.Core.CQRS.Extensions;
using Estudaki.Commons.Storage;
using Estudaki.Modules.Ai.Adapter.Configuration;
using Estudaki.Modules.Ai.Adapter.Services;
using Estudaki.Modules.Ai.Application.Consultations;
using Estudaki.Modules.Ai.Application.Errors;
using Estudaki.Modules.Ai.Application.Interfaces;
using Estudaki.Modules.Ai.Application.Prompts;
using Estudaki.Modules.Ai.Infrastructure.Data;
using Estudaki.Modules.Ai.Infrastructure.Data.Mappings;
using Estudaki.Modules.Ai.Infrastructure.Repository;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenAI;

namespace Estudaki.Modules.Ai.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAiModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        AiMongoMappings.RegisterMappings();
        services.AddScoped<IAiRepository, AIRepository>();
        services.AddScoped<IAIPromptComplementOrderRepository, AIPromptComplementOrderRepository>();
        services.AddScoped<AIPromptAssembler>();
        services.AddScoped<IAIService, OpenAIChatService>();

        services.Configure<AISettings>(configuration.GetSection(AISettings.SectionName));
        services.AddSingleton<IChatClient>(sp =>
        {
            var aiSettings = configuration.GetSection(AISettings.SectionName).Get<AISettings>()
                ?? throw new InvalidOperationException("AI configuration not found in appsettings.json");

            // Resilience (principle III): explicit timeout and the SDK's own retry policy
            // (exponential backoff on 408, 429, 5xx and network errors), instead of Polly.
            var options = new OpenAIClientOptions
            {
                NetworkTimeout = TimeSpan.FromSeconds(aiSettings.TimeoutInSeconds),
                RetryPolicy = new ClientRetryPolicy(aiSettings.MaxRetries)
            };
            if (!string.IsNullOrWhiteSpace(aiSettings.BaseUrl))
                options.Endpoint = new Uri(aiSettings.BaseUrl);

            var openAIClient = new OpenAIClient(new ApiKeyCredential(aiSettings.ApiKey), options);

            return openAIClient.GetChatClient(aiSettings.Model).AsIChatClient();
        });

        // Consultations (#15): Postgres (schema Ai) for usage, bucket for the full record.
        var postgresConnectionString = configuration.GetConnectionString("PostgresConnection")
            ?? throw new InvalidOperationException("Connection string 'PostgresConnection' not found.");
        services.AddDbContext<AiDbContext>(options => options.UseNpgsql(
            postgresConnectionString,
            npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", AiDbContext.Schema)));
        services.AddScoped<IAiConsultationRepository, AiConsultationRepository>();
        services.AddStorageService(configuration);
        services.AddOptions<AiConsultationOptions>()
            .Bind(configuration.GetSection(AiConsultationOptions.SectionName))
            .Validate(options => options.MaxConcurrency is > 0 and <= ushort.MaxValue,
                $"{AiConsultationOptions.SectionName}:MaxConcurrency must be a positive number.");

        services.AddSingleton(AiErrorCatalog.Instance);
        services.AddValidatorsFromAssembly(typeof(RunAiConsultationCommandValidator).Assembly);
        services.AddCQRSHandlers(typeof(RunAiConsultationCommandHandler).Assembly);

        return services;
    }
}
