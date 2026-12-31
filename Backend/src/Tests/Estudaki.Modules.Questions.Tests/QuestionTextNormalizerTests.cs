using Estudaki.Modules.Questions.Domain.Duplicates;

namespace Estudaki.Modules.Questions.Tests;

public class QuestionTextNormalizerTests
{
    private static string Comparable(string? html) => string.Concat(QuestionTextNormalizer.Tokens(html));

    [Theory]
    [InlineData("<p>A Constituição é a <strong>lei</strong> maior.</p>", "a constituicao e a lei maior")]
    [InlineData("União&nbsp;Europeia", "UNIÃO  EUROPEIA!")]
    [InlineData("UniãoEuropeia", "União Europeia")]
    [InlineData("<p>um</p><p>dois</p>", "um dois")]
    [InlineData("texto <img src=\"a.png\" alt=\"x\"> final", "texto final")]
    public void Ignores_accents_case_punctuation_spaces_and_markup(string left, string right)
        => Assert.Equal(Comparable(left), Comparable(right));

    [Fact]
    public void Keeps_mathematical_symbols()
        => Assert.NotEqual(Comparable("x + 1"), Comparable("x = 1"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("<p><img src=\"a.png\"></p>")]
    [InlineData("<p> ... </p>")]
    public void Content_without_text_has_no_tokens(string? html)
        => Assert.Empty(QuestionTextNormalizer.Tokens(html));

    [Fact]
    public void Plain_text_marks_images_and_keeps_the_original_wording()
        => Assert.Equal("Veja a figura: [imagem] É < 2?",
            QuestionTextNormalizer.PlainText("<p>Veja a <b>figura</b>: <img src='a.png'></p><p>É &lt; 2?</p>"));

    [Theory]
    [InlineData("<span class=\"ql-formula\" data-value=\"x^2 &lt; 4\"><span contenteditable=\"false\"><span class=\"katex\"><math><mi>x</mi></math><span class=\"katex-html\">x2</span></span></span></span>")]
    [InlineData("<span class='ql-formula' data-value='x^2 &lt; 4'></span>")]
    public void A_formula_is_read_from_its_latex_and_not_from_the_rendered_markup(string formula)
        => Assert.Equal("Se x^2 < 4 então <span>", QuestionTextNormalizer.PlainText($"<p>Se {formula} então <span>&lt;span&gt;</span></p>"));

    [Fact]
    public void Lists_the_image_sources()
        => Assert.Equal(["https://x/a.png?a=1&b=2", "b.png"],
            QuestionTextNormalizer.ImageSources("<img alt=\"\" src=\"https://x/a.png?a=1&amp;b=2\"><p><img src='b.png'/></p>"));
}
