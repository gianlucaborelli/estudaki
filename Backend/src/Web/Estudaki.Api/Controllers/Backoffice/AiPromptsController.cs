using System.Security.Claims;
using System.Text.RegularExpressions;
using Estudaki.Api.Http;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Ai.Application.Prompts;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Estudaki.Api.Controllers.Backoffice;

/// <summary>Versioned AI prompts (#42). Thin: translates HTTP to commands and queries.</summary>
[ApiController]
[Route("api/ai/prompts")]
[Authorize(Roles = "Admin,Backoffice")]
public sealed partial class AiPromptsController(
    ICommandDispatcher commandDispatcher,
    IQueryDispatcher queryDispatcher) : ControllerBase
{
    /// <summary>Prompts used by the code (registered or not) and the registered ones it no longer uses.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AIPromptSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
        => Ok(await queryDispatcher.DispatchAsync<GetAIPromptsQuery, IReadOnlyList<AIPromptSummaryDto>>(
            new GetAIPromptsQuery(), cancellationToken));

    /// <summary>A prompt with its text in use.</summary>
    [HttpGet("{name}")]
    [ProducesResponseType<AIPromptDetailDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(string name, CancellationToken cancellationToken)
    {
        if (!NamePattern().IsMatch(name))
            return InvalidName();

        var prompt = await queryDispatcher.DispatchAsync<GetAIPromptQuery, AIPromptDetailDto?>(
            new GetAIPromptQuery(name), cancellationToken);
        return prompt is null ? Problem(AIPromptErrors.NotFound) : Ok(prompt);
    }

    /// <summary>Saves the text and the description; a different text becomes the version in use.</summary>
    [HttpPut("{name}")]
    [ProducesResponseType<SaveAiPromptResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Save(
        string name, [FromBody] SaveAiPromptRequest request, CancellationToken cancellationToken)
    {
        if (!NamePattern().IsMatch(name))
            return InvalidName();

        try
        {
            var result = await commandDispatcher.DispatchAsync<SaveAIPromptCommand, SaveAIPromptResult>(
                new SaveAIPromptCommand(name, request.Content, request.Description, request.ExpectedRevision, CurrentUser()),
                cancellationToken);
            return result.Error is null
                ? Ok(new SaveAiPromptResponse(result.Outcome!, result.Prompt!))
                : Problem(result.Error);
        }
        catch (ValidationException ex)
        {
            return ApiProblem.Validation(HttpContext, ex);
        }
    }

    /// <summary>Versions, changes and how many consultations used each version.</summary>
    [HttpGet("{name}/versions")]
    [ProducesResponseType<AIPromptHistoryDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Versions(string name, CancellationToken cancellationToken)
    {
        if (!NamePattern().IsMatch(name))
            return InvalidName();

        var history = await queryDispatcher.DispatchAsync<GetAIPromptHistoryQuery, AIPromptHistoryDto?>(
            new GetAIPromptHistoryQuery(name), cancellationToken);
        return history is null ? Problem(AIPromptErrors.NotFound) : Ok(history);
    }

    /// <summary>The text of a version.</summary>
    [HttpGet("{name}/versions/{hash}")]
    [ProducesResponseType<AIPromptVersionDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Version(string name, string hash, CancellationToken cancellationToken)
    {
        if (!NamePattern().IsMatch(name))
            return InvalidName();
        if (!HashPattern().IsMatch(hash))
            return ApiProblem.Validation(HttpContext, "hash", "Version hash must be a lowercase SHA-256.");

        var result = await queryDispatcher.DispatchAsync<GetAIPromptVersionQuery, AIPromptVersionResult>(
            new GetAIPromptVersionQuery(name, hash), cancellationToken);
        return result.Error is null ? Ok(result.Version) : Problem(result.Error);
    }

    /// <summary>Puts an old version back in use.</summary>
    [HttpPost("{name}/revert")]
    [ProducesResponseType<AIPromptDetailDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Revert(
        string name, [FromBody] RevertAiPromptRequest request, CancellationToken cancellationToken)
    {
        if (!NamePattern().IsMatch(name))
            return InvalidName();

        try
        {
            var result = await commandDispatcher.DispatchAsync<RevertAIPromptCommand, RevertAIPromptResult>(
                new RevertAIPromptCommand(name, request.Hash, request.ExpectedRevision, CurrentUser()), cancellationToken);
            return result.Error is null ? Ok(result.Prompt) : Problem(result.Error);
        }
        catch (ValidationException ex)
        {
            return ApiProblem.Validation(HttpContext, ex);
        }
    }

    /// <summary>The history shows people, so the user name comes before the id.</summary>
    private string CurrentUser()
        => User.Identity?.Name ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";

    private ObjectResult InvalidName()
        => ApiProblem.Validation(HttpContext, "name", "Prompt names have up to 80 lowercase letters, digits and hyphens.");

    private ObjectResult Problem(string error) => error switch
    {
        AIPromptErrors.NotFound => ApiProblem.Result(HttpContext, StatusCodes.Status404NotFound, error, "Prompt not found."),
        AIPromptErrors.VersionNotFound => ApiProblem.Result(HttpContext, StatusCodes.Status404NotFound, error,
            "The version is not in the history of the prompt."),
        AIPromptErrors.ReadOnly => ApiProblem.Result(HttpContext, StatusCodes.Status409Conflict, error,
            "The prompt is not used by the system and cannot be changed."),
        AIPromptErrors.AlreadyCurrent => ApiProblem.Result(HttpContext, StatusCodes.Status409Conflict, error,
            "The version is already in use."),
        AIPromptErrors.Conflict => ApiProblem.Result(HttpContext, StatusCodes.Status409Conflict, error,
            "The prompt changed since it was loaded."),
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, "Unknown prompt error.")
    };

    [GeneratedRegex(@"\A[a-z0-9-]{1,80}\z")]
    private static partial Regex NamePattern();

    [GeneratedRegex(@"\A[0-9a-f]{64}\z")]
    private static partial Regex HashPattern();
}

/// <summary>Nullable so that a missing field reaches the validator and is answered with a code.</summary>
public sealed record SaveAiPromptRequest(string? Content, string? Description, long? ExpectedRevision);

public sealed record SaveAiPromptResponse(string Outcome, AIPromptDetailDto Prompt);

public sealed record RevertAiPromptRequest(string? Hash, long? ExpectedRevision);
