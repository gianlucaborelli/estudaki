using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Ai.Application.Errors;
using FluentValidation;

namespace Estudaki.Modules.Ai.Application.Prompts.Complements;

/// <summary>The exact instructions that a consultation of a category would send to the AI now.</summary>
public sealed record PreviewAIPromptQuery(string? Prompt, string? Category) : IQuery<PreviewAIPromptResult>;

/// <summary><c>Available</c> is false when the default prompt is not in use: the consultations fail.</summary>
public sealed record AIPromptPreviewDto(bool Available, string? Instructions, IReadOnlyList<AssembledComplement> Complements);

public sealed record PreviewAIPromptResult(string? Error, AIPromptPreviewDto? Preview);

public sealed class PreviewAIPromptQueryValidator : AbstractValidator<PreviewAIPromptQuery>
{
    public PreviewAIPromptQueryValidator()
        => RuleFor(query => query.Category)
            .Must((query, category) => AIPromptComplements.IsValidCategory(query.Prompt, category))
            .WithLocalizedMessage(AiMessages.CategoryInvalid)
            .OverridePropertyName("category");
}

public sealed class PreviewAIPromptQueryHandler(IValidator<PreviewAIPromptQuery> validator, AIPromptAssembler assembler)
    : IQueryHandler<PreviewAIPromptQuery, PreviewAIPromptResult>
{
    public async Task<PreviewAIPromptResult> HandleAsync(PreviewAIPromptQuery query, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(query, cancellationToken);

        if (AIPromptCatalog.TypeOf(query.Prompt) is not { } type)
            return new PreviewAIPromptResult(AIPromptErrors.NotFound, null);

        var assembled = await assembler.AssembleAsync(type, query.Category, cancellationToken);
        return new PreviewAIPromptResult(null, assembled is null
            ? new AIPromptPreviewDto(false, null, [])
            : new AIPromptPreviewDto(true, assembled.Instructions, assembled.Complements));
    }
}
