namespace Clarity.Core.Events.Payloads;

public class PomodoroInterruptedPayload : IEventPayload
{
    public string TaskId { get; set; } = string.Empty;
    public int SessionNumber { get; set; }
    public TimeSpan CompletedDuration { get; set; }
    public string Reason { get; set; } = string.Empty;
}
