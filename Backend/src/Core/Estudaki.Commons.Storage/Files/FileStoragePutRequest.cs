using Estudaki.Commons.Storage.Internal;
using FluentValidation;

namespace Estudaki.Commons.Storage.Files;

/// <summary>
/// Request to upload a file. Its fields match the parameters of
/// <see cref="IFileStorage.PutFileAsync(Stream, string, string, string, string, string, string, CancellationToken)"/>.
/// </summary>
public sealed class FileStoragePutRequest
{
    public Stream? Stream { get; set; }

    public string SchemaName { get; set; } = string.Empty;

    public string TypeName { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;

    public string ChunkName { get; set; } = IFileStorage.DefaultChunkName;

    /// <summary>File extension, with or without the leading dot.</summary>
    public string FileExtension { get; set; } = IFileStorage.DefaultExtension;

    public string ContentType { get; set; } = IFileStorage.DefaultContentType;

    public bool IsValid(out string message)
    {
        var result = new Validator().Validate(this);
        message = result.IsValid ? string.Empty : StorageKey.Errors(result);
        return result.IsValid;
    }

    private sealed class Validator : AbstractValidator<FileStoragePutRequest>
    {
        public Validator()
        {
            RuleFor(x => x.Stream)
                .NotNull()
                .WithMessage("{PropertyName} is required.")
                .Must(stream => stream!.CanRead)
                .When(x => x.Stream is not null)
                .WithMessage("{PropertyName} must be open for reading.");

            RuleFor(x => x.SchemaName).MustBeKeySegment();
            RuleFor(x => x.TypeName).MustBeKeySegment();
            RuleFor(x => x.Id).MustBeKeySegment();
            RuleFor(x => x.ChunkName).MustBeKeySegment();
            RuleFor(x => x.FileExtension.TrimStart('.')).MustBeKeySegment().OverridePropertyName(nameof(FileExtension));

            RuleFor(x => x.ContentType)
                .NotEmpty()
                .WithMessage("{PropertyName} is required.");
        }
    }
}
