using System.Net.Mime;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Estudaki.Commons.Core.Models;
using Estudaki.Commons.Storage.Internal;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Estudaki.Commons.Storage.Json;

internal sealed class JsonStorage : StorageServiceBase, IJsonStorage
{
    private const string Extension = "json";
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public JsonStorage(IObjectStore store, IOptions<StorageOptions> options, ILogger<JsonStorage> logger)
        : base(store, options.Value, logger)
    {
    }

    public Task<ServiceResponse<string>> PutJsonFileAsync(Stream stream, string schemaName, string typeName, string id,
        string chunkName = IJsonStorage.DefaultChunkName, CancellationToken cancellationToken = default)
        => PutJsonFileAsync(new JsonStoragePutRequest
        {
            Stream = stream,
            SchemaName = schemaName,
            TypeName = typeName,
            Id = id,
            ChunkName = chunkName
        }, cancellationToken);

    public Task<ServiceResponse<string>> PutJsonFileAsync(JsonStoragePutRequest request, CancellationToken cancellationToken = default)
    {
        if (!request.IsValid(out var message))
        {
            Logger.LogError("Invalid JSON storage put request: {ValidationErrors}", message);
            return Task.FromResult(ServiceResponse<string>.Fail(message));
        }

        var key = BuildJsonKey(request.SchemaName, request.TypeName, request.Id, request.ChunkName);
        return UploadCoreAsync(key, request.Stream!, MediaTypeNames.Application.Json, cancellationToken);
    }

    public IAsyncEnumerable<ServiceResponse<string>> GetJsonFileChunksAsync(Stream stream, string schemaName, string typeName, string id,
        CancellationToken cancellationToken = default)
        => GetJsonFileChunksAsync(new JsonStorageGetRequest
        {
            Stream = stream,
            SchemaName = schemaName,
            TypeName = typeName,
            Id = id
        }, cancellationToken);

    public async IAsyncEnumerable<ServiceResponse<string>> GetJsonFileChunksAsync(JsonStorageGetRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (!request.IsValid(out var message))
        {
            Logger.LogError("Invalid JSON storage get request: {ValidationErrors}", message);
            yield return ServiceResponse<string>.Fail(message);
            yield break;
        }

        var directory = StorageKey.Directory(Options.RootFolder, request.SchemaName, request.TypeName, request.Id);
        await foreach (var result in DownloadChunksCoreAsync(directory, request.Stream!, cancellationToken))
            yield return result;
    }

    public Task<ServiceResponse<IReadOnlyList<string>>> GetJsonKeyListAsync(string schemaName, string typeName, string id,
        CancellationToken cancellationToken = default)
        => StorageKey.AreSegments(schemaName, typeName, id)
            ? ListCoreAsync(StorageKey.Directory(Options.RootFolder, schemaName, typeName, id), cancellationToken)
            : Task.FromResult(ServiceResponse<IReadOnlyList<string>>.Fail(InvalidSegments));

    public Task<ServiceResponse> DownloadAsync(string key, Stream destination, CancellationToken cancellationToken = default)
    {
        if (!StorageKey.TryNormalize(key, out var normalized))
            return Task.FromResult(ServiceResponse.Fail($"Invalid storage key '{key}'."));
        if (destination is null || !destination.CanWrite)
            return Task.FromResult(ServiceResponse.Fail("Destination stream must be open for writing."));

        return DownloadCoreAsync(normalized, destination, cancellationToken);
    }

    public string BuildJsonKey(string schemaName, string typeName, string id, string chunkName = IJsonStorage.DefaultChunkName)
        => StorageKey.File(Options.RootFolder, schemaName, typeName, id, chunkName, Extension);

    public async Task<ServiceResponse<string>> PutJsonAsync<T>(T value, string schemaName, string typeName, string id,
        string chunkName = IJsonStorage.DefaultChunkName, CancellationToken cancellationToken = default)
    {
        if (!StorageKey.AreSegments(schemaName, typeName, id, chunkName))
            return ServiceResponse<string>.Fail(InvalidSegments);

        var key = BuildJsonKey(schemaName, typeName, id, chunkName);
        await using var buffer = new MemoryStream();
        try
        {
            await JsonSerializer.SerializeAsync(buffer, value, SerializerOptions, cancellationToken);
        }
        catch (NotSupportedException ex)
        {
            Logger.LogError(ex, "Failed to serialize {ValueType} for storage object {Key}", typeof(T).Name, key);
            return ServiceResponse<string>.Fail($"Failed to serialize '{typeof(T).Name}'.");
        }

        buffer.Position = 0;
        return await UploadCoreAsync(key, buffer, MediaTypeNames.Application.Json, cancellationToken);
    }

    public Task<ServiceResponse<T>> GetJsonAsync<T>(string schemaName, string typeName, string id,
        string chunkName = IJsonStorage.DefaultChunkName, CancellationToken cancellationToken = default)
        => StorageKey.AreSegments(schemaName, typeName, id, chunkName)
            ? ReadAsync<T>(BuildJsonKey(schemaName, typeName, id, chunkName), cancellationToken)
            : Task.FromResult(ServiceResponse<T>.Fail(InvalidSegments));

    public Task<ServiceResponse<T>> GetJsonByKeyAsync<T>(string key, CancellationToken cancellationToken = default)
        => StorageKey.TryNormalize(key, out var normalized)
            ? ReadAsync<T>(normalized, cancellationToken)
            : Task.FromResult(ServiceResponse<T>.Fail($"Invalid storage key '{key}'."));

    public async IAsyncEnumerable<ServiceResponse<T>> GetJsonChunksAsync<T>(string schemaName, string typeName, string id,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var keys = await GetJsonKeyListAsync(schemaName, typeName, id, cancellationToken);
        if (!keys.Success)
        {
            yield return ServiceResponse<T>.Fail(keys.Message!);
            yield break;
        }

        foreach (var key in keys.Data!)
            yield return await ReadAsync<T>(key, cancellationToken);
    }

    private async Task<ServiceResponse<T>> ReadAsync<T>(string key, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await Store.OpenReadAsync(key, cancellationToken);
            if (stream is null)
            {
                Logger.LogWarning("Storage object {Key} not found", key);
                return ServiceResponse<T>.Fail($"Object '{key}' not found.");
            }

            var value = await JsonSerializer.DeserializeAsync<T>(stream, SerializerOptions, cancellationToken);
            return value is null
                ? ServiceResponse<T>.Fail($"Object '{key}' is empty.")
                : ServiceResponse<T>.Ok(value);
        }
        catch (JsonException ex)
        {
            Logger.LogError(ex, "Storage object {Key} is not a valid {ValueType}", key, typeof(T).Name);
            return ServiceResponse<T>.Fail($"Object '{key}' is not a valid '{typeof(T).Name}'.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger.LogError(ex, "Failed to read storage object {Key}", key);
            return ServiceResponse<T>.Fail($"Failed to read '{key}'.");
        }
    }

    private const string InvalidSegments = "Schema name, type name, id and chunk name must be valid key segments.";
}
