namespace Estudaki.Commons.Core.Models;

public abstract class Event: Message
{
    public DateTime Timestamp { get; private set; }

    public Event()
    {
        Timestamp = DateTime.UtcNow;
    }
}
