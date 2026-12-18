using Estudaki.Commons.Storage.Internal;
using FluentValidation;

namespace Estudaki.Commons.Storage.Files;

/// <summary>
/// Request to download every chunk of a file. Its fields match the parameters of
/// <see cref="IFileStorage.GetFileChunksAsync(Stream, string, string, string, CancellationToken)"/>.
/// </summary>
public sealed class FileStorageGetRequest
{
    public Stream? Stream { get; set; }

    public string SchemaName { get; set; } = string.Empty;

    public string TypeName { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;

    public bool IsValid(out string message)
    {
        var result = new Validator().Validate(this);
        message = result.IsValid ? string.Empty : StorageKey.Errors(result);
        return result.IsValid;
    }

    private sealed class Validator : AbstractValidator<FileStorageGetRequest>
    {
        public Validator()
        {
            RuleFor(x => x.Stream)
                .NotNull()
                .WithMessage("{PropertyName} is required.")
                .Must(stream => stream!.CanWrite)
                .When(x => x.Stream is not null)
                .WithMessage("{PropertyName} must be open for writing.");

            RuleFor(x => x.SchemaName).MustBeKeySegment();
            RuleFor(x => x.TypeName).MustBeKeySegment();
            RuleFor(x => x.Id).MustBeKeySegment();
        }
    }
}
