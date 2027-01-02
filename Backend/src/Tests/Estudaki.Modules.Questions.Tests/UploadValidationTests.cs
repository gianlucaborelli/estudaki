using System.Text;
using Estudaki.Api.Controllers.Backoffice;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Models;
using Estudaki.Commons.Storage;
using Estudaki.Commons.Storage.Files;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Estudaki.Modules.Questions.Application.Commands;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Tests.Fakes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>
/// Issue #9 (principle VI): uploads are validated by their real content (file signature) and size;
/// SVG is not accepted; an unsupported file answers 400.
/// </summary>
public class UploadValidationTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46];
    private static readonly byte[] WebP = [.. "RIFF"u8, 0x24, 0, 0, 0, .. "WEBPVP8 "u8];
    private static readonly byte[] Pdf = [.. "%PDF-1.7\n"u8];
    private static readonly byte[] Svg = Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>");

    private static IFormFile File(byte[] content, string contentType, string name = "file", long? length = null)
    {
        var stream = new MemoryStream(content);
        return new FormFile(stream, 0, length ?? content.Length, name, name) { Headers = new HeaderDictionary(), ContentType = contentType };
    }

    [Theory]
    [InlineData("png", "image/png")]
    [InlineData("jpeg", "image/jpeg")]
    [InlineData("webp", "image/webp")]
    [InlineData("pdf", "application/pdf")]
    public void DetectsTheRealTypeFromTheSignature(string kind, string expected)
    {
        var bytes = kind switch { "png" => Png, "jpeg" => Jpeg, "webp" => WebP, _ => Pdf };

        Assert.Equal(expected, FileSignature.Detect(new MemoryStream(bytes)));
    }

    [Fact]
    public void UnknownContentIsNotDetected()
    {
        Assert.Null(FileSignature.Detect(new MemoryStream(Svg)));
        Assert.Null(FileSignature.Detect(new MemoryStream([])));
    }

    [Fact]
    public void DetectionLeavesTheStreamAtTheStart()
    {
        var stream = new MemoryStream(Png);

        FileSignature.Detect(stream);

        Assert.Equal(0, stream.Position);
    }

    [Theory]
    [InlineData("png")]
    [InlineData("jpeg")]
    [InlineData("webp")]
    public void AcceptsSupportedImages(string kind)
    {
        var bytes = kind switch { "png" => Png, "jpeg" => Jpeg, _ => WebP };
        var result = new UploadQuestionImagesCommandValidator().Validate(
            new UploadQuestionImagesCommand(File(bytes, "image/" + kind), "notice"));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void RejectsSvgEvenWhenDeclaredAsAnImage()
    {
        var result = new UploadQuestionImagesCommandValidator().Validate(
            new UploadQuestionImagesCommand(File(Svg, "image/png"), "notice"));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void RejectsImagesOverTheSizeLimit()
    {
        var result = new UploadQuestionImagesCommandValidator().Validate(
            new UploadQuestionImagesCommand(File(Png, "image/png", length: UploadQuestionImagesCommandValidator.MaxBytes + 1), "notice"));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void ExamFilesMustBePdfs()
    {
        var validator = new UploadExamFilesCommandValidator();

        Assert.True(validator.Validate(new UploadExamFilesCommand("n", "e", File(Pdf, "application/pdf"), File(Pdf, "application/pdf"))).IsValid);
        Assert.False(validator.Validate(new UploadExamFilesCommand("n", "e", File(Png, "application/pdf"), File(Pdf, "application/pdf"))).IsValid);
        Assert.False(validator.Validate(new UploadExamFilesCommand("n", "e", File(Pdf, "application/pdf"), File(Svg, "application/pdf"))).IsValid);
    }

    [Fact]
    public void RejectsExamFilesOverTheSizeLimit()
    {
        var tooLarge = File(Pdf, "application/pdf", length: UploadExamFilesCommandValidator.MaxBytes + 1);

        Assert.False(new UploadExamFilesCommandValidator()
            .Validate(new UploadExamFilesCommand("n", "e", tooLarge, File(Pdf, "application/pdf"))).IsValid);
    }

    [Fact]
    public async Task StoresImagesWithTheDetectedTypeNotTheDeclaredOne()
    {
        var notices = new FakePublicNoticeRepository();
        notices.Add(new PublicNotice { Id = "notice" });
        var storage = new RecordingStorage();
        var handler = new UploadQuestionImagesCommandHandler(new UploadQuestionImagesCommandValidator(), notices, storage);

        var result = await handler.HandleAsync(new UploadQuestionImagesCommand(File(Png, "image/jpeg"), "notice"));

        Assert.True(result.Success);
        Assert.EndsWith(".png", storage.FileName);
        Assert.Equal("image/png", storage.ContentType);
    }

    [Fact]
    public async Task ImageUploadAnswers400WhenTheFileIsNotSupported()
    {
        var controller = new ExamsController(new FailingCommandDispatcher(), new UnusedQueryDispatcher());

        var response = await controller.UploadImagensFromPublicNoticeId("notice", File(Svg, "image/png"));

        Assert.Equal("validation.failed", Assert.IsType<ApiErrorResult>(response).Definition.Code);
    }

    [Fact]
    public async Task ExamFilesUploadAnswers400WhenTheFileIsNotSupported()
    {
        var controller = new ExamsController(new FailingCommandDispatcher(), new UnusedQueryDispatcher());

        var response = await controller.UploadExamFiles("notice", "exam",
            new UploadExamFilesCommand("", "", File(Svg, "application/pdf"), File(Pdf, "application/pdf")));

        Assert.Equal("validation.failed", Assert.IsType<ApiErrorResult>(response).Definition.Code);
    }

    private sealed class RecordingStorage : IFileStorage
    {
        public string? FileName { get; private set; }
        public string? ContentType { get; private set; }

        public Task<ServiceResponse<string>> UploadAsync(string key, Stream stream, string contentType, CancellationToken cancellationToken = default)
        {
            FileName = key;
            ContentType = contentType;
            return Task.FromResult(ServiceResponse<string>.Ok(key));
        }

        public string GetPublicUrl(string key) => "https://storage/" + key;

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
        public Task<ServiceResponse<bool>> ExistsAsync(string key, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ServiceResponse> DeleteAsync(string key, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ServiceResponse<IReadOnlyList<string>>> ListKeysAsync(string prefix, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ServiceResponse<string>> CopyAsync(string sourceKey, string destinationKey, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ServiceResponse<string>> MoveAsync(string sourceKey, string destinationKey, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    /// <summary>Runs the real validators, as the command pipeline would, and returns their result.</summary>
    private sealed class FailingCommandDispatcher : ICommandDispatcher
    {
        public Task DispatchAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
            where TCommand : ICommand => throw new NotSupportedException();

        public async Task<TResult> DispatchAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
            where TCommand : ICommand<TResult>
        {
            var notices = new FakePublicNoticeRepository();
            notices.Add(new PublicNotice { Id = "notice" });
            object result = command switch
            {
                UploadQuestionImagesCommand images => await new UploadQuestionImagesCommandHandler(
                    new UploadQuestionImagesCommandValidator(), notices, new RecordingStorage()).HandleAsync(images, cancellationToken),
                UploadExamFilesCommand exam => await new UploadExamFilesCommandHandler(
                    new UploadExamFilesCommandValidator(), notices, new FakeQuestionRepository(), new RecordingStorage()).HandleAsync(exam, cancellationToken),
                _ => throw new NotSupportedException()
            };
            return (TResult)result;
        }
    }

    private sealed class UnusedQueryDispatcher : IQueryDispatcher
    {
        public Task<TResult> DispatchAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default)
            where TQuery : IQuery<TResult> => throw new NotSupportedException();
    }
}
