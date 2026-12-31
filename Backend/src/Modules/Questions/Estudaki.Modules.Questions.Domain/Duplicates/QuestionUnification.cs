using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.ValueObjects;

namespace Estudaki.Modules.Questions.Domain.Duplicates;

/// <summary>Rules to turn copies of a question into a single one linked to every exam (#48).</summary>
public static class QuestionUnification
{
    /// <summary>
    /// Different questions of the same exam can never be copies. The same number in the same exam is
    /// the exception: it is a copy left by an interrupted unification.
    /// </summary>
    public static bool HaveExamConflict(Question left, Question right)
        => left.Exams.Any(a => right.Exams.Any(b => a.ExamId == b.ExamId && !IsSameLink(a, b)));

    /// <summary>The exam the current version was extracted from, or null when it was never recorded.</summary>
    public static string? SourceExamId(Question question)
        => question.Exams.FirstOrDefault(exam => !string.IsNullOrEmpty(exam.SourceExamId))?.ExamId;

    /// <summary>
    /// The exams of the kept question after receiving the ones of the removed questions. Only the
    /// link the kept version came from has a source, the reference for the order of the alternatives.
    /// </summary>
    public static List<QuestionExam> MergeExams(Question kept, IEnumerable<Question> removed)
    {
        // Some questions have the same link stored more than once.
        var links = kept.Exams
            .OrderByDescending(exam => !string.IsNullOrEmpty(exam.SourceExamId))
            .DistinctBy(exam => (exam.ExamId, exam.QuestionNumber))
            .ToList();
        var onlyExam = links.Count == 1;
        var exams = links
            .Select(exam => WithSource(exam, onlyExam && string.IsNullOrEmpty(exam.SourceExamId) ? exam.ExamId : exam.SourceExamId ?? string.Empty))
            .ToList();
        foreach (var exam in removed.SelectMany(question => question.Exams))
            if (!exams.Any(existing => IsSameLink(existing, exam)))
                exams.Add(WithSource(exam, string.Empty));

        return exams;
    }

    private static bool IsSameLink(QuestionExam left, QuestionExam right)
        => left.ExamId == right.ExamId && left.QuestionNumber == right.QuestionNumber && left.QuestionNumber > 0;

    private static QuestionExam WithSource(QuestionExam exam, string sourceExamId) => new()
    {
        ExamId = exam.ExamId,
        PublicNoticeId = exam.PublicNoticeId,
        SourceExamId = sourceExamId,
        QuestionNumber = exam.QuestionNumber,
        Year = exam.Year,
        ExamCategory = exam.ExamCategory,
        ExaminerOrganization = exam.ExaminerOrganization,
        ContractingOrganization = exam.ContractingOrganization,
        Position = exam.Position,
        Phase = exam.Phase,
        Area = exam.Area,
        EducationLevel = exam.EducationLevel,
        ExamBookletUrl = exam.ExamBookletUrl,
        AnswerKeyUrl = exam.AnswerKeyUrl
    };
}
