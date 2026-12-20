using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Estudaki.Modules.Questions.Application.Reviews;

namespace Estudaki.Modules.Questions.Infrastructure.Reviews;

/// <summary>
/// In-process notifier (singleton): one channel per subscriber, filtered by public notice. Enough
/// for a single API instance; more replicas would need a backplane behind the same interface.
/// </summary>
public sealed class InMemoryQuestionReviewNotifier : IQuestionReviewNotifier
{
    private const int SubscriberBuffer = 256;

    private readonly ConcurrentDictionary<Guid, Subscriber> _subscribers = new();

    public int SubscriberCount => _subscribers.Count;

    public Task NotifyAsync(QuestionReviewUpdate update, CancellationToken cancellationToken = default)
    {
        foreach (var subscriber in _subscribers.Values)
            if (subscriber.PublicNoticeId == update.PublicNoticeId)
                subscriber.Channel.Writer.TryWrite(update);
        return Task.CompletedTask;
    }

    public IAsyncEnumerable<QuestionReviewUpdate> Subscribe(string publicNoticeId, CancellationToken cancellationToken = default)
    {
        // Registered right away, so nothing published after this call is missed.
        var id = Guid.NewGuid();
        var channel = Channel.CreateBounded<QuestionReviewUpdate>(new BoundedChannelOptions(SubscriberBuffer)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true
        });
        _subscribers[id] = new Subscriber(publicNoticeId, channel);
        return ReadAsync(id, channel, cancellationToken);
    }

    private async IAsyncEnumerable<QuestionReviewUpdate> ReadAsync(Guid id, Channel<QuestionReviewUpdate> channel,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        try
        {
            while (await channel.Reader.WaitToReadAsync(cancellationToken))
                while (channel.Reader.TryRead(out var update))
                    yield return update;
        }
        finally
        {
            _subscribers.TryRemove(id, out _);
            channel.Writer.TryComplete();
        }
    }

    private sealed record Subscriber(string PublicNoticeId, Channel<QuestionReviewUpdate> Channel);
}
