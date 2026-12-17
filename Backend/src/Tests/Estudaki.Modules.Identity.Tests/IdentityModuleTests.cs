using Estudaki.Modules.Identity.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Estudaki.Modules.Identity.Tests;

/// <summary>
/// Issue #19 (A2): 3 wrong passwords lock the account for 30 minutes.
/// </summary>
public class IdentityModuleTests
{
    [Fact]
    public void Lockout_after_three_failures_for_thirty_minutes()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:PostgresConnection"] = "Host=localhost;Database=unused"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIdentityModule(configuration);

        using var provider = services.BuildServiceProvider();
        var lockout = provider.GetRequiredService<IOptions<IdentityOptions>>().Value.Lockout;

        Assert.True(lockout.AllowedForNewUsers);
        Assert.Equal(3, lockout.MaxFailedAccessAttempts);
        Assert.Equal(TimeSpan.FromMinutes(30), lockout.DefaultLockoutTimeSpan);
    }
}
