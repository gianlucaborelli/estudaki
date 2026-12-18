using Estudaki.Commons.Core.CQRS;
using FluentValidation;

namespace Estudaki.Modules.Ai.Application.Commands;

public record UpdateAIPromptCommand(string Id, string Content, string? Description) : ICommand<CommandResult>;

public class UpdateAIPromptCommandValidator : AbstractValidator<UpdateAIPromptCommand>
{
    public UpdateAIPromptCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Prompt ID is required.");
        RuleFor(x => x.Content).NotEmpty().WithMessage("Prompt content is required.");
    }
}
