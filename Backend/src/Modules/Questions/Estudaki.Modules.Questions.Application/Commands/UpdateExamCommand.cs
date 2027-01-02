using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.Errors;
using Estudaki.Modules.Questions.Domain.Entities;
using FluentValidation;
using FluentValidation.Results;

namespace Estudaki.Modules.Questions.Application.Commands;

public record UpdateExamCommand(Exam Exam) : ICommand<CommandResult>;

public class UpdateExamCommandValidator : AbstractValidator<UpdateExamCommand>
{
    public UpdateExamCommandValidator()
    {
        RuleFor(x => x.Exam.Id).NotEmpty()
            .WithLocalizedMessage(QuestionMessages.ExamRequired);
    }
}