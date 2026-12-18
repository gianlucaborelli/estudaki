using Estudaki.Commons.Core.CQRS;
using FluentValidation;

namespace Estudaki.Modules.Ai.Application.Commands;

public record CreateAIPromptCommand(string Name, string Content, string? Description) : ICommand<CommandResult>;

public class CreateAIPromptCommandValidator : AbstractValidator<CreateAIPromptCommand>
{
    public CreateAIPromptCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .WithMessage("Prompt name is required.")
            .MaximumLength(120)
            .WithMessage("Prompt name must be at most 120 characters long.")
            .Matches("^[a-z0-9-]+$")
            .WithMessage("Prompt name must contain only lowercase letters, numbers and hyphens (e.g. \"review-question\").");

        RuleFor(x => x.Content)
            .NotEmpty()
            .WithMessage("Prompt content is required.");
    }
}
