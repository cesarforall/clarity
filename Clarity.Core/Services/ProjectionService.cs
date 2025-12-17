using Clarity.Core.Data;
using Clarity.Core.Events;
using Clarity.Core.Events.Payloads;
using Clarity.Core.Interfaces;
using Clarity.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Clarity.Core.Services;

public class ProjectionService : IProjectionService
{
    private readonly ClarityDbContext _context;
    private readonly IEventStore _eventStore;
    private readonly EventSerializer _serializer;

    public ProjectionService(
        ClarityDbContext context,
        IEventStore eventStore,
        EventSerializer serializer)
    {
        _context = context;
        _eventStore = eventStore;
        _serializer = serializer;
    }

    public async Task RebuildTasksViewAsync()
    {
        _context.TasksViews.RemoveRange(_context.TasksViews);
        await _context.SaveChangesAsync();

        var events = await _eventStore.GetEventsAsync();

        foreach (var @event in events)
        {
            await ApplyEventInternalAsync(@event, saveChanges: false);
        }

        await _context.SaveChangesAsync();
    }

    public async Task ApplyEventAsync(TimeTrackingEvent @event)
    {
        await ApplyEventInternalAsync(@event, saveChanges: true);
    }

    private async Task ApplyEventInternalAsync(TimeTrackingEvent @event, bool saveChanges)
    {
        switch (@event.EventType)
        {
            case nameof(TimerStartedEvent):
                await ApplyTimerStartedAsync(@event);
                break;

            case nameof(TimerStoppedEvent):
                await ApplyTimerStoppedAsync(@event);
                break;

            case nameof(TaskCategorizedEvent):
                await ApplyTaskCategorizedAsync(@event);
                break;

            case nameof(TaskRecategorizedEvent):
                await ApplyTaskRecategorizedAsync(@event);
                break;

            case nameof(PomodoroCompletedEvent):
                await ApplyPomodoroCompletedAsync(@event);
                break;

            case nameof(PomodoroInterruptedEvent):
                await ApplyPomodoroInterruptedAsync(@event);
                break;

            default:
                return;
        }

        if (saveChanges)
            await _context.SaveChangesAsync();
    }

    private async Task ApplyTimerStartedAsync(TimeTrackingEvent @event)
    {
        var payload = _serializer.Deserialize<TimerStartedPayload>(@event.Payload);

        var taskView = await GetOrCreateTaskViewAsync(payload.TaskId);
        taskView.Status = Models.TaskStatus.InProgress;
        taskView.ProjectId = payload.ProjectId;

        // Get and set project name
        var project = await _context.Projects.FindAsync(payload.ProjectId);
        taskView.ProjectName = project?.Name ?? string.Empty;

        taskView.LastModified = @event.Timestamp;
    }

    private async Task ApplyTimerStoppedAsync(TimeTrackingEvent @event)
    {
        var payload = _serializer.Deserialize<TimerStoppedPayload>(@event.Payload);

        var taskView = await GetOrCreateTaskViewAsync(payload.TaskId);
        taskView.Status = Models.TaskStatus.Completed;
        taskView.TotalDuration += payload.Duration;
        taskView.LastModified = @event.Timestamp;
        taskView.Description = payload.Description;
    }

    private async Task ApplyTaskCategorizedAsync(TimeTrackingEvent @event)
    {
        var payload = _serializer.Deserialize<TaskCategorizedPayload>(@event.Payload);

        var taskView = await GetOrCreateTaskViewAsync(payload.TaskId);
        taskView.ProjectId = payload.ProjectId;

        // Get and set project name
        var project = await _context.Projects.FindAsync(payload.ProjectId);
        taskView.ProjectName = project?.Name ?? string.Empty;

        taskView.TagIds = payload.TagIds;
        taskView.LastModified = @event.Timestamp;

        // Remove existing task-tag relationships
        var existingTaskTags = _context.TaskTags.Where(tt => tt.TaskId == payload.TaskId);
        _context.TaskTags.RemoveRange(existingTaskTags);

        // Create new task-tag relationships
        foreach (var tagId in payload.TagIds)
        {
            var taskTag = new TaskTag
            {
                TaskId = payload.TaskId,
                TagId = tagId
            };
            await _context.TaskTags.AddAsync(taskTag);
        }
    }

    private async Task ApplyTaskRecategorizedAsync(TimeTrackingEvent @event)
    {
        var payload = _serializer.Deserialize<TaskRecategorizedPayload>(@event.Payload);

        var taskView = await GetOrCreateTaskViewAsync(payload.TaskId);
        taskView.ProjectId = payload.NewProjectId;

        // Get and set project name
        var project = await _context.Projects.FindAsync(payload.NewProjectId);
        taskView.ProjectName = project?.Name ?? string.Empty;

        taskView.TagIds = payload.NewTagIds;
        taskView.LastModified = @event.Timestamp;

        // Remove existing task-tag relationships
        var existingTaskTags = _context.TaskTags.Where(tt => tt.TaskId == payload.TaskId);
        _context.TaskTags.RemoveRange(existingTaskTags);

        // Create new task-tag relationships
        foreach (var tagId in payload.NewTagIds)
        {
            var taskTag = new TaskTag
            {
                TaskId = payload.TaskId,
                TagId = tagId
            };
            await _context.TaskTags.AddAsync(taskTag);
        }
    }

    private async Task ApplyPomodoroCompletedAsync(TimeTrackingEvent @event)
    {
        var payload = _serializer.Deserialize<PomodoroCompletedPayload>(@event.Payload);

        var taskView = await GetOrCreateTaskViewAsync(payload.TaskId);
        taskView.TotalDuration += payload.Duration;
        taskView.LastModified = @event.Timestamp;
    }

    private async Task ApplyPomodoroInterruptedAsync(TimeTrackingEvent @event)
    {
        var payload = _serializer.Deserialize<PomodoroInterruptedPayload>(@event.Payload);

        var taskView = await GetOrCreateTaskViewAsync(payload.TaskId);
        taskView.TotalDuration += payload.CompletedDuration;
        taskView.Status = Models.TaskStatus.Paused;
        taskView.LastModified = @event.Timestamp;
    }

    private async Task<TasksView> GetOrCreateTaskViewAsync(string taskId)
    {
        var taskView = _context.TasksViews.Local.FirstOrDefault(t => t.TaskId == taskId);

        if (taskView == null)
        {
            taskView = await _context.TasksViews.FindAsync(taskId);
        }

        if (taskView == null)
        {
            taskView = new TasksView
            {
                TaskId = taskId,
                Status = Models.TaskStatus.NotStarted,
                LastModified = DateTime.UtcNow
            };
            await _context.TasksViews.AddAsync(taskView);
        }

        return taskView;
    }

    public async Task<TasksView?> GetTaskViewAsync(string taskId)
    {
        return await _context.TasksViews.FirstOrDefaultAsync(t => t.TaskId == taskId);
    }

    public async Task<IEnumerable<TasksView>> GetTasksViewAsync(string? projectId = null, Models.TaskStatus? status = null)
    {
        var query = _context.TasksViews.AsQueryable();

        if (!string.IsNullOrEmpty(projectId))
            query = query.Where(t => t.ProjectId == projectId);

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        return await query
            .OrderByDescending(t => t.LastModified)
            .ToListAsync();
    }
}
