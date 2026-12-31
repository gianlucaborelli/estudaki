using System.Text.Json;
using Estudaki.Modules.Questions.Application.Commands;
using Estudaki.Modules.Questions.Application.Duplicates;
using Estudaki.Modules.Questions.Domain.Duplicates;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Tests.Fakes;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using static Estudaki.Modules.Questions.Tests.DuplicateQuestions;

namespace Estudaki.Modules.Questions.Tests;

public class UnifyQuestionCommandHandlerTests
{
    private readonly FakeQuestionRepository _questions = new();
    private readonly FakePublicNoticeRepository _notices = new();

    public UnifyQuestionCommandHandlerTests()
    {
        _notices.Add(Notice("exam-a", "exam-b", "exam-c"));
        _questions.Add(Question("1", "exam-a", 5));
        _questions.Add(Question("2", "exam-b", 8));
        _questions.Add(Question("3", "exam-c", 12));
    }

    private Question Stored(string id) => _questions.Items.Single(question => question.Id == Id(id));

    private UnifyQuestionCommand Command(string kept, string[] ids, string[]? confirmed = null, string noticeId = NoticeId)
        => new(noticeId, Id(kept),
            ids.Select(id => new QuestionToUnify(Id(id), _questions.Items.FirstOrDefault(question => question.Id == Id(id)) is { } question
                ? QuestionContentHash.Of(question)
                : "missing")).ToList(),
            (confirmed ?? []).Select(Id).ToList(), "user-1");

    private Task<UnifyQuestionResult> Handle(UnifyQuestionCommand command)
        => new UnifyQuestionCommandHandler(new UnifyQuestionCommandValidator(), _questions, _notices,
            NullLogger<UnifyQuestionCommandHandler>.Instance).HandleAsync(command);

    private async Task AssertRefused(QuestionUnificationError expected, UnifyQuestionCommand command, params string[] questionIds)
    {
        var before = JsonSerializer.Serialize(_questions.Items);

        var result = await Handle(command);

        Assert.Equal(expected, result.Error);
        Assert.Equal(questionIds.Select(Id), result.QuestionIds);
        Assert.Equal(before, JsonSerializer.Serialize(_questions.Items));
    }

    [Fact]
    public async Task Keeps_the_chosen_version_linked_to_every_exam()
    {
        var content = QuestionContentHash.Of(Stored("2"));

        var result = await Handle(Command("2", ["1", "2", "3"]));

        Assert.Null(result.Error);
        Assert.Equal((3, 2), (result.ExamCount, result.RemovedCount));
        var kept = Assert.Single(_questions.Items);
        Assert.Equal(Id("2"), kept.Id);
        Assert.Equal([("exam-a", 5), ("exam-b", 8), ("exam-c", 12)],
            kept.Exams.Select(exam => (exam.ExamId, exam.QuestionNumber)).Order());
        Assert.Equal("exam-b", Assert.Single(kept.Exams, exam => !string.IsNullOrEmpty(exam.SourceExamId)).SourceExamId);
        Assert.Equal(content, QuestionContentHash.Of(kept));
    }

    [Fact]
    public async Task A_question_left_out_of_the_group_is_untouched()
    {
        await Handle(Command("1", ["1", "2"]));

        Assert.Equal("exam-c", Assert.Single(Stored("3").Exams).ExamId);
    }

    [Fact]
    public Task Unknown_notice() => AssertRefused(QuestionUnificationError.PublicNoticeNotFound, Command("1", ["1", "2"], noticeId: Id("bb")));

    [Fact]
    public Task Missing_question() => AssertRefused(QuestionUnificationError.QuestionMissing, Command("1", ["1", "2", "9"]), "9");

    [Fact]
    public Task Question_of_another_notice()
    {
        Stored("2").Exams = [Exam("exam-x", 1, noticeId: "other-notice")];
        return AssertRefused(QuestionUnificationError.NotInPublicNotice, Command("1", ["1", "2"]), "2");
    }

    [Fact]
    public Task Different_questions_of_the_same_exam()
    {
        _questions.Add(Question("4", "exam-a", 6));
        return AssertRefused(QuestionUnificationError.SameExam, Command("2", ["1", "2", "4"]));
    }

    [Fact]
    public Task Text_changed_after_the_check()
    {
        var command = Command("1", ["1", "2"]);
        Stored("2").Statement = "Outro texto";
        return AssertRefused(QuestionUnificationError.ContentChanged, command, "2");
    }

    [Fact]
    public Task Published_question_not_confirmed()
    {
        Stored("2").IsPublished = true;
        return AssertRefused(QuestionUnificationError.PublishedNotConfirmed, Command("1", ["1", "2", "3"]), "2");
    }

    [Fact]
    public async Task Published_question_confirmed_is_removed()
    {
        Stored("2").IsPublished = true;

        Assert.Null((await Handle(Command("1", ["1", "2"], confirmed: ["2"]))).Error);
        Assert.DoesNotContain(_questions.Items, question => question.Id == Id("2"));
        Assert.False(Stored("1").IsPublished);
    }

    [Fact]
    public async Task Keeping_the_published_version_needs_no_confirmation()
    {
        Stored("1").IsPublished = true;

        Assert.Null((await Handle(Command("1", ["1", "2"]))).Error);
        Assert.True(Stored("1").IsPublished);
    }

    [Fact]
    public Task Exams_of_the_kept_question_changed_during_the_operation()
    {
        _questions.FailConditionalWrites = true;
        return AssertRefused(QuestionUnificationError.Outdated, Command("1", ["1", "2"]));
    }

    [Fact]
    public async Task An_interrupted_removal_reports_the_remaining_ones_and_can_be_repeated()
    {
        _questions.FailRemovalOf.Add(Id("3"));

        var result = await Handle(Command("1", ["1", "2", "3"]));

        Assert.Equal(QuestionUnificationError.Incomplete, result.Error);
        Assert.Equal([Id("3")], result.QuestionIds);
        // No exam lost the question.
        Assert.Equal(3, Stored("1").Exams.Count);

        _questions.FailRemovalOf.Clear();
        Assert.Null((await Handle(Command("1", ["1", "3"]))).Error);
        Assert.Equal(3, Assert.Single(_questions.Items).Exams.Count);
    }

    [Fact]
    public async Task A_copy_already_removed_by_someone_else_counts_as_done()
    {
        _questions.RemovedElsewhere.Add(Id("2"));

        Assert.Null((await Handle(Command("1", ["1", "2", "3"]))).Error);
        Assert.Single(_questions.Items);
    }

    [Fact]
    public async Task A_copy_linked_to_another_exam_meanwhile_is_not_removed()
    {
        _questions.BeforeRemoval = id => Stored("2").Exams.Add(Exam("exam-d", 1));

        var result = await Handle(Command("1", ["1", "2"]));

        Assert.Equal(QuestionUnificationError.Incomplete, result.Error);
        Assert.NotNull(Stored("2"));
    }

    [Fact]
    public async Task Two_unifications_keeping_different_versions_never_lose_the_question()
    {
        var results = await Task.WhenAll(Handle(Command("1", ["1", "2"])), Handle(Command("2", ["1", "2"])));

        Assert.Single(results, result => result.Error is null);
        Assert.Single(results, result => result.Error == QuestionUnificationError.QuestionMissing);
        Assert.Equal(2, Assert.Single(_questions.Items, question => question.Id != Id("3")).Exams.Count);
    }

    public static TheoryData<string, string[]> InvalidGroups => new()
    {
        { "1", ["1"] },
        { "1", ["1", "1"] },
        { "3", ["1", "2"] },
        { "1", ["1", "zz"] },
        { "1", Enumerable.Range(1, 201).Select(i => i.ToString()).ToArray() }
    };

    [Theory]
    [MemberData(nameof(InvalidGroups))]
    public Task Refuses_an_invalid_group(string kept, string[] ids)
        => Assert.ThrowsAsync<ValidationException>(() => Handle(Command(kept, ids)));

    [Fact]
    public Task Refuses_a_question_without_hash()
    {
        var command = Command("1", ["1", "2"]);
        return Assert.ThrowsAsync<ValidationException>(() => Handle(command with
        {
            Questions = [command.Questions[0], command.Questions[1] with { ContentHash = "" }]
        }));
    }
}
