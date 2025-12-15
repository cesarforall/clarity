using Clarity.API.Data;
using Clarity.API.Models;
using Clarity.Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Clarity.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EventsController : ControllerBase
{
    private readonly ApiDbContext _dbContext;
    private readonly ILogger<EventsController> _logger;

    public EventsController(ApiDbContext dbContext, ILogger<EventsController> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    [HttpPost("sync")]
    public async Task<IActionResult> Sync([FromBody] SyncRequest request)
    {
        try
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { error = "User ID not found in token" });
            }

            var syncedCount = 0;
            var conflicts = new List<string>();

            foreach (var eventDto in request.Events)
            {
                // Check for duplicates
                var exists = await _dbContext.Events
                    .AnyAsync(e => e.EventId == eventDto.EventId);

                if (exists)
                {
                    conflicts.Add(eventDto.EventId);
                    continue;
                }

                // Create new event
                var timeTrackingEvent = new TimeTrackingEvent
                {
                    EventId = eventDto.EventId,
                    Timestamp = eventDto.Timestamp,
                    EventType = eventDto.EventType,
                    Payload = eventDto.PayloadJson,
                    DeviceId = eventDto.DeviceId,
                    SyncedAt = DateTime.UtcNow
                };

                _dbContext.Events.Add(timeTrackingEvent);

                // Link event to user
                var userEvent = new UserEvent
                {
                    UserId = userId,
                    EventId = eventDto.EventId
                };

                _dbContext.UserEvents.Add(userEvent);
                syncedCount++;
            }

            await _dbContext.SaveChangesAsync();

            _logger.LogInformation(
                "User {UserId} synced {SyncedCount} events with {ConflictCount} conflicts",
                userId, syncedCount, conflicts.Count);

            return Ok(new SyncResponse
            {
                SyncedCount = syncedCount,
                Conflicts = conflicts,
                ServerTimestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during event sync");
            return StatusCode(500, new { error = "An error occurred during sync" });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetEvents(
        [FromQuery] DateTime? after = null,
        [FromQuery] string? eventType = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 100)
    {
        try
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { error = "User ID not found in token" });
            }

            // Get user's event IDs
            var userEventIds = await _dbContext.UserEvents
                .Where(ue => ue.UserId == userId)
                .Select(ue => ue.EventId)
                .ToListAsync();

            // Query events
            var query = _dbContext.Events
                .Where(e => userEventIds.Contains(e.EventId));

            if (after.HasValue)
            {
                query = query.Where(e => e.Timestamp > after.Value);
            }

            if (!string.IsNullOrEmpty(eventType))
            {
                query = query.Where(e => e.EventType == eventType);
            }

            var totalCount = await query.CountAsync();
            var events = await query
                .OrderBy(e => e.Timestamp)
                .ThenBy(e => e.EventId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(e => new EventDto
                {
                    EventId = e.EventId,
                    Timestamp = e.Timestamp,
                    EventType = e.EventType,
                    PayloadJson = e.Payload,
                    DeviceId = e.DeviceId
                })
                .ToListAsync();

            return Ok(new
            {
                events,
                totalCount,
                page,
                pageSize,
                totalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving events");
            return StatusCode(500, new { error = "An error occurred while retrieving events" });
        }
    }
}
