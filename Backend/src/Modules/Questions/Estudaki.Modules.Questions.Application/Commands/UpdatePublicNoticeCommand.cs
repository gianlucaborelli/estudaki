using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Application.Errors;
using FluentValidation;
using FluentValidation.Results;

namespace Estudaki.Modules.Questions.Application.Commands;

public record UpdatePublicNoticeCommand(PublicNoticeDto PublicNoticeDto) : ICommand<CommandResult>;

public class UpdatePublicNoticeCommandValidator : AbstractValidator<UpdatePublicNoticeCommand>
{
    public UpdatePublicNoticeCommandValidator()
    {
        RuleFor(x => x.PublicNoticeDto.Id).NotEmpty()
            .WithLocalizedMessage(QuestionMessages.PublicNoticeRequired);
    }
}