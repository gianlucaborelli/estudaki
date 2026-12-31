using Estudaki.Modules.Questions.Domain.Duplicates;
using Estudaki.Modules.Questions.Domain.Entities;
using static Estudaki.Modules.Questions.Tests.DuplicateQuestions;

namespace Estudaki.Modules.Questions.Tests;

public class QuestionContentHashTests
{
    private static string HashAfter(Action<Question> change)
    {
        var question = Question("1", "exam-a", 1);
        change(question);
        return QuestionContentHash.Of(question);
    }

    private static readonly string Original = HashAfter(_ => { });

    [Fact]
    public void Changes_with_the_text_and_the_order_of_the_alternatives()
    {
        Assert.NotEqual(Original, HashAfter(question => question.Statement += " "));
        Assert.NotEqual(Original, HashAfter(question => question.Choices![0].Explanation = "Outro texto"));
        Assert.NotEqual(Original, HashAfter(question => question.Choices!.Reverse()));
        Assert.NotEqual(Original, HashAfter(question => question.Type = "open-ended"));
    }

    [Fact]
    public void Ignores_the_answer_key_the_exams_and_the_publication()
        => Assert.Equal(Original, HashAfter(question =>
        {
            question.Choices![0].IsCorrect = true;
            question.IsPublished = true;
            question.Exams.Add(Exam("exam-b", 2));
        }));
}
