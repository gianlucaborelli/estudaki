namespace Estudaki.Modules.Questions.Application.Reviews;

/// <summary>Settings of the question reviews (section <c>Questions:Reviews</c>).</summary>
public sealed class QuestionReviewOptions
{
    public const string SectionName = "Questions:Reviews";

    /// <summary>Minutes a review may stay pending before it fails with "timeout". Default: 30.</summary>
    public int PendingTimeoutMinutes { get; set; } = 30;
}
