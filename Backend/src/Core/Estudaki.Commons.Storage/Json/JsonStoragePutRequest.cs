using Estudaki.Commons.Storage.Internal;
using FluentValidation;

namespace Estudaki.Commons.Storage.Json;

/// <summary>
/// Request to upload a JSON document from a stream. Its fields match the parameters of
/// <see cref="IJsonStorage.PutJsonFileAsync(Stream, string, string, string, string, CancellationToken)"/>.
/// </summary>
public sealed class JsonStoragePutRequest
{
    public Stream? Stream { get; set; }

    public string SchemaName { get; set; } = string.Empty;

    public string TypeName { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;

    public string ChunkName { get; set; } = IJsonStorage.DefaultChunkName;

    public bool IsValid(out string message)
    {
        var result = new Validator().Validate(this);
        message = result.IsValid ? string.Empty : StorageKey.Errors(result);
        return result.IsValid;
    }

    private sealed class Validator : AbstractValidator<JsonStoragePutRequest>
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
        }
    }
}
