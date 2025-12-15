using Clarity.Core.Data;
using Clarity.Core.Events;
using Clarity.Core.Interfaces;
using Clarity.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Clarity.Core.Services;

public class EventStore : IEventStore
{
    private readonly IRepository<TimeTrackingEvent> _repository;
    private readonly ClarityDbContext _context;
    private readonly EventSerializer _serializer;

    public EventStore(
        IRepository<TimeTrackingEvent> repository,
        ClarityDbContext context,
        EventSerializer serializer)
    {
        _repository = repository;
        _context = context;
        _serializer = serializer;
    }

    public async Task<TimeTrackingEvent> SaveEventAsync(BaseEvent @event)
    {
        var payload = @event.GetPayload();
        var serializedPayload = _serializer.Serialize(payload);

        var persistenceEvent = new TimeTrackingEvent
        {
            EventId = @event.EventId,
            Timestamp = @event.Timestamp,
            EventType = @event.EventType,
            DeviceId = @event.DeviceId,
            Payload = serializedPayload,
            SyncedAt = null
        };

        return await _repository.AddAsync(persistenceEvent);
    }

    public async Task<IEnumerable<TimeTrackingEvent>> GetEventsAsync(DateTime? from = null, DateTime? to = null)
    {
        var query = _context.TimeTrackingEvents.AsQueryable();

        if (from.HasValue)
            query = query.Where(e => e.Timestamp >= from.Value);

        if (to.HasValue)
            query = query.Where(e => e.Timestamp <= to.Value);

        return await query
            .OrderBy(e => e.Timestamp)
            .ThenBy(e => e.EventId)
            .ToListAsync();
    }

    public async Task<IEnumerable<TimeTrackingEvent>> GetUnsyncedEventsAsync()
    {
        return await _context.TimeTrackingEvents
            .Where(e => e.SyncedAt == null)
            .OrderBy(e => e.Timestamp)
            .ThenBy(e => e.EventId)
            .ToListAsync();
    }

    public async Task MarkAsSyncedAsync(IEnumerable<string> eventIds)
    {
        var events = await _context.TimeTrackingEvents
            .Where(e => eventIds.Contains(e.EventId))
            .ToListAsync();

        var syncTime = DateTime.UtcNow;
        foreach (var @event in events)
        {
            @event.SyncedAt = syncTime;
        }

        await _context.SaveChangesAsync();
    }

    public async Task<IEnumerable<TimeTrackingEvent>> GetEventsByTypeAsync(string eventType)
    {
        return await _context.TimeTrackingEvents
            .Where(e => e.EventType == eventType)
            .OrderBy(e => e.Timestamp)
            .ThenBy(e => e.EventId)
            .ToListAsync();
    }
}
