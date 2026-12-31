namespace Estudaki.Modules.Questions.Domain.Duplicates;

/// <summary>Sorted multiset of the character trigrams of a set of fields. Trigrams never cross fields.</summary>
public sealed class QuestionTrigrams
{
    private readonly long[] _values;

    private QuestionTrigrams(long[] values) => _values = values;

    public int Count => _values.Length;

    internal ReadOnlySpan<long> Values => _values;

    public static QuestionTrigrams Of(IEnumerable<string> fields)
    {
        var values = new List<long>();
        foreach (var field in fields)
        {
            // Shorter fields ("15", "II") count as a single unit.
            if (field.Length is 1 or 2)
                values.Add(((long)field[0] << 32) | ((long)(field.Length == 2 ? field[1] : 0) << 16));
            for (var i = 0; i + 2 < field.Length; i++)
                values.Add(((long)field[i] << 32) | ((long)field[i + 1] << 16) | field[i + 2]);
        }

        var sorted = values.ToArray();
        Array.Sort(sorted);
        return new QuestionTrigrams(sorted);
    }
}

/// <summary>Dice coefficient over trigrams, as a whole percentage rounded down (research R3).</summary>
public static class QuestionSimilarity
{
    public static int Percent(QuestionTrigrams left, QuestionTrigrams right) => PercentIfAtLeast(left, right, 0) ?? 0;

    /// <summary>
    /// The similarity, or null when it is below the minimum. It stops at the first moment the minimum
    /// becomes impossible, which is what makes comparing every pair of a large notice affordable.
    /// </summary>
    public static int? PercentIfAtLeast(QuestionTrigrams left, QuestionTrigrams right, int minimumPercent)
    {
        var total = left.Count + right.Count;
        // Trigrams without a counterpart that still allow the minimum similarity.
        var allowed = (int)((100L - minimumPercent) * total / 100);
        if (total == 0 || Math.Abs(left.Count - right.Count) > allowed)
            return null;

        ReadOnlySpan<long> a = left.Values, b = right.Values;
        int i = 0, j = 0, unmatched = 0;
        while (i < a.Length && j < b.Length)
        {
            if (a[i] == b[j])
            {
                i++;
                j++;
                continue;
            }

            if (++unmatched > allowed)
                return null;
            if (a[i] < b[j])
                i++;
            else
                j++;
        }

        unmatched += a.Length - i + (b.Length - j);
        return unmatched > allowed ? null : (int)(100L * (total - unmatched) / total);
    }
}
