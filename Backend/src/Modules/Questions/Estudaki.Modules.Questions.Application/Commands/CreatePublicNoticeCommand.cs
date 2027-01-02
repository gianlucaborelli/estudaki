using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Application.Errors;
using FluentValidation;
using FluentValidation.Results;

namespace Estudaki.Modules.Questions.Application.Commands;

public record CreatePublicNoticeCommand(PublicNoticeDto PublicNoticeDto) : ICommand<CommandResult>;

public class CreatePublicNoticeCommandValidator : AbstractValidator<CreatePublicNoticeCommand>
{
    public CreatePublicNoticeCommandValidator()
    {
        RuleFor(x => x.PublicNoticeDto.Id).NotEmpty()
            .WithLocalizedMessage(QuestionMessages.PublicNoticeRequired);
    }
}
