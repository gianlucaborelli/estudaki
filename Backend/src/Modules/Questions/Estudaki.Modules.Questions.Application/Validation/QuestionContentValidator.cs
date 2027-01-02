using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Application.Errors;
using FluentValidation;

namespace Estudaki.Modules.Questions.Application.Validation;

/// <summary>
/// The least a question needs to be saved. Type, areas and the number of choices are not checked:
/// old questions may be incomplete and still have to be edited.
/// </summary>
internal sealed class QuestionContentValidator : AbstractValidator<QuestionDto>
{
    public QuestionContentValidator()
    {
        RuleFor(x => x.QuestionNumber).GreaterThan(0).WithLocalizedMessage(QuestionMessages.QuestionNumberInvalid);
        RuleFor(x => x.Statement).Must(HtmlContent.HasContent).WithLocalizedMessage(QuestionMessages.StatementRequired);
        RuleForEach(x => x.Choices).ChildRules(choice =>
            choice.RuleFor(x => x.Explanation).Must(HtmlContent.HasContent)
                .WithLocalizedMessage(QuestionMessages.ChoiceRequired));
    }
}
