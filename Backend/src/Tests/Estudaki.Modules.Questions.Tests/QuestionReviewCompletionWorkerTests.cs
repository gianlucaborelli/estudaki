using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Models;
using Estudaki.Infrastructure.Messaging.MessageBus;
using Estudaki.Modules.Questions.Application.Commands.Reviews.CompleteQuestionReview;
using Estudaki.Modules.Questions.Application.Commands.Reviews.ExpirePendingQuestionReviews;
using Estudaki.Modules.Questions.WorkerService;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Estudaki.Modules.Questions.Tests;

public class QuestionReviewCompletionWorkerTests
{
    private sealed class FakeBus(int failures) : IMessageBus
    {
        private int _failures = failures;
        public bool IsConnected => true;
        public int Attempts { get; private set; }
        public string? Subscriber { get; private set; }
        public TaskCompletionSource Subscribed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task PublishAsync<T>(T message, CancellationToken cancellationToken = default) where T : Event => Task.CompletedTask;

        public Task SubscribeAsync<T>(string subscriberName, Func<T, CancellationToken, Task> onMessage,
            CancellationToken cancellationToken = default, ushort prefetchCount = 1) where T : Event
        {
            Attempts++;
            if (_failures-- > 0)
                throw new InvalidOperationException("broker down");
            Subscriber = $"{typeof(T).Name}:{subscriberName}";
            Subscribed.TrySetResult();
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingDispatcher : ICommandDispatcher
    {
        public List<object> Commands { get; } = [];
        public Exception? Error { get; set; }

        public Task DispatchAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default) where TCommand : ICommand
        {
            Commands.Add(command!);
            return Task.CompletedTask;
        }

        public Task<TResult> DispatchAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
            where TCommand : ICommand<TResult>
        {
            Commands.Add(command!);
            if (Error is not null)
                throw Error;
            return Task.FromResult(default(TResult)!);
        }
    }

    private static IServiceScopeFactory Scopes(RecordingDispatcher dispatcher)
        => new ServiceCollection().AddScoped<ICommandDispatcher>(_ => dispatcher).BuildServiceProvider()
            .GetRequiredService<IServiceScopeFactory>();

    [Fact]
    public async Task Subscribes_in_background_and_retries_when_the_broker_is_down()
    {
        var bus = new FakeBus(failures: 1);
        var worker = new QuestionReviewCompletionWorker(bus, Scopes(new RecordingDispatcher()),
            NullLogger<QuestionReviewCompletionWorker>.Instance, TimeSpan.FromMilliseconds(10));

        await worker.StartAsync(CancellationToken.None);
        await bus.Subscribed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(2, bus.Attempts);
        Assert.Equal($"{nameof(AiConsultationCompleted)}:{nameof(QuestionReviewCompletionWorker)}", bus.Subscriber);
    }

    [Fact]
    public async Task Dispatches_the_completion_of_question_reviews_only()
    {
        var dispatcher = new RecordingDispatcher();
        var worker = new QuestionReviewCompletionWorker(new FakeBus(0), Scopes(dispatcher),
            NullLogger<QuestionReviewCompletionWorker>.Instance);
        var completed = new AiConsultationCompleted
        {
            ConsultationId = Guid.CreateVersion7(),
            Type = AiConsultationType.QuestionReview,
            Status = AiConsultationOutcome.Failed,
            Error = "provider_error"
        };

        await worker.HandleAsync(completed, CancellationToken.None);
        await worker.HandleAsync(new AiConsultationCompleted { Type = (AiConsultationType)42 }, CancellationToken.None);

        var command = Assert.IsType<CompleteQuestionReviewCommand>(Assert.Single(dispatcher.Commands));
        Assert.Equal(completed.ConsultationId, command.ConsultationId);
        Assert.Equal("provider_error", command.Error);
    }

    [Fact]
    public async Task Timeout_worker_dispatches_the_expiration_and_survives_errors()
    {
        var dispatcher = new RecordingDispatcher { Error = new InvalidOperationException("db down") };
        var worker = new QuestionReviewTimeoutWorker(Scopes(dispatcher), NullLogger<QuestionReviewTimeoutWorker>.Instance);

        await worker.ExpireAsync(CancellationToken.None);
        await worker.ExpireAsync(CancellationToken.None);

        Assert.Equal(2, dispatcher.Commands.Count);
        Assert.All(dispatcher.Commands, command => Assert.IsType<ExpirePendingQuestionReviewsCommand>(command));
    }
}
