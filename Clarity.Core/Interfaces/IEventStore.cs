using Clarity.Core.Events;
using Clarity.Core.Models;

namespace Clarity.Core.Interfaces;

public interface IEventStore
{
    /// <summary>
    /// Saves a domain event to the event store
    /// </summary>
    Task<TimeTrackingEvent> SaveEventAsync(BaseEvent @event);

    /// <summary>
    /// Gets events within a time range (inclusive)
    /// </summary>
    Task<IEnumerable<TimeTrackingEvent>> GetEventsAsync(DateTime? from = null, DateTime? to = null);

    /// <summary>
    /// Gets all events that haven't been synced to cloud
    /// </summary>
    Task<IEnumerable<TimeTrackingEvent>> GetUnsyncedEventsAsync();

    /// <summary>
    /// Marks events as synced
    /// </summary>
    Task MarkAsSyncedAsync(IEnumerable<string> eventIds);

    /// <summary>
    /// Gets events by type
    /// </summary>
    Task<IEnumerable<TimeTrackingEvent>> GetEventsByTypeAsync(string eventType);
}
