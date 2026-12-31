using Estudaki.Modules.Questions.Application.Duplicates;
using Estudaki.Modules.Questions.Application.Queries.CompareDuplicateQuestions;
using Estudaki.Modules.Questions.Domain.Duplicates;
using Estudaki.Modules.Questions.Tests.Fakes;
using FluentValidation;
using static Estudaki.Modules.Questions.Tests.DuplicateQuestions;

namespace Estudaki.Modules.Questions.Tests;

public class CompareDuplicateQuestionsQueryHandlerTests
{
    private readonly FakeQuestionRepository _questions = new();
    private readonly FakePublicNoticeRepository _notices = new();

    public CompareDuplicateQuestionsQueryHandlerTests()
    {
        _notices.Add(Notice("exam-a", "exam-b"));
        _questions.Add(Question("1", "exam-a", 1, "<p>Assinale a <b>correta</b>. <img src=\"a.png\"></p>", ["Brasília", "Rio de Janeiro"]));
        _questions.Add(Question("2", "exam-b", 1, "<p>Assinale a incorreta. <img src=\"b.png\"></p>", ["Rio de Janeiro", "Brasília", "Salvador"]));
    }

    private Task<CompareDuplicateQuestionsResult> Run(params string[] ids)
        => new CompareDuplicateQuestionsQueryHandler(new CompareDuplicateQuestionsQueryValidator(), _questions, _notices)
            .HandleAsync(new CompareDuplicateQuestionsQuery(NoticeId, Id(ids[0]), ids.Select(Id).ToList()));

    [Fact]
    public async Task Shows_the_differences_against_the_reference()
    {
        var result = await Run("1", "2");

        Assert.Null(result.Error);
        Assert.Equal([Id("1"), Id("2")], result.Questions.Select(question => question.QuestionId));
        var other = result.Questions[1];
        Assert.Equal(
            [new TextPart("equal", "Assinale a "), new("removed", "correta"), new("inserted", "incorreta"), new("equal", ". [imagem]")],
            other.Statement.Parts);
        Assert.Equal(["b.png"], other.Statement.Images);
        Assert.Equal([("A", "B"), ("B", "A"), (null, "C")],
            other.Alternatives.Select(alternative => (alternative.ReferenceOption, alternative.Option)));
        Assert.Equal([new TextPart("inserted", "Salvador")], other.Alternatives[2].Parts);
        Assert.Equal(QuestionContentHash.Of(_questions.Items[1]), other.ContentHash);
    }

    [Fact]
    public async Task The_reference_has_only_equal_parts()
    {
        var reference = (await Run("1", "2")).Questions[0];

        Assert.All(reference.Alternatives.SelectMany(alternative => alternative.Parts).Concat(reference.Statement.Parts),
            part => Assert.Equal("equal", part.Kind));
    }

    [Fact]
    public async Task Reports_missing_questions_and_questions_of_the_same_exam()
    {
        _questions.Add(Question("3", "exam-a", 2));

        Assert.Equal(QuestionUnificationError.QuestionMissing, (await Run("1", "9")).Error);
        Assert.Equal(QuestionUnificationError.SameExam, (await Run("1", "3")).Error);
    }

    [Fact]
    public Task Refuses_an_invalid_request() => Assert.ThrowsAsync<ValidationException>(() => Run("1"));
}
