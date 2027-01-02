using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Commons.Storage;
using Estudaki.Modules.Questions.Application.Errors;
using FluentValidation;
using Microsoft.AspNetCore.Http;

namespace Estudaki.Modules.Questions.Application.Commands
{
    public record UploadExamFilesCommand(string publicNoticeId, string examId, IFormFile examFile, IFormFile answerKeyFile) : ICommand<CommandResult>;

    public class UploadExamFilesCommandValidator : AbstractValidator<UploadExamFilesCommand>
    {
        /// <summary>Maximum size of each PDF (exam booklet and answer key): 25 MB.</summary>
        public const long MaxBytes = MaxMegabytes * 1024 * 1024;

        private const int MaxMegabytes = 25;

        public UploadExamFilesCommandValidator()
        {
            RuleFor(x => x.examFile).Must(BeAPdfWithinTheLimit)
                .WithLocalizedMessage(QuestionMessages.ExamFileInvalid, MaxMegabytes)
                .When(x => x.examFile is not null);
            RuleFor(x => x.answerKeyFile).Must(BeAPdfWithinTheLimit)
                .WithLocalizedMessage(QuestionMessages.AnswerKeyFileInvalid, MaxMegabytes)
                .When(x => x.answerKeyFile is not null);

            RuleFor(x => x.publicNoticeId).NotEmpty()
                .WithLocalizedMessage(QuestionMessages.PublicNoticeRequired);
            RuleFor(x => x.examId).NotEmpty()
                .WithLocalizedMessage(QuestionMessages.ExamRequired);
            RuleFor(x => x.examFile).NotNull()
                .WithLocalizedMessage(QuestionMessages.ExamFileRequired);
            RuleFor(x => x.answerKeyFile).NotNull()
                .WithLocalizedMessage(QuestionMessages.AnswerKeyFileRequired);
        }

        private static bool BeAPdfWithinTheLimit(IFormFile file)
            => file.Length <= MaxBytes && FileSignature.Detect(file.OpenReadStream()) == FileSignature.Pdf;
    }
}
