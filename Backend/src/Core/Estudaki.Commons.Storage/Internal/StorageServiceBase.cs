using Estudaki.Commons.Core.Models;
using Microsoft.Extensions.Logging;

namespace Estudaki.Commons.Storage.Internal;

/// <summary>
/// Stream operations shared by the file and JSON storages. Failures from the bucket are logged
/// with the affected key and returned as a failed <see cref="ServiceResponse"/>; cancellation
/// is not swallowed.
/// </summary>
internal abstract class StorageServiceBase
{
    protected StorageServiceBase(IObjectStore store, StorageOptions options, ILogger logger)
    {
        Store = store;
        Options = options;
        Logger = logger;
    }

    protected IObjectStore Store { get; }
    protected StorageOptions Options { get; }
    protected ILogger Logger { get; }

    protected async Task<ServiceResponse<string>> UploadCoreAsync(string key, Stream content, string contentType, CancellationToken cancellationToken)
    {
        try
        {
            await Store.PutAsync(key, content, contentType, cancellationToken);
            Logger.LogDebug("Storage object {Key} uploaded", key);
            return ServiceResponse<string>.Ok(key);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger.LogError(ex, "Failed to upload storage object {Key}", key);
            return ServiceResponse<string>.Fail($"Failed to upload '{key}'.");
        }
    }

    /// <summary>Appends the object to <paramref name="destination"/> without rewinding it.</summary>
    protected async Task<ServiceResponse> AppendCoreAsync(string key, Stream destination, CancellationToken cancellationToken)
    {
        try
        {
            await using var source = await Store.OpenReadAsync(key, cancellationToken);
            if (source is null)
            {
                Logger.LogWarning("Storage object {Key} not found", key);
                return ServiceResponse.Fail($"Object '{key}' not found.");
            }

            await source.CopyToAsync(destination, cancellationToken);
            return ServiceResponse.Ok();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger.LogError(ex, "Failed to download storage object {Key}", key);
            return ServiceResponse.Fail($"Failed to download '{key}'.");
        }
    }

    /// <summary>Writes the object to <paramref name="destination"/> and rewinds it when it can seek.</summary>
    protected async Task<ServiceResponse> DownloadCoreAsync(string key, Stream destination, CancellationToken cancellationToken)
    {
        var start = destination.CanSeek ? destination.Position : 0;
        var result = await AppendCoreAsync(key, destination, cancellationToken);
        if (result.Success && destination.CanSeek)
            destination.Position = start;
        return result;
    }

    protected async Task<ServiceResponse<IReadOnlyList<string>>> ListCoreAsync(string prefix, CancellationToken cancellationToken)
    {
        try
        {
            return ServiceResponse<IReadOnlyList<string>>.Ok(await Store.ListKeysAsync(prefix, cancellationToken));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger.LogError(ex, "Failed to list storage objects under {Prefix}", prefix);
            return ServiceResponse<IReadOnlyList<string>>.Fail($"Failed to list '{prefix}'.");
        }
    }

    /// <summary>
    /// Writes every chunk under <paramref name="directory"/> to the same destination, one after
    /// the other, yielding one result (with the chunk key) per chunk. The destination is rewound
    /// at the end when it can seek.
    /// </summary>
    protected async IAsyncEnumerable<ServiceResponse<string>> DownloadChunksCoreAsync(
        string directory, Stream destination, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var keys = await ListCoreAsync(directory, cancellationToken);
        if (!keys.Success)
        {
            yield return ServiceResponse<string>.Fail(keys.Message!);
            yield break;
        }

        if (keys.Data!.Count == 0)
        {
            Logger.LogWarning("No storage objects found under {Prefix}", directory);
            yield return ServiceResponse<string>.Fail($"No objects found under '{directory}'.");
            yield break;
        }

        var start = destination.CanSeek ? destination.Position : 0;
        foreach (var key in keys.Data)
        {
            var result = await AppendCoreAsync(key, destination, cancellationToken);
            yield return result.Success ? ServiceResponse<string>.Ok(key) : ServiceResponse<string>.Fail(result.Message!);
        }

        if (destination.CanSeek)
            destination.Position = start;
    }
}
