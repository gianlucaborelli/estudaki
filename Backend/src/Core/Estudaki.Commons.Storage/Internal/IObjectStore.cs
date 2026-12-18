namespace Estudaki.Commons.Storage.Internal;

/// <summary>
/// Raw object operations on the bucket. Internal seam between the public storage services
/// and the S3 client, so the services can be tested without the AWS SDK.
/// </summary>
internal interface IObjectStore
{
    /// <summary>Uploads the stream from its current position. The stream is not closed.</summary>
    Task PutAsync(string key, Stream content, string contentType, CancellationToken cancellationToken);

    /// <summary>Opens the object for reading, or returns null when it does not exist.</summary>
    Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken);

    Task DeleteAsync(string key, CancellationToken cancellationToken);

    /// <summary>Every key under the prefix, following pagination.</summary>
    Task<IReadOnlyList<string>> ListKeysAsync(string prefix, CancellationToken cancellationToken);

    Task CopyAsync(string sourceKey, string destinationKey, CancellationToken cancellationToken);
}
