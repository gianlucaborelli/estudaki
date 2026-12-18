using Estudaki.Commons.Core.Models;

namespace Estudaki.Commons.Storage.Files;

/// <summary>
/// Stores and reads files in the bucket through streams.
/// <para>
/// Two ways to address a file:
/// <list type="bullet">
///   <item>Structured: <c>{RootFolder}/{schemaName}/{typeName}/{id}/{chunkName}.{extension}</c>, built
///   by the service. A file can be split into chunks stored under the same id.</item>
///   <item>By key: a free path chosen by the caller (e.g. <c>files/exams/2024/...</c>).</item>
/// </list>
/// </para>
/// Bucket failures never throw: they are logged and returned as a failed response.
/// </summary>
public interface IFileStorage
{
    /// <summary>Chunk name used when none is given.</summary>
    const string DefaultChunkName = "default";

    /// <summary>Extension used when none is given.</summary>
    const string DefaultExtension = "bin";

    /// <summary>Content type used when none is given.</summary>
    const string DefaultContentType = "application/octet-stream";

    // Structured layout

    /// <summary>Uploads a file (or one chunk of it) and returns its key.</summary>
    /// <param name="stream">Data to upload, read from its current position. The caller keeps ownership: dispose it after the call.</param>
    /// <param name="schemaName">Context of the file. Ex.: "questions", "ai".</param>
    /// <param name="typeName">Kind of file. Ex.: "exam-booklet", "image".</param>
    /// <param name="id">Identifier of the entity that owns the file.</param>
    /// <param name="chunkName">
    /// Identifies one chunk when the file is split (e.g. "2021_01", "1", "2"). Uploading the same
    /// chunk name again overwrites it. Defaults to <see cref="DefaultChunkName"/>.
    /// </param>
    /// <param name="fileExtension">Extension, with or without the dot. Defaults to <see cref="DefaultExtension"/>.</param>
    /// <param name="contentType">MIME type stored with the object.</param>
    Task<ServiceResponse<string>> PutFileAsync(Stream stream, string schemaName, string typeName, string id,
        string chunkName = DefaultChunkName, string fileExtension = DefaultExtension,
        string contentType = DefaultContentType, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="PutFileAsync(Stream, string, string, string, string, string, string, CancellationToken)"/>
    Task<ServiceResponse<string>> PutFileAsync(FileStoragePutRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes every chunk of the file to <paramref name="stream"/>, one after the other, yielding
    /// one result (with the chunk key) per chunk. A file with one chunk is written at once.
    /// The stream is rewound at the end when it can seek.
    /// </summary>
    /// <param name="stream">Destination, open for writing. The caller keeps ownership.</param>
    IAsyncEnumerable<ServiceResponse<string>> GetFileChunksAsync(Stream stream, string schemaName, string typeName, string id,
        CancellationToken cancellationToken = default);

    /// <inheritdoc cref="GetFileChunksAsync(Stream, string, string, string, CancellationToken)"/>
    IAsyncEnumerable<ServiceResponse<string>> GetFileChunksAsync(FileStorageGetRequest request, CancellationToken cancellationToken = default);

    /// <summary>Keys of every chunk stored for the file.</summary>
    Task<ServiceResponse<IReadOnlyList<string>>> GetFileKeyListAsync(string schemaName, string typeName, string id,
        CancellationToken cancellationToken = default);

    /// <summary>Key of a file chunk, without uploading it (useful to save a reference first).</summary>
    string BuildFileKey(string schemaName, string typeName, string id,
        string chunkName = DefaultChunkName, string fileExtension = DefaultExtension);

    // By key

    /// <summary>Uploads <paramref name="stream"/> to <paramref name="key"/> and returns the key.</summary>
    Task<ServiceResponse<string>> UploadAsync(string key, Stream stream, string contentType, CancellationToken cancellationToken = default);

    /// <summary>Writes the object to <paramref name="destination"/> and rewinds it when it can seek.</summary>
    Task<ServiceResponse> DownloadAsync(string key, Stream destination, CancellationToken cancellationToken = default);

    /// <summary>Opens the object for reading. The caller must dispose the returned stream.</summary>
    Task<ServiceResponse<Stream>> OpenReadAsync(string key, CancellationToken cancellationToken = default);

    Task<ServiceResponse<bool>> ExistsAsync(string key, CancellationToken cancellationToken = default);

    Task<ServiceResponse> DeleteAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Every key under <paramref name="prefix"/>.</summary>
    Task<ServiceResponse<IReadOnlyList<string>>> ListKeysAsync(string prefix, CancellationToken cancellationToken = default);

    /// <summary>Copies the object and returns the destination key.</summary>
    Task<ServiceResponse<string>> CopyAsync(string sourceKey, string destinationKey, CancellationToken cancellationToken = default);

    /// <summary>Copies the object, deletes the source and returns the destination key.</summary>
    Task<ServiceResponse<string>> MoveAsync(string sourceKey, string destinationKey, CancellationToken cancellationToken = default);

    /// <summary>Public URL of a key: <c>{BaseUrl}/{key}</c>.</summary>
    string GetPublicUrl(string key);
}
