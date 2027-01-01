using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Ai.Application.Interfaces;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace Estudaki.Modules.Ai.Application.Prompts.Complements;

/// <summary>Deletes a complement that no consultation has used.</summary>
public sealed record DeleteAIPromptComplementCommand(string Name, long? ExpectedRevision) : ICommand<DeleteAIPromptComplementResult>;

public sealed record DeleteAIPromptComplementResult(string? Error);

public sealed class DeleteAIPromptComplementCommandValidator : AbstractValidator<DeleteAIPromptComplementCommand>
{
    public DeleteAIPromptComplementCommandValidator()
        => RuleFor(command => command.ExpectedRevision).ExpectedRevision();
}

/// <remarks>
/// The uses are in Postgres and the complement in MongoDB, without a common transaction: a consultation
/// that reads the complement and records its use between the count and the delete loses only the history
/// of the complement. Its title, version and exact text stay in the record (research R12).
/// </remarks>
public sealed class DeleteAIPromptComplementCommandHandler(
    IValidator<DeleteAIPromptComplementCommand> validator,
    IAiRepository prompts,
    IAiConsultationRepository consultations,
    ILogger<DeleteAIPromptComplementCommandHandler> logger)
    : ICommandHandler<DeleteAIPromptComplementCommand, DeleteAIPromptComplementResult>
{
    public async Task<DeleteAIPromptComplementResult> HandleAsync(
        DeleteAIPromptComplementCommand command, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        var prompt = await prompts.FindComplementAsync(command.Name, cancellationToken);
        if (prompt is null)
            return new DeleteAIPromptComplementResult(AIPromptErrors.NotFound);
        if (await consultations.WasUsedAsync(prompt, cancellationToken))
            return new DeleteAIPromptComplementResult(AIPromptComplementErrors.AlreadyUsed);
        if (!await prompts.TryDeleteAsync(prompt.Id, command.ExpectedRevision!.Value, cancellationToken))
            return new DeleteAIPromptComplementResult(AIPromptErrors.Conflict);

        logger.LogInformation("AI prompt complement {PromptName} of {Category} deleted.", prompt.Name, prompt.Complement!.Category);
        return new DeleteAIPromptComplementResult(null);
    }
}
