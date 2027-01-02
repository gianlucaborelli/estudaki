using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Estudaki.Infrastructure.Crosscutting.Errors;

/// <summary>Turns exceptions into the error contract; their details go only to the logs.</summary>
public sealed class ApiExceptionHandler(ApiProblemWriter writer, ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        switch (exception)
        {
            case ValidationException validation:
                await writer.WriteAsync(httpContext, CommonErrors.ValidationFailed, FieldErrors.From(validation.Errors));
                break;
            case BadHttpRequestException badRequest:
                await writer.WriteStatusAsync(httpContext, badRequest.StatusCode);
                break;
            default:
                // .NET 10 does not log an exception that a handler has handled.
                logger.LogError(exception, "Unhandled exception on {Method} {Path} (trace {SupportCode}).",
                    httpContext.Request.Method, httpContext.Request.Path, ApiProblemWriter.TraceId(httpContext));
                await writer.WriteAsync(httpContext, CommonErrors.ServerError);
                break;
        }

        return true;
    }
}
