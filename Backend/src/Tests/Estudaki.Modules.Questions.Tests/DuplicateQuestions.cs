using Estudaki.Modules.Questions.Domain.Duplicates;
using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.ValueObjects;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>Questions of one public notice for the duplicate-question tests (#48).</summary>
internal static class DuplicateQuestions
{
    public const string NoticeId = "6650000000000000000000aa";
    public const string Statement = "<p>De acordo com a Constituição Federal, assinale a alternativa correta sobre os direitos sociais.</p>";
    public static readonly string[] Alternatives =
        ["São direitos sociais a educação e a saúde.", "O lazer não é um direito social.", "A moradia depende de lei estadual."];

    /// <summary>A valid 24-character id ending with <paramref name="suffix"/> (hexadecimal).</summary>
    public static string Id(string suffix) => suffix.PadLeft(24, '0');

    public static Question Question(string id, string examId, int number, string? statement = Statement,
        string[]? alternatives = null, string type = QuestionType.MultipleChoice, bool isPublished = false)
        => new()
        {
            Id = Id(id),
            Type = type,
            Statement = statement,
            IsPublished = isPublished,
            Choices = (alternatives ?? Alternatives)
                .Select((text, i) => new Choice { Option = ((char)('A' + i)).ToString(), Explanation = text })
                .ToList(),
            Exams = [Exam(examId, number, examId)]
        };

    public static QuestionExam Exam(string examId, int number, string? source = "", string noticeId = NoticeId)
        => new() { ExamId = examId, PublicNoticeId = noticeId, QuestionNumber = number, SourceExamId = source! };

    public static PublicNotice Notice(params string[] examIds)
        => new() { Id = NoticeId, Exams = examIds.Select(id => new Exam { Id = id, Position = id }).ToList() };

    public static IReadOnlyList<DuplicateQuestionGroup> Group(int minimum, params Question[] questions)
        => DuplicateQuestionGrouper.Group(questions, NoticeId, minimum);
}
