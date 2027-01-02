using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Ai.Application.Errors;
using Estudaki.Modules.Ai.Application.Interfaces;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace Estudaki.Modules.Ai.Application.Prompts.Complements;

/// <summary>Turns a complement on or off, without a new version.</summary>
public sealed record SetAIPromptComplementActiveCommand(string Name, bool? IsActive, long? ExpectedRevision)
    : ICommand<AIPromptComplementResult>;

public sealed class SetAIPromptComplementActiveCommandValidator : AbstractValidator<SetAIPromptComplementActiveCommand>
{
    public SetAIPromptComplementActiveCommandValidator()
    {
        RuleFor(command => command.IsActive)
            .NotNull().WithLocalizedMessage(AiMessages.ActiveStateRequired)
            .OverridePropertyName("isActive");
        RuleFor(command => command.ExpectedRevision).ExpectedRevision();
    }
}

public sealed class SetAIPromptComplementActiveCommandHandler(
    IValidator<SetAIPromptComplementActiveCommand> validator,
    IAiRepository prompts,
    IAiConsultationRepository consultations,
    ILogger<SetAIPromptComplementActiveCommandHandler> logger)
    : ICommandHandler<SetAIPromptComplementActiveCommand, AIPromptComplementResult>
{
    public async Task<AIPromptComplementResult> HandleAsync(
        SetAIPromptComplementActiveCommand command, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        var prompt = await prompts.FindComplementAsync(command.Name, cancellationToken);
        if (prompt is null)
            return AIPromptComplementResult.Fail(AIPromptErrors.NotFound);

        var expectedRevision = command.ExpectedRevision!.Value;
        if (prompt.Revision != expectedRevision)
            return AIPromptComplementResult.Fail(AIPromptErrors.Conflict);

        if (prompt.SetActive(command.IsActive!.Value, DateTime.UtcNow))
        {
            if (!await prompts.TryReplaceAsync(prompt, expectedRevision, cancellationToken))
                return AIPromptComplementResult.Fail(AIPromptErrors.Conflict);
            logger.LogInformation("AI prompt complement {PromptName} of {Category} changed (active: {IsActive}).",
                prompt.Name, prompt.Complement!.Category, prompt.IsActive);
        }

        return new AIPromptComplementResult(null, await AIPromptCatalog.DetailAsync(prompt, consultations, cancellationToken));
    }
}
