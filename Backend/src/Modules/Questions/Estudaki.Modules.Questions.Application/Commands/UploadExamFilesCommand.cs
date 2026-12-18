using Estudaki.Commons.Core.CQRS;
using FluentValidation;
using Microsoft.AspNetCore.Http;

namespace Estudaki.Modules.Questions.Application.Commands
{
    public record UploadExamFilesCommand(string publicNoticeId, string examId, IFormFile examFile, IFormFile answerKeyFile) : ICommand<CommandResult>;

    public class UploadExamFilesCommandValidator : AbstractValidator<UploadExamFilesCommand>
    {
        public UploadExamFilesCommandValidator()
        {
            RuleFor(x => x.publicNoticeId).NotEmpty()
                .WithMessage("Public notice ID is required.");
            RuleFor(x => x.examId).NotEmpty()
                .WithMessage("Exam ID is required.");
            RuleFor(x => x.examFile).NotNull()
                .WithMessage("Exam file is required.");
            RuleFor(x => x.answerKeyFile).NotNull()
                .WithMessage("Answer key file is required.");
        }
    }
}
