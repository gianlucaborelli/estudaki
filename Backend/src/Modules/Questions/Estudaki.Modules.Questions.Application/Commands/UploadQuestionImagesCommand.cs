using Estudaki.Commons.Core.CQRS;
using FluentValidation;
using Microsoft.AspNetCore.Http;

namespace Estudaki.Modules.Questions.Application.Commands
{
    public record UploadQuestionImagesCommand(IFormFile File, string PublicNoticeId) : ICommand<CommandResult>;

    public class UploadQuestionImagesCommandValidator : AbstractValidator<UploadQuestionImagesCommand>
    {
        public UploadQuestionImagesCommandValidator()
        {
            RuleFor(x => x.PublicNoticeId).NotEmpty()
                .WithMessage("Public notice ID is required.");
            RuleFor(x => x.File).NotNull()
                .WithMessage("Exam files are required.");
        }
    }
}
