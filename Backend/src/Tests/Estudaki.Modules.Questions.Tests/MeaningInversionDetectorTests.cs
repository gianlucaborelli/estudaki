using Estudaki.Modules.Questions.Domain.Duplicates;
using Estudaki.Modules.Questions.Domain.Entities;
using static Estudaki.Modules.Questions.Tests.DuplicateQuestions;

namespace Estudaki.Modules.Questions.Tests;

public class MeaningInversionDetectorTests
{
    private static IReadOnlyList<string> Words(params Question[] questions) => MeaningInversionDetector.Detect(questions);

    private static Question With(string id, string statement, params string[] alternatives)
        => Question(id, $"exam-{id}", 1, statement, alternatives);

    [Theory]
    [InlineData("Assinale a correta.", "Assinale a incorreta.", new[] { "correta", "incorreta" })]
    [InlineData("Itens corretos", "Itens INCORRETOS", new[] { "corretos", "incorretos" })]
    [InlineData("É certo afirmar", "É errado afirmar", new[] { "certo", "errado" })]
    [InlineData("Todos são válidos", "Todos são válidos, exceto", new[] { "exceto" })]
    [InlineData("O réu pode recorrer", "O réu não pode recorrer", new[] { "não" })]
    public void Alerts_when_the_words_differ(string left, string right, string[] expected)
        => Assert.Equal(expected, Words(With("1", left), With("2", right)));

    [Fact]
    public void The_same_words_in_every_version_do_not_alert()
        => Assert.Empty(Words(With("1", "Assinale a incorreta"), With("2", "ASSINALE A INCORRETA."), With("3", "assinale a <b>incorreta</b>")));

    [Fact]
    public void Compares_each_alternative_with_its_counterpart()
    {
        Assert.Empty(Words(
            With("1", "X", "O lazer não é direito social", "A saúde é direito de todos"),
            With("2", "X", "A saúde é direito de todos", "O lazer não é direito social")));
        // Same number of "não" in total, but in different alternatives.
        Assert.Equal(["não"], Words(
            With("1", "X", "O lazer não é direito social", "A saúde é direito de todos"),
            With("2", "X", "O lazer é direito social", "A saúde não é direito de todos")));
    }

    [Fact]
    public void Alerts_when_only_the_last_version_differs()
        => Assert.Equal(["correta", "incorreta"], Words(With("1", "a correta"), With("2", "a correta"), With("3", "a incorreta")));
}
