using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Ai.Application.Errors;
using Estudaki.Modules.Ai.Application.Interfaces;
using Estudaki.Modules.Ai.Domain.Entities;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace Estudaki.Modules.Ai.Application.Prompts.Complements;

/// <summary>Registers a complement of a default prompt for one category, at the end of its order.</summary>
public sealed record CreateAIPromptComplementCommand(
    string? Prompt, string? Category, string? Title, string? Content, bool? IsActive, string By) : ICommand<AIPromptComplementResult>;

public sealed class CreateAIPromptComplementCommandValidator : AbstractValidator<CreateAIPromptComplementCommand>
{
    public CreateAIPromptComplementCommandValidator()
    {
        RuleFor(command => command.Category)
            .Must((command, category) => AIPromptComplements.IsValidCategory(command.Prompt, category))
            .WithLocalizedMessage(AiMessages.CategoryInvalid)
            .OverridePropertyName("category");
        RuleFor(command => command.Title).ComplementTitle();
        RuleFor(command => command.Content).PromptContent();
        RuleFor(command => command.IsActive)
            .NotNull().WithLocalizedMessage(AiMessages.ActiveStateRequired)
            .OverridePropertyName("isActive");
    }
}

/// <remarks>Allowed without a default prompt in use: the complement waits for it.</remarks>
public sealed class CreateAIPromptComplementCommandHandler(
    IValidator<CreateAIPromptComplementCommand> validator,
    IAiRepository prompts,
    ILogger<CreateAIPromptComplementCommandHandler> logger)
    : ICommandHandler<CreateAIPromptComplementCommand, AIPromptComplementResult>
{
    public async Task<AIPromptComplementResult> HandleAsync(
        CreateAIPromptComplementCommand command, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        if (AIPromptCatalog.TypeOf(command.Prompt) is not { } type)
            return AIPromptComplementResult.Fail(AIPromptErrors.NotFound);
        if (await prompts.IsTitleTakenAsync(type, command.Category!, command.Title!, null, cancellationToken))
            return AIPromptComplementResult.Fail(AIPromptComplementErrors.TitleTaken);

        var complement = AIPrompt.CreateComplement(command.Prompt!, type, command.Category!, command.Title!, command.Content!,
            command.IsActive!.Value, command.By, DateTime.UtcNow);
        await prompts.AddAsync(complement, cancellationToken);

        logger.LogInformation("AI prompt complement {PromptName} of {Category} created (active: {IsActive}): {ToHash}.",
            complement.Name, command.Category, complement.IsActive, complement.EffectiveCurrentHash);
        return new AIPromptComplementResult(null, AIPromptCatalog.ComplementDetail(complement, canDelete: true));
    }
}
