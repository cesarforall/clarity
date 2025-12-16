namespace Clarity.Core.Models;

public class TaskSummary
{
    public string TaskId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TimeSpan Duration { get; set; }
    public string? ProjectName { get; set; }
    public DateTime LastModified { get; set; }
}
