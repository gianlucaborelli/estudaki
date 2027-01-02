using Estudaki.Commons.Core.Errors;

namespace Estudaki.Modules.Identity.Application.Errors;

/// <summary>Validation messages; the texts are in <c>Errors.resx</c>, under <c>Validation.*</c>.</summary>
public static class AuthMessages
{
    public static readonly LocalizedText NameRequired = Text(nameof(NameRequired));
    public static readonly LocalizedText NameTooShort = Text(nameof(NameTooShort));
    public static readonly LocalizedText EmailRequired = Text(nameof(EmailRequired));
    public static readonly LocalizedText EmailInvalid = Text(nameof(EmailInvalid));
    public static readonly LocalizedText PasswordRequired = Text(nameof(PasswordRequired));
    public static readonly LocalizedText PasswordTooShort = Text(nameof(PasswordTooShort));
    public static readonly LocalizedText PasswordsDoNotMatch = Text(nameof(PasswordsDoNotMatch));

    private static LocalizedText Text(string name) => new($"Validation.{name}", AuthErrorTexts.Resources);
}
