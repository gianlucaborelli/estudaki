using System.Text.RegularExpressions;
using Estudaki.Commons.Core.AI.Consultations.QuestionReview;

namespace Estudaki.Modules.Questions.Domain.Reviews;

/// <summary>A field as sent to the AI: text with image markers, its type and the images taken out.</summary>
public sealed record FormattedReviewContent(string Text, ReviewContentType Type, IReadOnlyList<string> Images);

/// <summary>
/// Turns the HTML of a field into what is sent to the AI and back (research R3). Each
/// <c>&lt;img&gt;</c> tag becomes <see cref="ReviewContent.ImageMarker"/>; the rest of the HTML stays.
/// </summary>
public static partial class ReviewContentFormatter
{
    [GeneratedRegex(@"<img\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex ImageTag();

    [GeneratedRegex(@"<[^>]*>")]
    private static partial Regex AnyTag();

    public static FormattedReviewContent Format(string? html)
    {
        var source = html ?? string.Empty;
        var images = ImageTag().Matches(source).Select(match => match.Value).ToList();
        var text = Normalize(ImageTag().Replace(source, ReviewContent.ImageMarker));

        var onlyImages = images.Count > 0 && IsBlank(AnyTag().Replace(text.Replace(ReviewContent.ImageMarker, string.Empty), string.Empty));
        return new FormattedReviewContent(text, onlyImages ? ReviewContentType.Image : ReviewContentType.Text, images);
    }

    /// <summary>Same value once outer whitespace is ignored.</summary>
    public static string Normalize(string? text) => (text ?? string.Empty).Trim();

    public static int CountMarkers(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(ReviewContent.ImageMarker, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += ReviewContent.ImageMarker.Length;
        }

        return count;
    }

    /// <summary>
    /// Puts the images back, the i-th marker of <paramref name="correctedText"/> receiving the i-th
    /// image. Returns null when the number of markers does not match.
    /// </summary>
    public static string? RestoreImages(string correctedText, IReadOnlyList<string> images)
    {
        if (CountMarkers(correctedText) != images.Count)
            return null;

        var next = 0;
        return Regex.Replace(correctedText, Regex.Escape(ReviewContent.ImageMarker), _ => images[next++]);
    }

    private static bool IsBlank(string text)
        => string.IsNullOrWhiteSpace(text.Replace("&nbsp;", string.Empty, StringComparison.OrdinalIgnoreCase));
}
