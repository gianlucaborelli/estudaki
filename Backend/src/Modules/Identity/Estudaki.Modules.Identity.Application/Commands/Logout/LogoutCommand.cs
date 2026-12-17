using Estudaki.Commons.Core.CQRS;

namespace Estudaki.Modules.Identity.Application.Commands.Logout;

/// <summary>
/// Ends the current user's session (removes the authentication cookie).
/// </summary>
public record LogoutCommand : ICommand<CommandResult>;
