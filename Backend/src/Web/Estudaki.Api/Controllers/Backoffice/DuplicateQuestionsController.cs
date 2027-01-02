using System.Security.Claims;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Estudaki.Modules.Questions.Application.Commands;
using Estudaki.Modules.Questions.Application.Duplicates;
using Estudaki.Modules.Questions.Application.Queries.CompareDuplicateQuestions;
using Estudaki.Modules.Questions.Application.Queries.GetDuplicateQuestionGroups;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Estudaki.Api.Controllers.Backoffice;

/// <summary>Finds and unifies copies of a question among the exams of a public notice (#48).</summary>
[ApiController]
[Route("api/exams/{publicNoticeId}/duplicate-questions")]
[Authorize(Roles = "Admin,Backoffice")]
public sealed class DuplicateQuestionsController(ICommandDispatcher commandDispatcher, IQueryDispatcher queryDispatcher) : ControllerBase
{
    /// <summary>Groups of probable copies. Changes nothing.</summary>
    [HttpGet]
    [ProducesResponseType<DuplicateQuestionGroupsResult>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGroups(
        string publicNoticeId,
        [FromQuery] int minimumSimilarity = GetDuplicateQuestionGroupsQuery.DefaultSimilarity,
        CancellationToken cancellationToken = default)
    {
        var result = await queryDispatcher.DispatchAsync<GetDuplicateQuestionGroupsQuery, DuplicateQuestionGroupsResult?>(
            new GetDuplicateQuestionGroupsQuery(publicNoticeId, minimumSimilarity), cancellationToken);
        return result is null ? UnificationError(QuestionUnificationError.PublicNoticeNotFound, []) : Ok(result);
    }

    /// <summary>Differences of the questions of a group. A POST only because of the number of ids: changes nothing.</summary>
    [HttpPost("comparison")]
    [ProducesResponseType<CompareQuestionsResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Compare(string publicNoticeId, [FromBody] CompareQuestionsRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await queryDispatcher.DispatchAsync<CompareDuplicateQuestionsQuery, CompareDuplicateQuestionsResult>(
            new CompareDuplicateQuestionsQuery(publicNoticeId, request.ReferenceQuestionId ?? string.Empty, request.QuestionIds ?? []),
            cancellationToken);
        return result.Error is { } error
            ? UnificationError(error, result.ErrorQuestionIds)
            : Ok(new CompareQuestionsResponse(result.Questions));
    }

    /// <summary>Keeps one question, linked to every exam of the group, and removes the others.</summary>
    [HttpPost("unification")]
    [ProducesResponseType<UnifyQuestionsResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Unify(string publicNoticeId, [FromBody] UnifyQuestionsRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await commandDispatcher.DispatchAsync<UnifyQuestionCommand, UnifyQuestionResult>(
            new UnifyQuestionCommand(
                publicNoticeId,
                request.KeptQuestionId ?? string.Empty,
                (request.Questions ?? [])
                    .Select(question => new QuestionToUnify(question.QuestionId ?? string.Empty, question.ContentHash ?? string.Empty))
                    .ToList(),
                request.ConfirmedPublishedQuestionIds ?? [],
                CurrentUser()),
            cancellationToken);
        return result.Error is { } error
            ? UnificationError(error, result.QuestionIds)
            : Ok(new UnifyQuestionsResponse(result.QuestionId, result.ExamCount, result.RemovedCount));
    }

    private string CurrentUser()
        => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.Identity?.Name ?? "unknown";

    private ApiErrorResult UnificationError(QuestionUnificationError error, IReadOnlyList<string> questionIds)
        => this.Error(error.ToError(), new Dictionary<string, object?> { ["questionIds"] = questionIds });
}

public sealed record CompareQuestionsRequest(string? ReferenceQuestionId, IReadOnlyList<string>? QuestionIds);

public sealed record CompareQuestionsResponse(IReadOnlyList<QuestionComparison> Questions);

public sealed record UnifyQuestionsRequest(
    string? KeptQuestionId, IReadOnlyList<UnifyQuestionItem>? Questions, IReadOnlyList<string>? ConfirmedPublishedQuestionIds);

public sealed record UnifyQuestionItem(string? QuestionId, string? ContentHash);

public sealed record UnifyQuestionsResponse(string QuestionId, int ExamCount, int RemovedCount);
