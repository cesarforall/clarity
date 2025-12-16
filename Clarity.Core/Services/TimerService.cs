using Clarity.Core.Events;
using Clarity.Core.Events.Payloads;
using Clarity.Core.Interfaces;

namespace Clarity.Core.Services;

public class TimerService : ITimerService
{
    private readonly IEventStore _eventStore;
    private readonly IProjectionService _projectionService;
    private ActiveTimer? _activeTimer;

    public TimerService(IEventStore eventStore, IProjectionService projectionService)
    {
        _eventStore = eventStore;
        _projectionService = projectionService;
    }

    public async Task<string> StartTimerAsync(string? projectId = null, List<string>? tagIds = null)
    {
        if (_activeTimer != null)
        {
            throw new InvalidOperationException("There is already an active timer. Stop it before starting a new one.");
        }

        var taskId = Guid.NewGuid().ToString();
        var startTime = DateTime.UtcNow;

        var timerEvent = new TimerStartedEvent
        {
            DeviceId = Environment.MachineName,
            Payload = new TimerStartedPayload
            {
                TaskId = taskId,
                ProjectId = projectId ?? string.Empty,
                StartTime = startTime
            }
        };

        await _eventStore.SaveEventAsync(timerEvent);

        _activeTimer = new ActiveTimer
        {
            TaskId = taskId,
            ProjectId = projectId,
            TagIds = tagIds ?? new List<string>(),
            StartTime = startTime,
            IsPaused = false
        };

        return taskId;
    }

    public async Task StopTimerAsync(string taskId, string? description = null, string? projectId = null, List<string>? tagIds = null)
    {
        if (_activeTimer == null || _activeTimer.TaskId != taskId)
        {
            throw new InvalidOperationException("No active timer found with the specified task ID.");
        }

        var endTime = DateTime.UtcNow;
        var duration = endTime - _activeTimer.StartTime;

        var timerEvent = new TimerStoppedEvent
        {
            DeviceId = Environment.MachineName,
            Payload = new TimerStoppedPayload
            {
                TaskId = taskId,
                EndTime = endTime,
                Duration = duration,
                Description = description
            }
        };

        await _eventStore.SaveEventAsync(timerEvent);
        var persistedEvent = (await _eventStore.GetEventsByTypeAsync(nameof(TimerStoppedEvent))).Last();
        await _projectionService.ApplyEventAsync(persistedEvent);

        // Create TaskCategorizedEvent if project or tags are provided
        if (!string.IsNullOrEmpty(projectId) || (tagIds != null && tagIds.Count > 0))
        {
            var categorizedEvent = new TaskCategorizedEvent
            {
                DeviceId = Environment.MachineName,
                Payload = new TaskCategorizedPayload
                {
                    TaskId = taskId,
                    ProjectId = projectId ?? string.Empty,
                    TagIds = tagIds ?? new List<string>()
                }
            };

            await _eventStore.SaveEventAsync(categorizedEvent);
            var persistedCategorizedEvent = (await _eventStore.GetEventsByTypeAsync(nameof(TaskCategorizedEvent))).Last();
            await _projectionService.ApplyEventAsync(persistedCategorizedEvent);
        }

        _activeTimer = null;
    }

    public Task<ActiveTimer?> GetActiveTimerAsync()
    {
        return Task.FromResult(_activeTimer);
    }

    public async Task PauseTimerAsync(string taskId)
    {
        if (_activeTimer == null || _activeTimer.TaskId != taskId)
        {
            throw new InvalidOperationException("No active timer found with the specified task ID.");
        }

        if (_activeTimer.IsPaused)
        {
            throw new InvalidOperationException("Timer is already paused.");
        }

        var pausedAt = DateTime.UtcNow;

        var pauseEvent = new TimerPausedEvent
        {
            DeviceId = Environment.MachineName,
            Payload = new TimerPausedPayload
            {
                TaskId = taskId,
                PausedAt = pausedAt
            }
        };

        await _eventStore.SaveEventAsync(pauseEvent);

        _activeTimer.IsPaused = true;
        _activeTimer.PausedAt = pausedAt;
    }

    public async Task ResumeTimerAsync(string taskId)
    {
        if (_activeTimer == null || _activeTimer.TaskId != taskId)
        {
            throw new InvalidOperationException("No active timer found with the specified task ID.");
        }

        if (!_activeTimer.IsPaused)
        {
            throw new InvalidOperationException("Timer is not paused.");
        }

        var resumedAt = DateTime.UtcNow;

        var resumeEvent = new TimerResumedEvent
        {
            DeviceId = Environment.MachineName,
            Payload = new TimerResumedPayload
            {
                TaskId = taskId,
                ResumedAt = resumedAt
            }
        };

        await _eventStore.SaveEventAsync(resumeEvent);

        _activeTimer.IsPaused = false;
        _activeTimer.PausedAt = null;
    }
}
