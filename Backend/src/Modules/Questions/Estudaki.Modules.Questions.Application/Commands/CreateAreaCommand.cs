using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Questions.Application.Errors;
using Estudaki.Modules.Questions.Domain.ValueObjects;
using FluentValidation;
using FluentValidation.Results;

namespace Estudaki.Modules.Questions.Application.Commands;

public record CreateAreaCommand(string Name, AreaType Type) : ICommand<CommandResult>;

public class CreateAreaCommandValidator : AbstractValidator<CreateAreaCommand>
{
    internal const int MaximumNameLength = 120;

    public CreateAreaCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .WithLocalizedMessage(QuestionMessages.AreaNameRequired)
            .MaximumLength(MaximumNameLength)
            .WithLocalizedMessage(QuestionMessages.AreaNameTooLong, MaximumNameLength);

        RuleFor(x => x.Type)
            .IsInEnum()
            .WithLocalizedMessage(QuestionMessages.AreaTypeInvalid);
    }
}
