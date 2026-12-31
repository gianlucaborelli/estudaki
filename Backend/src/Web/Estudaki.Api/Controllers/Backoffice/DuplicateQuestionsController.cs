using System.Security.Claims;
using Estudaki.Api.Http;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.Commands;
using Estudaki.Modules.Questions.Application.Duplicates;
using Estudaki.Modules.Questions.Application.Queries.CompareDuplicateQuestions;
using Estudaki.Modules.Questions.Application.Queries.GetDuplicateQuestionGroups;
using FluentValidation;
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
        try
        {
            var result = await queryDispatcher.DispatchAsync<GetDuplicateQuestionGroupsQuery, DuplicateQuestionGroupsResult?>(
                new GetDuplicateQuestionGroupsQuery(publicNoticeId, minimumSimilarity), cancellationToken);
            return result is null ? Problem(QuestionUnificationError.PublicNoticeNotFound, []) : Ok(result);
        }
        catch (ValidationException ex)
        {
            return ApiProblem.Validation(HttpContext, ex);
        }
    }

    /// <summary>Differences of the questions of a group. A POST only because of the number of ids: changes nothing.</summary>
    [HttpPost("comparison")]
    [ProducesResponseType<CompareQuestionsResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Compare(string publicNoticeId, [FromBody] CompareQuestionsRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await queryDispatcher.DispatchAsync<CompareDuplicateQuestionsQuery, CompareDuplicateQuestionsResult>(
                new CompareDuplicateQuestionsQuery(publicNoticeId, request.ReferenceQuestionId ?? string.Empty, request.QuestionIds ?? []),
                cancellationToken);
            return result.Error is { } error
                ? Problem(error, result.ErrorQuestionIds)
                : Ok(new CompareQuestionsResponse(result.Questions));
        }
        catch (ValidationException ex)
        {
            return ApiProblem.Validation(HttpContext, ex);
        }
    }

    /// <summary>Keeps one question, linked to every exam of the group, and removes the others.</summary>
    [HttpPost("unification")]
    [ProducesResponseType<UnifyQuestionsResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Unify(string publicNoticeId, [FromBody] UnifyQuestionsRequest request,
        CancellationToken cancellationToken = default)
    {
        try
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
                ? Problem(error, result.QuestionIds)
                : Ok(new UnifyQuestionsResponse(result.QuestionId, result.ExamCount, result.RemovedCount));
        }
        catch (ValidationException ex)
        {
            return ApiProblem.Validation(HttpContext, ex);
        }
    }

    private string CurrentUser()
        => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.Identity?.Name ?? "unknown";

    private ObjectResult Problem(QuestionUnificationError error, IReadOnlyList<string> questionIds)
    {
        var (status, code, title) = error switch
        {
            QuestionUnificationError.PublicNoticeNotFound =>
                (StatusCodes.Status404NotFound, "public_notice.not_found", "Public notice not found."),
            QuestionUnificationError.QuestionMissing =>
                (StatusCodes.Status409Conflict, "question_unification.question_missing", "Some question no longer exists."),
            QuestionUnificationError.NotInPublicNotice =>
                (StatusCodes.Status409Conflict, "question_unification.not_in_public_notice", "Some question does not belong to the public notice."),
            QuestionUnificationError.SameExam =>
                (StatusCodes.Status409Conflict, "question_unification.same_exam", "The group has different questions of the same exam."),
            QuestionUnificationError.ContentChanged =>
                (StatusCodes.Status409Conflict, "question_unification.content_changed", "The text of some question changed after it was checked."),
            QuestionUnificationError.PublishedNotConfirmed =>
                (StatusCodes.Status409Conflict, "question_unification.published_not_confirmed", "The removal of published questions was not confirmed."),
            QuestionUnificationError.Outdated =>
                (StatusCodes.Status409Conflict, "question_unification.outdated", "The kept question changed during the operation."),
            QuestionUnificationError.Incomplete =>
                (StatusCodes.Status500InternalServerError, "question_unification.incomplete", "Some copies were not removed."),
            _ => throw new ArgumentOutOfRangeException(nameof(error), error, null)
        };

        var problem = ApiProblem.Create(HttpContext, status, code, title);
        problem.Extensions["questionIds"] = questionIds;
        return new ObjectResult(problem) { StatusCode = status, ContentTypes = { ApiProblem.ContentType } };
    }
}

public sealed record CompareQuestionsRequest(string? ReferenceQuestionId, IReadOnlyList<string>? QuestionIds);

public sealed record CompareQuestionsResponse(IReadOnlyList<QuestionComparison> Questions);

public sealed record UnifyQuestionsRequest(
    string? KeptQuestionId, IReadOnlyList<UnifyQuestionItem>? Questions, IReadOnlyList<string>? ConfirmedPublishedQuestionIds);

public sealed record UnifyQuestionItem(string? QuestionId, string? ContentHash);

public sealed record UnifyQuestionsResponse(string QuestionId, int ExamCount, int RemovedCount);
