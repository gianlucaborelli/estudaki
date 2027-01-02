using Estudaki.Commons.Core.Errors;
using Estudaki.Modules.Identity.Domain.Interfaces;

namespace Estudaki.Modules.Identity.Application.Errors;

/// <summary>Errors of login and registration.</summary>
public static class AuthErrors
{
    public static readonly ErrorDefinition InvalidCredentials =
        new(AuthErrorCodes.InvalidCredentials, ErrorKind.Unauthorized, "Invalid credentials.");

    public static readonly ErrorDefinition EmailNotConfirmed =
        new(AuthErrorCodes.EmailNotConfirmed, ErrorKind.Forbidden, "E-mail not confirmed.");

    public static readonly ErrorDefinition LockedOut =
        new(AuthErrorCodes.LockedOut, ErrorKind.Locked, "Account temporarily locked.");

    public static readonly ErrorDefinition RegistrationFailed =
        new("auth.registration_failed", ErrorKind.Invalid, "The user could not be registered.");
}
