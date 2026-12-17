using Estudaki.Modules.Identity.Adapter.Services;
using Estudaki.Modules.Identity.Domain.Entities;
using Estudaki.Modules.Identity.Domain.Interfaces;
using Estudaki.Modules.Identity.Tests.Fakes;
using Microsoft.AspNetCore.Identity;

namespace Estudaki.Modules.Identity.Tests;

/// <summary>
/// Issue #19 (A2): failed passwords must count towards lockout, and each outcome must
/// carry a stable code so the API can answer 401/423 instead of 200.
/// </summary>
public class AuthenticationServiceTests
{
    private readonly FakeUserManager _users = new();
    private readonly FakeSignInManager _signIn;
    private readonly AuthenticationService _service;

    public AuthenticationServiceTests()
    {
        _signIn = new FakeSignInManager(_users);
        _service = new AuthenticationService(_users, _signIn);
        _users.User = new ApplicationUser
        {
            Id = "user-1",
            Email = "admin@example.com",
            UserName = "admin@example.com",
            Name = "Admin",
            EmailConfirmed = true
        };
    }

    [Fact]
    public async Task Wrong_password_counts_towards_lockout()
    {
        _signIn.PasswordResult = SignInResult.Failed;

        await _service.LoginAsync("admin@example.com", "wrong-password");

        Assert.True(_signIn.LockoutOnFailureReceived);
    }

    [Fact]
    public async Task Wrong_password_fails_with_invalid_credentials_code()
    {
        _signIn.PasswordResult = SignInResult.Failed;

        var result = await _service.LoginAsync("admin@example.com", "wrong-password");

        Assert.False(result.Success);
        Assert.Equal(AuthErrorCodes.InvalidCredentials, result.Message);
        Assert.False(_signIn.SignedIn);
    }

    [Fact]
    public async Task Unknown_email_fails_with_the_same_code_as_a_wrong_password()
    {
        var result = await _service.LoginAsync("nobody@example.com", "any-password");

        Assert.Equal(AuthErrorCodes.InvalidCredentials, result.Message);
    }

    [Fact]
    public async Task Locked_account_fails_with_locked_out_code()
    {
        _signIn.PasswordResult = SignInResult.LockedOut;

        var result = await _service.LoginAsync("admin@example.com", "any-password");

        Assert.Equal(AuthErrorCodes.LockedOut, result.Message);
        Assert.False(_signIn.SignedIn);
    }

    [Fact]
    public async Task Correct_password_signs_in()
    {
        var result = await _service.LoginAsync("admin@example.com", "right-password");

        Assert.True(result.Success);
        Assert.True(_signIn.SignedIn);
    }

    [Fact]
    public async Task Logout_signs_out()
    {
        await _service.LogoutAsync();

        Assert.True(_signIn.SignedOut);
    }
}
