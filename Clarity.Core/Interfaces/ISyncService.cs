using Clarity.Core.Models;

namespace Clarity.Core.Interfaces;

public interface ISyncService
{
    /// <summary>
    /// Checks if synchronization is possible (requires authentication and connectivity)
    /// </summary>
    Task<bool> CanSyncAsync();

    /// <summary>
    /// Performs automatic synchronization of local events to server.
    /// Returns early with error if CanSyncAsync returns false.
    /// </summary>
    Task<SyncResult> SyncAsync();

    /// <summary>
    /// Gets current synchronization status
    /// </summary>
    Task<SyncStatus> GetSyncStatusAsync();

    /// <summary>
    /// Forces immediate synchronization regardless of network conditions.
    /// Still requires authentication.
    /// </summary>
    Task<SyncResult> ForceSyncAsync();

    /// <summary>
    /// Gets count of events pending synchronization
    /// </summary>
    Task<int> GetPendingEventsCountAsync();
}
