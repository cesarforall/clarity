namespace Clarity.Core.Models;

/// <summary>
/// Materialized view of task state rebuilt from events
/// </summary>
public class TasksView
{
    public string TaskId { get; set; } = string.Empty;
    public string ProjectId { get; set; } = string.Empty;
    public string ProjectName { get; set; } = string.Empty;
    public List<string> TagIds { get; set; } = new();
    public TimeSpan TotalDuration { get; set; }
    public DateTime LastModified { get; set; }
    public TaskStatus Status { get; set; }
    public string? Description { get; set; }
}

public enum TaskStatus
{
    NotStarted,
    InProgress,
    Completed,
    Paused
}
