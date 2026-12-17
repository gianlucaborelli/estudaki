using System.Globalization;
using System.Threading.RateLimiting;
using Estudaki.Api.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;

namespace Estudaki.Api.Security;

/// <summary>
/// Rate limit policy names, used with <see cref="EnableRateLimitingAttribute"/>.
/// </summary>
public static class RateLimitPolicies
{
    /// <summary>Login attempts: 5 per minute per client.</summary>
    public const string Login = "login";

    /// <summary>Anonymous writes (contact, question issues): 3 per minute per client.</summary>
    public const string PublicWrite = "public-write";

    /// <summary>Analytics session creation: 10 per minute per client.</summary>
    public const string AnalyticsSession = "analytics-session";

    /// <summary>Analytics events (views, attempts): 120 per minute per client.</summary>
    public const string AnalyticsEvents = "analytics-events";
}

public static class RateLimitingExtensions
{
    private const string RateLimitExceededCode = "rate_limit.exceeded";

    /// <summary>
    /// Registers per-client fixed-window limits. The client is the IP resolved by
    /// <see cref="UseClientIpForwarding"/>.
    /// </summary>
    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(RateLimitPolicies.Login, context => PerClient(context, permitLimit: 5));
            options.AddPolicy(RateLimitPolicies.PublicWrite, context => PerClient(context, permitLimit: 3));
            options.AddPolicy(RateLimitPolicies.AnalyticsSession, context => PerClient(context, permitLimit: 10));
            options.AddPolicy(RateLimitPolicies.AnalyticsEvents, context => PerClient(context, permitLimit: 120));

            options.OnRejected = async (context, cancellationToken) =>
            {
                var httpContext = context.HttpContext;

                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    httpContext.Response.Headers.RetryAfter =
                        ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }

                var problem = ApiProblem.Create(
                    httpContext, StatusCodes.Status429TooManyRequests, RateLimitExceededCode, "Too many requests.");

                await httpContext.Response.WriteAsJsonAsync(
                    problem, options: null, contentType: ApiProblem.ContentType, cancellationToken);
            };
        });

        return services;
    }

    /// <summary>
    /// The API is only called by the Frontend and Backoffice servers over loopback, so the
    /// socket address is always theirs. They forward the visitor's address in
    /// X-Forwarded-For; only loopback senders are trusted (framework default), and only the
    /// last hop is used, so a client cannot spoof it.
    /// </summary>
    public static IApplicationBuilder UseClientIpForwarding(this IApplicationBuilder app) =>
        app.UseForwardedHeaders(new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor,
            ForwardLimit = 1
        });

    private static RateLimitPartition<string> PerClient(HttpContext context, int permitLimit) =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
}
