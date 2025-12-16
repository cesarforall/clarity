using Clarity.Core.Models;

namespace Clarity.Core.Interfaces;

public interface ITimerService
{
    Task<string> StartTimerAsync(string? projectId = null, List<string>? tagIds = null);
    Task StopTimerAsync(string taskId, string? description = null, string? projectId = null, List<string>? tagIds = null);
    Task<ActiveTimer?> GetActiveTimerAsync();
    Task PauseTimerAsync(string taskId);
    Task ResumeTimerAsync(string taskId);
}

public class ActiveTimer
{
    public string TaskId { get; set; } = string.Empty;
    public string? ProjectId { get; set; }
    public List<string> TagIds { get; set; } = new();
    public DateTime StartTime { get; set; }
    public bool IsPaused { get; set; }
    public DateTime? PausedAt { get; set; }
}
