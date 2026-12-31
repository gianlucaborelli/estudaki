using Estudaki.Modules.Questions.Domain.Entities;

namespace Estudaki.Modules.Questions.Domain.Duplicates;

/// <summary>Probable copies of the same question. <see cref="Similarity"/> is the lowest of the pairs, in percent.</summary>
public sealed record DuplicateQuestionGroup(int Similarity, IReadOnlyList<Question> Questions);

/// <summary>
/// Groups the probable copies among the exams of a public notice (research R4). Every pair of a group
/// reaches the minimum similarity, and the result does not depend on the order of the questions.
/// </summary>
public static class DuplicateQuestionGrouper
{
    private sealed record Candidate(Question Question, QuestionTrigrams Trigrams);

    public static IReadOnlyList<DuplicateQuestionGroup> Group(IEnumerable<Question> questions, string publicNoticeId, int minimumPercent)
    {
        var candidates = Candidates(questions.OrderBy(question => question.Id, StringComparer.Ordinal).ToList(), publicNoticeId);
        var pairs = SimilarPairs(candidates, minimumPercent);

        // Greedy complete linkage: the most similar pairs first, joining two groups only when every
        // cross pair is also similar enough.
        var groups = Enumerable.Range(0, candidates.Count).Select(index => new List<int> { index }).ToArray();
        foreach (var (left, right) in pairs.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key).Select(pair => pair.Key))
        {
            var (into, from) = (groups[left], groups[right]);
            if (ReferenceEquals(into, from) || !into.All(a => from.All(b => pairs.ContainsKey(Key(a, b)))))
                continue;
            into.AddRange(from);
            foreach (var index in from)
                groups[index] = into;
        }

        return groups
            .Distinct()
            .Where(group => group.Count > 1)
            .Select(group => new DuplicateQuestionGroup(
                group.SelectMany(a => group.Where(b => a < b).Select(b => pairs[(a, b)])).Min(),
                group.Order().Select(index => candidates[index].Question).ToList()))
            .OrderByDescending(group => group.Similarity)
            .ThenBy(group => group.Questions[0].Id, StringComparer.Ordinal)
            .ToList();
    }

    private static List<Candidate> Candidates(List<Question> questions, string publicNoticeId)
    {
        var fields = questions
            .Select(question => (
                Question: question,
                ExamId: OriginExam(question, publicNoticeId),
                Tokens: new[] { question.Statement }
                    .Concat((question.Choices ?? []).Select(choice => choice.Explanation))
                    .Select(QuestionTextNormalizer.Tokens)
                    .ToList()))
            .ToList();
        var footers = new BookletFooterDetector(fields.SelectMany(field => field.Tokens
            .Select(tokens => new BookletText(field.ExamId, field.Question.Id, tokens))));

        return fields
            .Select(field => new Candidate(field.Question, QuestionTrigrams.Of(field.Tokens
                .Select(tokens => string.Concat(footers.RemoveFooters(field.ExamId, tokens))))))
            .Where(candidate => candidate.Trigrams.Count > 0)
            .ToList();
    }

    /// <summary>The exam whose booklet the text came from, or the first one of the notice when unknown.</summary>
    private static string OriginExam(Question question, string publicNoticeId)
        => QuestionUnification.SourceExamId(question)
           ?? question.Exams.FirstOrDefault(exam => exam.PublicNoticeId == publicNoticeId)?.ExamId
           ?? string.Empty;

    private static Dictionary<(int, int), int> SimilarPairs(List<Candidate> candidates, int minimumPercent)
    {
        var pairs = new Dictionary<(int, int), int>();
        for (var i = 0; i < candidates.Count; i++)
            for (var j = i + 1; j < candidates.Count; j++)
            {
                var (left, right) = (candidates[i], candidates[j]);
                if (left.Question.Type == right.Question.Type
                    && QuestionSimilarity.PercentIfAtLeast(left.Trigrams, right.Trigrams, minimumPercent) is { } similarity
                    && !QuestionUnification.HaveExamConflict(left.Question, right.Question))
                    pairs[(i, j)] = similarity;
            }

        return pairs;
    }

    private static (int, int) Key(int a, int b) => a < b ? (a, b) : (b, a);
}
