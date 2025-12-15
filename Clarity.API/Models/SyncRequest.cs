namespace Clarity.API.Models;

public class SyncRequest
{
    public List<EventDto> Events { get; set; } = new();
}

public class EventDto
{
    public string EventId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = string.Empty;
    public string DeviceId { get; set; } = string.Empty;
}
