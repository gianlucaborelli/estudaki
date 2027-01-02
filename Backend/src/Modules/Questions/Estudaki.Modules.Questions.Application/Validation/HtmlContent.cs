using System.Net;
using System.Text.RegularExpressions;

namespace Estudaki.Modules.Questions.Application.Validation;

/// <summary>Checks of the HTML written in the content editor.</summary>
internal static partial class HtmlContent
{
    /// <summary>Whether something is left besides the markup: text, an image or a formula.</summary>
    public static bool HasContent(string? html)
        => !string.IsNullOrWhiteSpace(html)
            && (Embed().IsMatch(html) || WebUtility.HtmlDecode(Tag().Replace(html, string.Empty)).Any(IsVisible));

    // The editor leaves byte order marks and zero-width spaces around formulas and the cursor.
    private static bool IsVisible(char character)
        => !char.IsWhiteSpace(character) && character is not ('\uFEFF' or '\u200B');

    [GeneratedRegex(@"<(img|svg|math)\b|\bdata-value\s*=\s*""[^""]", RegexOptions.IgnoreCase)]
    private static partial Regex Embed();

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex Tag();
}
