using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Clarity.Core.Data;
using Clarity.Core.Interfaces;
using Clarity.Core.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.ObjectModel;
using System.Globalization;

namespace Clarity.UI.ViewModels;

public partial class HistoryViewModel : ObservableObject
{
    private readonly ClarityDbContext _context;
    private readonly ICategoryService _categoryService;
    private readonly IRepository<Project> _projectRepository;
    private readonly IRepository<Tag> _tagRepository;

    [ObservableProperty]
    private ObservableCollection<Project> _allProjects = new();

    [ObservableProperty]
    private ObservableCollection<Tag> _allTags = new();

    [ObservableProperty]
    private Project? _filterProject;

    [ObservableProperty]
    private ObservableCollection<Tag> _filterTags = new();

    [ObservableProperty]
    private string _filterRange = "Última semana";

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private ObservableCollection<TaskGroup> _groupedTasks = new();

    public List<string> RangeOptions { get; } = new()
    {
        "Hoy",
        "Última semana",
        "Último mes",
        "Personalizado"
    };

    public HistoryViewModel(
        ClarityDbContext context,
        ICategoryService categoryService,
        IRepository<Project> projectRepository,
        IRepository<Tag> tagRepository)
    {
        _context = context;
        _categoryService = categoryService;
        _projectRepository = projectRepository;
        _tagRepository = tagRepository;
    }

    public async Task LoadDataAsync()
    {
        try
        {
            // Load all projects and tags
            var projects = await _projectRepository.GetAllAsync();
            AllProjects = new ObservableCollection<Project>(projects);

            var tags = await _tagRepository.GetAllAsync();
            AllTags = new ObservableCollection<Tag>(tags);

            // Apply default filter (last week)
            await ApplyFiltersAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading history data: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task ApplyFiltersAsync()
    {
        try
        {
            // Calculate date range
            var (startDate, endDate) = GetDateRange();

            // Query TasksView from database
            var query = _context.TasksViews
                .Where(t => t.LastModified >= startDate && t.LastModified <= endDate);

            // Apply project filter
            if (FilterProject != null)
            {
                query = query.Where(t => t.ProjectId == FilterProject.ProjectId);
            }

            // Apply tag filters
            if (FilterTags.Any())
            {
                var filterTagIds = FilterTags.Select(t => t.TagId).ToList();
                query = query.Where(t => t.TagIds.Any(tagId => filterTagIds.Contains(tagId)));
            }

            // Apply search text filter
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var searchLower = SearchText.ToLower();
                query = query.Where(t => t.Description != null && t.Description.ToLower().Contains(searchLower));
            }

            // Execute query
            var tasksViews = await query.ToListAsync();

            // Load related data and transform to HistoryTaskItem
            var historyTasks = new List<HistoryTaskItem>();

            foreach (var taskView in tasksViews)
            {
                // Get project name
                var project = await _projectRepository.GetByIdAsync(taskView.ProjectId);

                // Get tag names
                var taskTags = new List<string>();
                foreach (var tagId in taskView.TagIds)
                {
                    var tag = await _tagRepository.GetByIdAsync(tagId);
                    if (tag != null)
                    {
                        taskTags.Add(tag.Name);
                    }
                }

                // Get start time from events
                var startTime = await GetTaskStartTimeAsync(taskView.TaskId);

                historyTasks.Add(new HistoryTaskItem
                {
                    TaskId = taskView.TaskId,
                    Description = taskView.Description ?? "Sin descripción",
                    Duration = taskView.TotalDuration,
                    ProjectName = project?.Name,
                    TagNames = taskTags.Any() ? string.Join(", ", taskTags) : "Sin tags",
                    StartTime = startTime,
                    LastModified = taskView.LastModified,
                    ProjectId = taskView.ProjectId,
                    TagIds = taskView.TagIds
                });
            }

            // Group by date
            var grouped = historyTasks
                .OrderByDescending(t => t.LastModified)
                .GroupBy(t => t.LastModified.Date)
                .Select(g => new TaskGroup
                {
                    Date = FormatDateHeader(g.Key),
                    Tasks = new ObservableCollection<HistoryTaskItem>(g)
                })
                .ToList();

            GroupedTasks = new ObservableCollection<TaskGroup>(grouped);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error applying filters: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task ClearFiltersAsync()
    {
        FilterProject = null;
        FilterTags.Clear();
        FilterRange = "Última semana";
        SearchText = string.Empty;
        await ApplyFiltersAsync();
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        await ApplyFiltersAsync();
    }

    [RelayCommand]
    private async Task EditTaskAsync(HistoryTaskItem task)
    {
        try
        {
            var newDescription = await Application.Current?.MainPage?.DisplayPromptAsync(
                "Editar Tarea",
                "Descripción:",
                initialValue: task.Description);

            if (!string.IsNullOrWhiteSpace(newDescription) && newDescription != task.Description)
            {
                // Create TaskRecategorized event with updated description
                // This would require updating the event sourcing system to handle description changes
                // For now, we'll just show a message
                await Application.Current?.MainPage?.DisplayAlert(
                    "Información",
                    "La edición de descripción requiere crear un evento TaskRecategorized. Implementación pendiente.",
                    "OK");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error editing task: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task DeleteTaskAsync(HistoryTaskItem task)
    {
        try
        {
            var confirm = await Application.Current?.MainPage?.DisplayAlert(
                "Confirmar",
                "¿Está seguro de eliminar esta tarea?",
                "Eliminar",
                "Cancelar");

            if (confirm == true)
            {
                // Soft delete: mark all events for this task as deleted
                var events = await _context.TimeTrackingEvents
                    .Where(e => e.Payload.Contains(task.TaskId))
                    .ToListAsync();

                // For now, we'll just remove from the view
                // In a full implementation, you'd create a TaskDeleted event
                await Application.Current?.MainPage?.DisplayAlert(
                    "Información",
                    "La eliminación de tareas requiere manejo de eventos. Implementación pendiente.",
                    "OK");

                // Refresh the list
                await ApplyFiltersAsync();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error deleting task: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task RecategorizeTaskAsync(HistoryTaskItem task)
    {
        try
        {
            // Show project picker
            var projectNames = AllProjects.Select(p => p.Name).ToArray();
            var selectedProject = await Application.Current?.MainPage?.DisplayActionSheet(
                "Seleccionar Proyecto",
                "Cancelar",
                null,
                projectNames);

            if (selectedProject != null && selectedProject != "Cancelar")
            {
                var project = AllProjects.FirstOrDefault(p => p.Name == selectedProject);
                if (project != null)
                {
                    // For tags, we'll use a simple prompt for now
                    // In a full implementation, you'd show a multi-select dialog
                    var tagNamesInput = await Application.Current?.MainPage?.DisplayPromptAsync(
                        "Tags",
                        "Ingrese los nombres de tags separados por coma:",
                        initialValue: task.TagNames);

                    if (tagNamesInput != null)
                    {
                        var tagNames = tagNamesInput.Split(',')
                            .Select(t => t.Trim())
                            .Where(t => !string.IsNullOrEmpty(t))
                            .ToList();

                        var tagIds = new List<string>();
                        foreach (var tagName in tagNames)
                        {
                            var tag = AllTags.FirstOrDefault(t => t.Name.Equals(tagName, StringComparison.OrdinalIgnoreCase));
                            if (tag != null)
                            {
                                tagIds.Add(tag.TagId);
                            }
                        }

                        // Call the category service
                        await _categoryService.RecategorizeTaskAsync(task.TaskId, project.ProjectId, tagIds);

                        await Application.Current?.MainPage?.DisplayAlert(
                            "Éxito",
                            "Tarea recategorizada correctamente.",
                            "OK");

                        // Refresh the list
                        await ApplyFiltersAsync();
                    }
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error recategorizing task: {ex.Message}");
            await Application.Current?.MainPage?.DisplayAlert(
                "Error",
                $"No se pudo recategorizar la tarea: {ex.Message}",
                "OK");
        }
    }

    private (DateTime startDate, DateTime endDate) GetDateRange()
    {
        var now = DateTime.Now;
        var today = now.Date;

        return FilterRange switch
        {
            "Hoy" => (today, today.AddDays(1).AddSeconds(-1)),
            "Última semana" => (today.AddDays(-7), now),
            "Último mes" => (today.AddMonths(-1), now),
            "Personalizado" => (DateTime.MinValue, DateTime.MaxValue), // TODO: Implement custom date picker
            _ => (today.AddDays(-7), now)
        };
    }

    private string FormatDateHeader(DateTime date)
    {
        var today = DateTime.Today;
        var yesterday = today.AddDays(-1);

        if (date.Date == today)
            return "Hoy";
        else if (date.Date == yesterday)
            return "Ayer";
        else
            return date.ToString("dd MMM yyyy", new CultureInfo("es-ES"));
    }

    private async Task<DateTime> GetTaskStartTimeAsync(string taskId)
    {
        try
        {
            // Get the first TaskStarted event for this task
            var startEvent = await _context.TimeTrackingEvents
                .Where(e => e.EventType == "TaskStarted" && e.Payload.Contains(taskId))
                .OrderBy(e => e.Timestamp)
                .FirstOrDefaultAsync();

            return startEvent?.Timestamp ?? DateTime.MinValue;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error getting task start time: {ex.Message}");
            return DateTime.MinValue;
        }
    }
}
