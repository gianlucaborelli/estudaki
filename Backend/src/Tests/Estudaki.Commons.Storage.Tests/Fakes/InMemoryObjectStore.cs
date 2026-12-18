using Estudaki.Commons.Storage.Internal;

namespace Estudaki.Commons.Storage.Tests.Fakes;

/// <summary>In-memory bucket. Set <see cref="FailOn"/> to make one operation throw.</summary>
internal sealed class InMemoryObjectStore : IObjectStore
{
    public SortedDictionary<string, (byte[] Content, string ContentType)> Objects { get; } = new(StringComparer.Ordinal);

    /// <summary>Name of the operation that throws ("Put", "OpenRead", "Exists", "Delete", "List", "Copy").</summary>
    public string? FailOn { get; set; }

    public bool PutStreamWasClosed { get; private set; }

    public async Task PutAsync(string key, Stream content, string contentType, CancellationToken cancellationToken)
    {
        Throw("Put");
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        Objects[key] = (buffer.ToArray(), contentType);
        PutStreamWasClosed = !content.CanRead;
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken)
    {
        Throw("OpenRead");
        return Task.FromResult<Stream?>(Objects.TryGetValue(key, out var entry) ? new MemoryStream(entry.Content, writable: false) : null);
    }

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)
    {
        Throw("Exists");
        return Task.FromResult(Objects.ContainsKey(key));
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        Throw("Delete");
        Objects.Remove(key);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<string>> ListKeysAsync(string prefix, CancellationToken cancellationToken)
    {
        Throw("List");
        return Task.FromResult<IReadOnlyList<string>>(Objects.Keys.Where(key => key.StartsWith(prefix, StringComparison.Ordinal)).ToList());
    }

    public Task CopyAsync(string sourceKey, string destinationKey, CancellationToken cancellationToken)
    {
        Throw("Copy");
        if (!Objects.TryGetValue(sourceKey, out var entry))
            throw new InvalidOperationException("Source not found.");
        Objects[destinationKey] = entry;
        return Task.CompletedTask;
    }

    private void Throw(string operation)
    {
        if (FailOn == operation)
            throw new IOException($"Simulated {operation} failure.");
    }
}
