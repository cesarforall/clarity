using Clarity.Core.Data;
using Clarity.Core.Events;
using Clarity.Core.Events.Payloads;
using Clarity.Core.Interfaces;
using Clarity.Core.Models;
using Clarity.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Clarity.Tests;

public class EventStoreTests : IDisposable
{
    private readonly ClarityDbContext _context;
    private readonly IEventStore _eventStore;
    private readonly EventSerializer _serializer;

    public EventStoreTests()
    {
        var options = new DbContextOptionsBuilder<ClarityDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ClarityDbContext(options);
        _context.Database.EnsureCreated();
        _serializer = new EventSerializer();
        var repository = new Repository<TimeTrackingEvent>(_context);
        _eventStore = new EventStore(repository, _context, _serializer);
    }

    [Fact]
    public async Task SaveEventAsync_ShouldPersistEvent()
    {
        var @event = new TimerStartedEvent
        {
            DeviceId = "device-1",
            Payload = new TimerStartedPayload
            {
                TaskId = "task-123",
                ProjectId = "project-456",
                StartTime = DateTime.UtcNow
            }
        };

        var result = await _eventStore.SaveEventAsync(@event);

        Assert.NotNull(result);
        Assert.Equal(@event.EventId, result.EventId);
        Assert.Equal(@event.EventType, result.EventType);
        Assert.Null(result.SyncedAt);
    }

    [Fact]
    public async Task GetEventsAsync_WithDateRange_ShouldReturnFilteredEvents()
    {
        var now = DateTime.UtcNow;
        var event1 = CreateEvent(now.AddHours(-2));
        var event2 = CreateEvent(now.AddHours(-1));
        var event3 = CreateEvent(now);

        await _eventStore.SaveEventAsync(event1);
        await _eventStore.SaveEventAsync(event2);
        await _eventStore.SaveEventAsync(event3);

        var results = await _eventStore.GetEventsAsync(
            from: now.AddHours(-1.5),
            to: now.AddMinutes(-30));

        var events = results.ToList();
        Assert.Single(events);
        Assert.Equal(event2.EventId, events[0].EventId);
    }

    [Fact]
    public async Task GetUnsyncedEventsAsync_ShouldReturnOnlyUnsyncedEvents()
    {
        var event1 = CreateEvent(DateTime.UtcNow);
        var event2 = CreateEvent(DateTime.UtcNow);

        await _eventStore.SaveEventAsync(event1);
        var saved2 = await _eventStore.SaveEventAsync(event2);

        saved2.SyncedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var results = await _eventStore.GetUnsyncedEventsAsync();

        var events = results.ToList();
        Assert.Single(events);
        Assert.Equal(event1.EventId, events[0].EventId);
    }

    [Fact]
    public async Task MarkAsSyncedAsync_ShouldUpdateSyncedAt()
    {
        var event1 = CreateEvent(DateTime.UtcNow);
        var event2 = CreateEvent(DateTime.UtcNow);

        await _eventStore.SaveEventAsync(event1);
        await _eventStore.SaveEventAsync(event2);

        await _eventStore.MarkAsSyncedAsync(new[] { event1.EventId, event2.EventId });

        var unsynced = await _eventStore.GetUnsyncedEventsAsync();
        Assert.Empty(unsynced);
    }

    [Fact]
    public async Task GetEventsByTypeAsync_ShouldFilterByEventType()
    {
        var timerEvent = new TimerStartedEvent
        {
            DeviceId = "device-1",
            Payload = new TimerStartedPayload { TaskId = "task-1", ProjectId = "proj-1", StartTime = DateTime.UtcNow }
        };

        var pomodoroEvent = new PomodoroCompletedEvent
        {
            DeviceId = "device-1",
            Payload = new PomodoroCompletedPayload { TaskId = "task-1", SessionNumber = 1, Duration = TimeSpan.FromMinutes(25) }
        };

        await _eventStore.SaveEventAsync(timerEvent);
        await _eventStore.SaveEventAsync(pomodoroEvent);

        var results = await _eventStore.GetEventsByTypeAsync(nameof(TimerStartedEvent));

        var events = results.ToList();
        Assert.Single(events);
        Assert.Equal(timerEvent.EventId, events[0].EventId);
    }

    private TimerStartedEvent CreateEvent(DateTime timestamp)
    {
        return new TimerStartedEvent
        {
            Timestamp = timestamp,
            DeviceId = "device-1",
            Payload = new TimerStartedPayload
            {
                TaskId = Guid.NewGuid().ToString(),
                ProjectId = "project-1",
                StartTime = timestamp
            }
        };
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
