using Estudaki.Commons.Core.Errors;

namespace Estudaki.Modules.Questions.Application.Errors;

/// <summary>Errors of questions, public notices, reviews and unification.</summary>
public static class QuestionErrors
{
    public static readonly ErrorDefinition QuestionNotFound =
        new("question.not_found", ErrorKind.NotFound, "Question not found.");

    public static readonly ErrorDefinition ExamNotFound =
        new("exam.not_found", ErrorKind.NotFound, "Exam not found for the question.");

    public static readonly ErrorDefinition PublicNoticeNotFound =
        new("public_notice.not_found", ErrorKind.NotFound, "Public notice not found.");

    public static readonly ErrorDefinition QuestionSupportNotFound =
        new("question_support.not_found", ErrorKind.NotFound, "Question support not found.");

    public static readonly ErrorDefinition AreaNotFound =
        new("area.not_found", ErrorKind.NotFound, "Area not found.");

    public static readonly ErrorDefinition QuestionNotInExam =
        new("question.not_in_exam", ErrorKind.Conflict, "The question is not associated with the exam.");

    public static readonly ErrorDefinition PublicNoticeNotPublished =
        new("public_notice.not_published", ErrorKind.Conflict, "The public notice has not been published.");

    public static readonly ErrorDefinition PublicNoticeUnificationFailed =
        new("public_notice.unification_failed", ErrorKind.Internal, "The public notices could not be unified.");

    public static readonly ErrorDefinition IndexNowAlreadyConfirmed =
        new("index_now.already_confirmed", ErrorKind.Conflict, "IndexNow has already confirmed the question.");

    public static readonly ErrorDefinition IndexNowQueueUnavailable =
        new("index_now.queue_unavailable", ErrorKind.Unavailable, "The IndexNow queue is unavailable.");

    public static readonly ErrorDefinition StorageUploadFailed =
        new("storage.upload_failed", ErrorKind.DependencyFailed, "The file could not be stored.");

    public static readonly ErrorDefinition ReviewNotFound =
        new("question_review.not_found", ErrorKind.NotFound, "Review not found.");

    public static readonly ErrorDefinition ReviewItemNotFound =
        new("question_review.item_not_found", ErrorKind.NotFound, "Review item not found.");

    public static readonly ErrorDefinition ReviewAlreadyInProgress =
        new("question_review.already_in_progress", ErrorKind.Conflict, "The question already has a review in progress.");

    public static readonly ErrorDefinition ReviewNotAwaitingDecision =
        new("question_review.not_awaiting_decision", ErrorKind.Conflict, "The review is not awaiting a decision.");

    public static readonly ErrorDefinition ReviewItemAlreadyDecided =
        new("question_review.item_already_decided", ErrorKind.Conflict, "The item was already decided.");

    public static readonly ErrorDefinition ReviewItemOutdated =
        new("question_review.item_outdated", ErrorKind.Conflict, "The question changed after the review.");

    public static readonly ErrorDefinition ReviewChangesMismatch =
        new("question_review.changes_mismatch", ErrorKind.Invalid, "The changes sent are not the changes of the item.");

    public static readonly ErrorDefinition ReviewInvalidClassification =
        new("question_review.invalid_classification", ErrorKind.Unprocessable, "The resulting classification has a blank or too long name.");

    public static readonly ErrorDefinition ReviewRecordUnavailable =
        new("question_review.record_unavailable", ErrorKind.DependencyFailed, "The review record could not be read.");

    public static readonly ErrorDefinition UnificationQuestionMissing =
        new("question_unification.question_missing", ErrorKind.Conflict, "Some question no longer exists.");

    public static readonly ErrorDefinition UnificationNotInPublicNotice =
        new("question_unification.not_in_public_notice", ErrorKind.Conflict, "Some question does not belong to the public notice.");

    public static readonly ErrorDefinition UnificationSameExam =
        new("question_unification.same_exam", ErrorKind.Conflict, "The group has different questions of the same exam.");

    public static readonly ErrorDefinition UnificationContentChanged =
        new("question_unification.content_changed", ErrorKind.Conflict, "The text of some question changed after it was checked.");

    public static readonly ErrorDefinition UnificationPublishedNotConfirmed =
        new("question_unification.published_not_confirmed", ErrorKind.Conflict, "The removal of published questions was not confirmed.");

    public static readonly ErrorDefinition UnificationOutdated =
        new("question_unification.outdated", ErrorKind.Conflict, "The kept question changed during the operation.");

    public static readonly ErrorDefinition UnificationIncomplete =
        new("question_unification.incomplete", ErrorKind.Internal, "Some copies were not removed.");
}
