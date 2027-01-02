using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Application.Errors;
using Estudaki.Modules.Questions.Application.Validation;
using FluentValidation;

namespace Estudaki.Modules.Questions.Application.Commands;

/// <param name="Question">The content; its <c>IsReviewed</c> is ignored.</param>
/// <param name="Reviewed">Marks (true) or unmarks (false) the question as reviewed; null creates it as not reviewed.</param>
public record CreateQuestionCommand(QuestionDto Question, bool? Reviewed = null) : ICommand<CommandResult>;

public class AddNewQuestionIntoExamCommandValidator : AbstractValidator<CreateQuestionCommand>
{
    public AddNewQuestionIntoExamCommandValidator()
    {
        RuleFor(x => x.Question).NotNull().WithLocalizedMessage(QuestionMessages.QuestionRequired);
        When(x => x.Question is not null, () =>
        {
            RuleFor(x => x.Question.PublicNoticeId).NotEmpty().WithLocalizedMessage(QuestionMessages.PublicNoticeRequired);
            RuleFor(x => x.Question.ExamId).NotEmpty().WithLocalizedMessage(QuestionMessages.ExamRequired);
            RuleFor(x => x.Question).SetValidator(new QuestionContentValidator());
        });
    }
}
