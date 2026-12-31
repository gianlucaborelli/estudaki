using Estudaki.Modules.Questions.Application.Mappers;
using static Estudaki.Modules.Questions.Tests.DuplicateQuestions;

namespace Estudaki.Modules.Questions.Tests;

public class QuestionMapperTests
{
    [Fact]
    public void Exposes_the_exam_the_kept_version_came_from()
    {
        var question = Question("1", "exam-b", 8);
        question.Exams.Insert(0, Exam("exam-a", 5));

        var dto = question.ToDto(Notice("exam-a", "exam-b"), question.Exams[0]);

        Assert.Equal("exam-b", dto.SourceExamId);
        Assert.Equal(2, dto.ExamCount);
    }

    // The public endpoints use this mapper: only the backoffice list fills the mark.
    [Fact]
    public void Leaves_the_reviewed_mark_out()
    {
        var question = Question("1", "exam-a", 5);
        question.IsReviewed = true;

        Assert.Null(question.ToDto(Notice("exam-a"), question.Exams[0]).IsReviewed);
        Assert.Null(question.ToDto(question.Exams[0]).IsReviewed);
    }

    [Fact]
    public void Counts_each_exam_once()
    {
        var question = Question("1", "exam-a", 5);
        question.Exams.Add(Exam("exam-a", 5));

        Assert.Equal(1, question.ToDto(Notice("exam-a"), question.Exams[0]).ExamCount);
    }

    [Fact]
    public void The_source_is_null_when_unknown()
    {
        var question = Question("1", "exam-a", 5);
        question.Exams = [Exam("exam-a", 5), Exam("exam-b", 8)];

        Assert.Null(question.ToDto(Notice("exam-a"), question.Exams[0]).SourceExamId);
    }
}
