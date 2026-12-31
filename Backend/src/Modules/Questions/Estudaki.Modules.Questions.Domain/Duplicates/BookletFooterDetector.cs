namespace Estudaki.Modules.Questions.Domain.Duplicates;

/// <summary>A field of a question, attributed to the exam it was extracted from.</summary>
public sealed record BookletText(string ExamId, string QuestionId, IReadOnlyList<string> Tokens);

/// <summary>
/// Finds booklet footers mixed into the questions without knowing any format: a sequence of tokens
/// repeated in several questions of one exam and absent from every other exam (research R2). A false
/// positive has little effect, because a text absent from the other exams is not what makes two
/// questions equal.
/// </summary>
public sealed class BookletFooterDetector
{
    private const int MinimumQuestions = 3;

    private readonly record struct Occurrence(BookletText Text, int Position);

    /// <summary>Per exam, the occurrences of each pair of tokens that may belong to a footer.</summary>
    private readonly Dictionary<string, Dictionary<(string, string), List<Occurrence>>> _seeds = [];

    public BookletFooterDetector(IEnumerable<BookletText> texts)
    {
        var owners = new Dictionary<(string, string), string?>();
        var byExam = new Dictionary<string, Dictionary<(string, string), List<Occurrence>>>();
        foreach (var text in texts)
        {
            if (!byExam.TryGetValue(text.ExamId, out var pairs))
                byExam[text.ExamId] = pairs = [];
            for (var i = 0; i + 1 < text.Tokens.Count; i++)
            {
                var pair = (text.Tokens[i], text.Tokens[i + 1]);
                // Null: seen in more than one exam.
                owners[pair] = !owners.TryGetValue(pair, out var owner) || owner == text.ExamId ? text.ExamId : null;
                if (!pairs.TryGetValue(pair, out var occurrences))
                    pairs[pair] = occurrences = [];
                occurrences.Add(new Occurrence(text, i));
            }
        }

        foreach (var (examId, pairs) in byExam)
            _seeds[examId] = pairs
                .Where(pair => owners[pair.Key] is not null && HasEnoughQuestions(pair.Value))
                .ToDictionary(pair => pair.Key, pair => pair.Value);
    }

    public IReadOnlyList<string> RemoveFooters(string examId, IReadOnlyList<string> tokens)
    {
        if (!_seeds.TryGetValue(examId, out var seeds) || seeds.Count == 0)
            return tokens;

        var removed = new bool[tokens.Count];
        var found = false;
        for (var i = 0; i + 1 < tokens.Count; i++)
        {
            if (!seeds.TryGetValue((tokens[i], tokens[i + 1]), out var occurrences))
                continue;
            found = true;
            var left = Extend(tokens, i, occurrences, offset: 0, step: -1);
            var right = Extend(tokens, i, occurrences, offset: 1, step: 1);
            for (var k = i - left; k <= i + 1 + right; k++)
                removed[k] = true;
        }

        return found ? tokens.Where((_, index) => !removed[index]).ToList() : tokens;
    }

    /// <summary>How many tokens beyond the seed still repeat in enough questions of the exam.</summary>
    private static int Extend(IReadOnlyList<string> tokens, int position, List<Occurrence> occurrences, int offset, int step)
    {
        var matching = occurrences;
        for (var length = 1; ; length++)
        {
            var distance = offset + step * length;
            var index = position + distance;
            if (index < 0 || index >= tokens.Count)
                return length - 1;
            matching = matching.Where(occurrence =>
            {
                var other = occurrence.Position + distance;
                return other >= 0 && other < occurrence.Text.Tokens.Count && Same(tokens[index], occurrence.Text.Tokens[other]);
            }).ToList();
            if (!HasEnoughQuestions(matching))
                return length - 1;
        }
    }

    /// <summary>Page numbers change from question to question, so any two numbers count as equal.</summary>
    private static bool Same(string left, string right)
        => left == right || (left.All(char.IsAsciiDigit) && right.All(char.IsAsciiDigit));

    private static bool HasEnoughQuestions(List<Occurrence> occurrences)
        => occurrences.Count >= MinimumQuestions
           && occurrences.Select(occurrence => occurrence.Text.QuestionId).Distinct().Take(MinimumQuestions).Count() == MinimumQuestions;
}
