using Estudaki.Commons.Core.Models;
using Estudaki.Modules.Identity.Application.Commands.Register;
using Estudaki.Modules.Identity.Domain.Interfaces;

namespace Estudaki.Modules.Identity.Tests;

/// <summary>Issue #3: the texts of the identity service never reach the user.</summary>
public class RegisterUserCommandHandlerTests
{
    private sealed class FakeAuthenticationService(ServiceResponse response) : IAuthenticationService
    {
        public string? Registered { get; private set; }

        public Task<ServiceResponse> Register(string name, string email, string password, CancellationToken cancellationToken = default)
        {
            Registered = email;
            return Task.FromResult(response);
        }

        public Task<ServiceResponse<LoginResult>> LoginAsync(string email, string password, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task LogoutAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private static Task<Estudaki.Commons.Core.CQRS.CommandResult> Register(FakeAuthenticationService auth)
        => new RegisterUserCommandHandler(auth)
            .HandleAsync(new RegisterUserCommand("Ana", "ana@example.com", "secret1", "secret1"));

    [Fact]
    public async Task Registers_the_user()
    {
        var auth = new FakeAuthenticationService(ServiceResponse.Ok("ok"));

        Assert.True((await Register(auth)).Success);
        Assert.Equal("ana@example.com", auth.Registered);
    }

    [Fact]
    public async Task A_refusal_has_a_code_and_hides_the_reason()
    {
        var result = await Register(new FakeAuthenticationService(ServiceResponse.Fail("A user with this email already exists.")));

        Assert.Equal("auth.registration_failed", result.Error?.Code);
        Assert.DoesNotContain(result.ValidationResult.Errors, error => error.ErrorMessage.Contains("already exists"));
    }

    [Fact]
    public void Messages_are_in_portuguese()
        => Assert.Equal(["As senhas não são iguais."], new RegisterUserCommandValidator()
            .Validate(new RegisterUserCommand("Ana", "ana@example.com", "secret1", "other"))
            .Errors.Select(error => error.ErrorMessage));
}
