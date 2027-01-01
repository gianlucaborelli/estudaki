using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Ai.Application.Interfaces;
using Estudaki.Modules.Ai.Domain.Entities;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace Estudaki.Modules.Ai.Application.Prompts.Complements;

/// <summary>Saves the title and the text of a complement. Whether it is active does not change.</summary>
public sealed record SaveAIPromptComplementCommand(
    string Name, string? Title, string? Content, long? ExpectedRevision, string By) : ICommand<SaveAIPromptResult>;

public sealed class SaveAIPromptComplementCommandValidator : AbstractValidator<SaveAIPromptComplementCommand>
{
    public SaveAIPromptComplementCommandValidator()
    {
        RuleFor(command => command.Title).ComplementTitle();
        RuleFor(command => command.Content).PromptContent();
        RuleFor(command => command.ExpectedRevision).ExpectedRevision();
    }
}

public sealed class SaveAIPromptComplementCommandHandler(
    IValidator<SaveAIPromptComplementCommand> validator,
    IAiRepository prompts,
    IAiConsultationRepository consultations,
    ILogger<SaveAIPromptComplementCommandHandler> logger) : ICommandHandler<SaveAIPromptComplementCommand, SaveAIPromptResult>
{
    public async Task<SaveAIPromptResult> HandleAsync(
        SaveAIPromptComplementCommand command, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        var prompt = await prompts.FindComplementAsync(command.Name, cancellationToken);
        if (prompt is null)
            return Fail(AIPromptErrors.NotFound);

        var expectedRevision = command.ExpectedRevision!.Value;
        if (prompt.Revision != expectedRevision)
            return Fail(AIPromptErrors.Conflict);

        var complement = prompt.Complement!;
        if (await prompts.IsTitleTakenAsync(
                complement.ConsultationType, complement.Category, command.Title!, prompt.Name, cancellationToken))
            return Fail(AIPromptComplementErrors.TitleTaken);

        var fromHash = prompt.EffectiveCurrentHash;
        var outcome = prompt.SaveComplement(command.Title!, command.Content!, command.By, DateTime.UtcNow);
        if (outcome != AIPromptSaveOutcome.Unchanged
            && !await prompts.TryReplaceAsync(prompt, expectedRevision, cancellationToken))
            return Fail(AIPromptErrors.Conflict);

        logger.LogInformation("AI prompt complement {PromptName} of {Category} saved ({Outcome}): {FromHash} -> {ToHash}.",
            prompt.Name, complement.Category, outcome, fromHash, prompt.EffectiveCurrentHash);
        return new SaveAIPromptResult(null, outcome.ToString(),
            await AIPromptCatalog.DetailAsync(prompt, consultations, cancellationToken));
    }

    private static SaveAIPromptResult Fail(string error) => new(error, null, null);
}
