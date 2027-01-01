using System.Security.Claims;
using System.Text.RegularExpressions;
using Estudaki.Api.Http;
using Estudaki.Modules.Ai.Application.Prompts;
using Estudaki.Modules.Ai.Application.Prompts.Complements;
using Microsoft.AspNetCore.Mvc;

namespace Estudaki.Api.Controllers.Backoffice;

/// <summary>What the endpoints of the prompts (#42) and of their complements (#49) share.</summary>
internal static partial class AiPromptHttp
{
    public static bool IsName(string name) => NamePattern().IsMatch(name);

    /// <summary>The history shows people, so the user name comes before the id.</summary>
    public static string CurrentUser(this ControllerBase controller)
        => controller.User.Identity?.Name ?? controller.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";

    public static ObjectResult InvalidName(HttpContext context)
        => ApiProblem.Validation(context, "name", "Prompt names have up to 80 lowercase letters, digits and hyphens.");

    public static ObjectResult Problem(HttpContext context, string error)
    {
        var (status, title) = error switch
        {
            AIPromptErrors.NotFound => (StatusCodes.Status404NotFound, "Prompt not found."),
            AIPromptErrors.VersionNotFound => (StatusCodes.Status404NotFound, "The version is not in the history of the prompt."),
            AIPromptErrors.ReadOnly => (StatusCodes.Status409Conflict, "The prompt is not used by the system and cannot be changed."),
            AIPromptErrors.AlreadyCurrent => (StatusCodes.Status409Conflict, "The version is already in use."),
            AIPromptErrors.Conflict => (StatusCodes.Status409Conflict, "The prompt changed since it was loaded."),
            AIPromptComplementErrors.TitleTaken => (StatusCodes.Status409Conflict, "The category already has a complement with this title."),
            AIPromptComplementErrors.AlreadyUsed => (StatusCodes.Status409Conflict, "The complement was already used and cannot be deleted."),
            AIPromptComplementErrors.OrderConflict => (StatusCodes.Status409Conflict, "The complements of the category changed since they were loaded."),
            _ => throw new ArgumentOutOfRangeException(nameof(error), error, "Unknown prompt error.")
        };
        return ApiProblem.Result(context, status, error, title);
    }

    [GeneratedRegex(@"\A[a-z0-9-]{1,80}\z")]
    private static partial Regex NamePattern();
}
