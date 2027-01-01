using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Threading.Channels;
using Estudaki.Api.Http;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.Commands.Reviews.DecideQuestionReviewItem;
using Estudaki.Modules.Questions.Application.Commands.Reviews.RequestPublicNoticeReview;
using Estudaki.Modules.Questions.Application.Commands.Reviews.RequestQuestionReview;
using Estudaki.Modules.Questions.Application.Queries.Reviews.GetPublicNoticeReviewProgress;
using Estudaki.Modules.Questions.Application.Queries.Reviews.GetQuestionReviewDetail;
using Estudaki.Modules.Questions.Application.Queries.Reviews.GetQuestionReviewHistory;
using Estudaki.Modules.Questions.Application.Queries.Reviews.GetQuestionReviewNotes;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Application.Reviews;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Estudaki.Api.Controllers.Backoffice;

/// <summary>AI review of questions with human acceptance (#15). Thin: translates HTTP to commands and queries.</summary>
[ApiController]
[Route("api/questions")]
[Authorize(Roles = "Admin,Backoffice")]
public sealed class QuestionReviewsController(
    ICommandDispatcher commandDispatcher,
    IQueryDispatcher queryDispatcher,
    IQuestionReviewNotifier notifier) : ControllerBase
{
    public const string ReviewUpdatedEvent = "review-updated";
    public const string PingEvent = "ping";

    /// <summary>Interval of the keep-alive event of the SSE stream.</summary>
    internal TimeSpan PingInterval { get; init; } = TimeSpan.FromSeconds(25);

    /// <summary>Reviews every question of a public notice (or only counts them, with <c>dryRun</c>).</summary>
    [HttpPost("reviews")]
    [ProducesResponseType<RequestReviewResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<RequestReviewResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RequestPublicNoticeReview(
        [FromBody] RequestPublicNoticeReviewRequest request,
        CancellationToken cancellationToken)
    {
        RequestPublicNoticeReviewResult result;
        try
        {
            result = await commandDispatcher.DispatchAsync<RequestPublicNoticeReviewCommand, RequestPublicNoticeReviewResult>(
                new RequestPublicNoticeReviewCommand(request.PublicNoticeId ?? string.Empty, CurrentUser(), request.DryRun),
                cancellationToken);
        }
        catch (ValidationException ex)
        {
            return ApiProblem.Validation(HttpContext, ex);
        }

        if (!result.Found)
            return PublicNoticeNotFound();

        var response = new RequestReviewResponse(result.Total, result.Sent, result.SkippedInProgress, result.FailedToSend);
        return request.DryRun ? Ok(response) : Accepted(response);
    }

    /// <summary>Progress of the reviews of a public notice (latest review of each question).</summary>
    [HttpGet("reviews")]
    [ProducesResponseType<ReviewProgressResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProgress([FromQuery] string? publicNoticeId, CancellationToken cancellationToken)
    {
        var progress = await GetProgressAsync(publicNoticeId, cancellationToken);
        return progress is null ? PublicNoticeNotFound() : Ok(ReviewProgressResponse.From(progress));
    }

    /// <summary>
    /// Server-Sent Events with the review updates of a public notice: <c>review-updated</c> when a
    /// review reaches AwaitingDecision, Decided or Failed, and <c>ping</c> every 25 seconds.
    /// There is no replay: after reconnecting, the client reloads the progress.
    /// </summary>
    [HttpGet("reviews/events")]
    [Produces("text/event-stream")]
    public async Task<IActionResult> Events([FromQuery] string? publicNoticeId, CancellationToken cancellationToken)
    {
        if (await GetProgressAsync(publicNoticeId, cancellationToken) is null)
            return PublicNoticeNotFound();

        HttpContext.Response.Headers.CacheControl = "no-cache";
        HttpContext.Response.Headers["X-Accel-Buffering"] = "no";
        var updates = notifier.Subscribe(publicNoticeId!, cancellationToken);
        return new SseActionResult(TypedResults.ServerSentEvents(Stream(updates, cancellationToken)));
    }

    internal async IAsyncEnumerable<SseItem<object>> Stream(
        IAsyncEnumerable<QuestionReviewUpdate> updates,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var events = Channel.CreateUnbounded<SseItem<object>>(new UnboundedChannelOptions { SingleReader = true });
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        var forward = Task.Run(async () =>
        {
            try
            {
                await foreach (var update in updates.WithCancellation(stop.Token))
                    await events.Writer.WriteAsync(
                        new SseItem<object>(ReviewUpdatedResponse.From(update), ReviewUpdatedEvent), stop.Token);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                events.Writer.TryComplete();
            }
        }, CancellationToken.None);

        var ping = Task.Run(async () =>
        {
            try
            {
                using var timer = new PeriodicTimer(PingInterval);
                while (await timer.WaitForNextTickAsync(stop.Token))
                    await events.Writer.WriteAsync(new SseItem<object>(new { }, PingEvent), stop.Token);
            }
            catch (OperationCanceledException)
            {
            }
        }, CancellationToken.None);

        // First event right away, so the headers reach the browser and EventSource opens.
        yield return new SseItem<object>(new { }, PingEvent);

        try
        {
            while (await events.Reader.WaitToReadAsync(stop.Token))
                while (events.Reader.TryRead(out var item))
                    yield return item;
        }
        finally
        {
            await stop.CancelAsync();
            // The ping honours the token; the forwarding ends when the subscription observes the
            // cancellation, so it is not awaited (a source that ignores it must not hold the request).
            await ping;
            _ = forward.ContinueWith(task => _ = task.Exception, TaskContinuationOptions.OnlyOnFaulted);
        }
    }

    /// <summary>Reviews one question (US3). 202 with <c>status: Failed</c> when it could not be published.</summary>
    [HttpPost("{questionId}/reviews")]
    [ProducesResponseType<RequestQuestionReviewResponse>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> RequestQuestionReview(string questionId, CancellationToken cancellationToken)
    {
        RequestQuestionReviewResult result;
        try
        {
            result = await commandDispatcher.DispatchAsync<RequestQuestionReviewCommand, RequestQuestionReviewResult>(
                new RequestQuestionReviewCommand(questionId, CurrentUser()), cancellationToken);
        }
        catch (ValidationException ex)
        {
            return ApiProblem.Validation(HttpContext, ex);
        }

        return result.Error switch
        {
            RequestQuestionReviewError.QuestionNotFound => QuestionNotFound(),
            RequestQuestionReviewError.AlreadyInProgress => ApiProblem.Result(HttpContext, StatusCodes.Status409Conflict,
                "question_review.already_in_progress", "The question already has a review in progress."),
            _ => Accepted(new RequestQuestionReviewResponse(result.ReviewId!.Value, result.Status!))
        };
    }

    /// <summary>Reviews of a question, most recent first.</summary>
    [HttpGet("{questionId}/reviews")]
    [ProducesResponseType<IReadOnlyList<QuestionReviewHistoryEntry>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHistory(string questionId, CancellationToken cancellationToken)
    {
        var history = await queryDispatcher.DispatchAsync<GetQuestionReviewHistoryQuery, IReadOnlyList<QuestionReviewHistoryEntry>?>(
            new GetQuestionReviewHistoryQuery(questionId), cancellationToken);
        return history is null ? QuestionNotFound() : Ok(history);
    }

    /// <summary>Detail of a review, with the items computed from the record and their state.</summary>
    [HttpGet("reviews/{reviewId:guid}")]
    [ProducesResponseType<ReviewDetailResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReview(Guid reviewId, CancellationToken cancellationToken)
    {
        var result = await queryDispatcher.DispatchAsync<GetQuestionReviewDetailQuery, QuestionReviewDetailResult>(
            new GetQuestionReviewDetailQuery(reviewId), cancellationToken);

        return result.Error switch
        {
            QuestionReviewDetailError.ReviewNotFound => ReviewNotFound(),
            QuestionReviewDetailError.QuestionNotFound => QuestionNotFound(),
            QuestionReviewDetailError.RecordUnavailable => RecordUnavailable(),
            _ => Ok(ReviewDetailResponse.From(result.Detail!))
        };
    }

    /// <summary>Review notes of a question and of its support texts, most recent first.</summary>
    [HttpGet("{questionId}/review-notes")]
    [ProducesResponseType<IReadOnlyList<ReviewNoteResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNotes(string questionId, CancellationToken cancellationToken)
    {
        var notes = await queryDispatcher.DispatchAsync<GetQuestionReviewNotesQuery, IReadOnlyList<QuestionReviewNote>?>(
            new GetQuestionReviewNotesQuery(questionId), cancellationToken);
        return notes is null ? QuestionNotFound() : Ok(notes.Select(ReviewNoteResponse.From).ToList());
    }

    /// <summary>Confirms one item of the review, with a decision for each of its changes.</summary>
    [HttpPost("reviews/{reviewId:guid}/decisions")]
    [ProducesResponseType<ReviewDetailResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Decide(Guid reviewId, [FromBody] DecideReviewItemRequest request,
        CancellationToken cancellationToken)
    {
        var changes = new List<ReviewChangeDecision>();
        var requested = request.Changes ?? [];
        for (var index = 0; index < requested.Count; index++)
        {
            var change = requested[index];
            if (!Enum.TryParse<ReviewDecision>(change.Decision, ignoreCase: false, out var decision)
                || decision is not (ReviewDecision.Accepted or ReviewDecision.Rejected) || int.TryParse(change.Decision, out _))
                return ApiProblem.Validation(HttpContext, $"changes[{index}].decision", "Decision must be Accepted or Rejected.");
            changes.Add(new ReviewChangeDecision(change.ChangeId ?? string.Empty, decision, change.Note));
        }

        DecideQuestionReviewItemResult result;
        try
        {
            result = await commandDispatcher.DispatchAsync<DecideQuestionReviewItemCommand, DecideQuestionReviewItemResult>(
                new DecideQuestionReviewItemCommand(reviewId, request.Field ?? string.Empty, changes, CurrentUser()),
                cancellationToken);
        }
        catch (ValidationException ex)
        {
            return ApiProblem.Validation(HttpContext, ex);
        }

        return result.Error switch
        {
            DecideQuestionReviewItemError.ReviewNotFound => ReviewNotFound(),
            DecideQuestionReviewItemError.ItemNotFound => ApiProblem.Result(HttpContext, StatusCodes.Status404NotFound,
                "question_review.item_not_found", "Review item not found."),
            DecideQuestionReviewItemError.QuestionNotFound => QuestionNotFound(),
            DecideQuestionReviewItemError.NotAwaitingDecision => ApiProblem.Result(HttpContext, StatusCodes.Status409Conflict,
                "question_review.not_awaiting_decision", "The review is not awaiting a decision."),
            DecideQuestionReviewItemError.ItemAlreadyDecided => ApiProblem.Result(HttpContext, StatusCodes.Status409Conflict,
                "question_review.item_already_decided", "The item was already decided."),
            DecideQuestionReviewItemError.ItemOutdated => ApiProblem.Result(HttpContext, StatusCodes.Status409Conflict,
                "question_review.item_outdated", "The question changed after the review."),
            DecideQuestionReviewItemError.InvalidClassification => ApiProblem.Result(HttpContext,
                StatusCodes.Status422UnprocessableEntity, "question_review.invalid_classification",
                "The resulting classification has a blank or too long name."),
            DecideQuestionReviewItemError.ChangesMismatch => ApiProblem.Result(HttpContext, StatusCodes.Status400BadRequest,
                "question_review.changes_mismatch", "The changes sent are not the changes of the item."),
            DecideQuestionReviewItemError.RecordUnavailable => RecordUnavailable(),
            _ => Ok(ReviewDetailResponse.From(result.Detail!))
        };
    }

    private ObjectResult QuestionNotFound()
        => ApiProblem.Result(HttpContext, StatusCodes.Status404NotFound, "question.not_found", "Question not found.");

    private ObjectResult ReviewNotFound()
        => ApiProblem.Result(HttpContext, StatusCodes.Status404NotFound, "question_review.not_found", "Review not found.");

    private ObjectResult RecordUnavailable()
        => ApiProblem.Result(HttpContext, StatusCodes.Status502BadGateway, "question_review.record_unavailable",
            "The review record could not be read.");

    private Task<QuestionReviewProgress?> GetProgressAsync(string? publicNoticeId, CancellationToken cancellationToken)
        => queryDispatcher.DispatchAsync<GetPublicNoticeReviewProgressQuery, QuestionReviewProgress?>(
            new GetPublicNoticeReviewProgressQuery(publicNoticeId ?? string.Empty), cancellationToken);

    private string CurrentUser()
        => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.Identity?.Name ?? "unknown";

    private ObjectResult PublicNoticeNotFound()
        => ApiProblem.Result(HttpContext, StatusCodes.Status404NotFound, "public_notice.not_found", "Public notice not found.");

    /// <summary>Runs a minimal-API result from an MVC action.</summary>
    private sealed class SseActionResult(IResult result) : IActionResult
    {
        public IResult Result { get; } = result;

        public Task ExecuteResultAsync(ActionContext context) => Result.ExecuteAsync(context.HttpContext);
    }
}

public sealed class RequestPublicNoticeReviewRequest
{
    public string? PublicNoticeId { get; init; }
    public bool DryRun { get; init; }
}

public sealed record RequestReviewResponse(int Total, int Sent, int SkippedInProgress, int FailedToSend);

public sealed record ReviewCountsResponse(int Pending, int Failed, int AwaitingDecision, int Decided, int None)
{
    public static ReviewCountsResponse From(QuestionReviewCounts counts)
        => new(counts.Pending, counts.Failed, counts.AwaitingDecision, counts.Decided, counts.None);
}

public sealed record ReviewProgressItemResponse(string QuestionId, int? QuestionNumber, Guid? LatestReviewId, string Status,
    string? Error);

public sealed record ReviewProgressResponse(ReviewCountsResponse Counts, IReadOnlyList<ReviewProgressItemResponse> Questions)
{
    public static ReviewProgressResponse From(QuestionReviewProgress progress)
        => new(ReviewCountsResponse.From(progress.Counts),
            progress.Questions
                .Select(item => new ReviewProgressItemResponse(item.QuestionId, item.QuestionNumber, item.LatestReviewId,
                    item.Status, item.Error))
                .ToList());
}

public sealed record ReviewUpdatedResponse(Guid ReviewId, string QuestionId, string Status, string? Error, ReviewCountsResponse Counts)
{
    public static ReviewUpdatedResponse From(QuestionReviewUpdate update)
        => new(update.ReviewId, update.QuestionId, update.Status, update.Error, ReviewCountsResponse.From(update.Counts));
}

public sealed record RequestQuestionReviewResponse(Guid ReviewId, string Status);

public sealed class DecideReviewItemRequest
{
    public string? Field { get; init; }
    public List<DecideReviewChangeRequest>? Changes { get; init; }
}

public sealed class DecideReviewChangeRequest
{
    public string? ChangeId { get; init; }
    public string? Decision { get; init; }
    public string? Note { get; init; }
}

public sealed record ReviewChangeResponse(
    string Id,
    string Removed,
    string Inserted,
    int Start,
    string ContextBefore,
    string ContextAfter,
    IReadOnlyList<string> Labels,
    string? Decision);

public sealed record ReviewHiddenChangeResponse(string Removed, string Inserted, string Note);

public sealed record ReviewNoteResponse(
    Guid Id,
    string Field,
    string TargetType,
    string Removed,
    string Inserted,
    string ContextBefore,
    string ContextAfter,
    string Note,
    Guid ReviewId,
    string CreatedBy,
    DateTime CreatedAt)
{
    public static ReviewNoteResponse From(QuestionReviewNote note) => new(
        note.Id, note.Field, note.TargetType.ToString(), note.Removed, note.Inserted, note.ContextBefore,
        note.ContextAfter, note.Note, note.ConsultationId, note.CreatedBy, note.CreatedAt);
}

public sealed record ReviewDefectResponse(string Type, string Description, string Severity);

public sealed record ReviewItemResponse(
    string Field,
    string Kind,
    object Before,
    object After,
    string State,
    bool TypographyOnly,
    int? SupportUsageCount,
    string? DecidedBy,
    DateTime? DecidedAt,
    IReadOnlyList<ReviewChangeResponse> Changes,
    IReadOnlyList<ReviewHiddenChangeResponse> HiddenChanges);

public sealed record ReviewDetailResponse(
    Guid ReviewId,
    string QuestionId,
    string PublicNoticeId,
    string Status,
    string? Error,
    string RequestedBy,
    DateTime RequestedAt,
    DateTime? CompletedAt,
    DateTime? DecidedAt,
    string Summary,
    IReadOnlyList<ReviewDefectResponse> Defects,
    IReadOnlyList<ReviewItemResponse> Items,
    QuestionReviewPrompts? Prompts)
{
    public static ReviewDetailResponse From(QuestionReviewDetail detail) => new(
        detail.ReviewId, detail.QuestionId, detail.PublicNoticeId, detail.Status, detail.Error, detail.RequestedBy,
        detail.RequestedAt, detail.CompletedAt, detail.DecidedAt, detail.Summary,
        detail.Defects.Select(defect => new ReviewDefectResponse(defect.Type, defect.Description, defect.Severity)).ToList(),
        detail.Items.Select(item => new ReviewItemResponse(
            item.Field, item.Kind.ToString(), item.Before, item.After, item.State.ToString(), item.TypographyOnly,
            item.SupportUsageCount, item.DecidedBy, item.DecidedAt,
            item.Changes.Select(change => new ReviewChangeResponse(
                change.Id, change.Removed, change.Inserted, change.Start, change.ContextBefore, change.ContextAfter,
                change.Labels, change.Decision?.ToString())).ToList(),
            item.HiddenChanges.Select(hidden => new ReviewHiddenChangeResponse(hidden.Removed, hidden.Inserted, hidden.Note)).ToList()))
            .ToList(),
        detail.Prompts);
}
