using Estudaki.Commons.Core.Models;

namespace Estudaki.Commons.Storage.Json;

/// <summary>
/// Stores and reads JSON documents in the bucket, as raw streams or as typed objects
/// (e.g. the structured answer of an AI request).
/// <para>
/// Key layout: <c>{RootFolder}/{schemaName}/{typeName}/{id}/{chunkName}.json</c>. A document can be
/// split into chunks stored under the same id (e.g. one chunk per page or per batch item).
/// </para>
/// Bucket failures never throw: they are logged and returned as a failed response.
/// Typed methods use <see cref="System.Text.Json.JsonSerializerDefaults.Web"/> (camelCase,
/// case-insensitive reads).
/// </summary>
public interface IJsonStorage
{
    /// <summary>Chunk name used when none is given.</summary>
    const string DefaultChunkName = "default";

    // Streams

    /// <summary>Uploads a JSON document (or one chunk of it) from a stream and returns its key.</summary>
    /// <param name="stream">JSON to upload, read from its current position. The caller keeps ownership: dispose it after the call.</param>
    /// <param name="schemaName">Context of the document. Ex.: "ai", "questions".</param>
    /// <param name="typeName">Kind of document. Ex.: "exam-extraction".</param>
    /// <param name="id">Identifier of the entity or request that owns the document.</param>
    /// <param name="chunkName">
    /// Identifies one chunk when the document is split (e.g. "2021_01", "1", "2"). Uploading the same
    /// chunk name again overwrites it. Defaults to <see cref="DefaultChunkName"/>.
    /// </param>
    Task<ServiceResponse<string>> PutJsonFileAsync(Stream stream, string schemaName, string typeName, string id,
        string chunkName = DefaultChunkName, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="PutJsonFileAsync(Stream, string, string, string, string, CancellationToken)"/>
    Task<ServiceResponse<string>> PutJsonFileAsync(JsonStoragePutRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes every chunk of the document to <paramref name="stream"/>, one after the other,
    /// yielding one result (with the chunk key) per chunk. The stream is rewound at the end
    /// when it can seek.
    /// </summary>
    /// <param name="stream">Destination, open for writing. The caller keeps ownership.</param>
    IAsyncEnumerable<ServiceResponse<string>> GetJsonFileChunksAsync(Stream stream, string schemaName, string typeName, string id,
        CancellationToken cancellationToken = default);

    /// <inheritdoc cref="GetJsonFileChunksAsync(Stream, string, string, string, CancellationToken)"/>
    IAsyncEnumerable<ServiceResponse<string>> GetJsonFileChunksAsync(JsonStorageGetRequest request, CancellationToken cancellationToken = default);

    /// <summary>Keys of every chunk stored for the document.</summary>
    Task<ServiceResponse<IReadOnlyList<string>>> GetJsonKeyListAsync(string schemaName, string typeName, string id,
        CancellationToken cancellationToken = default);

    /// <summary>Writes the document at <paramref name="key"/> to <paramref name="destination"/> and rewinds it when it can seek.</summary>
    Task<ServiceResponse> DownloadAsync(string key, Stream destination, CancellationToken cancellationToken = default);

    /// <summary>Key of a chunk, without uploading it (useful to save a reference first).</summary>
    string BuildJsonKey(string schemaName, string typeName, string id, string chunkName = DefaultChunkName);

    // Typed

    /// <summary>Serializes <paramref name="value"/> and uploads it, returning its key.</summary>
    Task<ServiceResponse<string>> PutJsonAsync<T>(T value, string schemaName, string typeName, string id,
        string chunkName = DefaultChunkName, CancellationToken cancellationToken = default);

    /// <summary>Downloads one chunk and deserializes it as <typeparamref name="T"/>.</summary>
    Task<ServiceResponse<T>> GetJsonAsync<T>(string schemaName, string typeName, string id,
        string chunkName = DefaultChunkName, CancellationToken cancellationToken = default);

    /// <summary>Downloads the document at <paramref name="key"/> and deserializes it as <typeparamref name="T"/>.</summary>
    Task<ServiceResponse<T>> GetJsonByKeyAsync<T>(string key, CancellationToken cancellationToken = default);

    /// <summary>Deserializes every chunk of the document as <typeparamref name="T"/>, one result per chunk.</summary>
    IAsyncEnumerable<ServiceResponse<T>> GetJsonChunksAsync<T>(string schemaName, string typeName, string id,
        CancellationToken cancellationToken = default);
}
