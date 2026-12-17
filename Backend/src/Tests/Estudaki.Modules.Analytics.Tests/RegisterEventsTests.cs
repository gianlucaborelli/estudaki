using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Analytics.Application.Commands;
using Estudaki.Modules.Analytics.Domain.Enums;
using Estudaki.Modules.Analytics.Domain.ReadModels;
using Estudaki.Modules.Analytics.Domain.Repositories;
using Xunit;

namespace Estudaki.Modules.Analytics.Tests;

public class RegisterEventsTests
{
    private static readonly Guid Session = Guid.NewGuid();

    [Fact]
    public async Task ViewInActiveSessionRenewsItAndIsLinked()
    {
        var repository = new FakeRepository { ActiveSessions = { Session } };

        var result = await new RegisterQuestionViewCommandHandler(repository).HandleAsync(new RegisterQuestionViewCommand
        {
            SessionId = Session, QuestionId = " q1 ", Context = QuestionViewContext.Direct
        });

        Assert.True(result.Success);
        Assert.Equal(new EventResult(SessionActive: true), result.Data);
        Assert.Equal(Session, repository.Touched.Single());
        Assert.Equal((Session, "q1", QuestionViewContext.Direct), repository.Views.Single());
    }

    [Fact]
    public async Task ViewWithExpiredSessionIsCountedAnonymously()
    {
        var repository = new FakeRepository();

        var result = await new RegisterQuestionViewCommandHandler(repository).HandleAsync(new RegisterQuestionViewCommand
        {
            SessionId = Session, QuestionId = "q1", Context = QuestionViewContext.Search
        });

        Assert.True(result.Success);
        Assert.Equal(new EventResult(SessionActive: false), result.Data);
        Assert.Equal(((Guid?)null, "q1", QuestionViewContext.Search), repository.Views.Single());
    }

    [Fact]
    public async Task ViewWithoutConsentIsCountedAnonymously()
    {
        var repository = new FakeRepository();

        var result = await new RegisterQuestionViewCommandHandler(repository).HandleAsync(new RegisterQuestionViewCommand
        {
            SessionId = null, QuestionId = "q1", Context = QuestionViewContext.Direct
        });

        Assert.True(result.Success);
        Assert.Empty(repository.Touched);
        Assert.Null(repository.Views.Single().SessionId);
    }

    [Fact]
    public async Task AttemptInActiveSessionIsLinked()
    {
        var repository = new FakeRepository { ActiveSessions = { Session } };

        var result = await new RegisterQuestionAttemptCommandHandler(repository).HandleAsync(new RegisterQuestionAttemptCommand
        {
            SessionId = Session, QuestionId = "q1", OptionSelected = "B"
        });

        Assert.True(result.Success);
        Assert.Equal(new EventResult(SessionActive: true), result.Data);
        Assert.Equal((Session, "q1", "B"), repository.Attempts.Single());
    }

    [Fact]
    public async Task AttemptWithoutSessionIsCountedAnonymously()
    {
        var repository = new FakeRepository();

        var result = await new RegisterQuestionAttemptCommandHandler(repository).HandleAsync(new RegisterQuestionAttemptCommand
        {
            SessionId = null, QuestionId = "q1", OptionSelected = "B"
        });

        Assert.True(result.Success);
        Assert.Equal(((Guid?)null, "q1", "B"), repository.Attempts.Single());
    }

    [Theory]
    [InlineData("", "A")]
    [InlineData("q1", " ")]
    public async Task AttemptRequiresQuestionAndOption(string questionId, string option)
    {
        var repository = new FakeRepository();

        var result = await new RegisterQuestionAttemptCommandHandler(repository).HandleAsync(new RegisterQuestionAttemptCommand
        {
            QuestionId = questionId, OptionSelected = option
        });

        Assert.False(result.Success);
        Assert.Empty(repository.Attempts);
    }

    private sealed class FakeRepository : IAnalyticsRepository
    {
        public HashSet<Guid> ActiveSessions { get; } = [];
        public List<Guid> Touched { get; } = [];
        public List<(Guid? SessionId, string QuestionId, QuestionViewContext Context)> Views { get; } = [];
        public List<(Guid? SessionId, string QuestionId, string Option)> Attempts { get; } = [];

        public Task<bool> TouchSessionAsync(Guid sessionId, CancellationToken cancellationToken = default)
        {
            Touched.Add(sessionId);
            return Task.FromResult(ActiveSessions.Contains(sessionId));
        }

        public Task RegisterQuestionViewAsync(Guid? sessionId, string questionId, QuestionViewContext context,
            CancellationToken cancellationToken = default)
        {
            Views.Add((sessionId, questionId, context));
            return Task.CompletedTask;
        }

        public Task RegisterQuestionAttemptAsync(Guid? sessionId, string questionId, string optionSelected,
            CancellationToken cancellationToken = default)
        {
            Attempts.Add((sessionId, questionId, optionSelected));
            return Task.CompletedTask;
        }

        public Task<(Guid VisitorId, Guid SessionId)> CreateOrRetrieveVisitorSessionAsync(Guid visitorId, Guid? sessionId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<AnalyticsVisitsReadModel> GetVisitsAnalyticsAsync(AnalyticsRange range,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<AnalyticsQuestionsReadModel> GetQuestionsAnalyticsAsync(AnalyticsRange range,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
