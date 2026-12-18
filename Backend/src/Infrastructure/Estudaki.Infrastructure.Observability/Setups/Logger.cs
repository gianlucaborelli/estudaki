using Estudaki.Infrastructure.Observability.Configs;
using Grafana.OpenTelemetry;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;

namespace Estudaki.Infrastructure.Observability.Setups;

internal static class Logger
{
    internal static IHostApplicationBuilder LoggerInit(this WebApplicationBuilder builder)
    {
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole();
        builder.Logging.AddDebug();

        builder.Logging.AddOpenTelemetry(options =>
        {
            options.IncludeFormattedMessage = true;
            options.IncludeScopes = true;
            options.ParseStateValues = true;

            options.SetResourceBuilder(ResourceBuilder.CreateDefault()
                .AddService(
                    serviceName: OpenTelemetryExtensions.ServiceName,
                    serviceVersion: OpenTelemetryExtensions.ServiceVersion)
                .AddAttributes(new Dictionary<string, object>
                {
                    ["deployment.environment"] = builder.Environment.EnvironmentName,
                    ["host.name"] = Environment.MachineName
                }));

            // HttpContextAccessor reads the current request from an AsyncLocal, so a dedicated
            // instance works without building a second service provider.
            options.AddProcessor(new LogEnricher(new Microsoft.AspNetCore.Http.HttpContextAccessor()));

            options.UseGrafana().AddOtlpExporter();
        });

        return builder;
    }
}
