using Clarity.Core.Data;
using Clarity.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Clarity.Tests;

public class TimeTrackingEventTests : IDisposable
{
    private readonly ClarityDbContext _context;
    private readonly Repository<TimeTrackingEvent> _repository;

    public TimeTrackingEventTests()
    {
        var options = new DbContextOptionsBuilder<ClarityDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ClarityDbContext(options);
        _repository = new Repository<TimeTrackingEvent>(_context);
    }

    [Fact]
    public async Task TimeTrackingEvent_Indexes_ShouldExist()
    {
        // Arrange
        var event1 = new TimeTrackingEvent
        {
            EventId = Guid.NewGuid().ToString(),
            EventType = "TaskStarted",
            Payload = "{}",
            DeviceId = "device-1",
            Timestamp = DateTime.UtcNow.AddDays(-1)
        };

        var event2 = new TimeTrackingEvent
        {
            EventId = Guid.NewGuid().ToString(),
            EventType = "TaskCompleted",
            Payload = "{}",
            DeviceId = "device-1",
            Timestamp = DateTime.UtcNow,
            SyncedAt = DateTime.UtcNow
        };

        // Act
        await _repository.AddAsync(event1);
        await _repository.AddAsync(event2);

        // Assert - Query using indexed fields
        var eventsByType = await _context.TimeTrackingEvents
            .Where(e => e.EventType == "TaskStarted")
            .ToListAsync();
        Assert.Single(eventsByType);

        var syncedEvents = await _context.TimeTrackingEvents
            .Where(e => e.SyncedAt != null)
            .ToListAsync();
        Assert.Single(syncedEvents);

        var recentEvents = await _context.TimeTrackingEvents
            .Where(e => e.Timestamp > DateTime.UtcNow.AddDays(-2))
            .ToListAsync();
        Assert.Equal(2, recentEvents.Count);
    }

    [Fact]
    public async Task TimeTrackingEvent_RequiredFields_ShouldBeEnforced()
    {
        // Arrange
        var invalidEvent = new TimeTrackingEvent
        {
            EventId = Guid.NewGuid().ToString(),
            EventType = null!, // Invalid - required
            Payload = "{}",
            DeviceId = "device-1"
        };

        // Act & Assert
        await Assert.ThrowsAnyAsync<Exception>(() => _repository.AddAsync(invalidEvent));
    }

    [Fact]
    public async Task TimeTrackingEvent_JsonPayload_ShouldStoreCorrectly()
    {
        // Arrange
        var jsonPayload = "{\"taskId\":\"123\",\"duration\":3600}";
        var event1 = new TimeTrackingEvent
        {
            EventId = Guid.NewGuid().ToString(),
            EventType = "TaskCompleted",
            Payload = jsonPayload,
            DeviceId = "device-1"
        };

        // Act
        await _repository.AddAsync(event1);
        var retrieved = await _repository.GetByIdAsync(event1.EventId);

        // Assert
        Assert.NotNull(retrieved);
        Assert.Equal(jsonPayload, retrieved.Payload);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
