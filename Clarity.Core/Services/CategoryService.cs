using Clarity.Core.Data;
using Clarity.Core.Events;
using Clarity.Core.Events.Payloads;
using Clarity.Core.Interfaces;
using Clarity.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Clarity.Core.Services;

public class CategoryService : ICategoryService
{
    private readonly IEventStore _eventStore;
    private readonly IProjectionService _projectionService;
    private readonly IRepository<Project> _projectRepository;
    private readonly IRepository<Tag> _tagRepository;
    private readonly ClarityDbContext _context;

    public CategoryService(
        IEventStore eventStore,
        IProjectionService projectionService,
        IRepository<Project> projectRepository,
        IRepository<Tag> tagRepository,
        ClarityDbContext context)
    {
        _eventStore = eventStore;
        _projectionService = projectionService;
        _projectRepository = projectRepository;
        _tagRepository = tagRepository;
        _context = context;
    }

    public async Task CategorizeTaskAsync(string taskId, string projectId, List<string> tagIds)
    {
        var project = await _projectRepository.GetByIdAsync(projectId);
        if (project == null)
        {
            throw new ArgumentException($"Project with ID {projectId} not found.");
        }

        var categorizeEvent = new TaskCategorizedEvent
        {
            DeviceId = Environment.MachineName,
            Payload = new TaskCategorizedPayload
            {
                TaskId = taskId,
                ProjectId = projectId,
                TagIds = tagIds
            }
        };

        await _eventStore.SaveEventAsync(categorizeEvent);
        var persistedEvent = (await _eventStore.GetEventsByTypeAsync(nameof(TaskCategorizedEvent))).Last();
        await _projectionService.ApplyEventAsync(persistedEvent);
    }

    public async Task RecategorizeTaskAsync(string taskId, string newProjectId, List<string> newTagIds)
    {
        var taskView = await _projectionService.GetTaskViewAsync(taskId);
        if (taskView == null)
        {
            throw new ArgumentException($"Task with ID {taskId} not found.");
        }

        var project = await _projectRepository.GetByIdAsync(newProjectId);
        if (project == null)
        {
            throw new ArgumentException($"Project with ID {newProjectId} not found.");
        }

        var recategorizeEvent = new TaskRecategorizedEvent
        {
            DeviceId = Environment.MachineName,
            Payload = new TaskRecategorizedPayload
            {
                TaskId = taskId,
                OldProjectId = taskView.ProjectId,
                NewProjectId = newProjectId,
                OldTagIds = taskView.TagIds,
                NewTagIds = newTagIds
            }
        };

        await _eventStore.SaveEventAsync(recategorizeEvent);
        var persistedEvent = (await _eventStore.GetEventsByTypeAsync(nameof(TaskRecategorizedEvent))).Last();
        await _projectionService.ApplyEventAsync(persistedEvent);
    }

    public async Task<IEnumerable<Project>> GetProjectHierarchyAsync()
    {
        return await _context.Projects
            .Include(p => p.Parent)
            .Include(p => p.Children)
            .OrderBy(p => p.Level)
            .ThenBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<Project> CreateProjectAsync(string name, string? parentId = null, int level = 0)
    {
        if (level < 0 || level > 2)
        {
            throw new ArgumentException("Project level must be between 0 and 2 (Area/Project/Task).");
        }

        if (level > 0 && string.IsNullOrEmpty(parentId))
        {
            throw new ArgumentException("Parent project is required for levels 1 and 2.");
        }

        if (!string.IsNullOrEmpty(parentId))
        {
            var parent = await _projectRepository.GetByIdAsync(parentId);
            if (parent == null)
            {
                throw new ArgumentException($"Parent project with ID {parentId} not found.");
            }

            if (parent.Level != level - 1)
            {
                throw new ArgumentException($"Invalid hierarchy: parent level must be {level - 1} for child level {level}.");
            }
        }

        var project = new Project
        {
            ProjectId = Guid.NewGuid().ToString(),
            Name = name,
            ParentId = parentId,
            Level = level,
            CreatedAt = DateTime.UtcNow
        };

        return await _projectRepository.AddAsync(project);
    }

    public async Task<Tag> CreateTagAsync(string name, string color)
    {
        var existingTag = await _context.Tags
            .FirstOrDefaultAsync(t => t.Name == name);

        if (existingTag != null)
        {
            throw new InvalidOperationException($"Tag with name '{name}' already exists.");
        }

        var tag = new Tag
        {
            TagId = Guid.NewGuid().ToString(),
            Name = name,
            Color = color
        };

        return await _tagRepository.AddAsync(tag);
    }

    public async Task<IEnumerable<Tag>> GetAllTagsAsync()
    {
        return await _tagRepository.GetAllAsync();
    }
}
