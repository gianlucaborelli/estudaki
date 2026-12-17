using Estudaki.Modules.Questions.Application.Queries.GetQuestionById;
using Estudaki.Modules.Questions.Tests.Fakes;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>
/// Issue #18: the public question endpoint must never expose unpublished questions.
/// </summary>
public class GetQuestionByIdQueryHandlerTests
{
    private readonly FakeQuestionRepository _questions = new();
    private readonly GetQuestionByIdQueryHandler _handler;

    public GetQuestionByIdQueryHandlerTests()
    {
        _handler = new GetQuestionByIdQueryHandler(
            _questions,
            new FakePublicNoticeRepository(),
            new FakeQuestionSupportRepository());
    }

    [Fact]
    public async Task Returns_published_question()
    {
        var question = QuestionBuilder.Build(isPublished: true);
        _questions.Add(question);

        var result = await _handler.HandleAsync(new GetQuestionByIdQuery(question.Id));

        Assert.NotNull(result);
        Assert.Equal(question.Id, result.QuestionId);
    }

    [Fact]
    public async Task Returns_null_for_unpublished_question()
    {
        var question = QuestionBuilder.Build(isPublished: false);
        _questions.Add(question);

        var result = await _handler.HandleAsync(new GetQuestionByIdQuery(question.Id));

        Assert.Null(result);
    }

    [Fact]
    public async Task Returns_null_for_unknown_question()
    {
        var result = await _handler.HandleAsync(new GetQuestionByIdQuery("6760f0b5c8a1d2e3f4a5b6c7"));

        Assert.Null(result);
    }
}
