using Clarity.Core.Models;

namespace Clarity.Core.Interfaces;

public interface IPomodoroService
{
    Task<string> StartPomodoroAsync(PomodoroType type, string? projectId = null, List<string>? tagIds = null);
    Task CompletePomodoroAsync(string sessionId);
    Task InterruptPomodoroAsync(string sessionId, string reason);
    Task<ActivePomodoro?> GetActivePomodoroAsync();
    Task<PomodoroConfig?> GetActiveConfigAsync();
}

public enum PomodoroType
{
    Work,
    ShortBreak,
    LongBreak
}

public class ActivePomodoro
{
    public string SessionId { get; set; } = string.Empty;
    public string TaskId { get; set; } = string.Empty;
    public PomodoroType Type { get; set; }
    public DateTime StartTime { get; set; }
    public int SessionNumber { get; set; }
    public TimeSpan Duration { get; set; }
}
