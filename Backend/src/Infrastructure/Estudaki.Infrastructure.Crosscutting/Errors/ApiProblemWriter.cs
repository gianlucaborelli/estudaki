using System.Diagnostics;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Estudaki.Commons.Core.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Net.Http.Headers;

namespace Estudaki.Infrastructure.Crosscutting.Errors;

/// <summary>
/// The only place where an error becomes a response: RFC 9457 Problem Details with <c>code</c>,
/// <c>traceId</c> and the texts in the language of the request, whatever its <c>Accept</c>.
/// </summary>
public sealed class ApiProblemWriter(ApiErrorRegistry registry, ILogger<ApiProblemWriter> logger) : IProblemDetailsWriter
{
    public const string ContentType = "application/problem+json";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    public bool CanWrite(ProblemDetailsContext context) => true;

    /// <summary>Errors written by the framework have only a status: details it created are not sent.</summary>
    public async ValueTask WriteAsync(ProblemDetailsContext context)
        => await WriteStatusAsync(context.HttpContext, context.ProblemDetails.Status ?? context.HttpContext.Response.StatusCode);

    /// <summary>Writes the error of a status that has no error of its own, keeping the status.</summary>
    public Task WriteStatusAsync(HttpContext context, int status) => WriteAsync(context, FromStatus(status), status: status);

    public async Task WriteAsync(
        HttpContext context,
        ErrorDefinition definition,
        IReadOnlyDictionary<string, string[]>? fieldErrors = null,
        IReadOnlyDictionary<string, object?>? extensions = null,
        int? status = null)
    {
        var culture = context.Features.Get<IRequestCultureFeature>()?.RequestCulture.UICulture ?? ApiErrorLanguages.DefaultCulture;
        var statusCode = status ?? definition.Kind.ToStatusCode();

        // Unhandled exceptions are logged, with the exception, by ApiExceptionHandler.
        if (statusCode >= StatusCodes.Status500InternalServerError && definition != CommonErrors.ServerError)
            logger.LogError("Request failed with {ErrorCode} ({StatusCode}, trace {SupportCode}).",
                definition.Code, statusCode, TraceId(context));

        var problem = new ProblemDetails
        {
            Type = "about:blank",
            Title = definition.Title,
            Status = statusCode,
            Detail = Text(definition, culture),
            Instance = context.Request.Path
        };
        foreach (var (name, value) in extensions ?? new Dictionary<string, object?>())
            problem.Extensions[name] = value;
        problem.Extensions["code"] = definition.Code;
        problem.Extensions["traceId"] = TraceId(context);
        if (definition == CommonErrors.ValidationFailed)
            problem.Extensions["errors"] = fieldErrors ?? new Dictionary<string, string[]>();

        context.Response.StatusCode = statusCode;
        context.Response.Headers[HeaderNames.ContentLanguage] = culture.Name;
        await context.Response.WriteAsJsonAsync(problem, JsonOptions, ContentType, context.RequestAborted);
    }

    private string Text(ErrorDefinition definition, CultureInfo culture)
    {
        if (registry.FindText(definition, culture) is { Length: > 0 } text)
            return text;

        logger.LogError("Error {ErrorCode} has no text.", definition.Code);
        return registry.FindText(CommonErrors.ServerError, culture)!;
    }

    /// <summary>The id of the trace, which the user gives to the support to find the logs.</summary>
    internal static string TraceId(HttpContext context)
        => (context.Features.Get<IHttpActivityFeature>()?.Activity ?? Activity.Current)?.TraceId.ToHexString()
            ?? context.TraceIdentifier;

    private static ErrorDefinition FromStatus(int status) => status switch
    {
        StatusCodes.Status401Unauthorized => CommonErrors.AuthRequired,
        StatusCodes.Status403Forbidden => CommonErrors.AuthForbidden,
        StatusCodes.Status404NotFound => CommonErrors.RouteNotFound,
        StatusCodes.Status405MethodNotAllowed => CommonErrors.MethodNotAllowed,
        StatusCodes.Status413PayloadTooLarge => CommonErrors.RequestTooLarge,
        StatusCodes.Status415UnsupportedMediaType => CommonErrors.UnsupportedMediaType,
        StatusCodes.Status429TooManyRequests => CommonErrors.RateLimitExceeded,
        >= StatusCodes.Status500InternalServerError => CommonErrors.ServerError,
        _ => CommonErrors.RequestInvalid
    };
}
