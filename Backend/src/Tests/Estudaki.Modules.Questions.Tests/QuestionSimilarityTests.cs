using Estudaki.Modules.Questions.Domain.Duplicates;
using Estudaki.Modules.Questions.Domain.ValueObjects;
using static Estudaki.Modules.Questions.Tests.DuplicateQuestions;

namespace Estudaki.Modules.Questions.Tests;

public class QuestionSimilarityTests
{
    [Fact]
    public void Reordered_alternatives_and_markup_give_100()
    {
        var other = Question("2", "exam-b", 2, "DE ACORDO COM A CONSTITUICAO FEDERAL assinale a alternativa correta, sobre os direitos sociais",
            [Alternatives[2], Alternatives[0], Alternatives[1]]);

        Assert.Equal(100, Assert.Single(Group(95, Question("1", "exam-a", 1), other)).Similarity);
    }

    [Fact]
    public void The_answer_key_is_not_compared()
    {
        var a = Question("1", "exam-a", 1);
        var b = Question("2", "exam-b", 1);
        a.Choices![0].IsCorrect = true;
        b.Choices![1].IsCorrect = true;

        Assert.Equal(100, Assert.Single(Group(95, a, b, Question("3", "exam-c", 1))).Similarity);
    }

    [Fact]
    public void The_booklet_footer_does_not_lower_the_similarity()
    {
        const string footer = " PMRP2501 | 001-AgenteAdministrativo";
        var questions = new[]
        {
            Question("1", "exam-a", 1, Statement + footer),
            Question("2", "exam-a", 2, "Quanto à licitação pública, considere as modalidades." + footer, ["Pregão", "Leilão"]),
            Question("3", "exam-a", 3, "Sobre crase, observe o emprego do acento grave." + footer, ["Àquele", "À noite"]),
            Question("4", "exam-b", 9)
        };

        var group = Assert.Single(Group(95, questions));
        Assert.Equal(100, group.Similarity);
        Assert.Equal([Id("1"), Id("4")], group.Questions.Select(question => question.Id));
    }

    [Fact]
    public void Trigrams_do_not_cross_fields()
        => Assert.Equal(0, QuestionSimilarity.Percent(QuestionTrigrams.Of(["ab", "cd"]), QuestionTrigrams.Of(["abcd"])));

    [Fact]
    public void Similarity_is_rounded_down()
        // 2 common trigrams of 3 + 3: 66.6%.
        => Assert.Equal(66, QuestionSimilarity.Percent(QuestionTrigrams.Of(["abcde"]), QuestionTrigrams.Of(["abcdx"])));

    [Fact]
    public void Questions_of_different_types_or_without_text_are_not_compared()
    {
        Assert.Empty(Group(75,
            Question("1", "exam-a", 1, alternatives: []),
            Question("2", "exam-b", 1, alternatives: [], type: QuestionType.OpenEnded)));
        Assert.Empty(Group(75,
            Question("1", "exam-a", 1, "<img src='a.png'>", []),
            Question("2", "exam-b", 1, "<img src='a.png'>", [])));
    }
}
