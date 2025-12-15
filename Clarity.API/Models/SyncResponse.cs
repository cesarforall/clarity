namespace Clarity.API.Models;

public class SyncResponse
{
    public int SyncedCount { get; set; }
    public List<string> Conflicts { get; set; } = new();
    public DateTime ServerTimestamp { get; set; }
}
