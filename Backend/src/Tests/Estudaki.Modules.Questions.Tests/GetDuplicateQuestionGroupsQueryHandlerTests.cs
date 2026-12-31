using System.Text.Json;
using Estudaki.Modules.Questions.Application.Queries.GetDuplicateQuestionGroups;
using Estudaki.Modules.Questions.Domain.Duplicates;
using Estudaki.Modules.Questions.Tests.Fakes;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using static Estudaki.Modules.Questions.Tests.DuplicateQuestions;

namespace Estudaki.Modules.Questions.Tests;

public class GetDuplicateQuestionGroupsQueryHandlerTests
{
    private readonly FakeQuestionRepository _questions = new();
    private readonly FakePublicNoticeRepository _notices = new();

    public GetDuplicateQuestionGroupsQueryHandlerTests() => _notices.Add(Notice("exam-b", "exam-a"));

    private Task<DuplicateQuestionGroupsResult?> Run(string noticeId = NoticeId, int? minimum = null)
        => new GetDuplicateQuestionGroupsQueryHandler(new GetDuplicateQuestionGroupsQueryValidator(), _questions, _notices,
                NullLogger<GetDuplicateQuestionGroupsQueryHandler>.Instance)
            .HandleAsync(minimum is null ? new(noticeId) : new(noticeId, minimum.Value));

    [Fact]
    public async Task Unknown_notice_returns_null() => Assert.Null(await Run(Id("bb")));

    [Fact]
    public async Task Notice_without_questions_has_no_groups()
    {
        var result = await Run();

        Assert.Equal(0, result!.QuestionCount);
        Assert.Empty(result.Groups);
        Assert.Equal(90, result.MinimumSimilarity);
    }

    [Fact]
    public async Task Returns_the_groups_with_the_exams_of_the_notice_and_changes_nothing()
    {
        var first = Question("1", "exam-a", 5, isPublished: true);
        first.Exams.Add(Exam("exam-x", 1, noticeId: "other-notice"));
        _questions.Add(first);
        _questions.Add(Question("2", "exam-b", 8, alternatives: [Alternatives[1], Alternatives[0], Alternatives[2]]));
        _questions.Add(Question("3", "exam-a", 6, "Quanto é dois mais dois?", ["4", "5"]));
        var before = JsonSerializer.Serialize(_questions.Items);

        var result = await Run();

        Assert.Equal(3, result!.QuestionCount);
        var group = Assert.Single(result.Groups);
        Assert.Equal(100, group.Similarity);
        Assert.True(group.AlternativeOrderDiffers);
        Assert.Empty(group.InvertedMeaningWords);
        // Order of the exams in the notice.
        Assert.Equal([Id("2"), Id("1")], group.Questions.Select(question => question.QuestionId));
        var published = group.Questions[1];
        Assert.True(published.IsPublished);
        Assert.Equal(new DuplicateQuestionExam("exam-a", 5), Assert.Single(published.Exams));
        Assert.Equal(QuestionContentHash.Of(first), published.ContentHash);
        Assert.Equal(before, JsonSerializer.Serialize(_questions.Items));
    }

    [Fact]
    public async Task Shows_each_exam_once_and_an_excerpt_of_the_statement()
    {
        var statement = $"<p>Início <b>do</b> enunciado</p>{string.Concat(Enumerable.Repeat("palavra ", 60))}";
        var first = Question("1", "exam-b", 5, statement);
        first.Exams.Add(Exam("exam-b", 5));
        _questions.Add(first);
        _questions.Add(Question("2", "exam-a", 8, statement));

        var group = Assert.Single((await Run())!.Groups);

        Assert.Single(group.Questions[0].Exams);
        Assert.StartsWith("Início do enunciado palavra", group.Excerpt);
        Assert.EndsWith("palavra…", group.Excerpt);
        Assert.InRange(group.Excerpt.Length, 100, 161);
    }

    [Fact]
    public async Task Alerts_about_words_that_invert_the_meaning()
    {
        _questions.Add(Question("1", "exam-a", 5));
        _questions.Add(Question("2", "exam-b", 8, Statement.Replace("correta", "incorreta")));

        Assert.Equal(["correta", "incorreta"], Assert.Single((await Run())!.Groups).InvertedMeaningWords);
    }

    [Fact]
    public async Task A_lower_level_finds_less_similar_questions()
    {
        _questions.Add(Question("1", "exam-a", 1, "Considere o texto sobre a administração pública municipal e responda.", []));
        _questions.Add(Question("2", "exam-b", 1, "Considere o texto sobre a administração pública estadual e responda.", []));

        Assert.Empty((await Run())!.Groups);
        Assert.InRange(Assert.Single((await Run(minimum: 75))!.Groups).Similarity, 75, 89);
    }

    [Theory]
    [InlineData(75), InlineData(80), InlineData(85), InlineData(90), InlineData(95)]
    public async Task Accepts_the_five_levels(int minimum) => Assert.Equal(minimum, (await Run(minimum: minimum))!.MinimumSimilarity);

    [Theory]
    [InlineData(0), InlineData(70), InlineData(77), InlineData(100)]
    public Task Refuses_any_other_level(int minimum) => Assert.ThrowsAsync<ValidationException>(() => Run(minimum: minimum));
}
