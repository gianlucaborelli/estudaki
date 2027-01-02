using Estudaki.Infrastructure.Crosscutting.Errors;
using Xunit;

namespace Estudaki.Infrastructure.Crosscutting.Tests;

/// <summary>The codes are a contract with the clients: specs/003-contrato-de-erros/contracts/http-errors.md.</summary>
public class ErrorCodesTests
{
    /// <summary>405, 413 and 415 keep the status of the framework (see ApiErrorPipelineTests).</summary>
    private static readonly string[] StatusOfTheFramework =
        ["request.method_not_allowed", "request.too_large", "request.unsupported_media_type"];

    private static readonly HashSet<string> Listed = [.. typeof(ErrorCodesTests).GetMethod(nameof(Code_keeps_its_status_and_title))!
        .GetCustomAttributes(typeof(InlineDataAttribute), false).Cast<InlineDataAttribute>()
        .Select(data => (string)data.GetData(null!).Single()[0])];

    [Theory]
    [InlineData("validation.failed", 400, "Invalid request.")]
    [InlineData("auth.invalid_credentials", 401, "Invalid credentials.")]
    [InlineData("auth.email_not_confirmed", 403, "E-mail not confirmed.")]
    [InlineData("auth.locked_out", 423, "Account temporarily locked.")]
    [InlineData("rate_limit.exceeded", 429, "Too many requests.")]
    [InlineData("public_notice.not_found", 404, "Public notice not found.")]
    [InlineData("exam.not_found", 404, "Exam not found for the question.")]
    [InlineData("question.not_found", 404, "Question not found.")]
    [InlineData("question_review.not_found", 404, "Review not found.")]
    [InlineData("question_review.item_not_found", 404, "Review item not found.")]
    [InlineData("question_review.already_in_progress", 409, "The question already has a review in progress.")]
    [InlineData("question_review.not_awaiting_decision", 409, "The review is not awaiting a decision.")]
    [InlineData("question_review.item_already_decided", 409, "The item was already decided.")]
    [InlineData("question_review.item_outdated", 409, "The question changed after the review.")]
    [InlineData("question_review.changes_mismatch", 400, "The changes sent are not the changes of the item.")]
    [InlineData("question_review.invalid_classification", 422, "The resulting classification has a blank or too long name.")]
    [InlineData("question_review.record_unavailable", 502, "The review record could not be read.")]
    [InlineData("question_unification.question_missing", 409, "Some question no longer exists.")]
    [InlineData("question_unification.not_in_public_notice", 409, "Some question does not belong to the public notice.")]
    [InlineData("question_unification.same_exam", 409, "The group has different questions of the same exam.")]
    [InlineData("question_unification.content_changed", 409, "The text of some question changed after it was checked.")]
    [InlineData("question_unification.published_not_confirmed", 409, "The removal of published questions was not confirmed.")]
    [InlineData("question_unification.outdated", 409, "The kept question changed during the operation.")]
    [InlineData("question_unification.incomplete", 500, "Some copies were not removed.")]
    [InlineData("ai_prompt.not_found", 404, "Prompt not found.")]
    [InlineData("ai_prompt.version_not_found", 404, "The version is not in the history of the prompt.")]
    [InlineData("ai_prompt.read_only", 409, "The prompt is not used by the system and cannot be changed.")]
    [InlineData("ai_prompt.already_current", 409, "The version is already in use.")]
    [InlineData("ai_prompt.conflict", 409, "The prompt changed since it was loaded.")]
    [InlineData("ai_prompt_complement.title_taken", 409, "The category already has a complement with this title.")]
    [InlineData("ai_prompt_complement.already_used", 409, "The complement was already used and cannot be deleted.")]
    [InlineData("ai_prompt_complement.order_conflict", 409, "The complements of the category changed since they were loaded.")]
    [InlineData("ai_usage.invalid_period", 400, "The period is missing, inverted or longer than 366 days.")]
    [InlineData("auth.required", 401, "Authentication required.")]
    [InlineData("auth.forbidden", 403, "Access denied.")]
    [InlineData("route.not_found", 404, "Route not found.")]
    [InlineData("request.invalid", 400, "Malformed request.")]
    [InlineData("server.error", 500, "Internal server error.")]
    [InlineData("question_support.not_found", 404, "Question support not found.")]
    [InlineData("public_notice.not_published", 409, "The public notice has not been published.")]
    [InlineData("index_now.already_confirmed", 409, "IndexNow has already confirmed the question.")]
    [InlineData("index_now.queue_unavailable", 503, "The IndexNow queue is unavailable.")]
    [InlineData("storage.upload_failed", 502, "The file could not be stored.")]
    [InlineData("analytics.invalid_period", 400, "The analytics period is invalid.")]
    [InlineData("area.not_found", 404, "Area not found.")]
    [InlineData("question.not_in_exam", 409, "The question is not associated with the exam.")]
    [InlineData("public_notice.unification_failed", 500, "The public notices could not be unified.")]
    [InlineData("auth.registration_failed", 400, "The user could not be registered.")]
    public void Code_keeps_its_status_and_title(string code, int status, string title)
    {
        var definition = ApiErrorCatalogs.Registry.Get(code);

        Assert.Equal(status, definition.Kind.ToStatusCode());
        Assert.Equal(title, definition.Title);
    }

    [Fact]
    public void Every_code_is_in_the_contract()
        => Assert.Equal(Listed.Concat(StatusOfTheFramework).Order(),
            ApiErrorCatalogs.Registry.Definitions.Select(definition => definition.Code).Order());
}
