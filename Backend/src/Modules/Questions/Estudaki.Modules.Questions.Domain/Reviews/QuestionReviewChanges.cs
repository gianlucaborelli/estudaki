using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using DiffPlex;
using Estudaki.Commons.Core.AI.Consultations.QuestionReview;
using Estudaki.Modules.Questions.Domain.Entities;

namespace Estudaki.Modules.Questions.Domain.Reviews;

/// <summary>
/// One correction inside a review item (FR-013a), computed from the consultation record and never
/// persisted. <see cref="Start"/> and <see cref="Removed"/> point into the text before; the context
/// is a few tokens of that text around the change.
/// </summary>
public sealed record QuestionReviewChange(
    string Id,
    string Removed,
    string Inserted,
    int Start,
    string ContextBefore,
    string ContextAfter,
    IReadOnlyList<string> Labels,
    ReviewDecision? Decision = null);

/// <summary>A change hidden because a review note of the consultation input matches it (FR-036).</summary>
public sealed record QuestionReviewHiddenChange(string Removed, string Inserted, string Note);

/// <summary>
/// Splits a text field into changes, word by word (DiffPlex over tokens: words, whitespace runs,
/// punctuation, HTML tags and image markers), and applies a chosen subset of them. Changes separated
/// only by whitespace are merged. Applying every change gives the text after; applying none, the text
/// before.
/// </summary>
public static partial class QuestionReviewChanges
{
    // Tokens include whitespace: 6 tokens are about 3 words on each side.
    private const int ContextTokens = 6;

    [GeneratedRegex(@"\[imagem\]|&nbsp;|<[^>]*>|[\p{L}\p{M}\p{Nd}_]+|\s+|[^\p{L}\p{M}\p{Nd}_\s]")]
    private static partial Regex Token();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@" {2,}")]
    private static partial Regex DoubleSpace();

    [GeneratedRegex(@"<br\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex LineBreakTag();

    public static IReadOnlyList<QuestionReviewChange> Split(string before, string after)
    {
        var result = Differ.Instance.CreateDiffs(before, after, ignoreWhiteSpace: false, ignoreCase: false, new TokenChunker());
        var oldPieces = result.PiecesOld;
        var newPieces = result.PiecesNew;

        // Merge blocks separated only by whitespace: "gato preto" → "cão branco" is one change.
        var merged = new List<(int OldStart, int OldEnd, int NewStart, int NewEnd)>();
        foreach (var block in result.DiffBlocks)
        {
            var current = (OldStart: block.DeleteStartA, OldEnd: block.DeleteStartA + block.DeleteCountA,
                NewStart: block.InsertStartB, NewEnd: block.InsertStartB + block.InsertCountB);
            if (merged.Count > 0)
            {
                var last = merged[^1];
                var gap = oldPieces.Skip(last.OldEnd).Take(current.OldStart - last.OldEnd);
                if (gap.All(string.IsNullOrWhiteSpace))
                {
                    merged[^1] = (last.OldStart, current.OldEnd, last.NewStart, current.NewEnd);
                    continue;
                }
            }

            merged.Add(current);
        }

        var changes = new List<QuestionReviewChange>(merged.Count);
        foreach (var block in merged)
        {
            var (oldStart, oldEnd, newStart, newEnd) = block;
            // The diff may pull an equal token into the block (" UniãoEuropéia" → " União Européia"):
            // equal tokens at the edges belong to the context, not to the change.
            while (oldStart < oldEnd && newStart < newEnd && oldPieces[oldStart] == newPieces[newStart])
            {
                oldStart++;
                newStart++;
            }

            while (oldEnd > oldStart && newEnd > newStart && oldPieces[oldEnd - 1] == newPieces[newEnd - 1])
            {
                oldEnd--;
                newEnd--;
            }

            var start = oldPieces.Take(oldStart).Sum(piece => piece.Length);
            var removed = string.Concat(oldPieces.Skip(oldStart).Take(oldEnd - oldStart));
            var inserted = string.Concat(newPieces.Skip(newStart).Take(newEnd - newStart));
            var contextBefore = string.Concat(oldPieces.Skip(Math.Max(0, oldStart - ContextTokens)).Take(Math.Min(ContextTokens, oldStart)));
            var contextAfter = string.Concat(oldPieces.Skip(oldEnd).Take(ContextTokens));
            changes.Add(new QuestionReviewChange(
                ChangeId(start, removed, inserted), removed, inserted, start, contextBefore, contextAfter, Labels(removed, inserted)));
        }

        return changes;
    }

    /// <summary>A value that changes as a whole (main area, sub-areas): a single change.</summary>
    public static QuestionReviewChange Whole(string before, string after)
        => new(ChangeId(0, before, after), before, after, 0, string.Empty, string.Empty, []);

    /// <summary>The text before with only the changes in <paramref name="acceptedIds"/> applied.</summary>
    public static string Apply(string before, IEnumerable<QuestionReviewChange> changes, IReadOnlySet<string> acceptedIds)
    {
        var text = new StringBuilder(before);
        foreach (var change in changes.Where(change => acceptedIds.Contains(change.Id)).OrderByDescending(change => change.Start))
        {
            text.Remove(change.Start, change.Removed.Length);
            text.Insert(change.Start, change.Inserted);
        }

        return text.ToString();
    }

    /// <summary>Same text once quotes, dashes, whitespace and Unicode forms are made equal.</summary>
    public static bool IsTypographyOnly(string before, string after)
        => before != after && TypographyKey(before) == TypographyKey(after);

    /// <summary>The note was written for this change: same field, texts and context.</summary>
    public static bool Matches(QuestionReviewChange change, string field, ReviewNote note)
        => note.Field == field
           && note.Removed == change.Removed
           && note.Inserted == change.Inserted
           && note.ContextBefore == change.ContextBefore
           && note.ContextAfter == change.ContextAfter;

    private static IReadOnlyList<string> Labels(string removed, string inserted)
    {
        if (!IsTypographyOnly(removed, inserted))
            return [];

        var from = Classes(removed);
        var to = Classes(inserted);
        if (from.SequenceEqual(to))
            return ["unicode-normalization"];
        return [$"{string.Join('+', from)}>{string.Join('+', to)}"];
    }

    /// <summary>Lookalike character classes present in <paramref name="text"/>, in a fixed order.</summary>
    private static List<string> Classes(string text)
    {
        var classes = new List<string>();
        void Add(bool present, string code)
        {
            if (present)
                classes.Add(code);
        }

        Add(text.IndexOfAny(['\u201C', '\u201D', '\u201E', '\u201F']) >= 0, "curly-double-quote");
        Add(text.Contains('"'), "straight-double-quote");
        Add(text.IndexOfAny(['\u2018', '\u2019', '\u201A', '\u201B']) >= 0, "curly-single-quote");
        Add(text.Contains('\''), "straight-single-quote");
        Add(text.Contains('\u2013'), "en-dash");
        Add(text.Contains('\u2014'), "em-dash");
        Add(text.Contains('-'), "hyphen");
        Add(text.Contains('\u00A0') || text.Contains("&nbsp;", StringComparison.OrdinalIgnoreCase), "nbsp");
        Add(text.IndexOfAny(['\n', '\r']) >= 0 || LineBreakTag().IsMatch(text), "line-break");
        var doubleSpace = DoubleSpace().IsMatch(text);
        Add(doubleSpace, "double-space");
        Add(!doubleSpace && text.Contains(' '), "space");
        return classes;
    }

    private static string TypographyKey(string text)
    {
        var key = new StringBuilder(LineBreakTag().Replace(text.Normalize(NormalizationForm.FormC), " ")
            .Replace("&nbsp;", " ", StringComparison.OrdinalIgnoreCase));
        key.Replace('\u201C', '"').Replace('\u201D', '"').Replace('\u201E', '"').Replace('\u201F', '"')
            .Replace('\u2018', '\'').Replace('\u2019', '\'').Replace('\u201A', '\'').Replace('\u201B', '\'')
            .Replace('\u2013', '-').Replace('\u2014', '-').Replace('\u00A0', ' ');
        return Whitespace().Replace(key.ToString(), " ");
    }

    private static string ChangeId(int start, string removed, string inserted)
        => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{start}\u001F{removed}\u001F{inserted}")))[..12];

    private sealed class TokenChunker : IChunker
    {
        public IReadOnlyList<string> Chunk(string text) => Token().Matches(text).Select(match => match.Value).ToArray();
    }
}
