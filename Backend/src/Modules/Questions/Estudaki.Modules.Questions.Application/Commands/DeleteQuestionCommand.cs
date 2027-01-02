using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.Errors;
using FluentValidation;
using FluentValidation.Results;

namespace Estudaki.Modules.Questions.Application.Commands;

public record DeleteQuestionCommand(string QuestionId, string ExamId) : ICommand<CommandResult>;

public class DeleteQuestionCommandValidator : AbstractValidator<DeleteQuestionCommand>
{
    public DeleteQuestionCommandValidator()
    {
        RuleFor(x => x.QuestionId).NotNull().WithLocalizedMessage(QuestionMessages.QuestionRequired);
        RuleFor(x => x.ExamId).NotNull().WithLocalizedMessage(QuestionMessages.ExamRequired);
    }
}
