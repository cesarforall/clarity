using Clarity.Core.Data;
using Clarity.Core.Events;
using Clarity.Core.Events.Payloads;
using Clarity.Core.Interfaces;
using Clarity.Core.Models;
using Clarity.Core.Services;
using Microsoft.EntityFrameworkCore;
using Moq;
using Moq.Protected;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Clarity.Tests;

public class SyncServiceTests : IDisposable
{
    private readonly ClarityDbContext _context;
    private readonly IEventStore _eventStore;
    private readonly Mock<IProjectionService> _mockProjectionService;
    private readonly Mock<IAuthService> _mockAuthService;
    private readonly Mock<HttpMessageHandler> _mockHttpHandler;
    private readonly HttpClient _httpClient;
    private readonly EventSerializer _serializer;

    public SyncServiceTests()
    {
        var options = new DbContextOptionsBuilder<ClarityDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ClarityDbContext(options);
        _context.Database.EnsureCreated();

        _serializer = new EventSerializer();
        var repository = new Repository<TimeTrackingEvent>(_context);
        _eventStore = new EventStore(repository, _context, _serializer);

        _mockProjectionService = new Mock<IProjectionService>();
        _mockAuthService = new Mock<IAuthService>();
        _mockAuthService.Setup(x => x.IsAuthenticatedAsync()).ReturnsAsync(true);

        _mockHttpHandler = new Mock<HttpMessageHandler>();
        _httpClient = new HttpClient(_mockHttpHandler.Object)
        {
            BaseAddress = new Uri("https://api.example.com")
        };
    }

    [Fact]
    public async Task SyncAsync_SuccessfulSync_UpdatesSyncedAt()
    {
        // Arrange
        var @event = new TimerStartedEvent
        {
            DeviceId = "device-1",
            Payload = new TimerStartedPayload
            {
                TaskId = "task-1",
                ProjectId = "project-1",
                StartTime = DateTime.UtcNow
            }
        };
        await _eventStore.SaveEventAsync(@event);

        var successResponse = new SyncBatchResponse
        {
            SuccessfulEventIds = new List<string> { @event.EventId },
            FailedEventIds = new List<string>()
        };

        SetupHttpResponse(HttpStatusCode.OK, successResponse);

        var syncService = new SyncService(_eventStore, _context, _httpClient, _mockProjectionService.Object, _mockAuthService.Object);

        // Act
        var result = await syncService.SyncAsync();

        // Assert
        Assert.True(result.Success);
        Assert.Equal(1, result.SyncedCount);
        Assert.Equal(0, result.FailedCount);

        var unsyncedEvents = await _eventStore.GetUnsyncedEventsAsync();
        Assert.Empty(unsyncedEvents);
    }

    [Fact]
    public async Task SyncAsync_FailedEvent_CreatesRetryAttempt()
    {
        // Arrange
        var @event = new TimerStartedEvent
        {
            DeviceId = "device-1",
            Payload = new TimerStartedPayload
            {
                TaskId = "task-1",
                ProjectId = "project-1",
                StartTime = DateTime.UtcNow
            }
        };
        await _eventStore.SaveEventAsync(@event);

        var failureResponse = new SyncBatchResponse
        {
            SuccessfulEventIds = new List<string>(),
            FailedEventIds = new List<string> { @event.EventId }
        };

        SetupHttpResponse(HttpStatusCode.OK, failureResponse);

        var syncService = new SyncService(_eventStore, _context, _httpClient, _mockProjectionService.Object, _mockAuthService.Object);

        // Act
        var result = await syncService.SyncAsync();

        // Assert
        Assert.False(result.Success);
        Assert.Equal(0, result.SyncedCount);
        Assert.Equal(1, result.FailedCount);

        var attempt = await _context.SyncAttempts.FirstOrDefaultAsync(a => a.EventId == @event.EventId);
        Assert.NotNull(attempt);
        Assert.Equal(1, attempt.AttemptCount);
        Assert.NotNull(attempt.NextRetry);
    }

    [Fact]
    public async Task SyncAsync_RetryLogic_UsesExponentialBackoff()
    {
        // Arrange
        var @event = new TimerStartedEvent
        {
            DeviceId = "device-1",
            Payload = new TimerStartedPayload { TaskId = "task-1", ProjectId = "project-1", StartTime = DateTime.UtcNow }
        };
        await _eventStore.SaveEventAsync(@event);

        var failureResponse = new SyncBatchResponse
        {
            SuccessfulEventIds = new List<string>(),
            FailedEventIds = new List<string> { @event.EventId }
        };

        SetupHttpResponse(HttpStatusCode.OK, failureResponse);

        var syncService = new SyncService(_eventStore, _context, _httpClient, _mockProjectionService.Object, _mockAuthService.Object);

        // Act - First attempt
        var beforeFirstAttempt = DateTime.UtcNow;
        await syncService.SyncAsync();
        var attempt1 = await _context.SyncAttempts.FirstAsync(a => a.EventId == @event.EventId);

        // Verify first retry is scheduled for 30 seconds later
        Assert.Equal(1, attempt1.AttemptCount);
        Assert.NotNull(attempt1.NextRetry);
        var expectedFirstRetry = beforeFirstAttempt.AddSeconds(30);
        Assert.True(Math.Abs((attempt1.NextRetry.Value - expectedFirstRetry).TotalSeconds) < 2);

        // Act - Second attempt (simulate time passing)
        attempt1.NextRetry = DateTime.UtcNow.AddSeconds(-1);
        await _context.SaveChangesAsync();

        var beforeSecondAttempt = DateTime.UtcNow;
        await syncService.SyncAsync();
        var attempt2 = await _context.SyncAttempts.FirstAsync(a => a.EventId == @event.EventId);

        // Verify second retry is scheduled for 1 minute later
        Assert.Equal(2, attempt2.AttemptCount);
        Assert.NotNull(attempt2.NextRetry);
        var expectedSecondRetry = beforeSecondAttempt.AddMinutes(1);
        Assert.True(Math.Abs((attempt2.NextRetry.Value - expectedSecondRetry).TotalSeconds) < 2);
    }

    [Fact]
    public async Task SyncAsync_MaxRetriesReached_NoMoreRetries()
    {
        // Arrange
        var @event = new TimerStartedEvent
        {
            DeviceId = "device-1",
            Payload = new TimerStartedPayload { TaskId = "task-1", ProjectId = "project-1", StartTime = DateTime.UtcNow }
        };
        await _eventStore.SaveEventAsync(@event);

        // Create an attempt with 5 retries already
        var attempt = new SyncAttempt
        {
            EventId = @event.EventId,
            AttemptCount = 4,
            LastAttempt = DateTime.UtcNow.AddMinutes(-10),
            NextRetry = DateTime.UtcNow.AddSeconds(-1),
            ErrorMessage = "Previous error"
        };
        _context.SyncAttempts.Add(attempt);
        await _context.SaveChangesAsync();

        var failureResponse = new SyncBatchResponse
        {
            SuccessfulEventIds = new List<string>(),
            FailedEventIds = new List<string> { @event.EventId }
        };

        SetupHttpResponse(HttpStatusCode.OK, failureResponse);

        var syncService = new SyncService(_eventStore, _context, _httpClient, _mockProjectionService.Object, _mockAuthService.Object);

        // Act
        await syncService.SyncAsync();

        // Assert
        var updatedAttempt = await _context.SyncAttempts.FirstAsync(a => a.EventId == @event.EventId);
        Assert.Equal(5, updatedAttempt.AttemptCount);
        Assert.Null(updatedAttempt.NextRetry); // No more retries
    }

    [Fact]
    public async Task SyncAsync_NetworkError_HandlesGracefully()
    {
        // Arrange
        var @event = new TimerStartedEvent
        {
            DeviceId = "device-1",
            Payload = new TimerStartedPayload { TaskId = "task-1", ProjectId = "project-1", StartTime = DateTime.UtcNow }
        };
        await _eventStore.SaveEventAsync(@event);

        _mockHttpHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Network error"));

        var syncService = new SyncService(_eventStore, _context, _httpClient, _mockProjectionService.Object, _mockAuthService.Object);

        // Act
        var result = await syncService.SyncAsync();

        // Assert
        Assert.False(result.Success);
        Assert.NotNull(result.ErrorMessage);

        var syncState = await _context.SyncStates.FirstOrDefaultAsync();
        Assert.NotNull(syncState);
        Assert.Equal("failed", syncState.LastSyncStatus);
    }

    [Fact]
    public async Task SyncAsync_BatchesEvents_InGroupsOf50()
    {
        // Arrange - Create 75 events
        for (int i = 0; i < 75; i++)
        {
            var @event = new TimerStartedEvent
            {
                DeviceId = "device-1",
                Payload = new TimerStartedPayload
                {
                    TaskId = $"task-{i}",
                    ProjectId = "project-1",
                    StartTime = DateTime.UtcNow
                }
            };
            await _eventStore.SaveEventAsync(@event);
        }

        var callCount = 0;
        _mockHttpHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Post),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync((HttpRequestMessage req, CancellationToken ct) =>
            {
                callCount++;
                var successResponse = new SyncBatchResponse
                {
                    SuccessfulEventIds = new List<string>(),
                    FailedEventIds = new List<string>()
                };
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(successResponse)
                };
            });

        var syncService = new SyncService(_eventStore, _context, _httpClient, _mockProjectionService.Object, _mockAuthService.Object);

        // Act
        await syncService.SyncAsync();

        // Assert - Should have made 2 calls (50 + 25)
        Assert.Equal(2, callCount);
    }

    [Fact]
    public async Task ForceSyncAsync_ClearsRetrySchedules()
    {
        // Arrange
        var @event = new TimerStartedEvent
        {
            DeviceId = "device-1",
            Payload = new TimerStartedPayload { TaskId = "task-1", ProjectId = "project-1", StartTime = DateTime.UtcNow }
        };
        await _eventStore.SaveEventAsync(@event);

        var attempt = new SyncAttempt
        {
            EventId = @event.EventId,
            AttemptCount = 2,
            LastAttempt = DateTime.UtcNow.AddMinutes(-5),
            NextRetry = DateTime.UtcNow.AddHours(1), // Far in the future
            ErrorMessage = "Error"
        };
        _context.SyncAttempts.Add(attempt);
        await _context.SaveChangesAsync();

        var successResponse = new SyncBatchResponse
        {
            SuccessfulEventIds = new List<string> { @event.EventId },
            FailedEventIds = new List<string>()
        };

        SetupHttpResponse(HttpStatusCode.OK, successResponse);

        var syncService = new SyncService(_eventStore, _context, _httpClient, _mockProjectionService.Object, _mockAuthService.Object);

        // Act
        var result = await syncService.ForceSyncAsync();

        // Assert
        Assert.True(result.Success);
        var remainingAttempts = await _context.SyncAttempts.CountAsync();
        Assert.Equal(0, remainingAttempts);
    }

    [Fact]
    public async Task GetSyncStatusAsync_ReturnsCorrectStatus()
    {
        // Arrange
        var @event = new TimerStartedEvent
        {
            DeviceId = "device-1",
            Payload = new TimerStartedPayload { TaskId = "task-1", ProjectId = "project-1", StartTime = DateTime.UtcNow }
        };
        await _eventStore.SaveEventAsync(@event);

        var syncState = new SyncState
        {
            Id = 1,
            LastSyncTimestamp = DateTime.UtcNow.AddMinutes(-5),
            LastSyncStatus = "partial",
            FailedEventsCount = 1
        };
        _context.SyncStates.Add(syncState);
        await _context.SaveChangesAsync();

        var syncService = new SyncService(_eventStore, _context, _httpClient, _mockProjectionService.Object, _mockAuthService.Object);

        // Act
        var status = await syncService.GetSyncStatusAsync();

        // Assert
        Assert.Equal("partial", status.LastSyncStatus);
        Assert.Equal(1, status.PendingEventsCount);
        Assert.Equal(1, status.FailedEventsCount);
        Assert.NotNull(status.LastSyncTimestamp);
    }

    [Fact]
    public async Task GetPendingEventsCountAsync_ReturnsCorrectCount()
    {
        // Arrange
        var event1 = new TimerStartedEvent
        {
            DeviceId = "device-1",
            Payload = new TimerStartedPayload { TaskId = "task-1", ProjectId = "project-1", StartTime = DateTime.UtcNow }
        };
        var event2 = new TimerStartedEvent
        {
            DeviceId = "device-1",
            Payload = new TimerStartedPayload { TaskId = "task-2", ProjectId = "project-1", StartTime = DateTime.UtcNow }
        };

        await _eventStore.SaveEventAsync(event1);
        var saved2 = await _eventStore.SaveEventAsync(event2);

        // Mark one as synced
        saved2.SyncedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var syncService = new SyncService(_eventStore, _context, _httpClient, _mockProjectionService.Object, _mockAuthService.Object);

        // Act
        var count = await syncService.GetPendingEventsCountAsync();

        // Assert
        Assert.Equal(1, count);
    }

    private void SetupHttpResponse<T>(HttpStatusCode statusCode, T responseContent)
    {
        _mockHttpHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(statusCode)
            {
                Content = JsonContent.Create(responseContent)
            });
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
        _httpClient.Dispose();
    }
}
