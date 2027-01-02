using Estudaki.Commons.Core.Errors;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Microsoft.Extensions.DependencyInjection;

namespace Estudaki.Infrastructure.Crosscutting.Tests;

/// <summary>The catalogs of every module, as registered by the application.</summary>
internal static class ApiErrorCatalogs
{
    private static readonly Lazy<(IReadOnlyList<ErrorCatalog> Catalogs, ApiErrorRegistry Registry)> Registered = new(() =>
    {
        using var app = CompositionTests.CreateApplication();
        return (app.Services.GetServices<ErrorCatalog>().ToList(), app.Services.GetRequiredService<ApiErrorRegistry>());
    });

    public static IReadOnlyList<ErrorCatalog> All => Registered.Value.Catalogs;

    public static ApiErrorRegistry Registry => Registered.Value.Registry;
}
