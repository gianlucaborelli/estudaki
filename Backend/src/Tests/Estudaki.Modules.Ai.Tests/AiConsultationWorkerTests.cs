using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Commons.Core.Models;
using Estudaki.Infrastructure.Messaging.MessageBus;
using Estudaki.Modules.Ai.Application.Consultations;
using Estudaki.Modules.Ai.WorkerService;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Estudaki.Modules.Ai.Tests;

public class AiConsultationWorkerTests
{
    private sealed class FakeBus(int failures) : IMessageBus
    {
        private int _failures = failures;
        public bool IsConnected => true;
        public int Attempts { get; private set; }
        public string? Subscriber { get; private set; }
        public ushort Prefetch { get; private set; }
        public Delegate? Handler { get; private set; }
        public TaskCompletionSource Subscribed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task PublishAsync<T>(T message, CancellationToken cancellationToken = default) where T : Event
            => Task.CompletedTask;

        public Task SubscribeAsync<T>(string subscriberName, Func<T, CancellationToken, Task> onMessage,
            CancellationToken cancellationToken = default, ushort prefetchCount = 1) where T : Event
        {
            Attempts++;
            if (_failures-- > 0)
                throw new InvalidOperationException("broker down");
            Subscriber = subscriberName;
            Prefetch = prefetchCount;
            Handler = onMessage;
            Subscribed.TrySetResult();
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingDispatcher : ICommandDispatcher
    {
        public List<object> Commands { get; } = [];

        public Task DispatchAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
            where TCommand : ICommand
        {
            lock (Commands) Commands.Add(command!);
            return Task.CompletedTask;
        }

        public Task<TResult> DispatchAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
            where TCommand : ICommand<TResult> => throw new NotSupportedException();
    }

    private static (AiConsultationWorker Worker, RecordingDispatcher Dispatcher, ServiceProvider Provider) Build(FakeBus bus)
    {
        var dispatcher = new RecordingDispatcher();
        var provider = new ServiceCollection()
            .AddScoped<ICommandDispatcher>(_ => dispatcher)
            .BuildServiceProvider();
        var worker = new AiConsultationWorker(bus, provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new AiConsultationOptions { MaxConcurrency = 7 }),
            NullLogger<AiConsultationWorker>.Instance, TimeSpan.FromMilliseconds(10));
        return (worker, dispatcher, provider);
    }

    [Fact]
    public async Task Subscribes_in_background_with_the_configured_prefetch()
    {
        var bus = new FakeBus(failures: 0);
        var (worker, _, provider) = Build(bus);
        await using var _ = provider;

        await worker.StartAsync(CancellationToken.None);
        await bus.Subscribed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(nameof(AiConsultationWorker), bus.Subscriber);
        Assert.Equal(7, bus.Prefetch);
    }

    [Fact]
    public async Task Retries_the_subscription_when_the_broker_is_down()
    {
        var bus = new FakeBus(failures: 2);
        var (worker, _, provider) = Build(bus);
        await using var _ = provider;

        var start = worker.StartAsync(CancellationToken.None);
        Assert.True(start.IsCompleted);
        await bus.Subscribed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(3, bus.Attempts);
    }

    [Fact]
    public async Task Dispatches_one_command_per_message()
    {
        var bus = new FakeBus(failures: 0);
        var (worker, dispatcher, provider) = Build(bus);
        await using var _ = provider;
        var request = new AiConsultationRequested
        {
            ConsultationId = Guid.CreateVersion7(),
            Type = AiConsultationType.QuestionReview,
            Input = "{}",
            Reference = "publicNotice:1",
            RequestedBy = "user",
            RequestedAt = DateTime.UtcNow
        };

        await Task.WhenAll(worker.HandleAsync(request, CancellationToken.None),
            worker.HandleAsync(request, CancellationToken.None));

        Assert.Equal(2, dispatcher.Commands.Count);
        var command = Assert.IsType<RunAiConsultationCommand>(dispatcher.Commands[0]);
        Assert.Equal(request.ConsultationId, command.ConsultationId);
        Assert.Equal("publicNotice:1", command.Reference);
        worker.Dispose();
    }
}
