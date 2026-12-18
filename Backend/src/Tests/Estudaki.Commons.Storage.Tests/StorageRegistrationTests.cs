using Estudaki.Commons.Storage.Files;
using Estudaki.Commons.Storage.Internal;
using Estudaki.Commons.Storage.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Estudaki.Commons.Storage.Tests;

public class StorageRegistrationTests
{
    private static IConfiguration Configuration(bool complete = true) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AwsS3:BucketName"] = complete ? "bucket" : null,
            ["AwsS3:Region"] = "https://s3.example.com",
            ["AwsS3:AccessKey"] = "key",
            ["AwsS3:SecretKey"] = "secret",
            ["AwsS3:BaseUrl"] = "https://cdn.example/bucket"
        })
        .Build();

    [Fact]
    public void ResolvesBothStoragesFromConfiguration()
    {
        using var provider = new ServiceCollection()
            .AddLogging()
            .AddStorageService(Configuration())
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        Assert.Equal("https://cdn.example/bucket/a.png", provider.GetRequiredService<IFileStorage>().GetPublicUrl("a.png"));
        Assert.NotNull(provider.GetRequiredService<IJsonStorage>());
    }

    [Fact]
    public void RegisteringFromSeveralModulesRegistersOnce()
    {
        var services = new ServiceCollection()
            .AddStorageService(Configuration())
            .AddStorageService(Configuration());

        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IObjectStore));
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IFileStorage));
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IJsonStorage));
    }

    [Fact]
    public void IncompleteConfigurationFailsWithAClearMessage()
    {
        using var provider = new ServiceCollection()
            .AddLogging()
            .AddStorageService(Configuration(complete: false))
            .BuildServiceProvider();

        var error = Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<IFileStorage>());
        Assert.Contains("AwsS3", error.Message);
    }
}
