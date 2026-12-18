using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Domain.ValueObjects;
using FluentValidation;
using FluentValidation.Results;

namespace Estudaki.Modules.Questions.Application.Commands;

public record CreateAreaCommand(string Name, AreaType Type) : ICommand<CommandResult>;

public class CreateAreaCommandValidator : AbstractValidator<CreateAreaCommand>
{
    public CreateAreaCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .WithMessage("Area name is required.")
            .MaximumLength(120)
            .WithMessage("Area name must be at most 120 characters long.");

        RuleFor(x => x.Type)
            .IsInEnum()
            .WithMessage("Area type is invalid.");
    }
}
