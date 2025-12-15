namespace Clarity.Core.Events.Payloads;

public class TimerStartedPayload : IEventPayload
{
    public string TaskId { get; set; } = string.Empty;
    public string ProjectId { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
}
