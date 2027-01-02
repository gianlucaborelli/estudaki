using Estudaki.Commons.Core.Errors;

namespace Estudaki.Infrastructure.Crosscutting.Errors;

/// <summary>Errors that do not belong to a module.</summary>
public static class CommonErrors
{
    public static readonly ErrorDefinition ValidationFailed =
        new("validation.failed", ErrorKind.Invalid, "Invalid request.");

    public static readonly ErrorDefinition AuthRequired =
        new("auth.required", ErrorKind.Unauthorized, "Authentication required.");

    public static readonly ErrorDefinition AuthForbidden =
        new("auth.forbidden", ErrorKind.Forbidden, "Access denied.");

    public static readonly ErrorDefinition RateLimitExceeded =
        new("rate_limit.exceeded", ErrorKind.RateLimited, "Too many requests.");

    public static readonly ErrorDefinition RouteNotFound =
        new("route.not_found", ErrorKind.NotFound, "Route not found.");

    public static readonly ErrorDefinition RequestInvalid =
        new("request.invalid", ErrorKind.Invalid, "Malformed request.");

    public static readonly ErrorDefinition MethodNotAllowed =
        new("request.method_not_allowed", ErrorKind.Invalid, "Method not allowed.");

    public static readonly ErrorDefinition RequestTooLarge =
        new("request.too_large", ErrorKind.Invalid, "Request body too large.");

    public static readonly ErrorDefinition UnsupportedMediaType =
        new("request.unsupported_media_type", ErrorKind.Invalid, "Unsupported media type.");

    public static readonly ErrorDefinition ServerError =
        new("server.error", ErrorKind.Internal, "Internal server error.");
}
