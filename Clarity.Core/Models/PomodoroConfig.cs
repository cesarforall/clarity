namespace Clarity.Core.Models;

public class PomodoroConfig
{
    public string ConfigId { get; set; } = Guid.NewGuid().ToString();
    public int WorkDuration { get; set; } = 25;
    public int ShortBreak { get; set; } = 5;
    public int LongBreak { get; set; } = 15;
    public int SessionsUntilLong { get; set; } = 4;
    public bool IsActive { get; set; }
}
