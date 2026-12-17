using Estudaki.Modules.Identity.Domain.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Estudaki.Modules.Identity.Tests.Fakes;

/// <summary>
/// Minimal user store: the fake managers below override every member the tests reach.
/// </summary>
public sealed class NullUserStore : IUserStore<ApplicationUser>
{
    public void Dispose() { }
    public Task<string> GetUserIdAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(user.Id);
    public Task<string?> GetUserNameAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(user.UserName);
    public Task SetUserNameAsync(ApplicationUser user, string? userName, CancellationToken ct) => Task.CompletedTask;
    public Task<string?> GetNormalizedUserNameAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(user.NormalizedUserName);
    public Task SetNormalizedUserNameAsync(ApplicationUser user, string? normalizedName, CancellationToken ct) => Task.CompletedTask;
    public Task<IdentityResult> CreateAsync(ApplicationUser user, CancellationToken ct) => throw new NotSupportedException();
    public Task<IdentityResult> UpdateAsync(ApplicationUser user, CancellationToken ct) => throw new NotSupportedException();
    public Task<IdentityResult> DeleteAsync(ApplicationUser user, CancellationToken ct) => throw new NotSupportedException();
    public Task<ApplicationUser?> FindByIdAsync(string userId, CancellationToken ct) => throw new NotSupportedException();
    public Task<ApplicationUser?> FindByNameAsync(string normalizedUserName, CancellationToken ct) => throw new NotSupportedException();
}

public sealed class FakeUserManager() : UserManager<ApplicationUser>(
    new NullUserStore(), null!, null!, null!, null!, null!, null!, null!, null!)
{
    public ApplicationUser? User { get; set; }

    public override Task<ApplicationUser?> FindByEmailAsync(string email) =>
        Task.FromResult(User?.Email == email ? User : null);

    public override Task<IList<string>> GetRolesAsync(ApplicationUser user) =>
        Task.FromResult<IList<string>>(["Admin"]);
}

public sealed class FakeSignInManager(FakeUserManager userManager) : SignInManager<ApplicationUser>(
    userManager,
    new HttpContextAccessor(),
    new UserClaimsPrincipalFactory<ApplicationUser>(userManager, Microsoft.Extensions.Options.Options.Create(new IdentityOptions())),
    Microsoft.Extensions.Options.Options.Create(new IdentityOptions()),
    NullLogger<SignInManager<ApplicationUser>>.Instance,
    new AuthenticationSchemeProvider(Microsoft.Extensions.Options.Options.Create(new AuthenticationOptions())),
    new DefaultUserConfirmation<ApplicationUser>())
{
    public SignInResult PasswordResult { get; set; } = SignInResult.Success;
    public bool? LockoutOnFailureReceived { get; private set; }
    public bool SignedIn { get; private set; }
    public bool SignedOut { get; private set; }

    public override Task<SignInResult> CheckPasswordSignInAsync(ApplicationUser user, string password, bool lockoutOnFailure)
    {
        LockoutOnFailureReceived = lockoutOnFailure;
        return Task.FromResult(PasswordResult);
    }

    public override Task SignInAsync(ApplicationUser user, bool isPersistent, string? authenticationMethod = null)
    {
        SignedIn = true;
        return Task.CompletedTask;
    }

    public override Task SignOutAsync()
    {
        SignedOut = true;
        return Task.CompletedTask;
    }
}
