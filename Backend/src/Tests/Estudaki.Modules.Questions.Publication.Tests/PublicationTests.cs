using System.Net;
using System.Text.Json;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Models;
using Estudaki.Infrastructure.Messaging.MessageBus;
using Estudaki.Modules.Questions.Adapter.IndexNow;
using Estudaki.Modules.Questions.Application.Commands;
using Estudaki.Modules.Questions.Domain.Common;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Events;
using Estudaki.Modules.Questions.Domain.Repositories;
using Estudaki.Modules.Questions.Domain.ValueObjects;
using Estudaki.Modules.Questions.WorkerService;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Estudaki.Modules.Questions.Publication.Tests;

public class PublishPublicNoticeTests
{
    [Fact]
    public async Task PublishesNoticeAndQuestionsImmediatelyAndQueuesOneBatch()
    {
        var notices = new NoticeRepository { Notice = new PublicNotice { Id = "notice" } };
        var questions = new QuestionRepository { NoticeQuestionIds = ["one", "two"] };
        var publisher = new Publisher();
        var handler = new PublishPublicNoticeCommandHandler(notices, questions, publisher);

        var result = await handler.HandleAsync(new("notice"));

        Assert.True(result.Found);
        Assert.Equal(2, result.QuestionCount);
        Assert.True(result.IndexNowQueued);
        Assert.True(notices.Published);
        Assert.Equal("notice", questions.PublishedNoticeId);
        Assert.Equal(new[] { "one", "two" }, Assert.Single(publisher.Batches));
    }

    [Fact]
    public async Task SplitsLargeNoticesIntoBatchesWithinTheIndexNowLimit()
    {
        var ids = Enumerable.Range(0, 2500).Select(i => $"q{i}").ToList();
        var notices = new NoticeRepository { Notice = new PublicNotice { Id = "notice" } };
        var publisher = new Publisher();
        var handler = new PublishPublicNoticeCommandHandler(
            notices, new QuestionRepository { NoticeQuestionIds = ids }, publisher);

        await handler.HandleAsync(new("notice"));

        Assert.Equal(new[] { 1000, 1000, 500 }, publisher.Batches.Select(batch => batch.Count));
        Assert.Equal(ids, publisher.Batches.SelectMany(batch => batch));
    }

    [Fact]
    public async Task QueueFailureStillPublishesAndReportsIt()
    {
        var notices = new NoticeRepository { Notice = new PublicNotice { Id = "notice" } };
        var questions = new QuestionRepository { NoticeQuestionIds = ["one"] };
        var handler = new PublishPublicNoticeCommandHandler(notices, questions, new Publisher { Fail = true });

        var result = await handler.HandleAsync(new("notice"));

        Assert.True(result.Found);
        Assert.False(result.IndexNowQueued);
        Assert.True(notices.Published);
        Assert.Equal("notice", questions.PublishedNoticeId);
    }

    [Fact]
    public async Task MissingNoticeDoesNotPublish()
    {
        var notices = new NoticeRepository();
        var questions = new QuestionRepository();
        var publisher = new Publisher();
        var handler = new PublishPublicNoticeCommandHandler(notices, questions, publisher);

        var result = await handler.HandleAsync(new("missing"));

        Assert.False(result.Found);
        Assert.False(notices.Published);
        Assert.Null(questions.PublishedNoticeId);
        Assert.Empty(publisher.Batches);
    }

    [Fact]
    public async Task EmptyNoticeIsPublishedWithoutQueueing()
    {
        var notices = new NoticeRepository { Notice = new PublicNotice { Id = "notice" } };
        var publisher = new Publisher();
        var handler = new PublishPublicNoticeCommandHandler(notices, new QuestionRepository(), publisher);

        var result = await handler.HandleAsync(new("notice"));

        Assert.True(result.Found);
        Assert.Equal(0, result.QuestionCount);
        Assert.True(notices.Published);
        Assert.Empty(publisher.Batches);
    }
}

public class ResubmitQuestionToIndexNowTests
{
    private static Question QuestionOf(string notice, string? status, bool published = true) => new()
    {
        Id = "question",
        IsPublished = published,
        IndexNowStatus = status,
        Exams = [new QuestionExam { PublicNoticeId = notice }]
    };

    [Theory]
    [InlineData(IndexNowStatus.Failed, true)]
    [InlineData(IndexNowStatus.Pending, true)]
    [InlineData(null, true)]
    [InlineData(IndexNowStatus.Submitted, false)]
    public async Task QueuesFailedOrUnpublishedQuestionsOfPublishedNotices(string? status, bool published)
    {
        var notices = new NoticeRepository { Notice = new PublicNotice { Id = "notice", IsPublished = true } };
        var questions = new QuestionRepository { Question = QuestionOf("notice", status, published) };
        var publisher = new Publisher();
        var handler = new ResubmitQuestionToIndexNowCommandHandler(notices, questions, publisher);

        var result = await handler.HandleAsync(new("question"));

        Assert.Equal(ResubmitQuestionToIndexNowResult.Queued, result);
        Assert.Equal("question", questions.ResubmittedQuestionId);
        Assert.Equal(new[] { "question" }, Assert.Single(publisher.Batches));
    }

    [Fact]
    public async Task RejectsQuestionAlreadySubmitted()
    {
        var notices = new NoticeRepository { Notice = new PublicNotice { Id = "notice", IsPublished = true } };
        var questions = new QuestionRepository { Question = QuestionOf("notice", IndexNowStatus.Submitted) };
        var publisher = new Publisher();

        var result = await new ResubmitQuestionToIndexNowCommandHandler(notices, questions, publisher)
            .HandleAsync(new("question"));

        Assert.Equal(ResubmitQuestionToIndexNowResult.AlreadySubmitted, result);
        Assert.Empty(publisher.Batches);
    }

    [Fact]
    public async Task RejectsQuestionOfUnpublishedNotice()
    {
        var notices = new NoticeRepository { Notice = new PublicNotice { Id = "notice", IsPublished = false } };
        var questions = new QuestionRepository { Question = QuestionOf("notice", IndexNowStatus.Failed) };
        var publisher = new Publisher();

        var result = await new ResubmitQuestionToIndexNowCommandHandler(notices, questions, publisher)
            .HandleAsync(new("question"));

        Assert.Equal(ResubmitQuestionToIndexNowResult.NoticeNotPublished, result);
        Assert.Null(questions.ResubmittedQuestionId);
        Assert.Empty(publisher.Batches);
    }

    [Fact]
    public async Task ReportsMissingQuestion()
    {
        var result = await new ResubmitQuestionToIndexNowCommandHandler(
                new NoticeRepository(), new QuestionRepository(), new Publisher())
            .HandleAsync(new("missing"));

        Assert.Equal(ResubmitQuestionToIndexNowResult.NotFound, result);
    }

    [Fact]
    public async Task ReportsUnavailableQueue()
    {
        var notices = new NoticeRepository { Notice = new PublicNotice { Id = "notice", IsPublished = true } };
        var questions = new QuestionRepository { Question = QuestionOf("notice", IndexNowStatus.Failed) };

        var result = await new ResubmitQuestionToIndexNowCommandHandler(notices, questions, new Publisher { Fail = true })
            .HandleAsync(new("question"));

        Assert.Equal(ResubmitQuestionToIndexNowResult.QueueUnavailable, result);
    }
}

public class IndexNowWorkerTests
{
    private static readonly TimeSpan[] NoDelays = [TimeSpan.Zero, TimeSpan.Zero];

    private static (IndexNowWorkerHarness Harness, HttpTransport Transport) CreateWorker()
    {
        var transport = new HttpTransport();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["IndexNow:ApiKey"] = "test-key",
            ["IndexNow:Host"] = "estudaki.com.br"
        }).Build();
        var dispatcher = new RecordingDispatcher();
        var services = new ServiceCollection()
            .AddSingleton(new IndexNowAdapter(new HttpClient(transport), configuration))
            .AddSingleton<ICommandDispatcher>(dispatcher)
            .BuildServiceProvider();
        var bus = new FakeBus();
        var worker = new QuestionsPublicationWorker(bus, services.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<QuestionsPublicationWorker>.Instance, NoDelays, TimeSpan.Zero);
        return (new IndexNowWorkerHarness(worker, bus, dispatcher), transport);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Accepted)]
    public async Task MarksBatchSubmittedWhenIndexNowAccepts(HttpStatusCode status)
    {
        var (harness, transport) = CreateWorker();
        transport.Responses.Enqueue(status);
        await harness.StartAsync();

        await harness.Bus.Deliver(new QuestionsIndexNowRequested { QuestionIds = ["a", "b"] });

        var result = Assert.Single(harness.Dispatcher.Results);
        Assert.True(result.Submitted);
        Assert.Equal((int)status, result.HttpStatus);
        Assert.Equal(new[] { "a", "b" }, result.QuestionIds);

        using var json = JsonDocument.Parse(Assert.Single(transport.Bodies));
        Assert.Equal("estudaki.com.br", json.RootElement.GetProperty("host").GetString());
        Assert.Equal("test-key", json.RootElement.GetProperty("key").GetString());
        Assert.Equal(
            new[] { "https://estudaki.com.br/questions/a", "https://estudaki.com.br/questions/b" },
            json.RootElement.GetProperty("urlList").EnumerateArray().Select(url => url.GetString()));
    }

    [Fact]
    public async Task RetriesTransientFailuresBeforeGivingUp()
    {
        var (harness, transport) = CreateWorker();
        transport.Responses.Enqueue(HttpStatusCode.TooManyRequests);
        transport.FailNext = true;
        transport.Responses.Enqueue(HttpStatusCode.OK);
        await harness.StartAsync();

        await harness.Bus.Deliver(new QuestionsIndexNowRequested { QuestionIds = ["a"] });

        Assert.Equal(3, transport.Bodies.Count);
        Assert.True(Assert.Single(harness.Dispatcher.Results).Submitted);
    }

    [Fact]
    public async Task MarksFailedAfterExhaustingRetries()
    {
        var (harness, transport) = CreateWorker();
        for (var i = 0; i < 3; i++) transport.Responses.Enqueue(HttpStatusCode.ServiceUnavailable);
        await harness.StartAsync();

        await harness.Bus.Deliver(new QuestionsIndexNowRequested { QuestionIds = ["a"] });

        Assert.Equal(3, transport.Bodies.Count);
        var result = Assert.Single(harness.Dispatcher.Results);
        Assert.False(result.Submitted);
        Assert.Equal(503, result.HttpStatus);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.UnprocessableEntity)]
    public async Task DoesNotRetryPermanentRejections(HttpStatusCode status)
    {
        var (harness, transport) = CreateWorker();
        transport.Responses.Enqueue(status);
        await harness.StartAsync();

        await harness.Bus.Deliver(new QuestionsIndexNowRequested { QuestionIds = ["a"] });

        Assert.Single(transport.Bodies);
        var result = Assert.Single(harness.Dispatcher.Results);
        Assert.False(result.Submitted);
        Assert.Equal((int)status, result.HttpStatus);
    }

    [Fact]
    public async Task KeepsTryingToSubscribeWhileTheBrokerIsDown()
    {
        var (harness, _) = CreateWorker();
        harness.Bus.SubscribeFailures = 2;

        await harness.StartAsync();

        Assert.Equal(3, harness.Bus.SubscribeAttempts);
        Assert.True(harness.Bus.HasSubscriber<QuestionsIndexNowRequested>());
    }
}

public sealed record IndexNowWorkerHarness(QuestionsPublicationWorker Worker, FakeBus Bus, RecordingDispatcher Dispatcher)
{
    public async Task StartAsync()
    {
        await Worker.StartAsync(CancellationToken.None);
        await Bus.WaitForSubscriptionAsync();
    }
}

public sealed class HttpTransport : HttpMessageHandler
{
    public Queue<HttpStatusCode> Responses { get; } = new();
    public bool FailNext { get; set; }
    public List<string> Bodies { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://api.indexnow.org/indexnow", request.RequestUri?.ToString());
        Bodies.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
        if (Bodies.Count == 2 && FailNext)
            throw new HttpRequestException("Simulated failure");
        return new HttpResponseMessage(Responses.Dequeue());
    }
}

public sealed class FakeBus : IMessageBus
{
    private readonly Dictionary<Type, Func<Event, CancellationToken, Task>> handlers = [];
    private readonly TaskCompletionSource subscribed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int SubscribeFailures { get; set; }
    public int SubscribeAttempts { get; private set; }
    public bool IsConnected => true;

    public Task PublishAsync<T>(T message, CancellationToken cancellationToken = default) where T : Event
        => throw new NotSupportedException();

    public Task SubscribeAsync<T>(string subscriberName, Func<T, CancellationToken, Task> onMessage,
        CancellationToken cancellationToken = default, ushort prefetchCount = 1) where T : Event
    {
        SubscribeAttempts++;
        if (SubscribeFailures-- > 0)
            throw new InvalidOperationException("Broker is down");
        handlers[typeof(T)] = (message, token) => onMessage((T)message, token);
        subscribed.TrySetResult();
        return Task.CompletedTask;
    }

    public bool HasSubscriber<T>() => handlers.ContainsKey(typeof(T));
    public Task WaitForSubscriptionAsync() => subscribed.Task.WaitAsync(TimeSpan.FromSeconds(5));
    public Task Deliver<T>(T message) where T : Event => handlers[typeof(T)](message, CancellationToken.None);
}

public sealed class RecordingDispatcher : ICommandDispatcher
{
    public List<RegisterIndexNowResultCommand> Results { get; } = [];

    public Task DispatchAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand
    {
        Results.Add(Assert.IsType<RegisterIndexNowResultCommand>(command));
        return Task.CompletedTask;
    }

    public Task<TResult> DispatchAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand<TResult> => throw new NotSupportedException();
}

public sealed class Publisher : IPublicationEventPublisher
{
    public bool Fail { get; init; }
    public List<IReadOnlyList<string>> Batches { get; } = [];

    public Task RequestIndexNowAsync(IReadOnlyList<string> questionIds, CancellationToken cancellationToken)
    {
        if (Fail) throw new InvalidOperationException("Broker is down");
        Batches.Add(questionIds);
        return Task.CompletedTask;
    }
}

public sealed class NoticeRepository : IPublicNoticeRepository
{
    public PublicNotice? Notice { get; set; }
    public bool Published { get; private set; }
    public Task<PublicNotice> GetById(string id) => Task.FromResult(Notice?.Id == id ? Notice : null)!;
    public Task<List<PublicNotice>> GetByIds(List<string> ids)
        => Task.FromResult(Notice is not null && ids.Contains(Notice.Id) ? [Notice] : new List<PublicNotice>());
    public Task MarkPublishedAsync(string id, CancellationToken cancellationToken = default) { Published = true; return Task.CompletedTask; }
    public void Add(PublicNotice obj) => throw new NotSupportedException();
    public Task<IEnumerable<PublicNotice>> GetAll() => throw new NotSupportedException();
    public Task Update(PublicNotice obj) => throw new NotSupportedException();
    public Task Remove(string id) => throw new NotSupportedException();
    public Task<List<PublicNotice>> GetPublicNoticesList() => throw new NotSupportedException();
    public Task<PublicNotice> GetPublicNoticeByExamId(string examId) => throw new NotSupportedException();
    public Task<PublicNotice> GetByExamId(string examId) => throw new NotSupportedException();
    public Task<(List<PublicNotice> items, long totalItems)> GetPublicNoticesByFilters(int page, int pageSize, string? search, string? category, string? sortLabel, string? sortDirection) => throw new NotSupportedException();
}

public sealed class QuestionRepository : IQuestionRepository
{
    public List<string> NoticeQuestionIds { get; set; } = [];
    public Question? Question { get; set; }
    public string? PublishedNoticeId { get; private set; }
    public string? ResubmittedQuestionId { get; private set; }

    public Task<List<string>> PublishPublicNoticeQuestionsAsync(string publicNoticeId, CancellationToken cancellationToken = default)
    {
        PublishedNoticeId = publicNoticeId;
        return Task.FromResult(NoticeQuestionIds);
    }

    public Task MarkIndexNowPendingAsync(string questionId, CancellationToken cancellationToken = default)
    {
        ResubmittedQuestionId = questionId;
        return Task.CompletedTask;
    }

    public Task<Question> GetById(string id) => Task.FromResult(Question?.Id == id ? Question : null)!;
    public Task SetIndexNowResultAsync(IReadOnlyCollection<string> questionIds, string status, int? httpStatus, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<IReadOnlyDictionary<string, QuestionPublicationCount>> CountPublicationByPublicNoticeAsync(IReadOnlyCollection<string> publicNoticeIds, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public void Add(Question obj) => throw new NotSupportedException();
    public Task<IEnumerable<Question>> GetAll() => throw new NotSupportedException();
    public Task Update(Question obj) => throw new NotSupportedException();
    public Task Remove(string id) => throw new NotSupportedException();
    public Task<FilterParameters> FindFilterParametersAsync() => throw new NotSupportedException();
    public Task<(List<Question> Questions, long TotalCount)> FindQuestionsPaginatedAsync(FilterParameters p) => throw new NotSupportedException();
    public Task<List<Question>> GetByExamId(string id) => throw new NotSupportedException();
    public Task<(List<Question> Questions, long TotalCount)> GetByExamIdPaged(string id, int page, int pageSize, string? sortLabel, string? sortDirection) => throw new NotSupportedException();
    public Task<List<Question>> GetManyById(List<string> ids) => throw new NotSupportedException();
    public Task<List<Question>> GetByPublicNoticeId(string id) => throw new NotSupportedException();
    public Task<List<(string QuestionId, DateTime CreatedAt)>> GetPublishedQuestionsForSitemapAsync() => throw new NotSupportedException();
    public Task<bool> UpdateStatementIfUnchangedAsync(string questionId, string? expected, string value, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<bool> UpdateChoiceExplanationIfUnchangedAsync(string questionId, string option, string? expected, string value, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<bool> UpdateMainAreaIfUnchangedAsync(string questionId, string expected, string value, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<bool> UpdateSubAreasIfUnchangedAsync(string questionId, string[] expected, string[] value, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<bool> SetExamsIfUnchangedAsync(string questionId, IReadOnlyCollection<string> expectedExamIds, List<QuestionExam> exams, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<bool> RemoveIfUnchangedAsync(string questionId, IReadOnlyCollection<string> expectedExamIds, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<long> CountByQuestionSupportAsync(string questionSupportId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
}
