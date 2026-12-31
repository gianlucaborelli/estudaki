using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Ai.Application.Interfaces;
using Estudaki.Modules.Ai.Domain.Entities;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace Estudaki.Modules.Ai.Application.Prompts;

/// <summary>
/// Saves the text and the description of a prompt used by the code. <c>ExpectedRevision</c> is the
/// revision the person started from (0 for a prompt not registered yet).
/// </summary>
public sealed record SaveAIPromptCommand(string Name, string? Content, string? Description, long? ExpectedRevision, string By)
    : ICommand<SaveAIPromptResult>;

/// <summary><c>Error</c> is one of <see cref="AIPromptErrors"/>; otherwise there is an outcome and the saved prompt.</summary>
public sealed record SaveAIPromptResult(string? Error, string? Outcome, AIPromptDetailDto? Prompt);

public sealed class SaveAIPromptCommandValidator : AbstractValidator<SaveAIPromptCommand>
{
    public SaveAIPromptCommandValidator()
    {
        // The errors are answered by field: the names are the ones of the JSON body.
        RuleFor(command => command.Content)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Prompt content is required.")
            .MaximumLength(AIPrompt.MaxContentLength)
            .WithMessage($"Prompt content must be at most {AIPrompt.MaxContentLength} characters long.")
            .OverridePropertyName("content");
        RuleFor(command => command.Description)
            .MaximumLength(AIPrompt.MaxDescriptionLength)
            .WithMessage($"Prompt description must be at most {AIPrompt.MaxDescriptionLength} characters long.")
            .OverridePropertyName("description");
        RuleFor(command => command.ExpectedRevision)
            .Must(revision => revision >= 0).WithMessage("Expected revision is required and cannot be negative.")
            .OverridePropertyName("expectedRevision");
    }
}

public sealed class SaveAIPromptCommandHandler(
    IValidator<SaveAIPromptCommand> validator,
    IAiRepository prompts,
    ILogger<SaveAIPromptCommandHandler> logger) : ICommandHandler<SaveAIPromptCommand, SaveAIPromptResult>
{
    public async Task<SaveAIPromptResult> HandleAsync(SaveAIPromptCommand command, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        var prompt = await prompts.FindByNameAsync(command.Name, cancellationToken);
        if (!AiConsultationPrompts.IsKnown(command.Name))
            return Fail(prompt is null ? AIPromptErrors.NotFound : AIPromptErrors.ReadOnly);

        var expectedRevision = command.ExpectedRevision!.Value;
        if ((prompt?.Revision ?? 0) != expectedRevision)
            return Fail(AIPromptErrors.Conflict);

        var fromHash = prompt?.EffectiveCurrentHash;
        AIPromptSaveOutcome outcome;
        if (prompt is null)
        {
            prompt = AIPrompt.Create(command.Name, command.Content!, command.Description, command.By, DateTime.UtcNow);
            outcome = AIPromptSaveOutcome.Created;
            await prompts.AddAsync(prompt, cancellationToken);
        }
        else
        {
            outcome = prompt.Save(command.Content!, command.Description, command.By, DateTime.UtcNow);
            if (outcome != AIPromptSaveOutcome.Unchanged
                && !await prompts.TryReplaceAsync(prompt, expectedRevision, cancellationToken))
                return Fail(AIPromptErrors.Conflict);
        }

        logger.LogInformation("AI prompt {PromptName} saved ({Outcome}): {FromHash} -> {ToHash}.",
            prompt.Name, outcome, fromHash, prompt.EffectiveCurrentHash);
        return new SaveAIPromptResult(null, outcome.ToString(), AIPromptCatalog.Detail(prompt.Name, prompt));
    }

    private static SaveAIPromptResult Fail(string error) => new(error, null, null);
}
