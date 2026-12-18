using System.Text;
using Estudaki.Commons.Storage.Internal;
using Estudaki.Commons.Storage.Json;
using Estudaki.Commons.Storage.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Estudaki.Commons.Storage.Tests;

public class JsonStorageTests
{
    public sealed record AiAnswer(string Model, List<string> Items, int Tokens);

    private readonly InMemoryObjectStore _store = new();

    private JsonStorage CreateStorage() => new(_store,
        Options.Create(new StorageOptions { RootFolder = "storage" }),
        NullLogger<JsonStorage>.Instance);

    [Fact]
    public async Task TypedValuesRoundTrip()
    {
        var storage = CreateStorage();
        var answer = new AiAnswer("model-x", ["a", "b"], 42);

        var put = await storage.PutJsonAsync(answer, "ai", "exam-extraction", "req1");
        var get = await storage.GetJsonAsync<AiAnswer>("ai", "exam-extraction", "req1");

        Assert.Equal("storage/ai/exam-extraction/req1/default.json", put.Data);
        Assert.Equal("application/json", _store.Objects[put.Data!].ContentType);
        Assert.True(get.Success);
        Assert.Equal(answer.Model, get.Data!.Model);
        Assert.Equal(answer.Items, get.Data.Items);
        Assert.Equal(42, get.Data.Tokens);
    }

    [Fact]
    public async Task TypedValuesAreStoredAsCamelCase()
    {
        var storage = CreateStorage();

        var put = await storage.PutJsonAsync(new AiAnswer("m", [], 1), "ai", "answer", "req1");

        Assert.Contains("\"model\":\"m\"", Encoding.UTF8.GetString(_store.Objects[put.Data!].Content));
    }

    [Fact]
    public async Task StreamedJsonCanBeReadAsAType()
    {
        var storage = CreateStorage();
        using var raw = new MemoryStream("""{"Model":"raw","Items":["x"],"Tokens":7}"""u8.ToArray());

        var put = await storage.PutJsonFileAsync(raw, "ai", "answer", "req1");
        var get = await storage.GetJsonByKeyAsync<AiAnswer>(put.Data!);

        Assert.Equal("raw", get.Data!.Model);
    }

    [Fact]
    public async Task EveryChunkCanBeReadAsAType()
    {
        var storage = CreateStorage();
        await storage.PutJsonAsync(new AiAnswer("m", ["1"], 1), "ai", "batch", "req1", "001");
        await storage.PutJsonAsync(new AiAnswer("m", ["2"], 2), "ai", "batch", "req1", "002");

        var chunks = await storage.GetJsonChunksAsync<AiAnswer>("ai", "batch", "req1").ToListAsync();

        Assert.Equal([1, 2], chunks.Select(chunk => chunk.Data!.Tokens));
    }

    [Fact]
    public async Task RawChunksAreWrittenToTheStream()
    {
        var storage = CreateStorage();
        using (var raw = new MemoryStream("[1]"u8.ToArray())) await storage.PutJsonFileAsync(raw, "ai", "batch", "req1", "001");
        using var destination = new MemoryStream();

        var results = await storage.GetJsonFileChunksAsync(destination, "ai", "batch", "req1").ToListAsync();

        Assert.True(Assert.Single(results).Success);
        Assert.Equal("[1]", new StreamReader(destination).ReadToEnd());
    }

    [Fact]
    public async Task ReadingAMissingDocumentFails()
    {
        var result = await CreateStorage().GetJsonAsync<AiAnswer>("ai", "answer", "missing");

        Assert.False(result.Success);
        Assert.Contains("not found", result.Message);
    }

    [Fact]
    public async Task ReadingInvalidJsonFails()
    {
        var storage = CreateStorage();
        using var raw = new MemoryStream("not json"u8.ToArray());
        await storage.PutJsonFileAsync(raw, "ai", "answer", "req1");

        var result = await storage.GetJsonAsync<AiAnswer>("ai", "answer", "req1");

        Assert.False(result.Success);
        Assert.Contains("not a valid", result.Message);
    }

    [Fact]
    public async Task InvalidSegmentsAreRejectedBeforeTouchingTheBucket()
    {
        var result = await CreateStorage().PutJsonAsync(new AiAnswer("m", [], 0), "ai", "answer", "../escape");

        Assert.False(result.Success);
        Assert.Empty(_store.Objects);
    }

    [Fact]
    public async Task BucketFailuresAreReturnedNotThrown()
    {
        var storage = CreateStorage();
        _store.FailOn = "OpenRead";

        var result = await storage.GetJsonAsync<AiAnswer>("ai", "answer", "req1");

        Assert.False(result.Success);
    }
}
