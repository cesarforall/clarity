namespace Clarity.Core.Models;

public class SyncStatus
{
    public DateTime? LastSyncTimestamp { get; set; }
    public DateTime? LastServerTimestamp { get; set; }
    public int PendingEventsCount { get; set; }
    public int FailedEventsCount { get; set; }
    public string LastSyncStatus { get; set; } = "none"; // success, partial, failed, none
    public bool IsAuthRequired { get; set; }
}
