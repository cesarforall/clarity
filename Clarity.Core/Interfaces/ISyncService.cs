using Clarity.Core.Models;

namespace Clarity.Core.Interfaces;

public interface ISyncService
{
    /// <summary>
    /// Performs automatic synchronization of local events to server
    /// </summary>
    Task<SyncResult> SyncAsync();

    /// <summary>
    /// Gets current synchronization status
    /// </summary>
    Task<SyncStatus> GetSyncStatusAsync();

    /// <summary>
    /// Forces immediate synchronization regardless of network conditions
    /// </summary>
    Task<SyncResult> ForceSyncAsync();

    /// <summary>
    /// Gets count of events pending synchronization
    /// </summary>
    Task<int> GetPendingEventsCountAsync();
}
