using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Estudaki.Commons.Core.AI.Consultations.QuestionReview;

namespace Estudaki.Modules.Questions.Domain.Duplicates;

/// <summary>Turns the HTML of a field into the texts used to find and show duplicate questions (#48).</summary>
public static partial class QuestionTextNormalizer
{
    [GeneratedRegex(@"<img\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex ImageTag();

    [GeneratedRegex(@"\bsrc\s*=\s*(?:""([^""]*)""|'([^']*)')", RegexOptions.IgnoreCase)]
    private static partial Regex ImageSource();

    [GeneratedRegex(@"</?(?:p|div|br|li|ul|ol|h[1-6]|tr|td|th|table|blockquote|pre)\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex BlockTag();

    [GeneratedRegex(@"</?[a-z][^>]*>|<!--.*?-->", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex AnyTag();

    [GeneratedRegex(@"<span\b(?=[^>]*\bql-formula\b)[^>]*?\bdata-value\s*=\s*(?:""([^""]*)""|'([^']*)')[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex FormulaTag();

    [GeneratedRegex(@"<(/?)span\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex SpanTag();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    /// <summary>
    /// Comparable tokens: runs of letters and digits, and mathematical symbols. Case, accents,
    /// punctuation, markup and images are ignored. Joined without spaces, they absorb words glued
    /// or split by the OCR.
    /// </summary>
    public static IReadOnlyList<string> Tokens(string? html)
    {
        var tokens = new List<string>();
        var word = new StringBuilder();
        void Flush()
        {
            if (word.Length == 0)
                return;
            tokens.Add(word.ToString());
            word.Clear();
        }

        var text = ToText(ImageTag().Replace(html ?? string.Empty, " "));
        foreach (var character in text.Normalize(NormalizationForm.FormKD))
        {
            if (char.IsLetterOrDigit(character))
            {
                word.Append(char.ToLowerInvariant(character));
                continue;
            }

            var category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark or UnicodeCategory.Format)
                continue;
            Flush();
            if (category == UnicodeCategory.MathSymbol && character != '|')
                tokens.Add(character.ToString());
        }

        Flush();
        return tokens;
    }

    /// <summary>The text as the person reads it, with a marker in the place of each image.</summary>
    public static string PlainText(string? html)
        => Whitespace().Replace(ToText(ImageTag().Replace(html ?? string.Empty, ReviewContent.ImageMarker)), " ").Trim();

    public static IReadOnlyList<string> ImageSources(string? html)
        => ImageTag().Matches(html ?? string.Empty)
            .Select(tag => ImageSource().Match(tag.Value))
            .Where(source => source.Success)
            .Select(source => WebUtility.HtmlDecode(source.Groups[1].Success ? source.Groups[1].Value : source.Groups[2].Value))
            .Where(source => source.Length > 0)
            .ToList();

    private static string ToText(string html)
        => WebUtility.HtmlDecode(AnyTag().Replace(BlockTag().Replace(ReplaceFormulas(html), " "), string.Empty));

    /// <summary>Leaves only the LaTeX of each formula: the rendered markup repeats it in other forms.</summary>
    private static string ReplaceFormulas(string html)
    {
        var text = new StringBuilder();
        var position = 0;
        for (var formula = FormulaTag().Match(html); formula.Success; formula = FormulaTag().Match(html, position))
        {
            text.Append(html, position, formula.Index - position)
                .Append(formula.Groups[1].Success ? formula.Groups[1].Value : formula.Groups[2].Value);
            position = formula.Index + formula.Length;
            // Skip to the end of the formula, which has other spans inside.
            var depth = 1;
            for (var span = SpanTag().Match(html, position); span.Success && depth > 0; span = span.NextMatch())
            {
                depth += span.Groups[1].Length == 0 ? 1 : -1;
                position = span.Index + span.Length;
            }
        }

        return text.Append(html, position, html.Length - position).ToString();
    }
}
