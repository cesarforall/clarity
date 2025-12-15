using Clarity.Core.Models;

namespace Clarity.Core.Interfaces;

public interface IProjectionService
{
    /// <summary>
    /// Rebuilds the entire TasksView from all events in the event store
    /// </summary>
    Task RebuildTasksViewAsync();

    /// <summary>
    /// Applies a single event to update the TasksView
    /// </summary>
    Task ApplyEventAsync(TimeTrackingEvent @event);

    /// <summary>
    /// Gets the current state of a task
    /// </summary>
    Task<TasksView?> GetTaskViewAsync(string taskId);

    /// <summary>
    /// Gets all tasks, optionally filtered
    /// </summary>
    Task<IEnumerable<TasksView>> GetTasksViewAsync(string? projectId = null, Models.TaskStatus? status = null);
}
