using System.Net;
using System.Reflection;
using System.Text.Json;
using Estudaki.Api.Controllers;
using Estudaki.Api.Security;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Estudaki.Modules.Identity.Tests;

/// <summary>
/// Issue #19 (A2, B10): per-client limits on login and public write endpoints.
/// The API only sees the Frontend/Backoffice servers (loopback), so the client is
/// identified by the X-Forwarded-For those servers send.
/// </summary>
public class RateLimitingTests
{
    private static async Task<IHost> StartAsync()
    {
        var host = new HostBuilder()
            .ConfigureWebHost(web => web
                .UseTestServer()
                .ConfigureServices(services =>
                {
                    services.AddRouting();
                    services.AddApiErrors();
                    services.AddApiRateLimiting();
                })
                .Configure(app =>
                {
                    // TestServer has no socket: behave like the local Frontend/Backoffice proxy.
                    app.Use((context, next) =>
                    {
                        context.Connection.RemoteIpAddress = IPAddress.Loopback;
                        return next();
                    });
                    app.UseClientIpForwarding();
                    app.UseRouting();
                    app.UseRateLimiter();
                    app.UseEndpoints(endpoints =>
                    {
                        endpoints.MapPost("/login", () => Results.Ok()).RequireRateLimiting(RateLimitPolicies.Login);
                        endpoints.MapPost("/write", () => Results.Ok()).RequireRateLimiting(RateLimitPolicies.PublicWrite);
                    });
                }))
            .Build();

        await host.StartAsync();
        return host;
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string path, string clientIp)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Add("X-Forwarded-For", clientIp);
        return client.SendAsync(request);
    }

    [Fact]
    public async Task Login_allows_five_attempts_per_minute_per_client()
    {
        using var host = await StartAsync();
        var client = host.GetTestClient();

        for (var attempt = 1; attempt <= 5; attempt++)
            Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, "/login", "203.0.113.10")).StatusCode);

        var blocked = await PostAsync(client, "/login", "203.0.113.10");

        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.Equal("application/problem+json", blocked.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(await blocked.Content.ReadAsStringAsync());
        Assert.Equal("rate_limit.exceeded", problem.RootElement.GetProperty("code").GetString());
        Assert.StartsWith("Muitas tentativas", problem.RootElement.GetProperty("detail").GetString());
        Assert.True(blocked.Headers.RetryAfter?.Delta > TimeSpan.Zero);
    }

    [Fact]
    public async Task Each_client_has_its_own_limit()
    {
        using var host = await StartAsync();
        var client = host.GetTestClient();

        for (var attempt = 1; attempt <= 5; attempt++)
            await PostAsync(client, "/login", "203.0.113.10");

        var otherClient = await PostAsync(client, "/login", "198.51.100.20");

        Assert.Equal(HttpStatusCode.OK, otherClient.StatusCode);
    }

    [Fact]
    public async Task Public_writes_allow_three_requests_per_minute_per_client()
    {
        using var host = await StartAsync();
        var client = host.GetTestClient();

        for (var attempt = 1; attempt <= 3; attempt++)
            Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, "/write", "203.0.113.10")).StatusCode);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await PostAsync(client, "/write", "203.0.113.10")).StatusCode);
    }

    [Theory]
    [InlineData(typeof(IdentityController), nameof(IdentityController.Login), RateLimitPolicies.Login)]
    [InlineData(typeof(ContactsController), nameof(ContactsController.CreateContact), RateLimitPolicies.PublicWrite)]
    [InlineData(typeof(QuestionsController), nameof(QuestionsController.CreateIssue), RateLimitPolicies.PublicWrite)]
    public void Endpoints_use_their_rate_limit_policy(Type controller, string action, string policy)
    {
        var attribute = controller.GetMethod(action)!.GetCustomAttribute<EnableRateLimitingAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal(policy, attribute.PolicyName);
    }
}
