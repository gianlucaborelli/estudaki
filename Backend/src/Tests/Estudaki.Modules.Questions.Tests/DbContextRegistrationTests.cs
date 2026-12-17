using Estudaki.Modules.Analytics.Infrastructure.Data;
using Estudaki.Modules.Analytics.Infrastructure.Extensions;
using Estudaki.Modules.Questions.Infrastructure.Data;
using Estudaki.Modules.Questions.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>
/// Constituição: DbContexts são registrados com AddDbContext (scoped), nunca com
/// AddDbContextFactory, e precisam ser resolvíveis pela injeção de dependência.
/// </summary>
public class DbContextRegistrationTests
{
    private static ServiceProvider BuildProvider()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:PostgresConnection"] = "Host=localhost;Database=estudaki_test"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddQuestionsModule(configuration);
        services.AddAnalyticsModule(configuration);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void ModuleContextsAreResolvedPerScope()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<QuestionsDbContext>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<AnalyticsDbContext>());
    }

    [Fact]
    public void NoDbContextFactoryIsRegistered()
    {
        using var provider = BuildProvider();

        Assert.Null(provider.GetService<IDbContextFactory<QuestionsDbContext>>());
        Assert.Null(provider.GetService<IDbContextFactory<AnalyticsDbContext>>());
    }
}
