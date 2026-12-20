using Estudaki.Modules.Questions.Application.Reviews;
using Estudaki.Modules.Questions.Infrastructure.Reviews;

namespace Estudaki.Modules.Questions.Tests;

public class InMemoryQuestionReviewNotifierTests
{
    private static readonly QuestionReviewCounts Counts = new(1, 0, 0, 0, 0);

    private static QuestionReviewUpdate Update(string publicNoticeId, string questionId = "q") =>
        new(Guid.CreateVersion7(), questionId, publicNoticeId, "Decided", null, Counts);

    private static async Task<List<QuestionReviewUpdate>> TakeAsync(
        IAsyncEnumerable<QuestionReviewUpdate> stream, int count, CancellationToken cancellationToken)
    {
        var received = new List<QuestionReviewUpdate>();
        await foreach (var update in stream.WithCancellation(cancellationToken))
        {
            received.Add(update);
            if (received.Count == count)
                break;
        }

        return received;
    }

    [Fact]
    public async Task A_subscriber_only_receives_its_public_notice()
    {
        var notifier = new InMemoryQuestionReviewNotifier();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var stream = notifier.Subscribe("n1", timeout.Token);

        await notifier.NotifyAsync(Update("n2", "other"));
        await notifier.NotifyAsync(Update("n1", "mine"));

        var received = await TakeAsync(stream, 1, timeout.Token);
        Assert.Equal("mine", Assert.Single(received).QuestionId);
    }

    [Fact]
    public async Task Two_subscribers_receive_the_same_update()
    {
        var notifier = new InMemoryQuestionReviewNotifier();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var first = notifier.Subscribe("n1", timeout.Token);
        var second = notifier.Subscribe("n1", timeout.Token);
        var update = Update("n1");

        await notifier.NotifyAsync(update);

        Assert.Equal(update, Assert.Single(await TakeAsync(first, 1, timeout.Token)));
        Assert.Equal(update, Assert.Single(await TakeAsync(second, 1, timeout.Token)));
    }

    [Fact]
    public async Task Cancelling_removes_the_subscriber()
    {
        var notifier = new InMemoryQuestionReviewNotifier();
        using var cancellation = new CancellationTokenSource();
        var stream = notifier.Subscribe("n1", cancellation.Token);
        Assert.Equal(1, notifier.SubscriberCount);

        var reading = TakeAsync(stream, 10, cancellation.Token);
        await cancellation.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => reading);

        Assert.Equal(0, notifier.SubscriberCount);
        await notifier.NotifyAsync(Update("n1"));
    }
}
