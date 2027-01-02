namespace Estudaki.Commons.Core.Errors;

/// <summary>What went wrong, without HTTP: the composition project turns it into a status.</summary>
public enum ErrorKind
{
    Invalid,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
    Unprocessable,
    Locked,
    RateLimited,
    Internal,
    DependencyFailed,
    Unavailable
}
