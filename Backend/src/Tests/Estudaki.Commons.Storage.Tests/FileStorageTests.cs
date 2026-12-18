using System.Text;
using Estudaki.Commons.Storage.Files;
using Estudaki.Commons.Storage.Internal;
using Estudaki.Commons.Storage.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Estudaki.Commons.Storage.Tests;

public class FileStorageTests
{
    private readonly InMemoryObjectStore _store = new();

    private FileStorage CreateStorage(string rootFolder = "storage") => new(_store,
        Options.Create(new StorageOptions { RootFolder = rootFolder, BaseUrl = "https://cdn.example/bucket/" }),
        NullLogger<FileStorage>.Instance);

    private static MemoryStream Content(string text) => new(Encoding.UTF8.GetBytes(text));

    [Fact]
    public async Task PutFileStoresUnderTheStructuredKey()
    {
        var storage = CreateStorage();
        using var content = Content("pdf");

        var result = await storage.PutFileAsync(content, "questions", "exam-booklet", "abc123", fileExtension: ".pdf", contentType: "application/pdf");

        Assert.True(result.Success);
        Assert.Equal("storage/questions/exam-booklet/abc123/default.pdf", result.Data);
        Assert.Equal("application/pdf", _store.Objects[result.Data!].ContentType);
        Assert.False(_store.PutStreamWasClosed);
    }

    [Fact]
    public async Task KeysStartAtTheSchemaWhenThereIsNoRootFolder()
    {
        var storage = CreateStorage(rootFolder: "");

        Assert.Equal("questions/image/abc/1.png", storage.BuildFileKey("questions", "image", "abc", "1", "png"));
    }

    [Theory]
    [InlineData("a/b")]
    [InlineData("..")]
    [InlineData("")]
    [InlineData("a\\b")]
    public async Task PutFileRejectsSegmentsThatAreNotPlainNames(string id)
    {
        var storage = CreateStorage();
        using var content = Content("x");

        var result = await storage.PutFileAsync(content, "questions", "image", id);

        Assert.False(result.Success);
        Assert.Empty(_store.Objects);
    }

    [Fact]
    public async Task PutFileRejectsAStreamThatCannotBeRead()
    {
        var storage = CreateStorage();
        var closed = Content("x");
        closed.Dispose();

        var result = await storage.PutFileAsync(new FileStoragePutRequest
        {
            Stream = closed, SchemaName = "questions", TypeName = "image", Id = "abc"
        });

        Assert.False(result.Success);
        Assert.Contains("reading", result.Message);
    }

    [Fact]
    public async Task GetFileChunksWritesEveryChunkInOrderAndRewinds()
    {
        var storage = CreateStorage();
        using (var first = Content("first-")) await storage.PutFileAsync(first, "ai", "batch", "req1", "01");
        using (var second = Content("second")) await storage.PutFileAsync(second, "ai", "batch", "req1", "02");
        using (var other = Content("other")) await storage.PutFileAsync(other, "ai", "batch", "req2", "01");
        using var destination = new MemoryStream();

        var results = await storage.GetFileChunksAsync(destination, "ai", "batch", "req1").ToListAsync();

        Assert.All(results, result => Assert.True(result.Success));
        Assert.Equal(["storage/ai/batch/req1/01.bin", "storage/ai/batch/req1/02.bin"], results.Select(r => r.Data));
        Assert.Equal(0, destination.Position);
        Assert.Equal("first-second", new StreamReader(destination).ReadToEnd());
    }

    [Fact]
    public async Task GetFileChunksFailsWhenThereIsNothingStored()
    {
        var storage = CreateStorage();
        using var destination = new MemoryStream();

        var results = await storage.GetFileChunksAsync(destination, "ai", "batch", "missing").ToListAsync();

        Assert.False(Assert.Single(results).Success);
    }

    [Fact]
    public async Task UploadByKeyNormalizesTheLeadingSlash()
    {
        var storage = CreateStorage();
        using var content = Content("img");

        var result = await storage.UploadAsync("/files/exams/2024/org/notice/images/x.png", content, "image/png");

        Assert.Equal("files/exams/2024/org/notice/images/x.png", result.Data);
        Assert.True(_store.Objects.ContainsKey(result.Data!));
    }

    [Fact]
    public async Task UploadByKeyRejectsPathTraversal()
    {
        var storage = CreateStorage();
        using var content = Content("x");

        var result = await storage.UploadAsync("files/../secrets.txt", content, "text/plain");

        Assert.False(result.Success);
        Assert.Empty(_store.Objects);
    }

    [Fact]
    public async Task BucketFailuresAreReturnedNotThrown()
    {
        var storage = CreateStorage();
        _store.FailOn = "Put";
        using var content = Content("x");

        var result = await storage.UploadAsync("files/a.txt", content, "text/plain");

        Assert.False(result.Success);
        Assert.Contains("files/a.txt", result.Message);
    }

    [Fact]
    public async Task DownloadWritesTheObjectAndRewinds()
    {
        var storage = CreateStorage();
        using (var content = Content("hello")) await storage.UploadAsync("files/a.txt", content, "text/plain");
        using var destination = new MemoryStream();

        var result = await storage.DownloadAsync("files/a.txt", destination);

        Assert.True(result.Success);
        Assert.Equal("hello", new StreamReader(destination).ReadToEnd());
    }

    [Fact]
    public async Task OpenReadFailsForAMissingObject()
    {
        var result = await CreateStorage().OpenReadAsync("files/missing.txt");

        Assert.False(result.Success);
    }

    [Fact]
    public async Task ExistsReportsWhetherTheObjectIsThere()
    {
        var storage = CreateStorage();
        using (var content = Content("x")) await storage.UploadAsync("files/a.txt", content, "text/plain");

        Assert.True((await storage.ExistsAsync("files/a.txt")).Data);
        Assert.False((await storage.ExistsAsync("files/b.txt")).Data);
    }

    [Fact]
    public async Task MoveCopiesThenDeletesTheSource()
    {
        var storage = CreateStorage();
        using (var content = Content("x")) await storage.UploadAsync("files/old.pdf", content, "application/pdf");

        var result = await storage.MoveAsync("files/old.pdf", "files/new.pdf");

        Assert.Equal("files/new.pdf", result.Data);
        Assert.Equal(["files/new.pdf"], _store.Objects.Keys);
    }

    [Fact]
    public async Task MoveSucceedsWhenOnlyTheSourceDeletionFails()
    {
        var storage = CreateStorage();
        using (var content = Content("x")) await storage.UploadAsync("files/old.pdf", content, "application/pdf");
        _store.FailOn = "Delete";

        var result = await storage.MoveAsync("files/old.pdf", "files/new.pdf");

        Assert.True(result.Success);
        Assert.Equal(["files/new.pdf", "files/old.pdf"], _store.Objects.Keys);
    }

    [Fact]
    public async Task MoveFailsAndKeepsTheSourceWhenTheCopyFails()
    {
        var storage = CreateStorage();
        using (var content = Content("x")) await storage.UploadAsync("files/old.pdf", content, "application/pdf");
        _store.FailOn = "Copy";

        var result = await storage.MoveAsync("files/old.pdf", "files/new.pdf");

        Assert.False(result.Success);
        Assert.Equal(["files/old.pdf"], _store.Objects.Keys);
    }

    [Fact]
    public void PublicUrlJoinsTheBaseUrlAndTheKey()
    {
        Assert.Equal("https://cdn.example/bucket/files/a.png", CreateStorage().GetPublicUrl("/files/a.png"));
    }
}
