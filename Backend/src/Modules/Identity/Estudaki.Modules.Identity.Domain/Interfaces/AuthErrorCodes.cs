namespace Estudaki.Modules.Identity.Domain.Interfaces;

/// <summary>
/// Stable codes for authentication failures. Clients translate them into user-facing
/// messages, so they must not change once published.
/// </summary>
public static class AuthErrorCodes
{
    /// <summary>Unknown e-mail or wrong password (deliberately indistinguishable).</summary>
    public const string InvalidCredentials = "auth.invalid_credentials";

    /// <summary>Too many failed attempts: the account is temporarily locked.</summary>
    public const string LockedOut = "auth.locked_out";

    /// <summary>The account exists but its e-mail was never confirmed.</summary>
    public const string EmailNotConfirmed = "auth.email_not_confirmed";
}
