using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Ai.Application.Errors;
using Estudaki.Modules.Ai.Domain.Entities;
using FluentValidation;

namespace Estudaki.Modules.Ai.Application.Prompts;

/// <summary>Rules shared by the writes of prompts and complements. The errors are answered by JSON field name.</summary>
internal static class AIPromptRules
{
    public static void PromptContent<T>(this IRuleBuilderInitial<T, string?> rule) => rule
        .Cascade(CascadeMode.Stop)
        .NotEmpty().WithLocalizedMessage(AiMessages.PromptContentRequired)
        .MaximumLength(AIPrompt.MaxContentLength)
        .WithLocalizedMessage(AiMessages.PromptContentTooLong, AIPrompt.MaxContentLength)
        .OverridePropertyName("content");

    public static void ExpectedRevision<T>(this IRuleBuilderInitial<T, long?> rule) => rule
        .Must(revision => revision >= 0).WithLocalizedMessage(AiMessages.RevisionInvalid)
        .OverridePropertyName("expectedRevision");

    public static void ComplementTitle<T>(this IRuleBuilderInitial<T, string?> rule) => rule
        .Cascade(CascadeMode.Stop)
        .NotEmpty().WithLocalizedMessage(AiMessages.ComplementTitleRequired)
        .Must(title => title!.Trim().Length <= AIPromptComplement.MaxTitleLength)
        .WithLocalizedMessage(AiMessages.ComplementTitleTooLong, AIPromptComplement.MaxTitleLength)
        .OverridePropertyName("title");
}
