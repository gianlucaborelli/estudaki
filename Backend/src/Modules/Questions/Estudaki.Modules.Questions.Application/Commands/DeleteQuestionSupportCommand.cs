using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.Errors;
using FluentValidation;
using FluentValidation.Results;

namespace Estudaki.Modules.Questions.Application.Commands;

public record DeleteQuestionSupportCommand(string QuestionSupportId) : ICommand<CommandResult>;

public class DeleteQuestionSupportCommandValidator : AbstractValidator<DeleteQuestionSupportCommand>
{
    public DeleteQuestionSupportCommandValidator()
    {
        RuleFor(x => x.QuestionSupportId)
            .NotEmpty().WithLocalizedMessage(QuestionMessages.SupportRequired);
    }
}
