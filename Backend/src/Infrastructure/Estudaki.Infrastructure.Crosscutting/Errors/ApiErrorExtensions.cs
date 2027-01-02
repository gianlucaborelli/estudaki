using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;

namespace Estudaki.Infrastructure.Crosscutting.Errors;

public static class ApiErrorExtensions
{
    /// <summary>
    /// Registers the error contract. Each module registers its own <c>ErrorCatalog</c>.
    /// Call it before <c>AddControllers</c>: the first registered Problem Details writer is the one used.
    /// </summary>
    public static IServiceCollection AddApiErrors(this IServiceCollection services)
    {
        services.AddSingleton(CommonErrorCatalog.Instance);
        services.AddSingleton<ApiErrorRegistry>();
        services.AddSingleton<ApiProblemWriter>();
        services.AddSingleton<IProblemDetailsWriter>(provider => provider.GetRequiredService<ApiProblemWriter>());
        services.AddProblemDetails();
        services.AddExceptionHandler<ApiExceptionHandler>();

        services.AddOptions<ApiErrorLanguages>();
        services.ConfigureOptions<ConfigureRequestLocalization>();

        // The API has no pages: without a session it answers 401/403, never a redirect.
        // Post: the Identity module, registered later, replaces the events of the cookie.
        services.PostConfigure<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme, options =>
        {
            options.Events.OnRedirectToLogin = context => AnswerStatus(context, StatusCodes.Status401Unauthorized);
            options.Events.OnRedirectToAccessDenied = context => AnswerStatus(context, StatusCodes.Status403Forbidden);
        });

        services.PostConfigure<ApiBehaviorOptions>(options =>
        {
            options.SuppressMapClientErrors = true;
            options.InvalidModelStateResponseFactory = context => InvalidModelState(context.ModelState);
        });
        services.PostConfigure<MvcOptions>(options =>
            // Otherwise a field filled in from the route would be required in the body.
            options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);

        return services;
    }

    /// <summary>Must be the first middleware: it answers the errors of all the others.</summary>
    public static IApplicationBuilder UseApiErrors(this IApplicationBuilder app)
    {
        // Created now so that a repeated code stops the startup.
        var writer = app.ApplicationServices.GetRequiredService<ApiProblemWriter>();

        app.UseRequestLocalization();
        app.UseExceptionHandler();
        app.UseStatusCodePages(context =>
            writer.WriteStatusAsync(context.HttpContext, context.HttpContext.Response.StatusCode));
        return app;
    }

    private static Task AnswerStatus(RedirectContext<CookieAuthenticationOptions> context, int status)
    {
        context.Response.StatusCode = status;
        return Task.CompletedTask;
    }

    /// <summary>The messages of the framework are in English and technical, so they are not sent.</summary>
    private static ApiErrorResult InvalidModelState(ModelStateDictionary modelState)
    {
        var fields = modelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .Select(entry => entry.Key)
            .ToList();
        return fields.Any(field => field is "" or "$")
            ? new ApiErrorResult(CommonErrors.RequestInvalid)
            : new ApiErrorResult(CommonErrors.ValidationFailed,
                FieldErrors.From(fields.Select(field => (field, CommonMessages.ValueInvalid.Format()))));
    }
}
