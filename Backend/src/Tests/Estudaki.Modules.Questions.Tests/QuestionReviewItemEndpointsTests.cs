using Estudaki.Api.Controllers.Backoffice;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Estudaki.Modules.Questions.Application.Commands.Reviews.DecideQuestionReviewItem;
using Estudaki.Modules.Questions.Application.Commands.Reviews.RequestQuestionReview;
using Estudaki.Modules.Questions.Application.Queries.Reviews.GetQuestionReviewHistory;
using Estudaki.Modules.Questions.Application.Queries.Reviews.GetQuestionReviewNotes;
using Estudaki.Modules.Questions.Application.Reviews;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Reviews;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static Estudaki.Modules.Questions.Tests.QuestionReviewsControllerTests;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>Endpoints of the review detail, the decision per item, the single review and the history.</summary>
public class QuestionReviewItemEndpointsTests
{
    private readonly FakeDispatcher _dispatcher = new();
    private readonly QuestionReviewsController _controller;

    private static readonly QuestionReviewDetail Detail = new(
        Guid.CreateVersion7(), "q1", "n1", "AwaitingDecision", null, "u1", DateTime.UtcNow, DateTime.UtcNow, null,
        "Resumo", [],
        [
            new QuestionReviewItem("statement", QuestionReviewItemKind.Statement, "<p>a</p>", "<p>b</p>")
            {
                Changes = [new QuestionReviewChange("c1", "a", "b", 3, "<p>", "</p>", ["x>y"])],
                HiddenChanges = [new QuestionReviewHiddenChange("o ", "", "Está no caderno.")],
                TypographyOnly = true
            },
            new QuestionReviewItem("subAreas", QuestionReviewItemKind.SubAreas, new[] { "A" }, new[] { "A", "B" },
                QuestionReviewItemState.Accepted, null, "ana", DateTime.UtcNow)
        ]);

    public QuestionReviewItemEndpointsTests()
    {
        _controller = new QuestionReviewsController(_dispatcher, _dispatcher, new InMemoryNotifierStub());
        SignIn(_controller, "user-7");
    }

    private sealed class InMemoryNotifierStub : IQuestionReviewNotifier
    {
        public Task NotifyAsync(QuestionReviewUpdate update, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public IAsyncEnumerable<QuestionReviewUpdate> Subscribe(string publicNoticeId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    [Fact]
    public async Task Detail_returns_the_changes_hidden_changes_and_typography_flag()
    {
        _dispatcher.Handle = _ => new QuestionReviewDetailResult(Detail, null);

        var body = Assert.IsType<ReviewDetailResponse>(Assert.IsType<OkObjectResult>(await _controller.GetReview(Detail.ReviewId, default)).Value);

        var item = body.Items[0];
        Assert.True(item.TypographyOnly);
        var change = item.Changes.Single();
        Assert.Equal(("c1", "a", "b", 3, "<p>", "</p>", (string?)null),
            (change.Id, change.Removed, change.Inserted, change.Start, change.ContextBefore, change.ContextAfter, change.Decision));
        Assert.Equal(["x>y"], change.Labels);
        Assert.Equal(new ReviewHiddenChangeResponse("o ", "", "Está no caderno."), item.HiddenChanges.Single());
    }

    [Fact]
    public async Task Notes_of_a_question_or_404()
    {
        var note = QuestionReviewNote.Create(ReviewNoteTarget.QuestionSupport, "s1", "support:s1", "o ", "", "a ", "b",
            "Original.", Guid.NewGuid(), "ana", DateTime.UtcNow);
        _dispatcher.Handle = _ => (IReadOnlyList<QuestionReviewNote>)[note];

        var ok = Assert.IsType<OkObjectResult>(await _controller.GetNotes("q1", default));
        var response = Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<ReviewNoteResponse>>(ok.Value));
        Assert.Equal("QuestionSupport", response.TargetType);
        Assert.Equal(note.ConsultationId, response.ReviewId);
        Assert.Equal("q1", Assert.IsType<GetQuestionReviewNotesQuery>(Assert.Single(_dispatcher.Dispatched)).QuestionId);

        _dispatcher.Handle = _ => null;
        Assert.Equal("question.not_found", Code(await _controller.GetNotes("q1", default)));
    }

    [Theory]
    [InlineData(QuestionReviewDetailError.ReviewNotFound, 404, "question_review.not_found")]
    [InlineData(QuestionReviewDetailError.QuestionNotFound, 404, "question.not_found")]
    [InlineData(QuestionReviewDetailError.RecordUnavailable, 502, "question_review.record_unavailable")]
    public async Task Detail_errors_map_to_status_and_code(QuestionReviewDetailError error, int status, string code)
    {
        _dispatcher.Handle = _ => QuestionReviewDetailResult.Fail(error);

        var result = await _controller.GetReview(Guid.NewGuid(), default);

        Assert.Equal(status, Assert.IsType<ApiErrorResult>(result).StatusCode);
        Assert.Equal(code, Code(result));
    }

    [Fact]
    public async Task Detail_returns_the_items_as_strings_and_lists()
    {
        _dispatcher.Handle = _ => new QuestionReviewDetailResult(Detail, null);

        var body = Assert.IsType<ReviewDetailResponse>(Assert.IsType<OkObjectResult>(await _controller.GetReview(Detail.ReviewId, default)).Value);

        Assert.Equal("Statement", body.Items[0].Kind);
        Assert.Equal("Pending", body.Items[0].State);
        Assert.Equal(new[] { "A", "B" }, body.Items[1].After);
        Assert.Equal("ana", body.Items[1].DecidedBy);
    }

    [Theory]
    [InlineData(DecideQuestionReviewItemError.ReviewNotFound, 404, "question_review.not_found")]
    [InlineData(DecideQuestionReviewItemError.ItemNotFound, 404, "question_review.item_not_found")]
    [InlineData(DecideQuestionReviewItemError.QuestionNotFound, 404, "question.not_found")]
    [InlineData(DecideQuestionReviewItemError.NotAwaitingDecision, 409, "question_review.not_awaiting_decision")]
    [InlineData(DecideQuestionReviewItemError.ItemAlreadyDecided, 409, "question_review.item_already_decided")]
    [InlineData(DecideQuestionReviewItemError.ItemOutdated, 409, "question_review.item_outdated")]
    [InlineData(DecideQuestionReviewItemError.InvalidClassification, 422, "question_review.invalid_classification")]
    [InlineData(DecideQuestionReviewItemError.ChangesMismatch, 400, "question_review.changes_mismatch")]
    [InlineData(DecideQuestionReviewItemError.RecordUnavailable, 502, "question_review.record_unavailable")]
    public async Task Decision_errors_map_to_status_and_code(DecideQuestionReviewItemError error, int status, string code)
    {
        _dispatcher.Handle = _ => DecideQuestionReviewItemResult.Fail(error);

        var result = await _controller.Decide(Guid.NewGuid(), Request("Accepted"), default);

        Assert.Equal(status, Assert.IsType<ApiErrorResult>(result).StatusCode);
        Assert.Equal(code, Code(result));
    }

    [Fact]
    public async Task Decision_uses_the_user_from_the_claim_and_returns_the_detail()
    {
        _dispatcher.Handle = _ => new DecideQuestionReviewItemResult(Detail, null);

        var result = await _controller.Decide(Detail.ReviewId, Request("Rejected", "Está no caderno."), default);

        Assert.IsType<ReviewDetailResponse>(Assert.IsType<OkObjectResult>(result).Value);
        var command = Assert.IsType<DecideQuestionReviewItemCommand>(Assert.Single(_dispatcher.Dispatched));
        Assert.Equal("user-7", command.DecidedBy);
        var change = Assert.Single(command.Changes);
        Assert.Equal("c1", change.ChangeId);
        Assert.Equal(ReviewDecision.Rejected, change.Decision);
        Assert.Equal("Está no caderno.", change.Note);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("accepted")]
    [InlineData("0")]
    [InlineData("Maybe")]
    [InlineData("PartiallyAccepted")]
    public async Task Invalid_decision_is_a_validation_error(string? decision)
    {
        var result = await _controller.Decide(Guid.NewGuid(), Request(decision), default);

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<ApiErrorResult>(result).StatusCode);
        Assert.Equal("validation.failed", Code(result));
        Assert.Empty(_dispatcher.Dispatched);
    }

    private static DecideReviewItemRequest Request(string? decision, string? note = null) => new()
    {
        Field = "statement",
        Changes = [new DecideReviewChangeRequest { ChangeId = "c1", Decision = decision, Note = note }]
    };

    [Fact]
    public async Task Single_review_maps_202_404_and_409()
    {
        var reviewId = Guid.CreateVersion7();
        _dispatcher.Handle = _ => new RequestQuestionReviewResult(reviewId, "Failed", null);
        var accepted = Assert.IsType<AcceptedResult>(await _controller.RequestQuestionReview("q1", default));
        Assert.Equal(new RequestQuestionReviewResponse(reviewId, "Failed"), accepted.Value);
        Assert.Equal("user-7", Assert.IsType<RequestQuestionReviewCommand>(_dispatcher.Dispatched[0]).RequestedBy);

        _dispatcher.Handle = _ => RequestQuestionReviewResult.Fail(RequestQuestionReviewError.QuestionNotFound);
        Assert.Equal("question.not_found", Code(await _controller.RequestQuestionReview("q1", default)));

        _dispatcher.Handle = _ => RequestQuestionReviewResult.Fail(RequestQuestionReviewError.AlreadyInProgress);
        var conflict = await _controller.RequestQuestionReview("q1", default);
        Assert.Equal(409, Assert.IsType<ApiErrorResult>(conflict).StatusCode);
        Assert.Equal("question_review.already_in_progress", Code(conflict));
    }

    [Fact]
    public async Task History_returns_the_list_or_404()
    {
        _dispatcher.Handle = _ => (IReadOnlyList<QuestionReviewHistoryEntry>)[];
        Assert.IsType<OkObjectResult>(await _controller.GetHistory("q1", default));

        _dispatcher.Handle = _ => null;
        Assert.Equal("question.not_found", Code(await _controller.GetHistory("q1", default)));
    }

    [Fact]
    public async Task Detail_and_decision_answer_the_prompts_used()
    {
        var detail = Detail with { Prompts = new QuestionReviewPrompts("review-question", "aaa", [new("OAB", "bbb")]) };
        _dispatcher.Handle = request => request is DecideQuestionReviewItemCommand
            ? new DecideQuestionReviewItemResult(detail, null)
            : new QuestionReviewDetailResult(detail, null);
        var decision = new DecideReviewItemRequest { Field = "statement", Changes = [new() { ChangeId = "c1", Decision = "Accepted" }] };

        foreach (var result in new[] { await _controller.GetReview(detail.ReviewId, default), await _controller.Decide(detail.ReviewId, decision, default) })
        {
            var prompts = System.Text.Json.JsonSerializer.SerializeToElement(
                Assert.IsType<OkObjectResult>(result).Value, System.Text.Json.JsonSerializerOptions.Web).GetProperty("prompts");
            Assert.Equal("aaa", prompts.GetProperty("hash").GetString());
            Assert.Equal("OAB", prompts.GetProperty("complements")[0].GetProperty("title").GetString());
        }
    }
}
