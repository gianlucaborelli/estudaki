using Estudaki.Commons.Core.Errors;

namespace Estudaki.Modules.Comunications.Application.Errors;

/// <summary>Validation messages; the texts are in <c>Errors.resx</c>, under <c>Validation.*</c>.</summary>
public static class ContactMessages
{
    public static readonly LocalizedText NameRequired = Text(nameof(NameRequired));
    public static readonly LocalizedText EmailInvalid = Text(nameof(EmailInvalid));
    public static readonly LocalizedText MessageTooShort = Text(nameof(MessageTooShort));

    private static LocalizedText Text(string name) => new($"Validation.{name}", ContactErrorTexts.Resources);
}
