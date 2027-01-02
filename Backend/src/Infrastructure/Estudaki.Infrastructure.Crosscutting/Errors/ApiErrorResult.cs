using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Errors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Estudaki.Infrastructure.Crosscutting.Errors;

/// <summary>The error chosen by a controller. It only carries the data: <see cref="ApiProblemWriter"/> writes the response.</summary>
public sealed class ApiErrorResult(
    ErrorDefinition definition,
    IReadOnlyDictionary<string, string[]>? fieldErrors = null,
    IReadOnlyDictionary<string, object?>? extensions = null) : ActionResult, IStatusCodeActionResult
{
    public ErrorDefinition Definition { get; } = definition;

    public IReadOnlyDictionary<string, string[]>? FieldErrors { get; } = fieldErrors;

    public IReadOnlyDictionary<string, object?>? Extensions { get; } = extensions;

    public int? StatusCode => Definition.Kind.ToStatusCode();

    public override Task ExecuteResultAsync(ActionContext context)
        => context.HttpContext.RequestServices.GetRequiredService<ApiProblemWriter>()
            .WriteAsync(context.HttpContext, Definition, FieldErrors, Extensions);
}

public static class ApiErrorControllerExtensions
{
    /// <summary>The failure of a command: its business error or, without one, the validation errors.</summary>
    public static ApiErrorResult Failure(this ControllerBase controller, CommandResult result)
        => result.Error is { } error
            ? controller.Error(error)
            : new ApiErrorResult(CommonErrors.ValidationFailed, FieldErrors.From(result.ValidationResult.Errors));

    public static ApiErrorResult Error(
        this ControllerBase controller, ErrorDefinition definition, IReadOnlyDictionary<string, object?>? extensions = null)
        => new(definition, extensions: extensions);

    /// <summary>400 <c>validation.failed</c> for a field checked by the controller itself.</summary>
    public static ApiErrorResult ValidationError(this ControllerBase controller, string field, LocalizedText text)
        => new(CommonErrors.ValidationFailed, FieldErrors.From([(field, text.Format())]));
}
