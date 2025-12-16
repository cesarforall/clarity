using Clarity.Core.Data;
using Clarity.Core.Interfaces;
using Clarity.Core.Models;
using Clarity.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Clarity.Tests;

public class TimerServiceTests : IDisposable
{
    private readonly ClarityDbContext _context;
    private readonly IEventStore _eventStore;
    private readonly IProjectionService _projectionService;
    private readonly ITimerService _timerService;

    public TimerServiceTests()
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
        _timerService = new TimerService(_eventStore, _projectionService);
    }

    [Fact]
    public async Task StartTimerAsync_ShouldCreateActiveTimer()
    {
        var taskId = await _timerService.StartTimerAsync("project-1", new List<string> { "tag1" });

        Assert.NotNull(taskId);
        var activeTimer = await _timerService.GetActiveTimerAsync();
        Assert.NotNull(activeTimer);
        Assert.Equal(taskId, activeTimer.TaskId);
        Assert.Equal("project-1", activeTimer.ProjectId);
    }

    [Fact]
    public async Task StartTimerAsync_WhenTimerActive_ShouldThrowException()
    {
        await _timerService.StartTimerAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _timerService.StartTimerAsync());
    }

    [Fact]
    public async Task StopTimerAsync_ShouldStopActiveTimer()
    {
        var taskId = await _timerService.StartTimerAsync("project-1");
        await Task.Delay(100);

        await _timerService.StopTimerAsync(taskId);

        var activeTimer = await _timerService.GetActiveTimerAsync();
        Assert.Null(activeTimer);

        var taskView = await _projectionService.GetTaskViewAsync(taskId);
        Assert.NotNull(taskView);
        Assert.True(taskView.TotalDuration > TimeSpan.Zero);
    }

    [Fact]
    public async Task PauseTimerAsync_ShouldPauseActiveTimer()
    {
        var taskId = await _timerService.StartTimerAsync();

        await _timerService.PauseTimerAsync(taskId);

        var activeTimer = await _timerService.GetActiveTimerAsync();
        Assert.NotNull(activeTimer);
        Assert.True(activeTimer.IsPaused);
        Assert.NotNull(activeTimer.PausedAt);
    }

    [Fact]
    public async Task ResumeTimerAsync_ShouldResumeActivePausedTimer()
    {
        var taskId = await _timerService.StartTimerAsync();
        await _timerService.PauseTimerAsync(taskId);

        await _timerService.ResumeTimerAsync(taskId);

        var activeTimer = await _timerService.GetActiveTimerAsync();
        Assert.NotNull(activeTimer);
        Assert.False(activeTimer.IsPaused);
        Assert.Null(activeTimer.PausedAt);
    }

    [Fact]
    public async Task CompleteTimerWorkflow_ShouldPersistEvents()
    {
        var taskId = await _timerService.StartTimerAsync("project-1");
        await _timerService.PauseTimerAsync(taskId);
        await _timerService.ResumeTimerAsync(taskId);
        await _timerService.StopTimerAsync(taskId);

        var allEvents = await _eventStore.GetEventsAsync();
        var events = allEvents.ToList();

        Assert.Equal(4, events.Count);
        Assert.Contains(events, e => e.EventType == "TimerStartedEvent");
        Assert.Contains(events, e => e.EventType == "TimerPausedEvent");
        Assert.Contains(events, e => e.EventType == "TimerResumedEvent");
        Assert.Contains(events, e => e.EventType == "TimerStoppedEvent");
    }

    [Fact]
    public async Task StopTimerAsync_WithDescription_ShouldPersistDescription()
    {
        var taskId = await _timerService.StartTimerAsync();
        await Task.Delay(100);

        await _timerService.StopTimerAsync(taskId, "Test task description");

        var taskView = await _projectionService.GetTaskViewAsync(taskId);
        Assert.NotNull(taskView);
        Assert.Equal("Test task description", taskView.Description);
    }

    [Fact]
    public async Task StopTimerAsync_WithProjectAndTags_ShouldCreateTaskCategorizedEvent()
    {
        var projectId = "project-1";
        var tagIds = new List<string> { "tag-1", "tag-2" };

        var taskId = await _timerService.StartTimerAsync();
        await Task.Delay(100);

        await _timerService.StopTimerAsync(taskId, "Categorized task", projectId, tagIds);

        var allEvents = await _eventStore.GetEventsAsync();
        var events = allEvents.ToList();

        Assert.Contains(events, e => e.EventType == "TaskCategorizedEvent");

        var taskView = await _projectionService.GetTaskViewAsync(taskId);
        Assert.NotNull(taskView);
        Assert.Equal(projectId, taskView.ProjectId);
        Assert.Equal(2, taskView.TagIds.Count);
        Assert.Contains("tag-1", taskView.TagIds);
        Assert.Contains("tag-2", taskView.TagIds);
    }

    [Fact]
    public async Task StopTimerAsync_WithAllData_ShouldPersistCompleteTask()
    {
        var projectId = "project-1";
        var tagIds = new List<string> { "tag-1", "tag-2" };
        var description = "Complete task with all data";

        var taskId = await _timerService.StartTimerAsync(projectId, tagIds);
        await Task.Delay(100);

        await _timerService.StopTimerAsync(taskId, description, projectId, tagIds);

        var taskView = await _projectionService.GetTaskViewAsync(taskId);
        Assert.NotNull(taskView);
        Assert.Equal(description, taskView.Description);
        Assert.Equal(projectId, taskView.ProjectId);
        Assert.Equal(2, taskView.TagIds.Count);
        Assert.Equal(Clarity.Core.Models.TaskStatus.Completed, taskView.Status);
        Assert.True(taskView.TotalDuration > TimeSpan.Zero);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
