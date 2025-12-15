namespace Clarity.Core.Models;

public class SyncAttempt
{
    public int Id { get; set; }
    public string EventId { get; set; } = string.Empty;
    public int AttemptCount { get; set; }
    public DateTime LastAttempt { get; set; }
    public DateTime? NextRetry { get; set; }
    public string? ErrorMessage { get; set; }

    // Navigation property
    public TimeTrackingEvent? Event { get; set; }
}
