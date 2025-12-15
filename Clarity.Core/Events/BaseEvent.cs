namespace Clarity.Core.Events;

/// <summary>
/// Base class for all domain events
/// </summary>
public abstract class BaseEvent
{
    public string EventId { get; set; } = Guid.NewGuid().ToString();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string EventType { get; set; } = string.Empty;
    public string DeviceId { get; set; } = string.Empty;

    /// <summary>
    /// Gets the strongly-typed payload for this event
    /// </summary>
    public abstract IEventPayload GetPayload();
}
