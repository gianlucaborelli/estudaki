using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace Estudaki.Modules.Identity.Infrastructure.Middleware;

/// <summary>
/// Middleware que remove cookies de autenticação para endpoints públicos ([AllowAnonymous]).
/// Isso evita que o middleware de autenticação valide os cookies desnecessariamente,
/// melhorando drasticamente a performance de endpoints não autenticados.
/// </summary>
public class SkipAuthenticationCookieMiddleware
{
    private readonly RequestDelegate _next;
    private static readonly HashSet<string> AuthenticationCookieNames =
    [
        IdentityConstants.ApplicationScheme,
        IdentityConstants.ExternalScheme,
        IdentityConstants.TwoFactorUserIdScheme,
        IdentityConstants.TwoFactorRememberMeScheme
    ];

    public SkipAuthenticationCookieMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Verifica se o endpoint tem AllowAnonymous
        var endpoint = context.GetEndpoint();
        if (endpoint != null)
        {
            // Verifica se há AllowAnonymousAttribute
            var allowAnonymous = endpoint.Metadata.GetOrderedMetadata<IAllowAnonymous>().Any();

            if (allowAnonymous)
            {
                // Remove somente cookies de autenticação, preservando cookies funcionais
                // utilizados por endpoints públicos, como os identificadores do Analytics.
                var cookies = context.Request.Headers.Cookie
                    .ToString()
                    .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Where(cookie =>
                    {
                        var separatorIndex = cookie.IndexOf('=');
                        return separatorIndex <= 0 ||
                               !AuthenticationCookieNames.Contains(cookie[..separatorIndex].Trim());
                    })
                    .ToArray();

                context.Request.Headers.Cookie = string.Join("; ", cookies);
            }
        }

        await _next(context);
    }
}
