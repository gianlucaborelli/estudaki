using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Application.Errors;
using Estudaki.Modules.Questions.Application.Validation;
using FluentValidation;

namespace Estudaki.Modules.Questions.Application.Commands;

public record UpdateQuestionSupportCommand(QuestionSupportDto QuestionSupport) : ICommand<CommandResult>;

public class UpdateQuestionSupportCommandValidator : AbstractValidator<UpdateQuestionSupportCommand>
{
    public UpdateQuestionSupportCommandValidator()
    {
        RuleFor(x => x.QuestionSupport).NotNull()
            .WithLocalizedMessage(QuestionMessages.SupportRequired);
        When(x => x.QuestionSupport is not null, () =>
        {
            RuleFor(x => x.QuestionSupport.Id).NotEmpty()
                .WithLocalizedMessage(QuestionMessages.SupportRequired);
            RuleFor(x => x.QuestionSupport.Content).Must(HtmlContent.HasContent)
                .WithLocalizedMessage(QuestionMessages.SupportContentRequired);
        });
    }
}