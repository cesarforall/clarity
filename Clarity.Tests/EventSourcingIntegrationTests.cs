using Clarity.Core.Data;
using Clarity.Core.Events;
using Clarity.Core.Events.Payloads;
using Clarity.Core.Interfaces;
using Clarity.Core.Models;
using Clarity.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Clarity.Tests;

public class EventSourcingIntegrationTests : IDisposable
{
    private readonly ClarityDbContext _context;
    private readonly IEventStore _eventStore;
    private readonly IProjectionService _projectionService;

    public EventSourcingIntegrationTests()
    {
        var options = new DbContextOptionsBuilder<ClarityDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ClarityDbContext(options);
        _context.Database.EnsureCreated();
        var serializer = new EventSerializer();
        var repository = new Repository<TimeTrackingEvent>(_context);
        _eventStore = new EventStore(repository, _context, serializer);
        _projectionService = new ProjectionService(_context, _eventStore, serializer);
    }

    [Fact]
    public async Task CompleteWorkflow_ShouldMaintainEventSourcingIntegrity()
    {
        var taskId = "task-workflow-123";
        var projectId = "project-456";
        var deviceId = "device-mobile";

        var timerStarted = new TimerStartedEvent
        {
            DeviceId = deviceId,
            Payload = new TimerStartedPayload
            {
                TaskId = taskId,
                ProjectId = projectId,
                StartTime = DateTime.UtcNow
            }
        };
        var persistedStart = await _eventStore.SaveEventAsync(timerStarted);
        await _projectionService.ApplyEventAsync(persistedStart);

        var pomodoro1 = new PomodoroCompletedEvent
        {
            DeviceId = deviceId,
            Payload = new PomodoroCompletedPayload
            {
                TaskId = taskId,
                SessionNumber = 1,
                Duration = TimeSpan.FromMinutes(25)
            }
        };
        var persistedPom1 = await _eventStore.SaveEventAsync(pomodoro1);
        await _projectionService.ApplyEventAsync(persistedPom1);

        var pomodoro2 = new PomodoroInterruptedEvent
        {
            DeviceId = deviceId,
            Payload = new PomodoroInterruptedPayload
            {
                TaskId = taskId,
                SessionNumber = 2,
                CompletedDuration = TimeSpan.FromMinutes(15),
                Reason = "Phone call"
            }
        };
        var persistedPom2 = await _eventStore.SaveEventAsync(pomodoro2);
        await _projectionService.ApplyEventAsync(persistedPom2);

        var categorized = new TaskCategorizedEvent
        {
            DeviceId = deviceId,
            Payload = new TaskCategorizedPayload
            {
                TaskId = taskId,
                ProjectId = projectId,
                TagIds = new List<string> { "urgent", "client-work" }
            }
        };
        var persistedCat = await _eventStore.SaveEventAsync(categorized);
        await _projectionService.ApplyEventAsync(persistedCat);

        var timerStopped = new TimerStoppedEvent
        {
            DeviceId = deviceId,
            Payload = new TimerStoppedPayload
            {
                TaskId = taskId,
                EndTime = DateTime.UtcNow,
                Duration = TimeSpan.FromMinutes(40)
            }
        };
        var persistedStop = await _eventStore.SaveEventAsync(timerStopped);
        await _projectionService.ApplyEventAsync(persistedStop);

        var taskView = await _projectionService.GetTaskViewAsync(taskId);
        Assert.NotNull(taskView);
        Assert.Equal(projectId, taskView.ProjectId);
        Assert.Equal(Clarity.Core.Models.TaskStatus.Completed, taskView.Status);
        Assert.Equal(2, taskView.TagIds.Count);

        Assert.Equal(TimeSpan.FromMinutes(80), taskView.TotalDuration);

        var allEvents = await _eventStore.GetEventsAsync();
        Assert.Equal(5, allEvents.Count());

        var unsyncedEvents = await _eventStore.GetUnsyncedEventsAsync();
        Assert.Equal(5, unsyncedEvents.Count());

        var eventIds = unsyncedEvents.Select(e => e.EventId).ToList();
        await _eventStore.MarkAsSyncedAsync(eventIds);

        var stillUnsynced = await _eventStore.GetUnsyncedEventsAsync();
        Assert.Empty(stillUnsynced);
    }

    [Fact]
    public async Task RebuildFromEvents_ShouldReproduceSameState()
    {
        var taskId = "task-rebuild-test";
        var events = new List<BaseEvent>
        {
            new TimerStartedEvent
            {
                DeviceId = "device-1",
                Timestamp = DateTime.UtcNow.AddHours(-2),
                Payload = new TimerStartedPayload
                {
                    TaskId = taskId,
                    ProjectId = "proj-1",
                    StartTime = DateTime.UtcNow.AddHours(-2)
                }
            },
            new PomodoroCompletedEvent
            {
                DeviceId = "device-1",
                Timestamp = DateTime.UtcNow.AddHours(-1),
                Payload = new PomodoroCompletedPayload
                {
                    TaskId = taskId,
                    SessionNumber = 1,
                    Duration = TimeSpan.FromMinutes(25)
                }
            },
            new TimerStoppedEvent
            {
                DeviceId = "device-1",
                Timestamp = DateTime.UtcNow,
                Payload = new TimerStoppedPayload
                {
                    TaskId = taskId,
                    EndTime = DateTime.UtcNow,
                    Duration = TimeSpan.FromMinutes(30)
                }
            }
        };

        foreach (var @event in events)
        {
            await _eventStore.SaveEventAsync(@event);
        }

        await _projectionService.RebuildTasksViewAsync();

        var taskView = await _projectionService.GetTaskViewAsync(taskId);
        Assert.NotNull(taskView);
        Assert.Equal("proj-1", taskView.ProjectId);
        Assert.Equal(Clarity.Core.Models.TaskStatus.Completed, taskView.Status);
        Assert.Equal(TimeSpan.FromMinutes(55), taskView.TotalDuration);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
