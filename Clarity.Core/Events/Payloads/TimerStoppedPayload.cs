namespace Clarity.Core.Events.Payloads;

public class TimerStoppedPayload : IEventPayload
{
    public string TaskId { get; set; } = string.Empty;
    public DateTime EndTime { get; set; }
    public TimeSpan Duration { get; set; }
    public string? Description { get; set; }
}
