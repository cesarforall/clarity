namespace Clarity.Core.Events.Payloads;

public class TimerPausedPayload : IEventPayload
{
    public string TaskId { get; set; } = string.Empty;
    public DateTime PausedAt { get; set; }
}
