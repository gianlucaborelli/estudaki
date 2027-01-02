using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.DTOs;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Application.Errors;
using FluentValidation;
using FluentValidation.Results;

namespace Estudaki.Modules.Questions.Application.Commands.CreateNewPublicNotice;

public record CreateNewPublicNoticeCommand(PublicNoticeDto PublicNotice, ExamExtractionDto ExamExtraction) : ICommand<CommandResult>;

public class CreateNewPublicNoticeCommandValidator : AbstractValidator<CreateNewPublicNoticeCommand>
{
    public CreateNewPublicNoticeCommandValidator()
    {
        RuleFor(x => x.PublicNotice).NotNull().WithLocalizedMessage(QuestionMessages.PublicNoticeRequired);
        RuleFor(x => x.ExamExtraction).NotNull().WithLocalizedMessage(QuestionMessages.ExtractionRequired);
    }
}
