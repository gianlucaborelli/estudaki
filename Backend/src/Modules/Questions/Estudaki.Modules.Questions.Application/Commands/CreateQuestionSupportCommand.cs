using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.DTOs;
using FluentValidation;

namespace Estudaki.Modules.Questions.Application.Commands;

public record CreateQuestionSupportCommand(QuestionSupportDto QuestionSupportDto, string PublicNoticeId) : ICommand<CommandResult>;

public class CreateQuestionSupportCommandValidator : AbstractValidator<CreateQuestionSupportCommand>
{
    public CreateQuestionSupportCommandValidator()
    {
        RuleFor(x => x.QuestionSupportDto).NotNull()
            .WithMessage("Question support is required.");
        RuleFor(x => x.PublicNoticeId).NotEmpty()
            .WithMessage("Public notice ID is required.");
    }
}