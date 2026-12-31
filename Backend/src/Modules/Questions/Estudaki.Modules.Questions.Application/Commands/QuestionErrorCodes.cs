namespace Estudaki.Modules.Questions.Application.Commands;

/// <summary>Stable codes of the failures when creating or updating a question; part of the API contract.</summary>
public static class QuestionErrorCodes
{
    public const string QuestionNotFound = "question.not_found";
    public const string ExamNotFound = "exam.not_found";
    public const string PublicNoticeNotFound = "public_notice.not_found";
}
