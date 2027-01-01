using Estudaki.Modules.Ai.Domain.Entities;
using FluentValidation;

namespace Estudaki.Modules.Ai.Application.Prompts;

/// <summary>Rules shared by the writes of prompts and complements. The errors are answered by JSON field name.</summary>
internal static class AIPromptRules
{
    public static void PromptContent<T>(this IRuleBuilderInitial<T, string?> rule) => rule
        .Cascade(CascadeMode.Stop)
        .NotEmpty().WithMessage("Prompt content is required.")
        .MaximumLength(AIPrompt.MaxContentLength)
        .WithMessage($"Prompt content must be at most {AIPrompt.MaxContentLength} characters long.")
        .OverridePropertyName("content");

    public static void ExpectedRevision<T>(this IRuleBuilderInitial<T, long?> rule) => rule
        .Must(revision => revision >= 0).WithMessage("Expected revision is required and cannot be negative.")
        .OverridePropertyName("expectedRevision");

    public static void ComplementTitle<T>(this IRuleBuilderInitial<T, string?> rule) => rule
        .Cascade(CascadeMode.Stop)
        .NotEmpty().WithMessage("Complement title is required.")
        .Must(title => title!.Trim().Length <= AIPromptComplement.MaxTitleLength)
        .WithMessage($"Complement title must be at most {AIPromptComplement.MaxTitleLength} characters long.")
        .OverridePropertyName("title");
}
