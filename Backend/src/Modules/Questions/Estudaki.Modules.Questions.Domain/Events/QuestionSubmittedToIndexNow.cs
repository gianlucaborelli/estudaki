using Estudaki.Commons.Core.Models;

namespace Estudaki.Modules.Questions.Domain.Events;

public class QuestionSubmittedToIndexNow : Event
{
    public string QuestionId { get; set; } = string.Empty;
}
