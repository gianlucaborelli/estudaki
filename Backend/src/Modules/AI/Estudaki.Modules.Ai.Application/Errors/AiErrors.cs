using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Ai.Application.Prompts;
using Estudaki.Modules.Ai.Application.Prompts.Complements;

namespace Estudaki.Modules.Ai.Application.Errors;

/// <summary>Errors of prompts, complements and consultations.</summary>
public static class AiErrors
{
    public static readonly ErrorDefinition PromptNotFound =
        new(AIPromptErrors.NotFound, ErrorKind.NotFound, "Prompt not found.");

    public static readonly ErrorDefinition PromptVersionNotFound =
        new(AIPromptErrors.VersionNotFound, ErrorKind.NotFound, "The version is not in the history of the prompt.");

    public static readonly ErrorDefinition PromptReadOnly =
        new(AIPromptErrors.ReadOnly, ErrorKind.Conflict, "The prompt is not used by the system and cannot be changed.");

    public static readonly ErrorDefinition PromptAlreadyCurrent =
        new(AIPromptErrors.AlreadyCurrent, ErrorKind.Conflict, "The version is already in use.");

    public static readonly ErrorDefinition PromptConflict =
        new(AIPromptErrors.Conflict, ErrorKind.Conflict, "The prompt changed since it was loaded.");

    public static readonly ErrorDefinition ComplementTitleTaken =
        new(AIPromptComplementErrors.TitleTaken, ErrorKind.Conflict, "The category already has a complement with this title.");

    public static readonly ErrorDefinition ComplementAlreadyUsed =
        new(AIPromptComplementErrors.AlreadyUsed, ErrorKind.Conflict, "The complement was already used and cannot be deleted.");

    public static readonly ErrorDefinition ComplementOrderConflict =
        new(AIPromptComplementErrors.OrderConflict, ErrorKind.Conflict, "The complements of the category changed since they were loaded.");

    public static readonly ErrorDefinition UsageInvalidPeriod =
        new("ai_usage.invalid_period", ErrorKind.Invalid, "The period is missing, inverted or longer than 366 days.");
}
