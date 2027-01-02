using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Ai.Application.Errors;
using Estudaki.Modules.Ai.Application.Interfaces;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace Estudaki.Modules.Ai.Application.Prompts.Complements;

/// <summary>Sets the order of the complements of a category; <c>Names</c> must have all of them, active or not.</summary>
public sealed record ReorderAIPromptComplementsCommand(
    string? Prompt, string? Category, IReadOnlyList<string>? Names, long? ExpectedRevision) : ICommand<ReorderAIPromptComplementsResult>;

public sealed record ReorderAIPromptComplementsResult(string? Error, AIPromptComplementCategoryDto? Category);

public sealed class ReorderAIPromptComplementsCommandValidator : AbstractValidator<ReorderAIPromptComplementsCommand>
{
    public ReorderAIPromptComplementsCommandValidator()
    {
        RuleFor(command => command.Category)
            .Must((command, category) => AIPromptComplements.IsValidCategory(command.Prompt, category))
            .WithLocalizedMessage(AiMessages.CategoryInvalid)
            .OverridePropertyName("category");
        RuleFor(command => command.Names)
            .Must(names => names is not null && names.All(name => name is not null)).WithLocalizedMessage(AiMessages.ComplementNamesRequired)
            .OverridePropertyName("names");
        RuleFor(command => command.ExpectedRevision).ExpectedRevision();
    }
}

public sealed class ReorderAIPromptComplementsCommandHandler(
    IValidator<ReorderAIPromptComplementsCommand> validator,
    IAiRepository prompts,
    IAIPromptComplementOrderRepository orders,
    ILogger<ReorderAIPromptComplementsCommandHandler> logger)
    : ICommandHandler<ReorderAIPromptComplementsCommand, ReorderAIPromptComplementsResult>
{
    public async Task<ReorderAIPromptComplementsResult> HandleAsync(
        ReorderAIPromptComplementsCommand command, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        if (AIPromptCatalog.TypeOf(command.Prompt) is not { } type)
            return Fail(AIPromptErrors.NotFound);

        var complements = await prompts.GetComplementsAsync(type, command.Category, cancellationToken);
        var order = await orders.GetAsync(type, command.Category!, cancellationToken);
        var expectedRevision = command.ExpectedRevision!.Value;

        // Somebody else created, deleted or reordered: the person must see the current list first.
        var current = complements.Select(complement => complement.Name).Order(StringComparer.Ordinal);
        if (order.Revision != expectedRevision || !current.SequenceEqual(command.Names!.Order(StringComparer.Ordinal)))
            return Fail(AIPromptComplementErrors.OrderConflict);

        order.Reorder(command.Names!);
        if (!await orders.TrySaveAsync(order, expectedRevision, cancellationToken))
            return Fail(AIPromptComplementErrors.OrderConflict);

        logger.LogInformation("AI prompt complements of {PromptName} for {Category} reordered: {ComplementNames}.",
            command.Prompt, command.Category, order.Names);
        return new ReorderAIPromptComplementsResult(null, AIPromptComplements.ToCategory(command.Category!, order, complements));
    }

    private static ReorderAIPromptComplementsResult Fail(string error) => new(error, null);
}
