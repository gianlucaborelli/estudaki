namespace Estudaki.Modules.Questions.Domain.Duplicates;

/// <summary>Positions of an alternative in the reference and in the other question; null when it has no counterpart.</summary>
public sealed record AlternativePair(int? Reference, int? Other);

/// <summary>Links each alternative to its counterpart, whatever the position (research R5).</summary>
public static class AlternativeMatcher
{
    private const int MinimumPercent = 50;

    /// <summary>Pairs in the order of the reference, followed by the alternatives only the other question has.</summary>
    public static IReadOnlyList<AlternativePair> Match(IReadOnlyList<string?> reference, IReadOnlyList<string?> other)
    {
        var left = reference.Select(Trigrams).ToList();
        var right = other.Select(Trigrams).ToList();
        var counterpart = new int?[left.Count];
        var used = new bool[right.Count];

        var candidates = Enumerable.Range(0, left.Count)
            .SelectMany(i => Enumerable.Range(0, right.Count).Select(j => (I: i, J: j, Percent: QuestionSimilarity.Percent(left[i], right[j]))))
            .Where(pair => pair.Percent >= MinimumPercent)
            .OrderByDescending(pair => pair.Percent)
            .ThenBy(pair => Math.Abs(pair.I - pair.J))
            .ThenBy(pair => pair.I);
        foreach (var (i, j, _) in candidates)
            Pair(i, j);
        // What is left in the same position is the same alternative with another text ("15" and "16").
        if (left.Count == right.Count)
            for (var i = 0; i < left.Count; i++)
                Pair(i, i);

        return counterpart.Select((j, i) => new AlternativePair(i, j))
            .Concat(Enumerable.Range(0, right.Count).Where(j => !used[j]).Select(j => new AlternativePair(null, j)))
            .ToList();

        void Pair(int i, int j)
        {
            if (counterpart[i] is not null || used[j])
                return;
            counterpart[i] = j;
            used[j] = true;
        }
    }

    public static bool OrderDiffers(IReadOnlyList<AlternativePair> pairs)
    {
        var positions = pairs.Where(pair => pair is { Reference: not null, Other: not null }).Select(pair => pair.Other!.Value).ToList();
        return !positions.SequenceEqual(positions.Order());
    }

    private static QuestionTrigrams Trigrams(string? html)
        => QuestionTrigrams.Of([string.Concat(QuestionTextNormalizer.Tokens(html))]);
}
