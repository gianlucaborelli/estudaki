using System.Runtime.CompilerServices;
using Estudaki.Commons.Core.Models;
using Estudaki.Commons.Storage.Internal;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Estudaki.Commons.Storage.Files;

internal sealed class FileStorage : StorageServiceBase, IFileStorage
{
    public FileStorage(IObjectStore store, IOptions<StorageOptions> options, ILogger<FileStorage> logger)
        : base(store, options.Value, logger)
    {
    }

    public Task<ServiceResponse<string>> PutFileAsync(Stream stream, string schemaName, string typeName, string id,
        string chunkName = IFileStorage.DefaultChunkName, string fileExtension = IFileStorage.DefaultExtension,
        string contentType = IFileStorage.DefaultContentType, CancellationToken cancellationToken = default)
        => PutFileAsync(new FileStoragePutRequest
        {
            Stream = stream,
            SchemaName = schemaName,
            TypeName = typeName,
            Id = id,
            ChunkName = chunkName,
            FileExtension = fileExtension,
            ContentType = contentType
        }, cancellationToken);

    public Task<ServiceResponse<string>> PutFileAsync(FileStoragePutRequest request, CancellationToken cancellationToken = default)
    {
        if (!request.IsValid(out var message))
        {
            Logger.LogError("Invalid file storage put request: {ValidationErrors}", message);
            return Task.FromResult(ServiceResponse<string>.Fail(message));
        }

        var key = BuildFileKey(request.SchemaName, request.TypeName, request.Id, request.ChunkName, request.FileExtension);
        return UploadCoreAsync(key, request.Stream!, request.ContentType, cancellationToken);
    }

    public IAsyncEnumerable<ServiceResponse<string>> GetFileChunksAsync(Stream stream, string schemaName, string typeName, string id,
        CancellationToken cancellationToken = default)
        => GetFileChunksAsync(new FileStorageGetRequest
        {
            Stream = stream,
            SchemaName = schemaName,
            TypeName = typeName,
            Id = id
        }, cancellationToken);

    public async IAsyncEnumerable<ServiceResponse<string>> GetFileChunksAsync(FileStorageGetRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (!request.IsValid(out var message))
        {
            Logger.LogError("Invalid file storage get request: {ValidationErrors}", message);
            yield return ServiceResponse<string>.Fail(message);
            yield break;
        }

        var directory = StorageKey.Directory(Options.RootFolder, request.SchemaName, request.TypeName, request.Id);
        await foreach (var result in DownloadChunksCoreAsync(directory, request.Stream!, cancellationToken))
            yield return result;
    }

    public Task<ServiceResponse<IReadOnlyList<string>>> GetFileKeyListAsync(string schemaName, string typeName, string id,
        CancellationToken cancellationToken = default)
        => StorageKey.AreSegments(schemaName, typeName, id)
            ? ListCoreAsync(StorageKey.Directory(Options.RootFolder, schemaName, typeName, id), cancellationToken)
            : Task.FromResult(ServiceResponse<IReadOnlyList<string>>.Fail("Schema name, type name and id must be valid key segments."));

    public string BuildFileKey(string schemaName, string typeName, string id,
        string chunkName = IFileStorage.DefaultChunkName, string fileExtension = IFileStorage.DefaultExtension)
    {
        var extension = string.IsNullOrWhiteSpace(fileExtension) ? IFileStorage.DefaultExtension : fileExtension;
        return StorageKey.File(Options.RootFolder, schemaName, typeName, id, chunkName, extension);
    }

    public Task<ServiceResponse<string>> UploadAsync(string key, Stream stream, string contentType, CancellationToken cancellationToken = default)
    {
        if (!StorageKey.TryNormalize(key, out var normalized))
            return Task.FromResult(InvalidKey<string>(key));
        if (stream is null || !stream.CanRead)
            return Task.FromResult(ServiceResponse<string>.Fail("Stream must be open for reading."));

        var type = string.IsNullOrWhiteSpace(contentType) ? IFileStorage.DefaultContentType : contentType;
        return UploadCoreAsync(normalized, stream, type, cancellationToken);
    }

    public Task<ServiceResponse> DownloadAsync(string key, Stream destination, CancellationToken cancellationToken = default)
    {
        if (!StorageKey.TryNormalize(key, out var normalized))
            return Task.FromResult(ServiceResponse.Fail($"Invalid storage key '{key}'."));
        if (destination is null || !destination.CanWrite)
            return Task.FromResult(ServiceResponse.Fail("Destination stream must be open for writing."));

        return DownloadCoreAsync(normalized, destination, cancellationToken);
    }

    public async Task<ServiceResponse<Stream>> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        if (!StorageKey.TryNormalize(key, out var normalized))
            return InvalidKey<Stream>(key);

        try
        {
            var stream = await Store.OpenReadAsync(normalized, cancellationToken);
            if (stream is null)
            {
                Logger.LogWarning("Storage object {Key} not found", normalized);
                return ServiceResponse<Stream>.Fail($"Object '{normalized}' not found.");
            }

            return ServiceResponse<Stream>.Ok(stream);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger.LogError(ex, "Failed to open storage object {Key}", normalized);
            return ServiceResponse<Stream>.Fail($"Failed to open '{normalized}'.");
        }
    }

    public async Task<ServiceResponse<bool>> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        if (!StorageKey.TryNormalize(key, out var normalized))
            return InvalidKey<bool>(key);

        try
        {
            return ServiceResponse<bool>.Ok(await Store.ExistsAsync(normalized, cancellationToken));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger.LogError(ex, "Failed to check storage object {Key}", normalized);
            return ServiceResponse<bool>.Fail($"Failed to check '{normalized}'.");
        }
    }

    public async Task<ServiceResponse> DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        if (!StorageKey.TryNormalize(key, out var normalized))
            return ServiceResponse.Fail($"Invalid storage key '{key}'.");

        try
        {
            await Store.DeleteAsync(normalized, cancellationToken);
            return ServiceResponse.Ok();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger.LogError(ex, "Failed to delete storage object {Key}", normalized);
            return ServiceResponse.Fail($"Failed to delete '{normalized}'.");
        }
    }

    public Task<ServiceResponse<IReadOnlyList<string>>> ListKeysAsync(string prefix, CancellationToken cancellationToken = default)
        => StorageKey.TryNormalize(prefix, out var normalized)
            ? ListCoreAsync(normalized, cancellationToken)
            : Task.FromResult(InvalidKey<IReadOnlyList<string>>(prefix));

    public async Task<ServiceResponse<string>> CopyAsync(string sourceKey, string destinationKey, CancellationToken cancellationToken = default)
    {
        if (!StorageKey.TryNormalize(sourceKey, out var source))
            return InvalidKey<string>(sourceKey);
        if (!StorageKey.TryNormalize(destinationKey, out var destination))
            return InvalidKey<string>(destinationKey);

        try
        {
            await Store.CopyAsync(source, destination, cancellationToken);
            return ServiceResponse<string>.Ok(destination);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger.LogError(ex, "Failed to copy storage object {SourceKey} to {DestinationKey}", source, destination);
            return ServiceResponse<string>.Fail($"Failed to copy '{source}' to '{destination}'.");
        }
    }

    public async Task<ServiceResponse<string>> MoveAsync(string sourceKey, string destinationKey, CancellationToken cancellationToken = default)
    {
        var copy = await CopyAsync(sourceKey, destinationKey, cancellationToken);
        if (!copy.Success)
            return copy;

        // The copy already exists: a failed delete leaves a duplicate, not a lost file.
        var delete = await DeleteAsync(sourceKey, cancellationToken);
        if (!delete.Success)
            Logger.LogWarning("Storage object {SourceKey} was copied to {DestinationKey} but the source could not be deleted",
                sourceKey, copy.Data);

        return copy;
    }

    public string GetPublicUrl(string key)
        => $"{Options.BaseUrl.TrimEnd('/')}/{key.TrimStart('/')}";

    private static ServiceResponse<T> InvalidKey<T>(string? key) => ServiceResponse<T>.Fail($"Invalid storage key '{key}'.");
}
