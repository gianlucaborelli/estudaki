using Estudaki.Commons.Core.Models;
using Estudaki.Commons.Storage.Files;

namespace Estudaki.Modules.Questions.Tests.Fakes;

/// <summary>
/// Bucket kept as a set of keys. Move behaves like S3 (copy, then delete the source), so moving
/// a key onto itself deletes it.
/// </summary>
public sealed class InMemoryFileStorage : IFileStorage
{
    public const string BaseUrl = "https://cdn.example";

    public HashSet<string> Keys { get; } = [];

    /// <summary>Simulates the storage being unavailable.</summary>
    public bool Fails { get; set; }

    public List<(string Source, string Destination)> Moves { get; } = [];

    public string GetPublicUrl(string key) => $"{BaseUrl}/{key.TrimStart('/')}";

    public Task<ServiceResponse<bool>> ExistsAsync(string key, CancellationToken cancellationToken = default)
        => Task.FromResult(Fails ? ServiceResponse<bool>.Fail("Storage unavailable.") : ServiceResponse<bool>.Ok(Keys.Contains(key)));

    public Task<ServiceResponse<string>> MoveAsync(string sourceKey, string destinationKey, CancellationToken cancellationToken = default)
    {
        Moves.Add((sourceKey, destinationKey));
        Keys.Add(destinationKey);
        Keys.Remove(sourceKey);
        return Task.FromResult(ServiceResponse<string>.Ok(destinationKey));
    }

    public Task<ServiceResponse<string>> UploadAsync(string key, Stream stream, string contentType, CancellationToken cancellationToken = default)
    {
        if (Fails)
            return Task.FromResult(ServiceResponse<string>.Fail("Storage unavailable."));
        Keys.Add(key);
        return Task.FromResult(ServiceResponse<string>.Ok(key));
    }

    public Task<ServiceResponse<string>> PutFileAsync(Stream stream, string schemaName, string typeName, string id, string chunkName = IFileStorage.DefaultChunkName,
        string fileExtension = IFileStorage.DefaultExtension, string contentType = IFileStorage.DefaultContentType, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
    public Task<ServiceResponse<string>> PutFileAsync(FileStoragePutRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public IAsyncEnumerable<ServiceResponse<string>> GetFileChunksAsync(Stream stream, string schemaName, string typeName, string id, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
    public IAsyncEnumerable<ServiceResponse<string>> GetFileChunksAsync(FileStorageGetRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ServiceResponse<IReadOnlyList<string>>> GetFileKeyListAsync(string schemaName, string typeName, string id, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
    public string BuildFileKey(string schemaName, string typeName, string id, string chunkName = IFileStorage.DefaultChunkName, string fileExtension = IFileStorage.DefaultExtension)
        => throw new NotSupportedException();
    public Task<ServiceResponse> DownloadAsync(string key, Stream destination, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ServiceResponse<Stream>> OpenReadAsync(string key, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ServiceResponse> DeleteAsync(string key, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ServiceResponse<IReadOnlyList<string>>> ListKeysAsync(string prefix, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ServiceResponse<string>> CopyAsync(string sourceKey, string destinationKey, CancellationToken cancellationToken = default) => throw new NotSupportedException();
}
