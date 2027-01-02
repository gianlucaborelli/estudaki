using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Application.Errors;
using FluentValidation;
using FluentValidation.Results;

namespace Estudaki.Modules.Questions.Application.Commands;

public record AddExistingQuestionIntoExamCommand(QuestionDto Question, string ExamId) : ICommand<CommandResult>;

public class AddExistingQuestionIntoExamCommandValidator : AbstractValidator<AddExistingQuestionIntoExamCommand>
{
    public AddExistingQuestionIntoExamCommandValidator()
    {
        RuleFor(x => x.Question).NotNull().WithLocalizedMessage(QuestionMessages.QuestionRequired);
        RuleFor(x => x.Question.QuestionId).NotEmpty().WithLocalizedMessage(QuestionMessages.QuestionRequired)
            .When(x => x.Question is not null);
        RuleFor(x => x.ExamId).NotEmpty().WithLocalizedMessage(QuestionMessages.ExamRequired);
    }
}
