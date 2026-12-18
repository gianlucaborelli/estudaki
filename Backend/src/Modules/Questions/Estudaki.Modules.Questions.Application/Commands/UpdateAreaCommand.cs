using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Domain.ValueObjects;
using FluentValidation;
using FluentValidation.Results;

namespace Estudaki.Modules.Questions.Application.Commands;

public record UpdateAreaCommand(string Id, string Name, AreaType Type) : ICommand<CommandResult>;

public class UpdateAreaCommandValidator : AbstractValidator<UpdateAreaCommand>
{
    public UpdateAreaCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Area ID is required.");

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
