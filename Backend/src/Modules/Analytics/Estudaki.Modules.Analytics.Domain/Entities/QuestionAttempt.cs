namespace Estudaki.Modules.Analytics.Domain.Entities;

public class QuestionAttempt
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public string QuestionId { get; set; } = string.Empty;
    public string OptionSelected { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public VisitorSession Session { get; set; } = null!;
}
