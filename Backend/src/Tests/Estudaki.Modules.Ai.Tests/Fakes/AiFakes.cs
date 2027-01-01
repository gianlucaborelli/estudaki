using System.Text.Json;
using Estudaki.Commons.Core.AI;
using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.Models;
using Estudaki.Commons.Storage.Json;
using Estudaki.Modules.Ai.Application.Interfaces;
using Estudaki.Modules.Ai.Application.Usage;
using Estudaki.Modules.Ai.Domain.Entities;

namespace Estudaki.Modules.Ai.Tests.Fakes;

public sealed class InMemoryAiConsultationRepository : IAiConsultationRepository
{
    public Dictionary<Guid, AiConsultation> Items { get; } = [];
    public int Updates { get; private set; }
    public List<AiUsageFilter> UsageFilters { get; } = [];
    public AiUsageReport UsageReport { get; set; } = new(0, 0, 0, 0, [], [], []);

    public Task<(bool Created, AiConsultation Consultation)> TryAddAsync(AiConsultation consultation, CancellationToken cancellationToken = default)
    {
        if (Items.TryGetValue(consultation.Id, out var existing))
            return Task.FromResult((false, existing));
        Items[consultation.Id] = consultation;
        return Task.FromResult((true, consultation));
    }

    public Task UpdateAsync(AiConsultation consultation, CancellationToken cancellationToken = default)
    {
        Updates++;
        Items[consultation.Id] = consultation;
        return Task.CompletedTask;
    }

    public Task<AiConsultation?> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(Items.GetValueOrDefault(id));

    public Task<AiUsageReport> GetUsageAsync(AiUsageFilter filter, CancellationToken cancellationToken = default)
    {
        UsageFilters.Add(filter);
        return Task.FromResult(UsageReport);
    }

    public Dictionary<string, Dictionary<string, long>> CountsByHash { get; } = [];

    public Task<IReadOnlyDictionary<string, long>> CountByPromptHashAsync(string promptName, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyDictionary<string, long>>(CountsByHash.GetValueOrDefault(promptName) ?? []);

    public Dictionary<string, Dictionary<string, long>> ComplementCountsByHash { get; } = [];

    public Task<IReadOnlyDictionary<string, long>> CountComplementByPromptHashAsync(string promptName, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyDictionary<string, long>>(ComplementCountsByHash.GetValueOrDefault(promptName) ?? []);
}

public sealed class FakeAiService : IAIService
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    public string ResponseJson { get; set; } = "{}";
    public Exception? Error { get; set; }
    public int Calls { get; private set; }
    public List<IReadOnlyList<AIChatMessage>> Messages { get; } = [];
    public string? LastInstructions { get; private set; }

    /// <summary>Runs when the provider is called, before the answer.</summary>
    public Action? OnCall { get; set; }

    public Task<AIAgentResult<TResponse>> RunAgentWithUsageAsync<TResponse>(string instructions,
        IEnumerable<AIChatMessage>? messages = null, CancellationToken cancellationToken = default)
        where TResponse : class
    {
        Calls++;
        OnCall?.Invoke();
        LastInstructions = instructions;
        Messages.Add(messages?.ToList() ?? []);
        if (Error is not null)
            return Task.FromException<AIAgentResult<TResponse>>(Error);

        var result = JsonSerializer.Deserialize<TResponse>(ResponseJson, Web)!;
        return Task.FromResult(new AIAgentResult<TResponse>(result, ResponseJson, "gpt-test", 100, 25));
    }

    public Task<AIChatResponse> AskAsync(string prompt, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<AIChatResponse> ChatAsync(IEnumerable<AIChatMessage> messages, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<TResponse> RunAgentAsync<TResponse>(string instructions, IEnumerable<AIChatMessage>? messages = null,
        CancellationToken cancellationToken = default) where TResponse : class => throw new NotSupportedException();
}

public sealed class FakeConsultationPublisher : IAiConsultationEventPublisher
{
    public List<AiConsultationCompleted> Published { get; } = [];

    public Task PublishCompletedAsync(AiConsultationCompleted completed, CancellationToken cancellationToken = default)
    {
        Published.Add(completed);
        return Task.CompletedTask;
    }
}

/// <summary>Bucket kept in memory, as JSON text per key. <see cref="FailPuts"/> simulates an outage.</summary>
public sealed class InMemoryJsonStorage : IJsonStorage
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    public Dictionary<string, string> Objects { get; } = [];
    public bool FailPuts { get; set; }

    public string BuildJsonKey(string schemaName, string typeName, string id, string chunkName = IJsonStorage.DefaultChunkName)
        => $"{schemaName}/{typeName}/{id}/{chunkName}.json";

    public Task<ServiceResponse<string>> PutJsonAsync<T>(T value, string schemaName, string typeName, string id,
        string chunkName = IJsonStorage.DefaultChunkName, CancellationToken cancellationToken = default)
    {
        if (FailPuts)
            return Task.FromResult(ServiceResponse<string>.Fail("bucket down"));
        var key = BuildJsonKey(schemaName, typeName, id, chunkName);
        Objects[key] = JsonSerializer.Serialize(value, Web);
        return Task.FromResult(ServiceResponse<string>.Ok(key));
    }

    public Task<ServiceResponse<T>> GetJsonAsync<T>(string schemaName, string typeName, string id,
        string chunkName = IJsonStorage.DefaultChunkName, CancellationToken cancellationToken = default)
    {
        var key = BuildJsonKey(schemaName, typeName, id, chunkName);
        return Task.FromResult(Objects.TryGetValue(key, out var json)
            ? ServiceResponse<T>.Ok(JsonSerializer.Deserialize<T>(json, Web)!)
            : ServiceResponse<T>.Fail("not found"));
    }

    public Task<ServiceResponse<string>> PutJsonFileAsync(Stream stream, string schemaName, string typeName, string id, string chunkName = IJsonStorage.DefaultChunkName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ServiceResponse<string>> PutJsonFileAsync(JsonStoragePutRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public IAsyncEnumerable<ServiceResponse<string>> GetJsonFileChunksAsync(Stream stream, string schemaName, string typeName, string id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public IAsyncEnumerable<ServiceResponse<string>> GetJsonFileChunksAsync(JsonStorageGetRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ServiceResponse<IReadOnlyList<string>>> GetJsonKeyListAsync(string schemaName, string typeName, string id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ServiceResponse> DownloadAsync(string key, Stream destination, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ServiceResponse<T>> GetJsonByKeyAsync<T>(string key, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public IAsyncEnumerable<ServiceResponse<T>> GetJsonChunksAsync<T>(string schemaName, string typeName, string id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
}
