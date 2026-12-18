using System.Runtime.CompilerServices;
using System.Xml.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Estudaki.Infrastructure.Crosscutting.Tests;

public class CompositionTests
{
    private static WebApplicationBuilder CreateBuilder()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "mongodb://127.0.0.1:27017/estudaki-tests",
            ["ConnectionStrings:MessagingConnection"] = "amqp://guest:guest@127.0.0.1:5999/",
            ["ConnectionStrings:PostgresConnection"] = "Host=127.0.0.1;Database=tests;Username=tests;Password=tests",
        });
        builder.Host.UseDefaultServiceProvider(options =>
        {
            options.ValidateOnBuild = true;
            options.ValidateScopes = true;
        });
        return builder;
    }

    [Fact]
    public void AllRegisteredServicesCanBeConstructed()
    {
        var builder = CreateBuilder();
        builder.AddCrosscutting();

        using var app = builder.Build();

        Assert.NotNull(app.Services.GetService<IHostedService>());
    }

    [Fact]
    public void WebApplicationReferencesOnlyTheCrosscuttingProject()
    {
        var csproj = Path.Combine(SourceRoot(), "Web", "Estudaki.Api", "Estudaki.Api.csproj");

        var references = XDocument.Load(csproj).Descendants("ProjectReference")
            .Select(reference => Path.GetFileName(reference.Attribute("Include")!.Value.Replace('\\', '/')))
            .ToList();

        Assert.Equal(["Estudaki.Infrastructure.Crosscutting.csproj"], references);
    }

    /// <summary>Backend/src, derived from this source file's path at compile time.</summary>
    private static string SourceRoot([CallerFilePath] string thisFile = "")
        => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "..", ".."));
}
