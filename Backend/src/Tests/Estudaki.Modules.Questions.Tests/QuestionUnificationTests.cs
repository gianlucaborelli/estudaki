using Estudaki.Modules.Questions.Domain.Duplicates;
using static Estudaki.Modules.Questions.Tests.DuplicateQuestions;

namespace Estudaki.Modules.Questions.Tests;

public class QuestionUnificationTests
{
    [Fact]
    public void The_kept_question_receives_every_exam_with_its_number()
    {
        var kept = Question("2", "exam-b", 8);

        var exams = QuestionUnification.MergeExams(kept, [Question("1", "exam-a", 5), Question("3", "exam-c", 12)]);

        Assert.Equal([("exam-b", 8, "exam-b"), ("exam-a", 5, ""), ("exam-c", 12, "")],
            exams.Select(exam => (exam.ExamId, exam.QuestionNumber, exam.SourceExamId)));
    }

    [Fact]
    public void The_same_exam_with_the_same_number_is_not_repeated()
    {
        var kept = Question("1", "exam-a", 5);
        kept.Exams.Add(Exam("exam-b", 8));

        Assert.Equal(2, QuestionUnification.MergeExams(kept, [Question("2", "exam-b", 8)]).Count);
    }

    [Fact]
    public void Exams_of_other_public_notices_are_preserved()
    {
        var other = Question("2", "exam-b", 8);
        other.Exams.Add(Exam("exam-x", 3, noticeId: "other-notice"));

        var exams = QuestionUnification.MergeExams(Question("1", "exam-a", 5), [other]);

        Assert.Contains(exams, exam => exam.ExamId == "exam-x" && exam.PublicNoticeId == "other-notice" && exam.QuestionNumber == 3);
    }

    [Theory]
    [InlineData("", "exam-a")]
    [InlineData("exam-a", "")]
    [InlineData("exam-a", "exam-a")]
    [InlineData("", "")]
    public void A_link_stored_twice_is_kept_once_with_its_source(string first, string second)
    {
        var kept = Question("1", "exam-a", 5);
        kept.Exams = [Exam("exam-a", 5, first), Exam("exam-a", 5, second)];
        var other = Question("2", "exam-b", 8);
        other.Exams.Add(Exam("exam-b", 8));

        Assert.Equal([("exam-a", "exam-a"), ("exam-b", "")],
            QuestionUnification.MergeExams(kept, [other]).Select(exam => (exam.ExamId, exam.SourceExamId)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void A_single_exam_without_source_becomes_the_source(string? source)
    {
        var kept = Question("1", "exam-a", 5);
        kept.Exams[0].SourceExamId = source!;

        Assert.Equal("exam-a", QuestionUnification.MergeExams(kept, [Question("2", "exam-b", 8)])[0].SourceExamId);
    }

    [Fact]
    public void Several_exams_without_source_stay_without_source()
    {
        var kept = Question("1", "exam-a", 5);
        kept.Exams = [Exam("exam-a", 5), Exam("exam-c", 6)];

        Assert.All(QuestionUnification.MergeExams(kept, [Question("2", "exam-b", 8)]),
            exam => Assert.Equal(string.Empty, exam.SourceExamId));
    }

    [Fact]
    public void Does_not_change_the_questions_received()
    {
        var other = Question("2", "exam-b", 8);

        QuestionUnification.MergeExams(Question("1", "exam-a", 5), [other]);

        Assert.Equal("exam-b", other.Exams[0].SourceExamId);
    }
}
