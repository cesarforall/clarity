namespace Clarity.Core.Models;

public class SyncResult
{
    public int SyncedCount { get; set; }
    public int FailedCount { get; set; }
    public List<SyncConflict> Conflicts { get; set; } = new();
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
}

public class SyncConflict
{
    public string EventId { get; set; } = string.Empty;
    public string ConflictType { get; set; } = string.Empty;
    public string Resolution { get; set; } = string.Empty;
}
