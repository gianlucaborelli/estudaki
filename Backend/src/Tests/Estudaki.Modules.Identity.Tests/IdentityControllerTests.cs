using System.Reflection;
using Estudaki.Api.Controllers;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Identity.Application.Commands;
using Estudaki.Modules.Identity.Application.Commands.Login;
using Estudaki.Modules.Identity.Application.Commands.Logout;
using Estudaki.Modules.Identity.Domain.Interfaces;
using Estudaki.Commons.Core.Models;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.Logging.Abstractions;

namespace Estudaki.Modules.Identity.Tests;

/// <summary>
/// Issue #19: login answers 401/423/400 as Problem Details, logout exists and
/// public registration is gone.
/// </summary>
public class IdentityControllerTests
{
    private sealed class FakeAuthenticationService : IAuthenticationService
    {
        public ServiceResponse<LoginResult> LoginResponse { get; set; } =
            ServiceResponse<LoginResult>.Ok(new LoginResult { UserId = "user-1", Email = "admin@example.com", Name = "Admin" });

        public bool LoggedOut { get; private set; }

        public Task<ServiceResponse<LoginResult>> LoginAsync(string email, string password, CancellationToken cancellationToken = default) =>
            Task.FromResult(LoginResponse);

        public Task LogoutAsync(CancellationToken cancellationToken = default)
        {
            LoggedOut = true;
            return Task.CompletedTask;
        }

        public Task<ServiceResponse> Register(string name, string email, string password, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    /// <summary>
    /// Runs the real handlers, so the controller is exercised with the real command results.
    /// </summary>
    private sealed class HandlerDispatcher(FakeAuthenticationService auth) : ICommandDispatcher
    {
        public Task DispatchAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
            where TCommand : ICommand => throw new NotSupportedException();

        public async Task<TResult> DispatchAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
            where TCommand : ICommand<TResult>
        {
            object result = command switch
            {
                LoginCommand login => await new LoginCommandHandler(auth, new LoginCommandValidator()).HandleAsync(login, cancellationToken),
                LogoutCommand logout => await new LogoutCommandHandler(auth).HandleAsync(logout, cancellationToken),
                _ => throw new NotSupportedException()
            };
            return (TResult)result;
        }
    }

    private sealed class UnusedQueryDispatcher : IQueryDispatcher
    {
        public Task<TResult> DispatchAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default)
            where TQuery : IQuery<TResult> => throw new NotSupportedException();
    }

    private readonly FakeAuthenticationService _auth = new();
    private readonly IdentityController _controller;

    public IdentityControllerTests()
    {
        _controller = new IdentityController(new HandlerDispatcher(_auth), new UnusedQueryDispatcher(), NullLogger<IdentityController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    private static ApiErrorResult AssertProblem(IActionResult result, int status, string code)
    {
        var error = Assert.IsType<ApiErrorResult>(result);
        Assert.Equal(status, error.StatusCode);
        Assert.Equal(code, error.Definition.Code);
        return error;
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_401_problem()
    {
        _auth.LoginResponse = ServiceResponse<LoginResult>.Fail(AuthErrorCodes.InvalidCredentials);

        var result = await _controller.Login(new LoginCommand("admin@example.com", "wrong-password"));

        AssertProblem(result, StatusCodes.Status401Unauthorized, AuthErrorCodes.InvalidCredentials);
    }

    [Fact]
    public async Task Login_on_locked_account_returns_423_problem()
    {
        _auth.LoginResponse = ServiceResponse<LoginResult>.Fail(AuthErrorCodes.LockedOut);

        var result = await _controller.Login(new LoginCommand("admin@example.com", "any-password"));

        AssertProblem(result, StatusCodes.Status423Locked, AuthErrorCodes.LockedOut);
    }

    [Theory]
    [InlineData(AuthErrorCodes.EmailNotConfirmed, 403, AuthErrorCodes.EmailNotConfirmed)]
    [InlineData("unexpected", 401, AuthErrorCodes.InvalidCredentials)]
    public async Task Login_answers_the_code_of_the_service_or_invalid_credentials(string answered, int status, string code)
    {
        _auth.LoginResponse = ServiceResponse<LoginResult>.Fail(answered);

        AssertProblem(await _controller.Login(new LoginCommand("admin@example.com", "any-password")), status, code);
    }

    [Fact]
    public async Task Login_with_invalid_input_returns_400_validation_problem()
    {
        var result = await _controller.Login(new LoginCommand("not-an-email", ""));

        var error = AssertProblem(result, StatusCodes.Status400BadRequest, "validation.failed");
        Assert.Equal(["Informe um e-mail válido."], error.FieldErrors!["email"]);
        Assert.Contains("Informe a senha.", error.FieldErrors["password"]);
    }

    [Fact]
    public async Task Login_with_valid_credentials_returns_200()
    {
        var result = await _controller.Login(new LoginCommand("admin@example.com", "right-password"));

        Assert.IsType<OkObjectResult>(result);
    }

    [Fact]
    public async Task Logout_ends_the_session_and_returns_204()
    {
        var result = await _controller.Logout();

        Assert.IsType<NoContentResult>(result);
        Assert.True(_auth.LoggedOut);
    }

    [Fact]
    public void Public_registration_endpoint_no_longer_exists()
    {
        var routes = typeof(IdentityController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .SelectMany(method => method.GetCustomAttributes<HttpMethodAttribute>())
            .Select(attribute => attribute.Template?.ToLowerInvariant());

        Assert.DoesNotContain("register", routes);
    }
}
