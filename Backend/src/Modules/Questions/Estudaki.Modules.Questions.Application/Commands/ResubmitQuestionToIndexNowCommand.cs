using Estudaki.Commons.Core.CQRS;

namespace Estudaki.Modules.Questions.Application.Commands;

public record ResubmitQuestionToIndexNowCommand(string QuestionId) : ICommand<ResubmitQuestionToIndexNowResult>;

public enum ResubmitQuestionToIndexNowResult
{
    Queued,
    NotFound,
    NoticeNotPublished,
    AlreadySubmitted,
    QueueUnavailable
}
