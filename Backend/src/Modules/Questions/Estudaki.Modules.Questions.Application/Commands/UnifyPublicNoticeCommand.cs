using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.Errors;
using FluentValidation;
using FluentValidation.Results;

namespace Estudaki.Modules.Questions.Application.Commands;

public record UnifyPublicNoticeCommand (List<string> PublicNoticeIds) : ICommand<CommandResult>;

public class UnifyPublicNoticeCommandValidator : AbstractValidator<UnifyPublicNoticeCommand>
{
    public UnifyPublicNoticeCommandValidator()
    {
        RuleFor(x => x.PublicNoticeIds)
            .NotEmpty().WithLocalizedMessage(QuestionMessages.PublicNoticeRequired);
    }
}