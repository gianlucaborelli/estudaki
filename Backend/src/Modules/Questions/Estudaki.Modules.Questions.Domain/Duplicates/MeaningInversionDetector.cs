using Estudaki.Modules.Questions.Domain.Entities;

namespace Estudaki.Modules.Questions.Domain.Duplicates;

/// <summary>
/// Finds words that invert the meaning of a question and are not the same in every version
/// ("assinale a correta" and "assinale a incorreta"), field by field (research R5).
/// </summary>
public static class MeaningInversionDetector
{
    /// <summary>Normalized word and the way it is shown.</summary>
    private static readonly Dictionary<string, string> Words = new[]
        {
            "correta", "correto", "corretas", "corretos", "incorreta", "incorreto", "incorretas", "incorretos",
            "certa", "certo", "certas", "certos", "errada", "errado", "erradas", "errados",
            "verdadeira", "verdadeiro", "verdadeiras", "verdadeiros", "falsa", "falso", "falsas", "falsos",
            "exceto", "não"
        }
        .ToDictionary(word => string.Concat(QuestionTextNormalizer.Tokens(word)));

    /// <summary>The words that differ from the first question to any of the others; empty when there is no alert.</summary>
    public static IReadOnlyList<string> Detect(IReadOnlyList<Question> questions)
    {
        var differing = new HashSet<string>();
        var reference = questions[0];
        foreach (var other in questions.Skip(1))
        {
            Compare(reference.Statement, other.Statement);
            var (left, right) = (Texts(reference), Texts(other));
            foreach (var pair in AlternativeMatcher.Match(left, right))
                Compare(pair.Reference is { } i ? left[i] : null, pair.Other is { } j ? right[j] : null);
        }

        return Words.Where(word => differing.Contains(word.Key)).Select(word => word.Value).ToList();

        void Compare(string? before, string? after)
        {
            var (left, right) = (Count(before), Count(after));
            differing.UnionWith(Words.Keys.Where(word => left.GetValueOrDefault(word) != right.GetValueOrDefault(word)));
        }
    }

    private static List<string?> Texts(Question question)
        => (question.Choices ?? []).Select(choice => choice.Explanation).ToList();

    private static Dictionary<string, int> Count(string? html)
        => QuestionTextNormalizer.Tokens(html).Where(Words.ContainsKey).CountBy(word => word).ToDictionary();
}
