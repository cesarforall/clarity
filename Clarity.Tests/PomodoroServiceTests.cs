using Clarity.Core.Data;
using Clarity.Core.Interfaces;
using Clarity.Core.Models;
using Clarity.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Clarity.Tests;

public class PomodoroServiceTests : IDisposable
{
    private readonly ClarityDbContext _context;
    private readonly IEventStore _eventStore;
    private readonly IProjectionService _projectionService;
    private readonly IPomodoroService _pomodoroService;

    public PomodoroServiceTests()
    {
        var options = new DbContextOptionsBuilder<ClarityDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ClarityDbContext(options);
        _context.Database.EnsureCreated();

        var config = new PomodoroConfig
        {
            ConfigId = Guid.NewGuid().ToString(),
            WorkDuration = 25,
            ShortBreak = 5,
            LongBreak = 15,
            SessionsUntilLong = 4,
            IsActive = true
        };
        _context.PomodoroConfigs.Add(config);
        _context.SaveChanges();

        var serializer = new EventSerializer();
        var repository = new Repository<TimeTrackingEvent>(_context);
        _eventStore = new EventStore(repository, _context, serializer);
        _projectionService = new ProjectionService(_context, _eventStore, serializer);
        _pomodoroService = new PomodoroService(_eventStore, _projectionService, _context);
    }

    [Fact]
    public async Task StartPomodoroAsync_ShouldCreateActivePomodoro()
    {
        var sessionId = await _pomodoroService.StartPomodoroAsync(PomodoroType.Work, "project-1");

        Assert.NotNull(sessionId);
        var activePomodoro = await _pomodoroService.GetActivePomodoroAsync();
        Assert.NotNull(activePomodoro);
        Assert.Equal(sessionId, activePomodoro.SessionId);
        Assert.Equal(PomodoroType.Work, activePomodoro.Type);
    }

    [Fact]
    public async Task CompletePomodoroAsync_ShouldCompleteSession()
    {
        var sessionId = await _pomodoroService.StartPomodoroAsync(PomodoroType.Work, "project-1");

        await _pomodoroService.CompletePomodoroAsync(sessionId);

        var activePomodoro = await _pomodoroService.GetActivePomodoroAsync();
        Assert.Null(activePomodoro);

        var events = await _eventStore.GetEventsByTypeAsync("PomodoroCompletedEvent");
        Assert.Single(events);
    }

    [Fact]
    public async Task InterruptPomodoroAsync_ShouldInterruptSession()
    {
        var sessionId = await _pomodoroService.StartPomodoroAsync(PomodoroType.Work, "project-1");
        await Task.Delay(100);

        await _pomodoroService.InterruptPomodoroAsync(sessionId, "Phone call");

        var activePomodoro = await _pomodoroService.GetActivePomodoroAsync();
        Assert.Null(activePomodoro);

        var events = await _eventStore.GetEventsByTypeAsync("PomodoroInterruptedEvent");
        Assert.Single(events);
    }

    [Fact]
    public async Task GetActiveConfigAsync_ShouldReturnActiveConfig()
    {
        var config = await _pomodoroService.GetActiveConfigAsync();

        Assert.NotNull(config);
        Assert.Equal(25, config.WorkDuration);
        Assert.Equal(5, config.ShortBreak);
        Assert.Equal(15, config.LongBreak);
    }

    [Fact]
    public async Task StartPomodoroAsync_WhenPomodoroActive_ShouldThrowException()
    {
        await _pomodoroService.StartPomodoroAsync(PomodoroType.Work);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _pomodoroService.StartPomodoroAsync(PomodoroType.Work));
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
