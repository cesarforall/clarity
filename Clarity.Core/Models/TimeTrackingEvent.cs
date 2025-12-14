namespace Clarity.Core.Models;

public class TimeTrackingEvent
{
    public string EventId { get; set; } = Guid.NewGuid().ToString();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string EventType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public string DeviceId { get; set; } = string.Empty;
    public DateTime? SyncedAt { get; set; }
}
