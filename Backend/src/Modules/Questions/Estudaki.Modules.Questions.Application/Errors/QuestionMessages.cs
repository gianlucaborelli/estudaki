using Estudaki.Commons.Core.Errors;

namespace Estudaki.Modules.Questions.Application.Errors;

/// <summary>Validation messages; the texts are in <c>Errors.resx</c>, under <c>Validation.*</c>.</summary>
public static class QuestionMessages
{
    public static readonly LocalizedText QuestionRequired = Text(nameof(QuestionRequired));
    public static readonly LocalizedText QuestionNumberInvalid = Text(nameof(QuestionNumberInvalid));
    public static readonly LocalizedText StatementRequired = Text(nameof(StatementRequired));
    public static readonly LocalizedText ChoiceRequired = Text(nameof(ChoiceRequired));
    public static readonly LocalizedText SupportRequired = Text(nameof(SupportRequired));
    public static readonly LocalizedText SupportContentRequired = Text(nameof(SupportContentRequired));
    public static readonly LocalizedText PublicNoticeRequired = Text(nameof(PublicNoticeRequired));
    public static readonly LocalizedText PublicNoticeInvalid = Text(nameof(PublicNoticeInvalid));
    public static readonly LocalizedText ExamRequired = Text(nameof(ExamRequired));
    public static readonly LocalizedText ExtractionRequired = Text(nameof(ExtractionRequired));
    public static readonly LocalizedText ExamFileRequired = Text(nameof(ExamFileRequired));
    public static readonly LocalizedText ExamFileInvalid = Text(nameof(ExamFileInvalid));
    public static readonly LocalizedText AnswerKeyFileRequired = Text(nameof(AnswerKeyFileRequired));
    public static readonly LocalizedText AnswerKeyFileInvalid = Text(nameof(AnswerKeyFileInvalid));
    public static readonly LocalizedText ImageRequired = Text(nameof(ImageRequired));
    public static readonly LocalizedText ImageTooLarge = Text(nameof(ImageTooLarge));
    public static readonly LocalizedText ImageTypeInvalid = Text(nameof(ImageTypeInvalid));
    public static readonly LocalizedText AreaRequired = Text(nameof(AreaRequired));
    public static readonly LocalizedText AreaNameRequired = Text(nameof(AreaNameRequired));
    public static readonly LocalizedText AreaNameTooLong = Text(nameof(AreaNameTooLong));
    public static readonly LocalizedText AreaTypeInvalid = Text(nameof(AreaTypeInvalid));
    public static readonly LocalizedText RequesterInvalid = Text(nameof(RequesterInvalid));
    public static readonly LocalizedText ReviewRequired = Text(nameof(ReviewRequired));
    public static readonly LocalizedText ReviewItemInvalid = Text(nameof(ReviewItemInvalid));
    public static readonly LocalizedText ReviewChangesRequired = Text(nameof(ReviewChangesRequired));
    public static readonly LocalizedText ReviewChangeInvalid = Text(nameof(ReviewChangeInvalid));
    public static readonly LocalizedText ReviewDecisionInvalid = Text(nameof(ReviewDecisionInvalid));
    public static readonly LocalizedText ReviewNoteNotAllowed = Text(nameof(ReviewNoteNotAllowed));
    public static readonly LocalizedText ReviewNoteInvalid = Text(nameof(ReviewNoteInvalid));
    public static readonly LocalizedText GroupSizeInvalid = Text(nameof(GroupSizeInvalid));
    public static readonly LocalizedText ContentHashRequired = Text(nameof(ContentHashRequired));
    public static readonly LocalizedText KeptQuestionInvalid = Text(nameof(KeptQuestionInvalid));
    public static readonly LocalizedText ReferenceQuestionInvalid = Text(nameof(ReferenceQuestionInvalid));
    public static readonly LocalizedText SimilarityInvalid = Text(nameof(SimilarityInvalid));
    public static readonly LocalizedText NameRequired = Text(nameof(NameRequired));
    public static readonly LocalizedText EmailRequired = Text(nameof(EmailRequired));
    public static readonly LocalizedText EmailInvalid = Text(nameof(EmailInvalid));
    public static readonly LocalizedText IssueTypeRequired = Text(nameof(IssueTypeRequired));
    public static readonly LocalizedText IssueDescriptionTooLong = Text(nameof(IssueDescriptionTooLong));
    public static readonly LocalizedText PageInvalid = Text(nameof(PageInvalid));

    private static LocalizedText Text(string name) => new($"Validation.{name}", QuestionErrorTexts.Resources);
}
