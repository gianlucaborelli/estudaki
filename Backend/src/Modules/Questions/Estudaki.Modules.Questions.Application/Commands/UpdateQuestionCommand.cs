using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Application.Errors;
using Estudaki.Modules.Questions.Application.Validation;
using FluentValidation;
using FluentValidation.Results;

namespace Estudaki.Modules.Questions.Application.Commands;

/// <param name="Question">The new content; its <c>IsReviewed</c> is ignored, as it may be outdated.</param>
/// <param name="Reviewed">Marks (true) or unmarks (false) the question as reviewed; null keeps the current mark.</param>
public record UpdateQuestionCommand(QuestionDto Question, bool? Reviewed = null): ICommand<CommandResult>;

public class UpdateQuestionCommandValidator : AbstractValidator<UpdateQuestionCommand>
{
    public UpdateQuestionCommandValidator()
    {
        RuleFor(x => x.Question).NotNull().WithLocalizedMessage(QuestionMessages.QuestionRequired);
        RuleFor(x => x.Question).SetValidator(new QuestionContentValidator()).When(x => x.Question is not null);
    }
}