using Clarity.Core.Data;
using Clarity.Core.Events;
using Clarity.Core.Events.Payloads;
using Clarity.Core.Interfaces;
using Clarity.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Clarity.Core.Services;

public class PomodoroService : IPomodoroService
{
    private readonly IEventStore _eventStore;
    private readonly IProjectionService _projectionService;
    private readonly ClarityDbContext _context;
    private ActivePomodoro? _activePomodoro;
    private int _completedWorkSessions = 0;

    public PomodoroService(
        IEventStore eventStore,
        IProjectionService projectionService,
        ClarityDbContext context)
    {
        _eventStore = eventStore;
        _projectionService = projectionService;
        _context = context;
    }

    public async Task<string> StartPomodoroAsync(PomodoroType type, string? projectId = null, List<string>? tagIds = null)
    {
        if (_activePomodoro != null)
        {
            throw new InvalidOperationException("There is already an active Pomodoro session.");
        }

        var config = await GetActiveConfigAsync();
        if (config == null)
        {
            throw new InvalidOperationException("No active Pomodoro configuration found.");
        }

        var sessionId = Guid.NewGuid().ToString();
        var taskId = Guid.NewGuid().ToString();
        var startTime = DateTime.UtcNow;

        var duration = type switch
        {
            PomodoroType.Work => TimeSpan.FromMinutes(config.WorkDuration),
            PomodoroType.ShortBreak => TimeSpan.FromMinutes(config.ShortBreak),
            PomodoroType.LongBreak => TimeSpan.FromMinutes(config.LongBreak),
            _ => TimeSpan.FromMinutes(config.WorkDuration)
        };

        var sessionNumber = type == PomodoroType.Work ? _completedWorkSessions + 1 : 0;

        if (type == PomodoroType.Work && !string.IsNullOrEmpty(projectId))
        {
            var timerEvent = new TimerStartedEvent
            {
                DeviceId = Environment.MachineName,
                Payload = new TimerStartedPayload
                {
                    TaskId = taskId,
                    ProjectId = projectId,
                    StartTime = startTime
                }
            };
            await _eventStore.SaveEventAsync(timerEvent);
        }

        _activePomodoro = new ActivePomodoro
        {
            SessionId = sessionId,
            TaskId = taskId,
            Type = type,
            StartTime = startTime,
            SessionNumber = sessionNumber,
            Duration = duration
        };

        return sessionId;
    }

    public async Task CompletePomodoroAsync(string sessionId)
    {
        if (_activePomodoro == null || _activePomodoro.SessionId != sessionId)
        {
            throw new InvalidOperationException("No active Pomodoro session found with the specified ID.");
        }

        var completedEvent = new PomodoroCompletedEvent
        {
            DeviceId = Environment.MachineName,
            Payload = new PomodoroCompletedPayload
            {
                TaskId = _activePomodoro.TaskId,
                SessionNumber = _activePomodoro.SessionNumber,
                Duration = _activePomodoro.Duration
            }
        };

        await _eventStore.SaveEventAsync(completedEvent);
        var persistedEvent = (await _eventStore.GetEventsByTypeAsync(nameof(PomodoroCompletedEvent))).Last();
        await _projectionService.ApplyEventAsync(persistedEvent);

        if (_activePomodoro.Type == PomodoroType.Work)
        {
            _completedWorkSessions++;
        }

        _activePomodoro = null;
    }

    public async Task InterruptPomodoroAsync(string sessionId, string reason)
    {
        if (_activePomodoro == null || _activePomodoro.SessionId != sessionId)
        {
            throw new InvalidOperationException("No active Pomodoro session found with the specified ID.");
        }

        var elapsedTime = DateTime.UtcNow - _activePomodoro.StartTime;

        var interruptedEvent = new PomodoroInterruptedEvent
        {
            DeviceId = Environment.MachineName,
            Payload = new PomodoroInterruptedPayload
            {
                TaskId = _activePomodoro.TaskId,
                SessionNumber = _activePomodoro.SessionNumber,
                CompletedDuration = elapsedTime,
                Reason = reason
            }
        };

        await _eventStore.SaveEventAsync(interruptedEvent);
        var persistedEvent = (await _eventStore.GetEventsByTypeAsync(nameof(PomodoroInterruptedEvent))).Last();
        await _projectionService.ApplyEventAsync(persistedEvent);

        _activePomodoro = null;
    }

    public Task<ActivePomodoro?> GetActivePomodoroAsync()
    {
        return Task.FromResult(_activePomodoro);
    }

    public async Task<PomodoroConfig?> GetActiveConfigAsync()
    {
        return await _context.PomodoroConfigs
            .FirstOrDefaultAsync(c => c.IsActive);
    }
}
