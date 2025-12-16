using Clarity.Core.Data;
using Clarity.Core.Interfaces;
using Clarity.Core.Models;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Json;

namespace Clarity.Core.Services;

public class SyncService : ISyncService
{
    private readonly IEventStore _eventStore;
    private readonly ClarityDbContext _context;
    private readonly HttpClient _httpClient;
    private readonly IProjectionService _projectionService;
    private readonly IAuthService _authService;

    private const int BatchSize = 50;
    private const int MaxRetryAttempts = 5;
    private static readonly TimeSpan[] RetryDelays = new[]
    {
        TimeSpan.Zero,           // Immediate
        TimeSpan.FromSeconds(30),
        TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(2),
        TimeSpan.FromMinutes(5)
    };

    public SyncService(
        IEventStore eventStore,
        ClarityDbContext context,
        HttpClient httpClient,
        IProjectionService projectionService,
        IAuthService authService)
    {
        _eventStore = eventStore;
        _context = context;
        _httpClient = httpClient;
        _projectionService = projectionService;
        _authService = authService;
    }

    public async Task<bool> CanSyncAsync()
    {
        // Check if user is authenticated
        var isAuthenticated = await _authService.IsAuthenticatedAsync();
        if (!isAuthenticated)
        {
            return false;
        }

        // Check network connectivity (basic check via HttpClient)
        try
        {
            // A simple connectivity check - could be improved with Connectivity plugin
            return _httpClient.BaseAddress != null;
        }
        catch
        {
            return false;
        }
    }

    public async Task<SyncResult> SyncAsync()
    {
        // Check if sync is possible
        if (!await CanSyncAsync())
        {
            return new SyncResult
            {
                Success = false,
                ErrorMessage = "Authentication required. Please login to sync your data."
            };
        }

        var result = new SyncResult { Success = true };

        try
        {
            // Get unsynced events
            var unsyncedEvents = (await _eventStore.GetUnsyncedEventsAsync()).ToList();
            if (unsyncedEvents.Count == 0)
            {
                await UpdateSyncStateAsync("success", 0, 0);
                return result;
            }

            // Filter out events that should be retried later
            var eventsToSync = await FilterEventsByRetryScheduleAsync(unsyncedEvents);

            // If no events to sync (all are scheduled for future retry), return early
            if (eventsToSync.Count == 0)
            {
                var pendingCount = await GetPendingEventsCountAsync();
                await UpdateSyncStateAsync(pendingCount > 0 ? "partial" : "success", 0, 0);
                result.Success = true;
                return result;
            }

            // Process in batches
            var batches = eventsToSync
                .Select((e, i) => new { Event = e, Index = i })
                .GroupBy(x => x.Index / BatchSize)
                .Select(g => g.Select(x => x.Event).ToList())
                .ToList();

            foreach (var batch in batches)
            {
                var batchResult = await SyncBatchAsync(batch);
                result.SyncedCount += batchResult.SyncedCount;
                result.FailedCount += batchResult.FailedCount;
                result.Conflicts.AddRange(batchResult.Conflicts);

                if (!batchResult.Success)
                {
                    result.Success = false;
                }

                // Propagate error message if any
                if (!string.IsNullOrEmpty(batchResult.ErrorMessage))
                {
                    result.ErrorMessage = batchResult.ErrorMessage;
                }
            }

            // Update sync state
            var status = result.FailedCount == 0 ? "success" :
                        result.SyncedCount > 0 ? "partial" : "failed";
            await UpdateSyncStateAsync(status, result.SyncedCount, result.FailedCount);

            // Fetch incremental updates from server
            await FetchIncrementalUpdatesAsync();
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ErrorMessage = ex.Message;
            await UpdateSyncStateAsync("failed", 0, 0);
        }

        return result;
    }

    public async Task<SyncStatus> GetSyncStatusAsync()
    {
        var syncState = await GetOrCreateSyncStateAsync();
        var pendingCount = await _context.TimeTrackingEvents
            .Where(e => e.SyncedAt == null)
            .CountAsync();

        var isAuthenticated = await _authService.IsAuthenticatedAsync();

        return new SyncStatus
        {
            LastSyncTimestamp = syncState.LastSyncTimestamp,
            LastServerTimestamp = syncState.LastServerTimestamp,
            PendingEventsCount = pendingCount,
            FailedEventsCount = syncState.FailedEventsCount,
            LastSyncStatus = syncState.LastSyncStatus,
            IsAuthRequired = !isAuthenticated && pendingCount > 0
        };
    }

    public async Task<SyncResult> ForceSyncAsync()
    {
        // Clear retry schedules to force immediate sync
        var attempts = await _context.SyncAttempts.ToListAsync();
        _context.SyncAttempts.RemoveRange(attempts);
        await _context.SaveChangesAsync();
        return await SyncAsync();
    }

    public async Task<int> GetPendingEventsCountAsync()
    {
        return await _context.TimeTrackingEvents
            .Where(e => e.SyncedAt == null)
            .CountAsync();
    }

    private async Task<SyncResult> SyncBatchAsync(List<TimeTrackingEvent> batch)
    {
        var result = new SyncResult { Success = true };

        try
        {
            // Prepare batch for API
            var batchData = new
            {
                events = batch.Select(e => new
                {
                    eventId = e.EventId,
                    timestamp = e.Timestamp.ToString("o"),
                    eventType = e.EventType,
                    payload = e.Payload,
                    deviceId = e.DeviceId
                }).ToList()
            };

            // Send to API
            var response = await _httpClient.PostAsJsonAsync("/api/events/sync", batchData);

            if (response.IsSuccessStatusCode)
            {
                var responseData = await response.Content.ReadFromJsonAsync<SyncBatchResponse>();

                // Mark successful events as synced
                if (responseData?.SuccessfulEventIds != null && responseData.SuccessfulEventIds.Any())
                {
                    await _eventStore.MarkAsSyncedAsync(responseData.SuccessfulEventIds);
                    result.SyncedCount = responseData.SuccessfulEventIds.Count;

                    // Clear sync attempts for successful events
                    await ClearSyncAttemptsAsync(responseData.SuccessfulEventIds);
                }

                // Handle failed events with retry logic
                if (responseData?.FailedEventIds != null && responseData.FailedEventIds.Any())
                {
                    result.Success = false;
                    result.FailedCount = responseData.FailedEventIds.Count;
                    await HandleFailedEventsAsync(responseData.FailedEventIds, "Server rejected events");
                }
            }
            else
            {
                // All events in batch failed
                result.Success = false;
                result.FailedCount = batch.Count;
                var eventIds = batch.Select(e => e.EventId).ToList();
                await HandleFailedEventsAsync(eventIds, $"HTTP {response.StatusCode}: {response.ReasonPhrase}");
            }
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.FailedCount = batch.Count;
            result.ErrorMessage = ex.Message;
            var eventIds = batch.Select(e => e.EventId).ToList();
            await HandleFailedEventsAsync(eventIds, ex.Message);
        }

        return result;
    }

    private async Task HandleFailedEventsAsync(List<string> eventIds, string errorMessage)
    {
        foreach (var eventId in eventIds)
        {
            var attempt = await _context.SyncAttempts
                .FirstOrDefaultAsync(a => a.EventId == eventId);

            if (attempt == null)
            {
                attempt = new SyncAttempt
                {
                    EventId = eventId,
                    AttemptCount = 1,
                    LastAttempt = DateTime.UtcNow,
                    NextRetry = DateTime.UtcNow + RetryDelays[1],
                    ErrorMessage = errorMessage
                };
                _context.SyncAttempts.Add(attempt);
            }
            else
            {
                attempt.AttemptCount++;
                attempt.LastAttempt = DateTime.UtcNow;

                if (attempt.AttemptCount < MaxRetryAttempts)
                {
                    var delayIndex = Math.Min(attempt.AttemptCount, RetryDelays.Length - 1);
                    attempt.NextRetry = DateTime.UtcNow + RetryDelays[delayIndex];
                }
                else
                {
                    // Max retries reached, no more automatic retries
                    attempt.NextRetry = null;
                }

                attempt.ErrorMessage = errorMessage;
            }
        }

        await _context.SaveChangesAsync();
    }

    private async Task ClearSyncAttemptsAsync(List<string> eventIds)
    {
        var attempts = await _context.SyncAttempts
            .Where(a => eventIds.Contains(a.EventId))
            .ToListAsync();

        _context.SyncAttempts.RemoveRange(attempts);
        await _context.SaveChangesAsync();
    }

    private async Task<List<TimeTrackingEvent>> FilterEventsByRetryScheduleAsync(List<TimeTrackingEvent> events)
    {
        var now = DateTime.UtcNow;
        var eventIds = events.Select(e => e.EventId).ToList();

        var attemptsToRetry = await _context.SyncAttempts
            .Where(a => eventIds.Contains(a.EventId))
            .Where(a => a.NextRetry == null || a.NextRetry <= now)
            .Select(a => a.EventId)
            .ToListAsync();

        var eventsWithoutAttempts = events
            .Where(e => !_context.SyncAttempts.Any(a => a.EventId == e.EventId))
            .Select(e => e.EventId)
            .ToList();

        var allowedEventIds = attemptsToRetry.Concat(eventsWithoutAttempts).ToHashSet();

        return events.Where(e => allowedEventIds.Contains(e.EventId)).ToList();
    }

    private async Task FetchIncrementalUpdatesAsync()
    {
        var syncState = await GetOrCreateSyncStateAsync();

        try
        {
            var queryString = syncState.LastServerTimestamp.HasValue
                ? $"/api/events/sync?after={syncState.LastServerTimestamp.Value:o}"
                : "/api/events/sync";

            var response = await _httpClient.GetAsync(queryString);

            if (response.IsSuccessStatusCode)
            {
                var serverEvents = await response.Content.ReadFromJsonAsync<ServerEventsResponse>();

                if (serverEvents?.Events != null && serverEvents.Events.Any())
                {
                    // Merge server events with local events
                    await MergeServerEventsAsync(serverEvents.Events);

                    // Update last server timestamp
                    var latestTimestamp = serverEvents.Events.Max(e => e.Timestamp);
                    syncState.LastServerTimestamp = latestTimestamp;
                    await _context.SaveChangesAsync();

                    // Rebuild TasksView from all events
                    await _projectionService.RebuildTasksViewAsync();
                }
            }
        }
        catch (Exception)
        {
            // Log error but don't fail the entire sync
            // Incremental sync can be retried next time
        }
    }

    private async Task MergeServerEventsAsync(List<ServerEvent> serverEvents)
    {
        foreach (var serverEvent in serverEvents)
        {
            var existingEvent = await _context.TimeTrackingEvents
                .FirstOrDefaultAsync(e => e.EventId == serverEvent.EventId);

            if (existingEvent == null)
            {
                // New event from server, add it
                var newEvent = new TimeTrackingEvent
                {
                    EventId = serverEvent.EventId,
                    Timestamp = serverEvent.Timestamp,
                    EventType = serverEvent.EventType,
                    Payload = serverEvent.Payload,
                    DeviceId = serverEvent.DeviceId,
                    SyncedAt = DateTime.UtcNow // Already synced since it came from server
                };
                _context.TimeTrackingEvents.Add(newEvent);
            }
            else if (serverEvent.Timestamp > existingEvent.Timestamp)
            {
                // Conflict: server version is newer (last-write-wins)
                existingEvent.Timestamp = serverEvent.Timestamp;
                existingEvent.EventType = serverEvent.EventType;
                existingEvent.Payload = serverEvent.Payload;
                existingEvent.DeviceId = serverEvent.DeviceId;
                existingEvent.SyncedAt = DateTime.UtcNow;
            }
        }

        await _context.SaveChangesAsync();
    }

    private async Task UpdateSyncStateAsync(string status, int syncedCount, int failedCount)
    {
        var syncState = await GetOrCreateSyncStateAsync();

        syncState.LastSyncTimestamp = DateTime.UtcNow;
        syncState.LastSyncStatus = status;
        syncState.FailedEventsCount = failedCount;
        syncState.PendingEventsCount = await GetPendingEventsCountAsync();

        await _context.SaveChangesAsync();
    }

    private async Task<SyncState> GetOrCreateSyncStateAsync()
    {
        var syncState = await _context.SyncStates.FirstOrDefaultAsync();

        if (syncState == null)
        {
            syncState = new SyncState
            {
                Id = 1,
                LastSyncStatus = "none"
            };
            _context.SyncStates.Add(syncState);
            await _context.SaveChangesAsync();
        }

        return syncState;
    }
}

// DTOs for API communication
public class SyncBatchResponse
{
    public List<string> SuccessfulEventIds { get; set; } = new();
    public List<string> FailedEventIds { get; set; } = new();
}

public class ServerEventsResponse
{
    public List<ServerEvent> Events { get; set; } = new();
}

public class ServerEvent
{
    public string EventId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public string DeviceId { get; set; } = string.Empty;
}
