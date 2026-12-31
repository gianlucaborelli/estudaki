using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Ai.Application.Interfaces;
using Estudaki.Modules.Ai.Domain.Entities;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace Estudaki.Modules.Ai.Application.Prompts;

/// <summary>Puts an old version of a prompt back in use.</summary>
public sealed record RevertAIPromptCommand(string Name, string? Hash, long? ExpectedRevision, string By)
    : ICommand<RevertAIPromptResult>;

/// <summary><c>Error</c> is one of <see cref="AIPromptErrors"/>; otherwise there is the prompt after the change.</summary>
public sealed record RevertAIPromptResult(string? Error, AIPromptDetailDto? Prompt);

public sealed class RevertAIPromptCommandValidator : AbstractValidator<RevertAIPromptCommand>
{
    public RevertAIPromptCommandValidator()
    {
        RuleFor(command => command.Hash)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Version hash is required.")
            .Matches(@"\A[0-9a-f]{64}\z").WithMessage("Version hash must be a lowercase SHA-256.")
            .OverridePropertyName("hash");
        RuleFor(command => command.ExpectedRevision)
            .Must(revision => revision >= 0).WithMessage("Expected revision is required and cannot be negative.")
            .OverridePropertyName("expectedRevision");
    }
}

public sealed class RevertAIPromptCommandHandler(
    IValidator<RevertAIPromptCommand> validator,
    IAiRepository prompts,
    ILogger<RevertAIPromptCommandHandler> logger) : ICommandHandler<RevertAIPromptCommand, RevertAIPromptResult>
{
    public async Task<RevertAIPromptResult> HandleAsync(RevertAIPromptCommand command, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        var prompt = await prompts.FindByNameAsync(command.Name, cancellationToken);
        if (prompt is null)
            return Fail(AiConsultationPrompts.IsKnown(command.Name) ? AIPromptErrors.VersionNotFound : AIPromptErrors.NotFound);
        if (!AiConsultationPrompts.IsKnown(command.Name))
            return Fail(AIPromptErrors.ReadOnly);

        var expectedRevision = command.ExpectedRevision!.Value;
        if (prompt.Revision != expectedRevision)
            return Fail(AIPromptErrors.Conflict);

        var fromHash = prompt.EffectiveCurrentHash;
        var outcome = prompt.Revert(command.Hash!, command.By, DateTime.UtcNow);
        if (outcome == AIPromptRevertOutcome.VersionNotFound)
            return Fail(AIPromptErrors.VersionNotFound);
        if (outcome == AIPromptRevertOutcome.AlreadyCurrent)
            return Fail(AIPromptErrors.AlreadyCurrent);
        if (!await prompts.TryReplaceAsync(prompt, expectedRevision, cancellationToken))
            return Fail(AIPromptErrors.Conflict);

        logger.LogInformation("AI prompt {PromptName} saved ({Outcome}): {FromHash} -> {ToHash}.",
            prompt.Name, outcome, fromHash, prompt.EffectiveCurrentHash);
        return new RevertAIPromptResult(null, AIPromptCatalog.Detail(prompt.Name, prompt));
    }

    private static RevertAIPromptResult Fail(string error) => new(error, null);
}
