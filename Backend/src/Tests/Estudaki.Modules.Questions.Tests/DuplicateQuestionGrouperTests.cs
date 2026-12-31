using Estudaki.Modules.Questions.Domain.Entities;
using static Estudaki.Modules.Questions.Tests.DuplicateQuestions;

namespace Estudaki.Modules.Questions.Tests;

public class DuplicateQuestionGrouperTests
{
    // Statements of 100 distinct-looking characters: each replaced block lowers the similarity.
    private const string Base = "abcdefghijklmnopqrstuvwxyz0123456789zyxwvutsrqponmlkjihgfedcba9876543210qazwsxedcrfvtgbyhnujmikolp";

    private static Question Plain(string id, string exam, string statement, int number = 1)
        => Question(id, exam, number, statement, []);

    [Fact]
    public void A_question_similar_to_two_different_ones_does_not_join_them()
    {
        var a = Plain("1", "exam-a", "1111" + Base[4..]);
        var b = Plain("2", "exam-b", Base);
        var c = Plain("3", "exam-c", Base[..^8] + "22223333");
        // a-b and b-c reach 90; a-c does not.
        Assert.Single(Group(90, a, b));
        Assert.Single(Group(90, b, c));
        Assert.Empty(Group(90, a, c));

        var group = Assert.Single(Group(90, a, b, c));

        // The middle question stays with the closest one.
        Assert.Equal([Id("1"), Id("2")], group.Questions.Select(question => question.Id));
    }

    [Fact]
    public void Questions_of_the_same_exam_are_never_grouped()
    {
        Assert.Empty(Group(75, Plain("1", "exam-a", Base, 1), Plain("2", "exam-a", Base, 2)));

        var group = Assert.Single(Group(75,
            Plain("1", "exam-a", "11" + Base[2..], 1), Plain("2", "exam-a", Base, 2), Plain("3", "exam-b", Base)));
        Assert.Equal([Id("2"), Id("3")], group.Questions.Select(question => question.Id));
    }

    [Fact]
    public void A_leftover_copy_with_the_same_number_is_grouped_again()
    {
        var kept = Plain("1", "exam-a", Base, 5);
        kept.Exams.Add(Exam("exam-b", 8));

        Assert.Equal(2, Assert.Single(Group(90, kept, Plain("2", "exam-b", Base, 8))).Questions.Count);
    }

    [Fact]
    public void The_similarity_of_the_group_is_the_lowest_pair()
    {
        var a = Plain("1", "exam-a", Base);
        var b = Plain("2", "exam-b", Base);
        var c = Plain("3", "exam-c", "11" + Base[2..]);
        var lowest = Assert.Single(Group(75, a, c)).Similarity;

        Assert.True(lowest < 100);
        Assert.Equal(lowest, Assert.Single(Group(75, a, b, c)).Similarity);
    }

    [Fact]
    public void The_result_does_not_depend_on_the_input_order_and_no_question_repeats()
    {
        var questions = Enumerable.Range(1, 9)
            .Select(i => Plain(i.ToString(), $"exam-{i % 4}", new string((char)('0' + i % 3), i % 3 * 2) + Base[(i % 3 * 2)..], i))
            .ToArray();
        string Describe(Question[] input) => string.Join(" | ", Group(75, input)
            .Select(group => $"{group.Similarity}:{string.Join(',', group.Questions.Select(question => question.Id).Order())}"));

        var expected = Describe(questions);

        Assert.NotEmpty(expected);
        Assert.Equal(expected, Describe([.. questions.Reverse()]));
        var ids = Group(75, questions).SelectMany(group => group.Questions).Select(question => question.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }
}
