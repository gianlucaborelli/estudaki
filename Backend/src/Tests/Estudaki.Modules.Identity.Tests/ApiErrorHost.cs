using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace Estudaki.Modules.Identity.Tests;

/// <summary>The pipeline of the API (errors, session, controllers) with endpoints and handlers of the test.</summary>
internal sealed class ApiErrorHost : IDisposable
{
    private readonly IHost _host;

    public ApiErrorHost(Action<IEndpointRouteBuilder>? endpoints = null, Action<IServiceCollection>? services = null)
    {
        _host = new HostBuilder()
            .ConfigureLogging(logging => logging.ClearProviders().AddProvider(Logs))
            .ConfigureWebHost(web => web
                .UseTestServer()
                .ConfigureServices(collection =>
                {
                    // The order of the API: the cookies of the module come after the error contract.
                    collection.AddApiErrors();
                    collection.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
                    collection.AddAuthorization();
                    collection.AddSingleton(Estudaki.Modules.Questions.Application.Errors.QuestionErrorCatalog.Instance);
                    collection.AddSingleton<ICommandDispatcher>(Dispatcher);
                    collection.AddSingleton<IQueryDispatcher>(Dispatcher);
                    collection.AddControllers().AddApplicationPart(typeof(Estudaki.Api.Controllers.ContactsController).Assembly);
                    Estudaki.Api.Security.RateLimitingExtensions.AddApiRateLimiting(collection);
                    services?.Invoke(collection);
                })
                .Configure(app =>
                {
                    app.UseApiErrors();
                    app.UseRouting();
                    app.UseAuthentication();
                    app.UseAuthorization();
                    app.UseRateLimiter();
                    app.UseEndpoints(routes =>
                    {
                        routes.MapControllers();
                        endpoints?.Invoke(routes);
                    });
                }))
            .Start();
        Client = _host.GetTestClient();
    }

    public HttpClient Client { get; }

    public TestDispatcher Dispatcher { get; } = new();

    public TestLogs Logs { get; } = new();

    public async Task<(HttpResponseMessage Response, JsonElement Problem)> SendAsync(
        HttpMethod method, string path, string? body = null, string? language = null, string? accept = null,
        string contentType = "application/json")
    {
        var request = new HttpRequestMessage(method, path);
        if (body is not null)
            request.Content = new StringContent(body, Encoding.UTF8, new MediaTypeHeaderValue(contentType));
        if (language is not null)
            request.Headers.TryAddWithoutValidation("Accept-Language", language);
        if (accept is not null)
            request.Headers.TryAddWithoutValidation("Accept", accept);

        var response = await Client.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();
        return (response, content.StartsWith('{') ? JsonDocument.Parse(content).RootElement.Clone() : default);
    }

    public void Dispose() => _host.Dispose();
}

internal sealed class TestDispatcher : ICommandDispatcher, IQueryDispatcher
{
    public Func<object, Task<object?>> Handle { get; set; } = _ => throw new NotSupportedException();

    Task ICommandDispatcher.DispatchAsync<TCommand>(TCommand command, CancellationToken cancellationToken) => Handle(command!);

    async Task<TResult> ICommandDispatcher.DispatchAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken)
        => (TResult)(await Handle(command!))!;

    async Task<TResult> IQueryDispatcher.DispatchAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken)
        => (TResult)(await Handle(query!))!;
}

internal sealed class TestLogs : ILoggerProvider, ILogger
{
    public ConcurrentQueue<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = [];

    public IEnumerable<(LogLevel Level, string Message, Exception? Exception)> Errors
        => Entries.Where(entry => entry.Level >= LogLevel.Error);

    public ILogger CreateLogger(string categoryName) => this;
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;
    public void Dispose() { }

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        => Entries.Enqueue((logLevel, formatter(state, exception), exception));
}
