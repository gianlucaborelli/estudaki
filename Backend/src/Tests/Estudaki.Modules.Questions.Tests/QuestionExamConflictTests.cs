using Estudaki.Modules.Questions.Domain.Duplicates;
using static Estudaki.Modules.Questions.Tests.DuplicateQuestions;

namespace Estudaki.Modules.Questions.Tests;

public class QuestionExamConflictTests
{
    [Theory]
    [InlineData("exam-a", 1, "exam-b", 1, false)]
    [InlineData("exam-a", 1, "exam-a", 2, true)]
    [InlineData("exam-a", 3, "exam-a", 3, false)]
    [InlineData("exam-a", 0, "exam-a", 0, true)]
    public void Questions_of_the_same_exam_conflict_unless_they_have_the_same_number(
        string examA, int numberA, string examB, int numberB, bool expected)
        => Assert.Equal(expected, QuestionUnification.HaveExamConflict(
            Question("1", examA, numberA), Question("2", examB, numberB)));

    [Fact]
    public void Any_shared_exam_counts()
    {
        var unified = Question("1", "exam-a", 1);
        unified.Exams.Add(Exam("exam-b", 7));

        Assert.True(QuestionUnification.HaveExamConflict(unified, Question("2", "exam-b", 8)));
    }
}
