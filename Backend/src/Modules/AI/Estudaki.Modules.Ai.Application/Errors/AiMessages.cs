using Estudaki.Commons.Core.Errors;

namespace Estudaki.Modules.Ai.Application.Errors;

/// <summary>Validation messages; the texts are in <c>Errors.resx</c>, under <c>Validation.*</c>.</summary>
public static class AiMessages
{
    public static readonly LocalizedText PromptContentRequired = Text(nameof(PromptContentRequired));
    public static readonly LocalizedText PromptContentTooLong = Text(nameof(PromptContentTooLong));
    public static readonly LocalizedText PromptDescriptionTooLong = Text(nameof(PromptDescriptionTooLong));
    public static readonly LocalizedText PromptNameInvalid = Text(nameof(PromptNameInvalid));
    public static readonly LocalizedText ComplementTitleRequired = Text(nameof(ComplementTitleRequired));
    public static readonly LocalizedText ComplementTitleTooLong = Text(nameof(ComplementTitleTooLong));
    public static readonly LocalizedText ComplementNamesRequired = Text(nameof(ComplementNamesRequired));
    public static readonly LocalizedText CategoryInvalid = Text(nameof(CategoryInvalid));
    public static readonly LocalizedText ActiveStateRequired = Text(nameof(ActiveStateRequired));
    public static readonly LocalizedText RevisionInvalid = Text(nameof(RevisionInvalid));
    public static readonly LocalizedText VersionRequired = Text(nameof(VersionRequired));
    public static readonly LocalizedText VersionInvalid = Text(nameof(VersionInvalid));
    public static readonly LocalizedText ConsultationTypeInvalid = Text(nameof(ConsultationTypeInvalid));

    private static LocalizedText Text(string name) => new($"Validation.{name}", AiErrorTexts.Resources);
}
