using System.Net;
using System.Text.Json;
using EasyNetQ;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Models;
using Estudaki.Infrastructure.Messaging.MessageBus;
using Estudaki.Modules.Questions.Adapter.IndexNow;
using Estudaki.Modules.Questions.Application.Commands;
using Estudaki.Modules.Questions.Domain.Common;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.Events;
using Estudaki.Modules.Questions.Domain.Repositories;
using Estudaki.Modules.Questions.WorkerService;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Estudaki.Modules.Questions.Publication.Tests;

public class PublicationTests
{
    [Fact]
    public async Task PublishingNoticeSendsOneEventPerDistinctQuestion()
    {
        var notices = new NoticeRepository { Notice = new PublicNotice { Id = "notice" } };
        var questions = new QuestionRepository { Questions = [new() { Id = "one" }, new() { Id = "two" }, new() { Id = "one" }] };
        var publisher = new Publisher();
        var handler = new PublishPublicNoticeCommandHandler(notices, questions, publisher);

        Assert.True(await handler.HandleAsync(new("notice")));
        Assert.True(notices.Published);
        Assert.Equal(new[] { "one", "two" }, publisher.Events.Select(e => e.QuestionId));
        Assert.All(publisher.Events, e => Assert.Equal("notice", e.PublicNoticeId));
    }

    [Fact]
    public async Task MissingNoticeDoesNotPublish()
    {
        var notices = new NoticeRepository();
        var publisher = new Publisher();
        var handler = new PublishPublicNoticeCommandHandler(notices, new QuestionRepository(), publisher);

        Assert.False(await handler.HandleAsync(new("missing")));
        Assert.False(notices.Published);
        Assert.Empty(publisher.Events);
    }

    [Fact]
    public async Task EmptyNoticeIsPublishedWithoutSendingEvents()
    {
        var notices = new NoticeRepository { Notice = new PublicNotice { Id = "notice" } };
        var publisher = new Publisher();
        var handler = new PublishPublicNoticeCommandHandler(notices, new QuestionRepository(), publisher);

        Assert.True(await handler.HandleAsync(new("notice")));
        Assert.True(notices.Published);
        Assert.Empty(publisher.Events);
    }

    [Fact]
    public async Task ConfirmedQuestionCommandUpdatesOnlyThatQuestion()
    {
        var questions = new QuestionRepository();
        await new PublishQuestionCommandHandler(questions).HandleAsync(new("question"));
        Assert.Equal("question", questions.PublishedQuestionId);
    }

    [Fact]
    public async Task WorkerSubmitsIndividuallyAndOnlyPublishesAfterOk()
    {
        var transport = new HttpTransport();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["IndexNow:ApiKey"] = "test-key"
        }).Build();
        var services = new ServiceCollection()
            .AddSingleton(new IndexNowAdapter(new HttpClient(transport), configuration))
            .AddScoped<ICommandDispatcher, RecordingDispatcher>()
            .BuildServiceProvider();
        var bus = new FakeBus();
        var worker = new QuestionsPublicationWorker(bus, services.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<QuestionsPublicationWorker>.Instance);
        await worker.StartAsync(CancellationToken.None);

        transport.Status = HttpStatusCode.Forbidden;
        await bus.Deliver(new QuestionPublicationRequested { PublicNoticeId = "notice", QuestionId = "failed" });
        Assert.Empty(bus.Published);

        transport.Status = HttpStatusCode.Accepted;
        await bus.Deliver(new QuestionPublicationRequested { PublicNoticeId = "notice", QuestionId = "pending" });
        Assert.Empty(bus.Published);

        transport.Fail = true;
        await bus.Deliver(new QuestionPublicationRequested { PublicNoticeId = "notice", QuestionId = "network-error" });
        Assert.Empty(bus.Published);
        transport.Fail = false;

        transport.Status = HttpStatusCode.OK;
        await bus.Deliver(new QuestionPublicationRequested { PublicNoticeId = "notice", QuestionId = "success" });
        var published = Assert.IsType<QuestionSubmittedToIndexNow>(Assert.Single(bus.Published));
        Assert.Equal("success", published.QuestionId);
        Assert.Equal(4, transport.Bodies.Count);
        foreach (var (body, id) in transport.Bodies.Zip(new[] { "failed", "pending", "network-error", "success" }))
        {
            using var json = JsonDocument.Parse(body);
            Assert.Equal("estudaki.com.br", json.RootElement.GetProperty("host").GetString());
            var urls = json.RootElement.GetProperty("urlList");
            Assert.Equal(1, urls.GetArrayLength());
            Assert.Equal($"https://estudaki.com.br/questions/{id}", urls[0].GetString());
        }

        await bus.Deliver(published);
        Assert.Equal("success", RecordingDispatcher.LastQuestionId);
    }

    private sealed class HttpTransport : HttpMessageHandler
    {
        public HttpStatusCode Status { get; set; }
        public bool Fail { get; set; }
        public List<string> Bodies { get; } = [];
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("https://api.indexnow.org/indexnow", request.RequestUri?.ToString());
            Bodies.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
            if (Fail) throw new HttpRequestException("Falha simulada");
            return new HttpResponseMessage(Status);
        }
    }

    private sealed class FakeBus : IMessageBus
    {
        private readonly Dictionary<Type, Func<Event, CancellationToken, Task>> handlers = [];
        public List<Event> Published { get; } = [];
        public bool IsConnected => true;
        public IAdvancedBus AdvancedBus => throw new NotSupportedException();
        public Task PublishAsync<T>(T message) where T : Event { Published.Add(message); return Task.CompletedTask; }
        public Task SubscribeAsync<T>(string handlerName, Func<T, CancellationToken, Task> onMessage,
            CancellationToken cancellationToken, ushort refetchCount = 1) where T : Event
        {
            handlers[typeof(T)] = (message, token) => onMessage((T)message, token);
            return Task.CompletedTask;
        }
        public Task SubscribeOnErrorQueueAsync<T>(Func<T, CancellationToken, Task> onMessage,
            CancellationToken cancellationToken, ushort refetchCount = 1) where T : EasyNetQ.SystemMessages.Error
            => throw new NotSupportedException();
        public Task Deliver<T>(T message) where T : Event => handlers[typeof(T)](message, CancellationToken.None);
    }

    private sealed class RecordingDispatcher : ICommandDispatcher
    {
        public static string? LastQuestionId { get; private set; }
        public Task DispatchAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default) where TCommand : ICommand
        {
            LastQuestionId = Assert.IsType<PublishQuestionCommand>(command).QuestionId;
            return Task.CompletedTask;
        }
        public Task<TResult> DispatchAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
            where TCommand : ICommand<TResult> => throw new NotSupportedException();
    }

    private sealed class Publisher : IPublicationEventPublisher
    {
        public List<QuestionPublicationRequested> Events { get; } = [];
        public Task PublishAsync(QuestionPublicationRequested publication, CancellationToken cancellationToken)
        {
            Events.Add(publication);
            return Task.CompletedTask;
        }
    }

    private sealed class NoticeRepository : IPublicNoticeRepository
    {
        public PublicNotice? Notice { get; set; }
        public bool Published { get; private set; }
        public Task<PublicNotice> GetById(string id) => Task.FromResult(Notice!);
        public Task MarkPublishedAsync(string id, CancellationToken cancellationToken = default) { Published = true; return Task.CompletedTask; }
        public void Add(PublicNotice obj) => throw new NotSupportedException();
        public Task<IEnumerable<PublicNotice>> GetAll() => throw new NotSupportedException();
        public Task Update(PublicNotice obj) => throw new NotSupportedException();
        public Task Remove(string id) => throw new NotSupportedException();
        public Task<List<PublicNotice>> GetByIds(List<string> ids) => throw new NotSupportedException();
        public Task<List<PublicNotice>> GetPublicNoticesList() => throw new NotSupportedException();
        public Task<PublicNotice> GetPublicNoticeByExamId(string examId) => throw new NotSupportedException();
        public Task<PublicNotice> GetByExamId(string examId) => throw new NotSupportedException();
        public Task<(List<PublicNotice> items, long totalItems)> GetPublicNoticesByFilters(int page, int pageSize, string? search, string? category, string? sortLabel, string? sortDirection) => throw new NotSupportedException();
    }

    private sealed class QuestionRepository : IQuestionRepository
    {
        public List<Question> Questions { get; set; } = [];
        public string? PublishedQuestionId { get; private set; }
        public Task<List<Question>> GetByPublicNoticeId(string id) => Task.FromResult(Questions);
        public Task MarkPublishedAsync(string id, CancellationToken cancellationToken = default) { PublishedQuestionId = id; return Task.CompletedTask; }
        public void Add(Question obj) => throw new NotSupportedException();
        public Task<Question> GetById(string id) => throw new NotSupportedException();
        public Task<IEnumerable<Question>> GetAll() => throw new NotSupportedException();
        public Task Update(Question obj) => throw new NotSupportedException();
        public Task Remove(string id) => throw new NotSupportedException();
        public Task<FilterParameters> FindFilterParametersAsync() => throw new NotSupportedException();
        public Task<(List<Question> Questions, long TotalCount)> FindQuestionsPaginatedAsync(FilterParameters p) => throw new NotSupportedException();
        public Task<List<Question>> GetByExamId(string id) => throw new NotSupportedException();
        public Task<(List<Question> Questions, long TotalCount)> GetByExamIdPaged(string id, int page, int pageSize, string? sortLabel, string? sortDirection) => throw new NotSupportedException();
        public Task<List<Question>> GetManyById(List<string> ids) => throw new NotSupportedException();
        public Task<List<(string QuestionId, DateTime CreatedAt)>> GetPublishedQuestionsForSitemapAsync() => throw new NotSupportedException();
    }
}
