using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.Commands.CreateQuestionIssue;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Application.Queries.GetFilterParameters;
using Estudaki.Modules.Questions.Application.Queries.GetQuestionById;
using Estudaki.Modules.Questions.Application.Queries.SearchQuestions;
using Estudaki.Modules.Questions.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Estudaki.Api.Security;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Estudaki.Modules.Questions.Application.Errors;

namespace Estudaki.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public class QuestionsController (ICommandDispatcher commandDispatcher, IQueryDispatcher queryDispatcher) : ControllerBase
{
    public ICommandDispatcher CommandDispatcher = commandDispatcher;
    public IQueryDispatcher QueryDispatcher = queryDispatcher;

    [HttpGet]
    public async Task<IActionResult> GetQuestions([FromQuery] FilterParameters query)
    {
        if (query.Page < 1)
            return this.ValidationError("page", QuestionMessages.PageInvalid);

        var queryRequest = new SearchQuestionsPaginatedQuery(query);
        var result = await QueryDispatcher.DispatchAsync<SearchQuestionsPaginatedQuery, PagedResult<QuestionDto>>(queryRequest);
        return Ok(result);
    }

    [HttpGet("parameters")]
    public async Task<IActionResult> GetParameters([FromQuery] FilterParameters query)
    {
        var queryRequest = new GetFilterParametersQuery(query);
        var result = await QueryDispatcher.DispatchAsync<GetFilterParametersQuery, FilterParameters>(queryRequest);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetQuestionById(string id)
    {
        var queryRequest = new GetQuestionByIdQuery(id);
        var result = await QueryDispatcher.DispatchAsync<GetQuestionByIdQuery, QuestionDto?>(queryRequest);

        return result is null ? this.Error(QuestionErrors.QuestionNotFound) : Ok(result);
    }

    [HttpPost("{id}/issues")]
    [EnableRateLimiting(RateLimitPolicies.PublicWrite)]
    public async Task<IActionResult> CreateIssue([FromRoute] string id, [FromBody] CreateQuestionIssueCommand command)
    {
        command.QuestionId = id;
        var result = await CommandDispatcher.DispatchAsync<CreateQuestionIssueCommand, CommandResult>(command);
        return result.Success ? Ok(result.Data) : this.Failure(result);
    }
}
