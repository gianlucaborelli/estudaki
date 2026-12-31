using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.DTOs;
using FluentValidation;

namespace Estudaki.Modules.Questions.Application.Commands;

/// <param name="Question">The content; its <c>IsReviewed</c> is ignored.</param>
/// <param name="Reviewed">Marks (true) or unmarks (false) the question as reviewed; null creates it as not reviewed.</param>
public record CreateQuestionCommand(QuestionDto Question, bool? Reviewed = null) : ICommand<CommandResult>;

public class AddNewQuestionIntoExamCommandValidator : AbstractValidator<CreateQuestionCommand>
{
    public AddNewQuestionIntoExamCommandValidator()
    {
        RuleFor(x => x.Question).NotNull().WithMessage("Question cannot be null.");
        RuleFor(x => x.Question.PublicNoticeId).NotEmpty().WithMessage("Public Notice Id cannot be empty.");
        RuleFor(x => x.Question.ExamId).NotEmpty().WithMessage("Exam Id cannot be empty.");
    }
}
