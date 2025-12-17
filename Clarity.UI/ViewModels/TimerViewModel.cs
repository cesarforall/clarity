using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Clarity.Core.Interfaces;
using Clarity.Core.Models;
using System.Collections.ObjectModel;

namespace Clarity.UI.ViewModels;

public partial class TimerViewModel : ObservableObject
{
    private readonly ITimerService _timerService;
    private readonly ICategoryService _categoryService;
    private readonly IRepository<Tag> _tagRepository;
    private readonly IRepository<TasksView> _tasksViewRepository;
    private IDispatcherTimer? _dispatcherTimer;
    private string? _currentTaskId;

    [ObservableProperty]
    private TimeSpan _elapsedTime;

    [ObservableProperty]
    private bool _isRunning;

    [ObservableProperty]
    private bool _isPaused;

    [ObservableProperty]
    private string _description = string.Empty;

    [ObservableProperty]
    private Project? _selectedProject;

    [ObservableProperty]
    private ObservableCollection<Tag> _selectedTags = new();

    [ObservableProperty]
    private ObservableCollection<Project> _availableProjects = new();

    [ObservableProperty]
    private ObservableCollection<Tag> _availableTags = new();

    [ObservableProperty]
    private string _todaySummary = string.Empty;

    [ObservableProperty]
    private string _weeklySummary = string.Empty;

    [ObservableProperty]
    private ObservableCollection<TaskSummary> _recentTasks = new();

    public TimerViewModel(
        ITimerService timerService,
        ICategoryService categoryService,
        IRepository<Tag> tagRepository,
        IRepository<TasksView> tasksViewRepository)
    {
        _timerService = timerService;
        _categoryService = categoryService;
        _tagRepository = tagRepository;
        _tasksViewRepository = tasksViewRepository;
    }

    public async Task LoadDataAsync()
    {
        await LoadProjectsAsync();
        await LoadTagsAsync();
        await UpdateSummariesAsync();
        await LoadRecentTasksAsync();
    }

    [RelayCommand]
    private async Task StartAsync()
    {
        if (IsRunning) return;

        try
        {
            var tagIds = SelectedTags.Select(t => t.TagId).ToList();
            _currentTaskId = await _timerService.StartTimerAsync(
                SelectedProject?.ProjectId,
                tagIds);

            StartDispatcherTimer();
            IsRunning = true;
            IsPaused = false;
            ElapsedTime = TimeSpan.Zero;
        }
        catch (Exception ex)
        {
            // Handle error - could show alert to user
            System.Diagnostics.Debug.WriteLine($"Error starting timer: {ex.Message}");
        }
    }

    [RelayCommand]
    private void Pause()
    {
        if (!IsRunning) return;

        StopDispatcherTimer();
        IsRunning = false;
        IsPaused = true;
    }

    [RelayCommand]
    private async Task StopAsync()
    {
        if (!IsRunning && !IsPaused) return;

        try
        {
            StopDispatcherTimer();

            if (_currentTaskId != null)
            {
                var tagIds = SelectedTags.Select(t => t.TagId).ToList();
                await _timerService.StopTimerAsync(
                    _currentTaskId,
                    Description,
                    SelectedProject?.ProjectId,
                    tagIds);
            }

            IsRunning = false;
            IsPaused = false;
            ElapsedTime = TimeSpan.Zero;
            Description = string.Empty;
            SelectedProject = null;
            SelectedTags.Clear();
            _currentTaskId = null;

            await UpdateSummariesAsync();
            await LoadRecentTasksAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error stopping timer: {ex.Message}");
        }
    }

    private void StartDispatcherTimer()
    {
        _dispatcherTimer = Application.Current?.Dispatcher.CreateTimer();
        if (_dispatcherTimer == null) return;

        _dispatcherTimer.Interval = TimeSpan.FromSeconds(1);
        _dispatcherTimer.Tick += (s, e) =>
        {
            ElapsedTime = ElapsedTime.Add(TimeSpan.FromSeconds(1));
        };
        _dispatcherTimer.Start();
    }

    private void StopDispatcherTimer()
    {
        if (_dispatcherTimer != null)
        {
            _dispatcherTimer.Stop();
            _dispatcherTimer = null;
        }
    }

    private async Task LoadProjectsAsync()
    {
        try
        {
            var projects = await _categoryService.GetProjectHierarchyAsync();
            AvailableProjects.Clear();
            foreach (var project in projects)
            {
                AvailableProjects.Add(project);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading projects: {ex.Message}");
        }
    }

    private async Task LoadTagsAsync()
    {
        try
        {
            var tags = await _tagRepository.GetAllAsync();
            AvailableTags.Clear();
            foreach (var tag in tags)
            {
                AvailableTags.Add(tag);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading tags: {ex.Message}");
        }
    }

    private async Task UpdateSummariesAsync()
    {
        try
        {
            var today = DateTime.Today;
            var weekAgo = today.AddDays(-7);

            var allTasks = await _tasksViewRepository.GetAllAsync();

            var todayTasks = allTasks.Where(t => t.LastModified.Date == today);
            var todayDuration = todayTasks.Sum(t => t.TotalDuration.TotalHours);
            TodaySummary = $"Today: {todayDuration:F2} hours";

            var weekTasks = allTasks.Where(t => t.LastModified.Date >= weekAgo);
            var weekDuration = weekTasks.Sum(t => t.TotalDuration.TotalHours);
            WeeklySummary = $"This week: {weekDuration:F2} hours";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error updating summaries: {ex.Message}");
            TodaySummary = "Today: 0.00 hours";
            WeeklySummary = "This week: 0.00 hours";
        }
    }

    private async Task LoadRecentTasksAsync()
    {
        try
        {
            var allTasks = await _tasksViewRepository.GetAllAsync();

            var taskSummaries = allTasks
                .Where(t => t.Status == Core.Models.TaskStatus.Completed)
                .OrderByDescending(t => t.LastModified)
                .Take(3)
                .Select(t => new TaskSummary
                {
                    TaskId = t.TaskId,
                    Description = t.Description ?? $"Task {t.TaskId.Substring(0, 8)}",
                    Duration = t.TotalDuration,
                    ProjectName = t.ProjectName,
                    LastModified = t.LastModified
                })
                .ToList();

            RecentTasks.Clear();
            foreach (var task in taskSummaries)
            {
                RecentTasks.Add(task);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading recent tasks: {ex.Message}");
        }
    }
}
