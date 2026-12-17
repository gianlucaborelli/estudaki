using Estudaki.Commons.Core.Models;

namespace Estudaki.Modules.Questions.Domain.Events;

public class QuestionPublicationRequested : Event
{
    public string PublicNoticeId { get; set; } = string.Empty;
    public string QuestionId { get; set; } = string.Empty;
}
