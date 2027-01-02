using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Ai.Application.Prompts;
using Estudaki.Modules.Ai.Application.Prompts.Complements;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Estudaki.Api.Controllers.Backoffice;

/// <summary>
/// Complementary prompts by exam category (#49). Reading one, its history and reverting a version are in
/// <see cref="AiPromptsController"/>, which accepts the name of a complement.
/// </summary>
[ApiController]
[Route("api/ai/prompt-complements")]
[Authorize(Roles = "Admin,Backoffice")]
public sealed class AiPromptComplementsController(
    ICommandDispatcher commandDispatcher,
    IQueryDispatcher queryDispatcher) : ControllerBase
{
    /// <summary>Every category of a default prompt, with its complements in the order sent.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AIPromptComplementCategoryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] string? prompt, CancellationToken cancellationToken)
    {
        var categories = await queryDispatcher.DispatchAsync<GetAIPromptComplementsQuery, IReadOnlyList<AIPromptComplementCategoryDto>?>(
            new GetAIPromptComplementsQuery(prompt ?? string.Empty), cancellationToken);
        return categories is null ? this.PromptError(AIPromptErrors.NotFound) : Ok(categories);
    }

    /// <summary>Creates a complement at the end of the order of its category.</summary>
    [HttpPost]
    [ProducesResponseType<AIPromptDetailDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateAiPromptComplementRequest request, CancellationToken cancellationToken)
    {
        var result = await commandDispatcher.DispatchAsync<CreateAIPromptComplementCommand, AIPromptComplementResult>(
            new CreateAIPromptComplementCommand(request.Prompt, request.Category, request.Title, request.Content,
                request.IsActive, this.CurrentUser()), cancellationToken);
        return result.Error is null
            ? Created($"/api/ai/prompts/{result.Prompt!.Name}", result.Prompt)
            : this.PromptError(result.Error);
    }

    /// <summary>Saves the title and the text, without changing whether it is active.</summary>
    [HttpPut("{name}")]
    [ProducesResponseType<SaveAiPromptResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Save(
        string name, [FromBody] SaveAiPromptComplementRequest request, CancellationToken cancellationToken)
    {
        if (!AiPromptHttp.IsName(name))
            return this.InvalidName();

        var result = await commandDispatcher.DispatchAsync<SaveAIPromptComplementCommand, SaveAIPromptResult>(
            new SaveAIPromptComplementCommand(name, request.Title, request.Content, request.ExpectedRevision, this.CurrentUser()),
            cancellationToken);
        return result.Error is null
            ? Ok(new SaveAiPromptResponse(result.Outcome!, result.Prompt!))
            : this.PromptError(result.Error);
    }

    /// <summary>Turns a complement on or off.</summary>
    [HttpPut("{name}/active")]
    [ProducesResponseType<AIPromptDetailDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SetActive(
        string name, [FromBody] SetAiPromptComplementActiveRequest request, CancellationToken cancellationToken)
    {
        if (!AiPromptHttp.IsName(name))
            return this.InvalidName();

        var result = await commandDispatcher.DispatchAsync<SetAIPromptComplementActiveCommand, AIPromptComplementResult>(
            new SetAIPromptComplementActiveCommand(name, request.IsActive, request.ExpectedRevision), cancellationToken);
        return result.Error is null ? Ok(result.Prompt) : this.PromptError(result.Error);
    }

    /// <summary>Deletes a complement that was never used.</summary>
    [HttpDelete("{name}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(string name, [FromQuery] long? expectedRevision, CancellationToken cancellationToken)
    {
        if (!AiPromptHttp.IsName(name))
            return this.InvalidName();

        var result = await commandDispatcher.DispatchAsync<DeleteAIPromptComplementCommand, DeleteAIPromptComplementResult>(
            new DeleteAIPromptComplementCommand(name, expectedRevision), cancellationToken);
        return result.Error is null ? NoContent() : this.PromptError(result.Error);
    }

    /// <summary>Sets the order of the complements of a category.</summary>
    [HttpPut("order")]
    [ProducesResponseType<AIPromptComplementCategoryDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Reorder([FromBody] ReorderAiPromptComplementsRequest request, CancellationToken cancellationToken)
    {
        var result = await commandDispatcher.DispatchAsync<ReorderAIPromptComplementsCommand, ReorderAIPromptComplementsResult>(
            new ReorderAIPromptComplementsCommand(request.Prompt, request.Category, request.Names, request.ExpectedRevision),
            cancellationToken);
        return result.Error is null ? Ok(result.Category) : this.PromptError(result.Error);
    }

    /// <summary>The exact instructions a consultation of the category would send now.</summary>
    [HttpGet("preview")]
    [ProducesResponseType<AIPromptPreviewDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Preview(
        [FromQuery] string? prompt, [FromQuery] string? category, CancellationToken cancellationToken)
    {
        var result = await queryDispatcher.DispatchAsync<PreviewAIPromptQuery, PreviewAIPromptResult>(
            new PreviewAIPromptQuery(prompt, category), cancellationToken);
        return result.Error is null ? Ok(result.Preview) : this.PromptError(result.Error);
    }
}

/// <summary>Nullable so that a missing field reaches the validator and is answered with a code.</summary>
public sealed record CreateAiPromptComplementRequest(string? Prompt, string? Category, string? Title, string? Content, bool? IsActive);

public sealed record SaveAiPromptComplementRequest(string? Title, string? Content, long? ExpectedRevision);

public sealed record SetAiPromptComplementActiveRequest(bool? IsActive, long? ExpectedRevision);

public sealed record ReorderAiPromptComplementsRequest(
    string? Prompt, string? Category, IReadOnlyList<string>? Names, long? ExpectedRevision);
