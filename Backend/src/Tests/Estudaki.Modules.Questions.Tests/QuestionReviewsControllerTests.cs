using System.Reflection;
using System.Security.Claims;
using Estudaki.Api.Controllers.Backoffice;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.Commands.Reviews.RequestPublicNoticeReview;
using Estudaki.Modules.Questions.Application.Queries.Reviews.GetPublicNoticeReviewProgress;
using Estudaki.Modules.Questions.Application.Reviews;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Estudaki.Modules.Questions.Tests;

public class QuestionReviewsControllerTests
{
    internal sealed class FakeDispatcher : ICommandDispatcher, IQueryDispatcher
    {
        public List<object> Dispatched { get; } = [];
        public Func<object, object?> Handle { get; set; } = _ => null;

        public Task DispatchAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default) where TCommand : ICommand
        {
            Dispatched.Add(command!);
            Handle(command!);
            return Task.CompletedTask;
        }

        public Task<TResult> DispatchAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
            where TCommand : ICommand<TResult>
        {
            Dispatched.Add(command!);
            return Task.FromResult((TResult)Handle(command!)!);
        }

        Task<TResult> IQueryDispatcher.DispatchAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken)
        {
            Dispatched.Add(query!);
            return Task.FromResult((TResult)Handle(query!)!);
        }
    }

    private sealed class StubNotifier : IQuestionReviewNotifier
    {
        public Func<IAsyncEnumerable<QuestionReviewUpdate>> Updates { get; set; } = Empty;

        public Task NotifyAsync(QuestionReviewUpdate update, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public IAsyncEnumerable<QuestionReviewUpdate> Subscribe(string publicNoticeId, CancellationToken cancellationToken = default)
            => Updates();

        private static async IAsyncEnumerable<QuestionReviewUpdate> Empty()
        {
            await Task.CompletedTask;
            yield break;
        }
    }

    private static readonly QuestionReviewProgress EmptyProgress =
        new(new QuestionReviewCounts(0, 0, 0, 0, 2), [new("q1", 1, null, "None", null), new("q2", null, null, "None", null)]);

    internal static void SignIn(ControllerBase controller, string userId = "user-42")
        => controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, userId), new Claim(ClaimTypes.Role, "Backoffice")], "test"))
            }
        };

    internal static string? Code(IActionResult result)
        => (Assert.IsType<ProblemDetails>(Assert.IsType<ObjectResult>(result).Value)).Extensions["code"] as string;

    private readonly FakeDispatcher _dispatcher = new();
    private readonly StubNotifier _notifier = new();
    private readonly QuestionReviewsController _controller;

    public QuestionReviewsControllerTests()
    {
        _controller = new QuestionReviewsController(_dispatcher, _dispatcher, _notifier) { PingInterval = TimeSpan.FromMilliseconds(20) };
        SignIn(_controller);
    }

    [Fact]
    public void Every_endpoint_requires_the_backoffice_roles()
    {
        var authorize = typeof(QuestionReviewsController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.Equal("Admin,Backoffice", authorize?.Roles);
        Assert.DoesNotContain(typeof(QuestionReviewsController).GetMethods(),
            method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        Assert.Equal("api/questions", typeof(QuestionReviewsController).GetCustomAttribute<RouteAttribute>()?.Template);
    }

    [Fact]
    public async Task Request_returns_202_with_the_counts_and_uses_the_user_from_the_claim()
    {
        _dispatcher.Handle = _ => new RequestPublicNoticeReviewResult(true, 3, 2, 1, 0);

        var result = await _controller.RequestPublicNoticeReview(
            new RequestPublicNoticeReviewRequest { PublicNoticeId = "n1" }, CancellationToken.None);

        var accepted = Assert.IsType<AcceptedResult>(result);
        Assert.Equal(new RequestReviewResponse(3, 2, 1, 0), accepted.Value);
        var command = Assert.IsType<RequestPublicNoticeReviewCommand>(Assert.Single(_dispatcher.Dispatched));
        Assert.Equal("user-42", command.RequestedBy);
        Assert.False(command.DryRun);
    }

    [Fact]
    public async Task Dry_run_returns_200()
    {
        _dispatcher.Handle = _ => new RequestPublicNoticeReviewResult(true, 3, 2, 1, 0);

        var result = await _controller.RequestPublicNoticeReview(
            new RequestPublicNoticeReviewRequest { PublicNoticeId = "n1", DryRun = true }, CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
    }

    [Fact]
    public async Task Request_maps_not_found_and_validation()
    {
        _dispatcher.Handle = _ => RequestPublicNoticeReviewResult.NotFound;
        var notFound = await _controller.RequestPublicNoticeReview(new RequestPublicNoticeReviewRequest { PublicNoticeId = "n1" }, default);
        Assert.Equal(StatusCodes.Status404NotFound, Assert.IsType<ObjectResult>(notFound).StatusCode);
        Assert.Equal("public_notice.not_found", Code(notFound));

        _dispatcher.Handle = _ => throw new ValidationException([new ValidationFailure("PublicNoticeId", "Public notice id is invalid.")]);
        var invalid = await _controller.RequestPublicNoticeReview(new RequestPublicNoticeReviewRequest(), default);
        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<ObjectResult>(invalid).StatusCode);
        Assert.Equal("validation.failed", Code(invalid));
    }

    [Fact]
    public async Task Progress_returns_counts_or_404()
    {
        _dispatcher.Handle = _ => EmptyProgress;
        var ok = Assert.IsType<OkObjectResult>(await _controller.GetProgress("n1", default));
        var body = Assert.IsType<ReviewProgressResponse>(ok.Value);
        Assert.Equal(2, body.Counts.None);
        Assert.Equal([1, null], body.Questions.Select(item => item.QuestionNumber));
        Assert.Equal("n1", Assert.IsType<GetPublicNoticeReviewProgressQuery>(Assert.Single(_dispatcher.Dispatched)).PublicNoticeId);

        _dispatcher.Handle = _ => null;
        Assert.Equal("public_notice.not_found", Code(await _controller.GetProgress("n1", default)));
        Assert.Equal("public_notice.not_found", Code(await _controller.Events("n1", default)));
    }

    [Fact]
    public async Task Events_stream_starts_with_a_ping_then_forwards_updates_and_pings()
    {
        var update = new QuestionReviewUpdate(Guid.CreateVersion7(), "q1", "n1", "AwaitingDecision", null,
            new QuestionReviewCounts(0, 0, 1, 0, 1));
        _notifier.Updates = () => Updates(update);
        using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var items = new List<System.Net.ServerSentEvents.SseItem<object>>();
        await foreach (var item in _controller.Stream(_notifier.Subscribe("n1"), cancel.Token))
        {
            items.Add(item);
            if (items.Any(i => i.EventType == QuestionReviewsController.ReviewUpdatedEvent)
                && items.Count(i => i.EventType == QuestionReviewsController.PingEvent) >= 2)
                break;
        }

        Assert.Equal(QuestionReviewsController.PingEvent, items[0].EventType);
        var data = Assert.IsType<ReviewUpdatedResponse>(
            items.Single(i => i.EventType == QuestionReviewsController.ReviewUpdatedEvent).Data);
        Assert.Equal(update.ReviewId, data.ReviewId);
        Assert.Equal(1, data.Counts.AwaitingDecision);
    }

    private static async IAsyncEnumerable<QuestionReviewUpdate> Updates(QuestionReviewUpdate update)
    {
        await Task.Yield();
        yield return update;
        await Task.Delay(Timeout.Infinite);
    }
}
