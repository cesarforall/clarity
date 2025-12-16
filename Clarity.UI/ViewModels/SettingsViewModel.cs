using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Clarity.Core.Interfaces;
using Clarity.Core.Models;
using System.Collections.ObjectModel;

namespace Clarity.UI.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly IAuthService _authService;
    private readonly ISyncService _syncService;
    private readonly ICategoryService _categoryService;
    private readonly IRepository<PomodoroConfig> _pomodoroRepository;
    private readonly IRepository<Project> _projectRepository;
    private readonly IRepository<Tag> _tagRepository;

    [ObservableProperty]
    private bool _isAuthenticated;

    [ObservableProperty]
    private string? _userEmail;

    [ObservableProperty]
    private string _syncStatus = "Unknown";

    [ObservableProperty]
    private string _lastSyncTime = "Never";

    [ObservableProperty]
    private int _pendingEventsCount;

    [ObservableProperty]
    private int _workDuration = 25;

    [ObservableProperty]
    private int _shortBreak = 5;

    [ObservableProperty]
    private int _longBreak = 15;

    [ObservableProperty]
    private int _sessionsUntilLong = 4;

    [ObservableProperty]
    private ObservableCollection<Project> _projects = new();

    [ObservableProperty]
    private ObservableCollection<Tag> _tags = new();

    public SettingsViewModel(
        IAuthService authService,
        ISyncService syncService,
        ICategoryService categoryService,
        IRepository<PomodoroConfig> pomodoroRepository,
        IRepository<Project> projectRepository,
        IRepository<Tag> tagRepository)
    {
        _authService = authService;
        _syncService = syncService;
        _categoryService = categoryService;
        _pomodoroRepository = pomodoroRepository;
        _projectRepository = projectRepository;
        _tagRepository = tagRepository;
    }

    public async Task LoadDataAsync()
    {
        await LoadAuthenticationStatusAsync();
        await LoadSyncStatusAsync();
        await LoadPomodoroConfigAsync();
        await LoadProjectsAsync();
        await LoadTagsAsync();
    }

    private async Task LoadAuthenticationStatusAsync()
    {
        try
        {
            IsAuthenticated = await _authService.IsAuthenticatedAsync();
            if (IsAuthenticated)
            {
                var userInfo = await _authService.GetUserInfoAsync();
                UserEmail = userInfo?.Email ?? "Unknown user";
            }
            else
            {
                UserEmail = null;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading auth status: {ex.Message}");
            IsAuthenticated = false;
            UserEmail = null;
        }
    }

    private async Task LoadSyncStatusAsync()
    {
        try
        {
            var status = await _syncService.GetSyncStatusAsync();
            PendingEventsCount = status.PendingEventsCount;

            SyncStatus = status.LastSyncStatus switch
            {
                "success" => "Synchronized",
                "partial" => "Partially synchronized",
                "failed" => "Sync failed",
                _ => "Not synchronized"
            };

            if (status.LastSyncTimestamp.HasValue)
            {
                var elapsed = DateTime.UtcNow - status.LastSyncTimestamp.Value;
                if (elapsed.TotalMinutes < 1)
                    LastSyncTime = "Just now";
                else if (elapsed.TotalMinutes < 60)
                    LastSyncTime = $"{(int)elapsed.TotalMinutes} min ago";
                else if (elapsed.TotalHours < 24)
                    LastSyncTime = $"{(int)elapsed.TotalHours} hours ago";
                else
                    LastSyncTime = $"{(int)elapsed.TotalDays} days ago";
            }
            else
            {
                LastSyncTime = "Never";
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading sync status: {ex.Message}");
            SyncStatus = "Unknown";
            LastSyncTime = "Never";
            PendingEventsCount = 0;
        }
    }

    private async Task LoadPomodoroConfigAsync()
    {
        try
        {
            var configs = await _pomodoroRepository.GetAllAsync();
            var activeConfig = configs.FirstOrDefault(c => c.IsActive);

            if (activeConfig != null)
            {
                WorkDuration = activeConfig.WorkDuration;
                ShortBreak = activeConfig.ShortBreak;
                LongBreak = activeConfig.LongBreak;
                SessionsUntilLong = activeConfig.SessionsUntilLong;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading pomodoro config: {ex.Message}");
        }
    }

    private async Task LoadProjectsAsync()
    {
        try
        {
            var projects = await _categoryService.GetProjectHierarchyAsync();
            Projects.Clear();
            foreach (var project in projects)
            {
                Projects.Add(project);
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
            Tags.Clear();
            foreach (var tag in tags)
            {
                Tags.Add(tag);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading tags: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        try
        {
            var result = await _authService.LoginAsync();
            if (result.Success)
            {
                await LoadAuthenticationStatusAsync();
                await LoadSyncStatusAsync();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error during login: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task LogoutAsync()
    {
        try
        {
            await _authService.LogoutAsync();
            await LoadAuthenticationStatusAsync();
            await LoadSyncStatusAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error during logout: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task SyncNowAsync()
    {
        try
        {
            SyncStatus = "Synchronizing...";
            var result = await _syncService.SyncAsync();
            await LoadSyncStatusAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error during sync: {ex.Message}");
            SyncStatus = "Sync failed";
        }
    }

    [RelayCommand]
    private async Task SavePomodoroConfigAsync()
    {
        try
        {
            var configs = await _pomodoroRepository.GetAllAsync();

            // Deactivate all existing configs
            foreach (var config in configs)
            {
                config.IsActive = false;
                await _pomodoroRepository.UpdateAsync(config);
            }

            // Create new active config
            var newConfig = new PomodoroConfig
            {
                WorkDuration = WorkDuration,
                ShortBreak = ShortBreak,
                LongBreak = LongBreak,
                SessionsUntilLong = SessionsUntilLong,
                IsActive = true
            };

            await _pomodoroRepository.AddAsync(newConfig);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving pomodoro config: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task AddProjectAsync()
    {
        try
        {
            // TODO: Show dialog to get project name
            var projectName = await Application.Current?.MainPage?.DisplayPromptAsync(
                "New Project",
                "Enter project name:",
                "Create",
                "Cancel");

            if (string.IsNullOrWhiteSpace(projectName))
                return;

            await _categoryService.CreateProjectAsync(projectName);
            await LoadProjectsAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error adding project: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task EditProjectAsync(Project project)
    {
        try
        {
            var newName = await Application.Current?.MainPage?.DisplayPromptAsync(
                "Edit Project",
                "Enter new name:",
                "Save",
                "Cancel",
                initialValue: project.Name);

            if (string.IsNullOrWhiteSpace(newName) || newName == project.Name)
                return;

            project.Name = newName;
            await _projectRepository.UpdateAsync(project);
            await LoadProjectsAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error editing project: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task DeleteProjectAsync(Project project)
    {
        try
        {
            var confirm = await Application.Current?.MainPage?.DisplayAlert(
                "Delete Project",
                $"Are you sure you want to delete '{project.Name}'?",
                "Delete",
                "Cancel");

            if (confirm != true)
                return;

            await _projectRepository.DeleteAsync(project.ProjectId);
            await LoadProjectsAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error deleting project: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task AddTagAsync()
    {
        try
        {
            var tagName = await Application.Current?.MainPage?.DisplayPromptAsync(
                "New Tag",
                "Enter tag name:",
                "Create",
                "Cancel");

            if (string.IsNullOrWhiteSpace(tagName))
                return;

            await _categoryService.CreateTagAsync(tagName, "#808080");
            await LoadTagsAsync();

            await Application.Current?.MainPage?.DisplayAlert(
                "Success",
                $"Tag '{tagName}' created successfully.",
                "OK");
        }
        catch (InvalidOperationException ex)
        {
            // Tag already exists
            await Application.Current?.MainPage?.DisplayAlert(
                "Error",
                ex.Message,
                "OK");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error adding tag: {ex.Message}");
            await Application.Current?.MainPage?.DisplayAlert(
                "Error",
                $"Failed to create tag: {ex.Message}",
                "OK");
        }
    }

    [RelayCommand]
    private async Task EditTagAsync(Tag tag)
    {
        try
        {
            var newName = await Application.Current?.MainPage?.DisplayPromptAsync(
                "Edit Tag",
                "Enter new name:",
                "Save",
                "Cancel",
                initialValue: tag.Name);

            if (string.IsNullOrWhiteSpace(newName) || newName == tag.Name)
                return;

            tag.Name = newName;
            await _tagRepository.UpdateAsync(tag);
            await LoadTagsAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error editing tag: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task DeleteTagAsync(Tag tag)
    {
        try
        {
            var confirm = await Application.Current?.MainPage?.DisplayAlert(
                "Delete Tag",
                $"Are you sure you want to delete '{tag.Name}'?",
                "Delete",
                "Cancel");

            if (confirm != true)
                return;

            await _tagRepository.DeleteAsync(tag.TagId);
            await LoadTagsAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error deleting tag: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task ExportDataAsync()
    {
        try
        {
            await Application.Current?.MainPage?.DisplayAlert(
                "Export Data",
                "Export functionality will be implemented soon.",
                "OK");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error exporting data: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task DeleteAccountAsync()
    {
        try
        {
            var confirm = await Application.Current?.MainPage?.DisplayAlert(
                "Delete Account",
                "This will delete all local data and sign you out. This action cannot be undone. Are you sure?",
                "Delete",
                "Cancel");

            if (confirm != true)
                return;

            // TODO: Implement account deletion
            // - Clear all local SQLite data
            // - Clear SecureStorage
            // - Sign out
            await Application.Current?.MainPage?.DisplayAlert(
                "Delete Account",
                "Account deletion will be implemented soon.",
                "OK");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error deleting account: {ex.Message}");
        }
    }
}
