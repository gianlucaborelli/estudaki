using Microsoft.AspNetCore.Mvc;

namespace Estudaki.Api.Http;

/// <summary>
/// Builds RFC 9457 Problem Details responses with the stable <c>code</c> and the
/// <c>traceId</c> extensions required by the constitution.
/// </summary>
public static class ApiProblem
{
    public const string ContentType = "application/problem+json";

    public static ProblemDetails Create(HttpContext httpContext, int status, string code, string title)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Instance = httpContext.Request.Path
        };

        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;

        return problem;
    }

    public static ObjectResult Result(HttpContext httpContext, int status, string code, string title) =>
        new(Create(httpContext, status, code, title))
        {
            StatusCode = status,
            ContentTypes = { ContentType }
        };
}
