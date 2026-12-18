using Amazon.Runtime;
using Amazon.S3;
using Estudaki.Commons.Storage.Files;
using Estudaki.Commons.Storage.Internal;
using Estudaki.Commons.Storage.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Estudaki.Commons.Storage;

public static class StorageServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IFileStorage"/> and <see cref="IJsonStorage"/> over the bucket configured
    /// in the <c>AwsS3</c> section. Safe to call from every module that needs storage: only the
    /// first call registers.
    /// </summary>
    public static IServiceCollection AddStorageService(this IServiceCollection services, IConfiguration configuration)
    {
        if (services.Any(descriptor => descriptor.ServiceType == typeof(IObjectStore)))
            return services;

        services.AddOptions<StorageOptions>().Bind(configuration.GetSection(StorageOptions.SectionName));

        services.TryAddSingleton<IObjectStore>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<StorageOptions>>();
            return new S3ObjectStore(CreateClient(options.Value), options);
        });
        services.TryAddSingleton<IFileStorage, FileStorage>();
        services.TryAddSingleton<IJsonStorage, JsonStorage>();

        return services;
    }

    private static AmazonS3Client CreateClient(StorageOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.BucketName) || string.IsNullOrWhiteSpace(options.Region))
            throw new InvalidOperationException(
                $"Storage configuration section '{StorageOptions.SectionName}' is missing or incomplete (BucketName and Region are required).");

        var credentials = new BasicAWSCredentials(options.AccessKey, options.SecretKey);
        // Resilience (principle III): explicit timeout and the AWS SDK's standard retry mode
        // (exponential backoff with jitter on throttling, 5xx and network errors).
        var config = new AmazonS3Config
        {
            ServiceURL = options.Region,
            ForcePathStyle = true,
            UseHttp = false,
            Timeout = TimeSpan.FromMinutes(10),
            RetryMode = RequestRetryMode.Standard,
            MaxErrorRetry = 3
        };

        return new AmazonS3Client(credentials, config);
    }
}
