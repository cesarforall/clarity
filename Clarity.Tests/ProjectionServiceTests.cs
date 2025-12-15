using Clarity.Core.Data;
using Clarity.Core.Events;
using Clarity.Core.Events.Payloads;
using Clarity.Core.Interfaces;
using Clarity.Core.Models;
using Clarity.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Clarity.Tests;

public class ProjectionServiceTests : IDisposable
{
    private readonly ClarityDbContext _context;
    private readonly IEventStore _eventStore;
    private readonly IProjectionService _projectionService;
    private readonly EventSerializer _serializer;

    public ProjectionServiceTests()
    {
        var options = new DbContextOptionsBuilder<ClarityDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ClarityDbContext(options);
        _serializer = new EventSerializer();
        var repository = new Repository<TimeTrackingEvent>(_context);
        _eventStore = new EventStore(repository, _context, _serializer);
        _projectionService = new ProjectionService(_context, _eventStore, _serializer);
    }

    [Fact]
    public async Task ApplyEvent_TimerStarted_ShouldCreateTaskView()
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

        var persistedEvent = await _eventStore.SaveEventAsync(@event);

        await _projectionService.ApplyEventAsync(persistedEvent);

        var taskView = await _projectionService.GetTaskViewAsync("task-123");
        Assert.NotNull(taskView);
        Assert.Equal("project-456", taskView.ProjectId);
        Assert.Equal(Clarity.Core.Models.TaskStatus.InProgress, taskView.Status);
    }

    [Fact]
    public async Task ApplyEvent_TimerStopped_ShouldUpdateDuration()
    {
        var startEvent = new TimerStartedEvent
        {
            DeviceId = "device-1",
            Payload = new TimerStartedPayload
            {
                TaskId = "task-123",
                ProjectId = "project-456",
                StartTime = DateTime.UtcNow
            }
        };

        var stopEvent = new TimerStoppedEvent
        {
            DeviceId = "device-1",
            Payload = new TimerStoppedPayload
            {
                TaskId = "task-123",
                EndTime = DateTime.UtcNow,
                Duration = TimeSpan.FromMinutes(30)
            }
        };

        var persistedStart = await _eventStore.SaveEventAsync(startEvent);
        var persistedStop = await _eventStore.SaveEventAsync(stopEvent);

        await _projectionService.ApplyEventAsync(persistedStart);
        await _projectionService.ApplyEventAsync(persistedStop);

        var taskView = await _projectionService.GetTaskViewAsync("task-123");
        Assert.NotNull(taskView);
        Assert.Equal(TimeSpan.FromMinutes(30), taskView.TotalDuration);
        Assert.Equal(Clarity.Core.Models.TaskStatus.Completed, taskView.Status);
    }

    [Fact]
    public async Task RebuildTasksViewAsync_ShouldRecreateAllViews()
    {
        var events = new List<BaseEvent>
        {
            new TimerStartedEvent
            {
                Payload = new TimerStartedPayload { TaskId = "task-1", ProjectId = "proj-1", StartTime = DateTime.UtcNow }
            },
            new TimerStoppedEvent
            {
                Payload = new TimerStoppedPayload { TaskId = "task-1", EndTime = DateTime.UtcNow, Duration = TimeSpan.FromMinutes(25) }
            },
            new TimerStartedEvent
            {
                Payload = new TimerStartedPayload { TaskId = "task-2", ProjectId = "proj-2", StartTime = DateTime.UtcNow }
            }
        };

        foreach (var @event in events)
        {
            @event.DeviceId = "device-1";
            await _eventStore.SaveEventAsync(@event);
        }

        await _projectionService.RebuildTasksViewAsync();

        var allTasks = await _projectionService.GetTasksViewAsync();
        Assert.Equal(2, allTasks.Count());

        var task1 = await _projectionService.GetTaskViewAsync("task-1");
        Assert.NotNull(task1);
        Assert.Equal(TimeSpan.FromMinutes(25), task1.TotalDuration);
        Assert.Equal(Clarity.Core.Models.TaskStatus.Completed, task1.Status);

        var task2 = await _projectionService.GetTaskViewAsync("task-2");
        Assert.NotNull(task2);
        Assert.Equal(Clarity.Core.Models.TaskStatus.InProgress, task2.Status);
    }

    [Fact]
    public async Task ApplyEvent_TaskRecategorized_ShouldUpdateProjectAndTags()
    {
        var categorizeEvent = new TaskCategorizedEvent
        {
            DeviceId = "device-1",
            Payload = new TaskCategorizedPayload
            {
                TaskId = "task-123",
                ProjectId = "old-project",
                TagIds = new List<string> { "tag1", "tag2" }
            }
        };

        var recategorizeEvent = new TaskRecategorizedEvent
        {
            DeviceId = "device-1",
            Payload = new TaskRecategorizedPayload
            {
                TaskId = "task-123",
                OldProjectId = "old-project",
                NewProjectId = "new-project",
                OldTagIds = new List<string> { "tag1", "tag2" },
                NewTagIds = new List<string> { "tag3", "tag4", "tag5" }
            }
        };

        var persisted1 = await _eventStore.SaveEventAsync(categorizeEvent);
        var persisted2 = await _eventStore.SaveEventAsync(recategorizeEvent);

        await _projectionService.ApplyEventAsync(persisted1);
        await _projectionService.ApplyEventAsync(persisted2);

        var taskView = await _projectionService.GetTaskViewAsync("task-123");
        Assert.NotNull(taskView);
        Assert.Equal("new-project", taskView.ProjectId);
        Assert.Equal(3, taskView.TagIds.Count);
        Assert.Contains("tag3", taskView.TagIds);
    }

    [Fact]
    public async Task GetTasksViewAsync_WithFilters_ShouldReturnFilteredResults()
    {
        var events = new List<BaseEvent>
        {
            new TimerStartedEvent
            {
                Payload = new TimerStartedPayload { TaskId = "task-1", ProjectId = "proj-1", StartTime = DateTime.UtcNow }
            },
            new TimerStartedEvent
            {
                Payload = new TimerStartedPayload { TaskId = "task-2", ProjectId = "proj-2", StartTime = DateTime.UtcNow }
            },
            new TimerStoppedEvent
            {
                Payload = new TimerStoppedPayload { TaskId = "task-1", EndTime = DateTime.UtcNow, Duration = TimeSpan.FromMinutes(30) }
            }
        };

        foreach (var @event in events)
        {
            @event.DeviceId = "device-1";
            var persisted = await _eventStore.SaveEventAsync(@event);
            await _projectionService.ApplyEventAsync(persisted);
        }

        var proj1Tasks = await _projectionService.GetTasksViewAsync(projectId: "proj-1");
        var completedTasks = await _projectionService.GetTasksViewAsync(status: Clarity.Core.Models.TaskStatus.Completed);

        Assert.Single(proj1Tasks);
        Assert.Single(completedTasks);
        Assert.Equal("task-1", completedTasks.First().TaskId);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
