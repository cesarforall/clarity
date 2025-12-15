namespace Clarity.Core.Events.Payloads;

public class PomodoroCompletedPayload : IEventPayload
{
    public string TaskId { get; set; } = string.Empty;
    public int SessionNumber { get; set; }
    public TimeSpan Duration { get; set; }
}
