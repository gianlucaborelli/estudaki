using Estudaki.Commons.Core.CQRS;

namespace Estudaki.Modules.Questions.Application.Commands.Reviews.ExpirePendingQuestionReviews;

/// <summary>Fails the reviews pending for longer than <c>Questions:Reviews:PendingTimeoutMinutes</c> (FR-011a). Returns how many expired.</summary>
public sealed record ExpirePendingQuestionReviewsCommand : ICommand<int>;
