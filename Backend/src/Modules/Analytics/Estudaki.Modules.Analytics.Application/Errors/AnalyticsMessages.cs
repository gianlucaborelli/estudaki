using Estudaki.Commons.Core.Errors;

namespace Estudaki.Modules.Analytics.Application.Errors;

/// <summary>Validation messages; the texts are in <c>Errors.resx</c>, under <c>Validation.*</c>.</summary>
public static class AnalyticsMessages
{
    public static readonly LocalizedText QuestionRequired = Text(nameof(QuestionRequired));
    public static readonly LocalizedText OptionInvalid = Text(nameof(OptionInvalid));
    public static readonly LocalizedText ViewContextInvalid = Text(nameof(ViewContextInvalid));

    private static LocalizedText Text(string name) => new($"Validation.{name}", AnalyticsErrorTexts.Resources);
}
