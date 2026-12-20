using Estudaki.Commons.Core.AI.Consultations.QuestionReview;
using Estudaki.Modules.Questions.Domain.Reviews;

namespace Estudaki.Modules.Questions.Tests;

public class ReviewContentFormatterTests
{
    private const string First = "<img src=\"https://cdn/a.png\" alt=\"a\">";
    private const string Second = "<IMG class='x' src='https://cdn/b.png'/>";

    [Fact]
    public void Images_become_markers_and_are_returned_in_order()
    {
        var content = ReviewContentFormatter.Format($"<p>Veja {First} e {Second}</p>");

        Assert.Equal("<p>Veja [imagem] e [imagem]</p>", content.Text);
        Assert.Equal([First, Second], content.Images);
        Assert.Equal(ReviewContentType.Text, content.Type);
        Assert.DoesNotContain("cdn", content.Text);
    }

    [Fact]
    public void A_field_with_only_an_image_is_of_type_image()
    {
        Assert.Equal(ReviewContentType.Image, ReviewContentFormatter.Format($"<p>{First}</p><p><br></p>").Type);
        Assert.Equal(ReviewContentType.Image, ReviewContentFormatter.Format($" {First}&nbsp;").Type);
        Assert.Equal(ReviewContentType.Text, ReviewContentFormatter.Format("<p>texto</p>").Type);
        Assert.Equal(ReviewContentType.Text, ReviewContentFormatter.Format(null).Type);
    }

    [Fact]
    public void Outer_whitespace_is_normalized()
    {
        Assert.Equal("<p>a</p>", ReviewContentFormatter.Format("  <p>a</p>\n").Text);
        Assert.Equal("x", ReviewContentFormatter.Normalize(" x "));
        Assert.Equal(string.Empty, ReviewContentFormatter.Normalize(null));
    }

    [Fact]
    public void Restore_puts_each_image_back_in_place()
    {
        var restored = ReviewContentFormatter.RestoreImages("<p>Veja [imagem], depois [imagem].</p>", [First, Second]);

        Assert.Equal($"<p>Veja {First}, depois {Second}.</p>", restored);
    }

    [Fact]
    public void Restore_detects_a_different_number_of_markers()
    {
        Assert.Null(ReviewContentFormatter.RestoreImages("<p>Veja [imagem]</p>", [First, Second]));
        Assert.Null(ReviewContentFormatter.RestoreImages("<p>[imagem][imagem]</p>", [First]));
        Assert.Equal(2, ReviewContentFormatter.CountMarkers("[imagem] e [imagem]"));
        Assert.Equal(0, ReviewContentFormatter.CountMarkers(null));
    }
}
