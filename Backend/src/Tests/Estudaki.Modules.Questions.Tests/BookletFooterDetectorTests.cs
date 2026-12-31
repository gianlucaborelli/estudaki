using Estudaki.Modules.Questions.Domain.Duplicates;

namespace Estudaki.Modules.Questions.Tests;

public class BookletFooterDetectorTests
{
    private static readonly string[] Bodies =
    [
        "Quanto à licitação pública, considere as modalidades previstas",
        "Sobre crase, observe o emprego do acento grave",
        "No editor de planilhas, a função soma recebe intervalos",
        "Um capital aplicado a juros simples rende por mês"
    ];

    private static BookletText Text(string examId, string questionId, string text)
        => new(examId, questionId, QuestionTextNormalizer.Tokens(text));

    private static string Clean(BookletFooterDetector detector, BookletText text)
        => string.Concat(detector.RemoveFooters(text.ExamId, text.Tokens));

    [Theory]
    [InlineData("PMRP2501 | 001-AgenteAdministrativo", "PMRP2501 | 002-Contador")]
    [InlineData("Página {0} de 12 – Cargo: Analista Judiciário", "Página {0} de 12 – Cargo: Técnico Judiciário")]
    [InlineData("CONCURSO 2025 TIPO 1 BRANCA ENFERMEIRO", "CONCURSO 2025 TIPO 1 BRANCA MOTORISTA")]
    public void Removes_the_footer_of_each_booklet_whatever_its_format(string footerA, string footerB)
    {
        var a = Bodies.Select((body, i) => Text("a", $"a{i}", $"{body} {string.Format(footerA, i + 3)}")).ToList();
        var b = Bodies.Select((body, i) => Text("b", $"b{i}", $"{body} {string.Format(footerB, i + 5)}")).ToList();
        var detector = new BookletFooterDetector([.. a, .. b]);

        for (var i = 0; i < Bodies.Length; i++)
            Assert.Equal(Clean(detector, a[i]), Clean(detector, b[i]));
    }

    [Fact]
    public void Removes_a_footer_in_the_middle_of_the_text()
    {
        const string footer = "PMRP2501 | 001-AgenteAdministrativo";
        var texts = Bodies.Select((body, i) => Text("a", $"a{i}", body.Replace(" o ", $" {footer} o ").Replace(", ", $" {footer} "))).ToList();
        var detector = new BookletFooterDetector([.. texts, Text("b", "b0", Bodies[0])]);

        Assert.Equal(string.Concat(QuestionTextNormalizer.Tokens(Bodies[0])), Clean(detector, texts[0]));
    }

    [Fact]
    public void Keeps_a_sentence_common_to_several_booklets()
    {
        const string sentence = "Assinale a alternativa correta";
        var texts = new[] { "a", "b" }
            .SelectMany(exam => Bodies.Select((body, i) => Text(exam, $"{exam}{i}", $"{body} {sentence}")))
            .ToList();
        var detector = new BookletFooterDetector(texts);

        Assert.All(texts, text => Assert.Equal(string.Concat(text.Tokens), Clean(detector, text)));
    }

    [Fact]
    public void Keeps_a_text_repeated_in_fewer_than_three_questions()
    {
        var texts = Bodies.Take(2).Select((body, i) => Text("a", $"a{i}", $"{body} conforme o edital")).ToList();
        var detector = new BookletFooterDetector(texts);

        Assert.All(texts, text => Assert.Equal(string.Concat(text.Tokens), Clean(detector, text)));
    }
}
