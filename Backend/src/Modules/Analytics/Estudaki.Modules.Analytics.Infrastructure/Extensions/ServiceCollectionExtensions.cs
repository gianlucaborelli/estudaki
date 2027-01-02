using Estudaki.Commons.Core.CQRS.Extensions;
using Estudaki.Modules.Analytics.Application.Commands;
using Estudaki.Modules.Analytics.Application.Errors;
using Estudaki.Modules.Analytics.Application.Queries;
using Estudaki.Modules.Analytics.Infrastructure.Data;
using Estudaki.Modules.Analytics.Infrastructure.Data.Repositories;
using Estudaki.Modules.Analytics.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Estudaki.Modules.Analytics.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAnalyticsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("PostgresConnection")
            ?? throw new InvalidOperationException("Connection string 'PostgresConnection' not found.");

        services.AddDbContext<AnalyticsDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();
        services.AddSingleton(AnalyticsErrorCatalog.Instance);
        services.AddCQRSHandlers(typeof(CreateOrRetrieveVisitorSessionCommandHandler).Assembly);
        services.AddCQRSHandlers(typeof(GetAnalyticsVisitsQueryHandler).Assembly);
        return services;
    }
}
