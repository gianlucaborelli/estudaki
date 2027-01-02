using System.Text.RegularExpressions;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Estudaki.Modules.Ai.Application.Errors;
using Estudaki.Modules.Ai.Application.Prompts;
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
        if (!AiPromptHttp.IsName(name))
            return this.InvalidName();

        var prompt = await queryDispatcher.DispatchAsync<GetAIPromptQuery, AIPromptDetailDto?>(
            new GetAIPromptQuery(name), cancellationToken);
        return prompt is null ? this.PromptError(AIPromptErrors.NotFound) : Ok(prompt);
    }

    /// <summary>Saves the text and the description; a different text becomes the version in use.</summary>
    [HttpPut("{name}")]
    [ProducesResponseType<SaveAiPromptResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Save(
        string name, [FromBody] SaveAiPromptRequest request, CancellationToken cancellationToken)
    {
        if (!AiPromptHttp.IsName(name))
            return this.InvalidName();

        var result = await commandDispatcher.DispatchAsync<SaveAIPromptCommand, SaveAIPromptResult>(
            new SaveAIPromptCommand(name, request.Content, request.Description, request.ExpectedRevision, this.CurrentUser()),
            cancellationToken);
        return result.Error is null
            ? Ok(new SaveAiPromptResponse(result.Outcome!, result.Prompt!))
            : this.PromptError(result.Error);
    }

    /// <summary>Versions, changes and how many consultations used each version.</summary>
    [HttpGet("{name}/versions")]
    [ProducesResponseType<AIPromptHistoryDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Versions(string name, CancellationToken cancellationToken)
    {
        if (!AiPromptHttp.IsName(name))
            return this.InvalidName();

        var history = await queryDispatcher.DispatchAsync<GetAIPromptHistoryQuery, AIPromptHistoryDto?>(
            new GetAIPromptHistoryQuery(name), cancellationToken);
        return history is null ? this.PromptError(AIPromptErrors.NotFound) : Ok(history);
    }

    /// <summary>The text of a version.</summary>
    [HttpGet("{name}/versions/{hash}")]
    [ProducesResponseType<AIPromptVersionDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Version(string name, string hash, CancellationToken cancellationToken)
    {
        if (!AiPromptHttp.IsName(name))
            return this.InvalidName();
        if (!HashPattern().IsMatch(hash))
            return this.ValidationError("hash", AiMessages.VersionInvalid);

        var result = await queryDispatcher.DispatchAsync<GetAIPromptVersionQuery, AIPromptVersionResult>(
            new GetAIPromptVersionQuery(name, hash), cancellationToken);
        return result.Error is null ? Ok(result.Version) : this.PromptError(result.Error);
    }

    /// <summary>Puts an old version back in use.</summary>
    [HttpPost("{name}/revert")]
    [ProducesResponseType<AIPromptDetailDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Revert(
        string name, [FromBody] RevertAiPromptRequest request, CancellationToken cancellationToken)
    {
        if (!AiPromptHttp.IsName(name))
            return this.InvalidName();

        var result = await commandDispatcher.DispatchAsync<RevertAIPromptCommand, RevertAIPromptResult>(
            new RevertAIPromptCommand(name, request.Hash, request.ExpectedRevision, this.CurrentUser()), cancellationToken);
        return result.Error is null ? Ok(result.Prompt) : this.PromptError(result.Error);
    }

    [GeneratedRegex(@"\A[0-9a-f]{64}\z")]
    private static partial Regex HashPattern();
}

/// <summary>Nullable so that a missing field reaches the validator and is answered with a code.</summary>
public sealed record SaveAiPromptRequest(string? Content, string? Description, long? ExpectedRevision);

public sealed record SaveAiPromptResponse(string Outcome, AIPromptDetailDto Prompt);

public sealed record RevertAiPromptRequest(string? Hash, long? ExpectedRevision);
