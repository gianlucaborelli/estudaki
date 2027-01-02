using Estudaki.Infrastructure.Crosscutting.Errors;
using Estudaki.Modules.Ai.Application.Errors;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;

namespace Estudaki.Api.Controllers.Backoffice;

/// <summary>What the endpoints of the prompts (#42) and of their complements (#49) share.</summary>
internal static partial class AiPromptHttp
{
    public static bool IsName(string name) => NamePattern().IsMatch(name);

    /// <summary>The history shows people, so the user name comes before the id.</summary>
    public static string CurrentUser(this ControllerBase controller)
        => controller.User.Identity?.Name ?? controller.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";

    public static ApiErrorResult InvalidName(this ControllerBase controller)
        => controller.ValidationError("name", AiMessages.PromptNameInvalid);

    /// <summary>The error of a code answered by the commands and queries of the prompts.</summary>
    public static ApiErrorResult PromptError(this ControllerBase controller, string code)
        => controller.Error(AiErrorCatalog.Instance.Get(code));

    [GeneratedRegex(@"\A[a-z0-9-]{1,80}\z")]
    private static partial Regex NamePattern();
}
