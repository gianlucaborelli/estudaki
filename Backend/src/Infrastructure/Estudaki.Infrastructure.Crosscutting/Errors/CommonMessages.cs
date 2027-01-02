using Estudaki.Commons.Core.Errors;

namespace Estudaki.Infrastructure.Crosscutting.Errors;

/// <summary>Validation messages; the texts are in <c>Errors.resx</c>, under <c>Validation.*</c>.</summary>
public static class CommonMessages
{
    public static readonly LocalizedText ValueInvalid = Text(nameof(ValueInvalid));

    private static LocalizedText Text(string name) => new($"Validation.{name}", CommonErrorTexts.Resources);
}
