using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Commons.Storage;
using Estudaki.Modules.Questions.Application.Errors;
using FluentValidation;
using Microsoft.AspNetCore.Http;

namespace Estudaki.Modules.Questions.Application.Commands
{
    public record UploadQuestionImagesCommand(IFormFile File, string PublicNoticeId) : ICommand<CommandResult>;

    public class UploadQuestionImagesCommandValidator : AbstractValidator<UploadQuestionImagesCommand>
    {
        /// <summary>Maximum image size: 5 MB.</summary>
        public const long MaxBytes = MaxMegabytes * 1024 * 1024;

        private const int MaxMegabytes = 5;

        /// <summary>Accepted images, by real content. SVG is not accepted: it can carry scripts.</summary>
        public static readonly IReadOnlySet<string> SupportedTypes =
            new HashSet<string> { FileSignature.Png, FileSignature.Jpeg, FileSignature.WebP };

        public UploadQuestionImagesCommandValidator()
        {
            RuleFor(x => x.File)
                .Cascade(CascadeMode.Stop)
                .Must(file => file.Length <= MaxBytes)
                .WithLocalizedMessage(QuestionMessages.ImageTooLarge, MaxMegabytes)
                .Must(file => SupportedTypes.Contains(FileSignature.Detect(file.OpenReadStream()) ?? string.Empty))
                .WithLocalizedMessage(QuestionMessages.ImageTypeInvalid)
                .When(x => x.File is not null);

            RuleFor(x => x.PublicNoticeId).NotEmpty()
                .WithLocalizedMessage(QuestionMessages.PublicNoticeRequired);
            RuleFor(x => x.File).NotNull()
                .WithLocalizedMessage(QuestionMessages.ImageRequired);
        }
    }
}
