using System.Net;
using System.Reflection;
using Amazon.S3;
using Amazon.S3.Model;
using Estudaki.Commons.Storage.Internal;
using Microsoft.Extensions.Options;

namespace Estudaki.Commons.Storage.Tests;

/// <summary>Adapter tests: the S3 client is simulated and only the calls used are answered.</summary>
public class S3ObjectStoreTests
{
    private static S3ObjectStore CreateStore(S3ClientProxy proxy)
        => new((IAmazonS3)(object)proxy, Options.Create(new StorageOptions { BucketName = "bucket" }));

    [Fact]
    public async Task ExistsIsFalseWhenTheObjectIsNotFound()
    {
        var proxy = S3ClientProxy.Create();
        proxy.On("GetObjectMetadataAsync", _ => throw new AmazonS3Exception("missing") { StatusCode = HttpStatusCode.NotFound });

        Assert.False(await CreateStore(proxy).ExistsAsync("a.txt", CancellationToken.None));
    }

    [Fact]
    public async Task ExistsRethrowsOtherFailures()
    {
        var proxy = S3ClientProxy.Create();
        proxy.On("GetObjectMetadataAsync", _ => throw new AmazonS3Exception("denied") { StatusCode = HttpStatusCode.Forbidden });

        await Assert.ThrowsAsync<AmazonS3Exception>(() => CreateStore(proxy).ExistsAsync("a.txt", CancellationToken.None));
    }

    [Fact]
    public async Task OpenReadIsNullWhenTheKeyDoesNotExist()
    {
        var proxy = S3ClientProxy.Create();
        proxy.On("GetObjectAsync", _ => throw new AmazonS3Exception("missing") { ErrorCode = "NoSuchKey" });

        Assert.Null(await CreateStore(proxy).OpenReadAsync("a.txt", CancellationToken.None));
    }

    [Fact]
    public async Task ListFollowsPaginationAndToleratesEmptyPages()
    {
        var proxy = S3ClientProxy.Create();
        var pages = new Queue<ListObjectsV2Response>([
            new() { S3Objects = [new S3Object { Key = "p/1" }, new S3Object { Key = "p/2" }], IsTruncated = true, NextContinuationToken = "t1" },
            new() { S3Objects = null, IsTruncated = true, NextContinuationToken = "t2" },
            new() { S3Objects = [new S3Object { Key = "p/3" }], IsTruncated = false }
        ]);
        var tokens = new List<string?>();
        proxy.On("ListObjectsV2Async", args =>
        {
            var request = (ListObjectsV2Request)args[0]!;
            Assert.Equal("bucket", request.BucketName);
            Assert.Equal("p/", request.Prefix);
            tokens.Add(request.ContinuationToken);
            return pages.Dequeue();
        });

        var keys = await CreateStore(proxy).ListKeysAsync("p/", CancellationToken.None);

        Assert.Equal(["p/1", "p/2", "p/3"], keys);
        Assert.Equal([null, "t1", "t2"], tokens);
    }

    [Fact]
    public async Task PutLeavesTheCallerStreamOpen()
    {
        var proxy = S3ClientProxy.Create();
        PutObjectRequest? sent = null;
        proxy.On("PutObjectAsync", args =>
        {
            sent = (PutObjectRequest)args[0]!;
            return new PutObjectResponse();
        });

        await CreateStore(proxy).PutAsync("k.json", new MemoryStream(), "application/json", CancellationToken.None);

        Assert.NotNull(sent);
        Assert.False(sent!.AutoCloseStream);
        Assert.Equal("bucket", sent.BucketName);
        Assert.Equal("application/json", sent.ContentType);
    }

    /// <summary>Fake <see cref="IAmazonS3"/> built with <see cref="DispatchProxy"/>: each handler returns the response object.</summary>
    public class S3ClientProxy : DispatchProxy
    {
        private readonly Dictionary<string, Func<object?[], object>> _handlers = new();

        public static S3ClientProxy Create() => (S3ClientProxy)(object)Create<IAmazonS3, S3ClientProxy>();

        public void On(string method, Func<object?[], object> handler) => _handlers[method] = handler;

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod is null || !_handlers.TryGetValue(targetMethod.Name, out var handler))
                throw new NotSupportedException($"Unexpected call to {targetMethod?.Name}.");

            var returnType = targetMethod.ReturnType;
            try
            {
                var response = handler(args ?? []);
                return typeof(Task).GetMethod(nameof(Task.FromResult))!
                    .MakeGenericMethod(returnType.GetGenericArguments()[0])
                    .Invoke(null, [response]);
            }
            catch (Exception ex)
            {
                return typeof(Task).GetMethod(nameof(Task.FromException), 1, [typeof(Exception)])!
                    .MakeGenericMethod(returnType.GetGenericArguments()[0])
                    .Invoke(null, [ex]);
            }
        }
    }
}
