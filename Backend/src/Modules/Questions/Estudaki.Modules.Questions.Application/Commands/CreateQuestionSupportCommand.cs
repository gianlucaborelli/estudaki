using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Application.Errors;
using Estudaki.Modules.Questions.Application.Validation;
using FluentValidation;

namespace Estudaki.Modules.Questions.Application.Commands;

public record CreateQuestionSupportCommand(QuestionSupportDto QuestionSupportDto, string PublicNoticeId) : ICommand<CommandResult>;

public class CreateQuestionSupportCommandValidator : AbstractValidator<CreateQuestionSupportCommand>
{
    public CreateQuestionSupportCommandValidator()
    {
        RuleFor(x => x.QuestionSupportDto).NotNull()
            .WithLocalizedMessage(QuestionMessages.SupportRequired);
        RuleFor(x => x.QuestionSupportDto.Content).Must(HtmlContent.HasContent)
            .WithLocalizedMessage(QuestionMessages.SupportContentRequired)
            .When(x => x.QuestionSupportDto is not null);
        RuleFor(x => x.PublicNoticeId).NotEmpty()
            .WithLocalizedMessage(QuestionMessages.PublicNoticeRequired);
    }
}