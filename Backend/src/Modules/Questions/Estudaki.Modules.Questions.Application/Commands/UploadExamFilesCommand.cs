using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Storage;
using FluentValidation;
using Microsoft.AspNetCore.Http;

namespace Estudaki.Modules.Questions.Application.Commands
{
    public record UploadExamFilesCommand(string publicNoticeId, string examId, IFormFile examFile, IFormFile answerKeyFile) : ICommand<CommandResult>;

    public class UploadExamFilesCommandValidator : AbstractValidator<UploadExamFilesCommand>
    {
        /// <summary>Maximum size of each PDF (exam booklet and answer key): 25 MB.</summary>
        public const long MaxBytes = 25 * 1024 * 1024;

        public UploadExamFilesCommandValidator()
        {
            RuleFor(x => x.examFile).Must(BeAPdfWithinTheLimit)
                .WithMessage("Exam file must be a PDF of at most 25 MB.")
                .When(x => x.examFile is not null);
            RuleFor(x => x.answerKeyFile).Must(BeAPdfWithinTheLimit)
                .WithMessage("Answer key file must be a PDF of at most 25 MB.")
                .When(x => x.answerKeyFile is not null);

            RuleFor(x => x.publicNoticeId).NotEmpty()
                .WithMessage("O ID do edital é obrigatório.");
            RuleFor(x => x.examId).NotEmpty()
                .WithMessage("O ID do exame é obrigatório.");
            RuleFor(x => x.examFile).NotNull()
                .WithMessage("O arquivo do exame é obrigatório.");
            RuleFor(x => x.answerKeyFile).NotNull()
                .WithMessage("O arquivo do gabarito é obrigatório.");
        }

        private static bool BeAPdfWithinTheLimit(IFormFile file)
            => file.Length <= MaxBytes && FileSignature.Detect(file.OpenReadStream()) == FileSignature.Pdf;
    }
}
