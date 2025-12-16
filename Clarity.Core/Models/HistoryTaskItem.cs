namespace Clarity.Core.Models;

public class HistoryTaskItem
{
    public string TaskId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TimeSpan Duration { get; set; }
    public string? ProjectName { get; set; }
    public string TagNames { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime LastModified { get; set; }
    public string ProjectId { get; set; } = string.Empty;
    public List<string> TagIds { get; set; } = new();
}
