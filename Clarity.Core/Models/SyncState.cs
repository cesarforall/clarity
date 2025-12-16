namespace Clarity.Core.Models;

public class SyncState
{
    public int Id { get; set; } = 1; // Single row table
    public DateTime? LastSyncTimestamp { get; set; }
    public DateTime? LastServerTimestamp { get; set; }
    public int PendingEventsCount { get; set; }
    public int FailedEventsCount { get; set; }
    public string LastSyncStatus { get; set; } = "none"; // success, partial, failed, none
    public bool IsAuthRequired { get; set; }
}
