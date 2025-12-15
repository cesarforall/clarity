namespace Clarity.Core.Events.Payloads;

public class TimerResumedPayload : IEventPayload
{
    public string TaskId { get; set; } = string.Empty;
    public DateTime ResumedAt { get; set; }
}
