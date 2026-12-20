using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Estudaki.Api.Http;

/// <summary>
/// Builds RFC 9457 Problem Details responses with the stable <c>code</c> and the
/// <c>traceId</c> extensions required by the constitution.
/// </summary>
public static class ApiProblem
{
    public const string ContentType = "application/problem+json";
    public const string ValidationFailed = "validation.failed";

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

    /// <summary>400 <c>validation.failed</c> with the errors by field.</summary>
    public static ObjectResult Validation(HttpContext httpContext, IReadOnlyDictionary<string, string[]> errors)
    {
        var problem = Create(httpContext, StatusCodes.Status400BadRequest, ValidationFailed, "Invalid request.");
        problem.Extensions["errors"] = errors;
        return new ObjectResult(problem)
        {
            StatusCode = StatusCodes.Status400BadRequest,
            ContentTypes = { ContentType }
        };
    }

    public static ObjectResult Validation(HttpContext httpContext, ValidationException exception)
        => Validation(httpContext, exception.Errors
            .GroupBy(error => string.IsNullOrEmpty(error.PropertyName) ? "request" : error.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray()));

    public static ObjectResult Validation(HttpContext httpContext, string field, string message)
        => Validation(httpContext, new Dictionary<string, string[]> { [field] = [message] });
}
