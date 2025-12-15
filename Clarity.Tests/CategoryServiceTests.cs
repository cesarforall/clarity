using Clarity.Core.Data;
using Clarity.Core.Interfaces;
using Clarity.Core.Models;
using Clarity.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Clarity.Tests;

public class CategoryServiceTests : IDisposable
{
    private readonly ClarityDbContext _context;
    private readonly IEventStore _eventStore;
    private readonly IProjectionService _projectionService;
    private readonly ICategoryService _categoryService;

    public CategoryServiceTests()
    {
        var options = new DbContextOptionsBuilder<ClarityDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ClarityDbContext(options);
        _context.Database.EnsureCreated();

        var serializer = new EventSerializer();
        var repository = new Repository<TimeTrackingEvent>(_context);
        _eventStore = new EventStore(repository, _context, serializer);
        _projectionService = new ProjectionService(_context, _eventStore, serializer);

        var projectRepository = new Repository<Project>(_context);
        var tagRepository = new Repository<Tag>(_context);
        _categoryService = new CategoryService(_eventStore, _projectionService, projectRepository, tagRepository, _context);
    }

    [Fact]
    public async Task CreateProjectAsync_WithValidLevel_ShouldCreateProject()
    {
        var project = await _categoryService.CreateProjectAsync("Area 1", null, 0);

        Assert.NotNull(project);
        Assert.Equal("Area 1", project.Name);
        Assert.Equal(0, project.Level);
        Assert.Null(project.ParentId);
    }

    [Fact]
    public async Task CreateProjectAsync_WithInvalidLevel_ShouldThrowException()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _categoryService.CreateProjectAsync("Invalid", null, 3));
    }

    [Fact]
    public async Task CreateProjectAsync_WithHierarchy_ShouldValidateParent()
    {
        var area = await _categoryService.CreateProjectAsync("Area 1", null, 0);

        var project = await _categoryService.CreateProjectAsync("Project 1", area.ProjectId, 1);

        Assert.NotNull(project);
        Assert.Equal(area.ProjectId, project.ParentId);
        Assert.Equal(1, project.Level);
    }

    [Fact]
    public async Task CreateProjectAsync_WithInvalidHierarchy_ShouldThrowException()
    {
        var area = await _categoryService.CreateProjectAsync("Area 1", null, 0);

        await Assert.ThrowsAsync<ArgumentException>(
            () => _categoryService.CreateProjectAsync("Task 1", area.ProjectId, 2));
    }

    [Fact]
    public async Task CreateTagAsync_WithUniqueName_ShouldCreateTag()
    {
        var tag = await _categoryService.CreateTagAsync("urgent", "#FF0000");

        Assert.NotNull(tag);
        Assert.Equal("urgent", tag.Name);
        Assert.Equal("#FF0000", tag.Color);
    }

    [Fact]
    public async Task CreateTagAsync_WithDuplicateName_ShouldThrowException()
    {
        await _categoryService.CreateTagAsync("urgent", "#FF0000");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _categoryService.CreateTagAsync("urgent", "#00FF00"));
    }

    [Fact]
    public async Task CategorizeTaskAsync_ShouldCreateEvent()
    {
        var project = await _categoryService.CreateProjectAsync("Project 1", null, 0);
        var tag1 = await _categoryService.CreateTagAsync("urgent", "#FF0000");
        var tag2 = await _categoryService.CreateTagAsync("important", "#00FF00");

        var taskId = Guid.NewGuid().ToString();
        await _categoryService.CategorizeTaskAsync(taskId, project.ProjectId, new List<string> { tag1.TagId, tag2.TagId });

        var taskView = await _projectionService.GetTaskViewAsync(taskId);
        Assert.NotNull(taskView);
        Assert.Equal(project.ProjectId, taskView.ProjectId);
        Assert.Equal(2, taskView.TagIds.Count);
    }

    [Fact]
    public async Task RecategorizeTaskAsync_ShouldUpdateTaskView()
    {
        var project1 = await _categoryService.CreateProjectAsync("Project 1", null, 0);
        var project2 = await _categoryService.CreateProjectAsync("Project 2", null, 0);
        var tag1 = await _categoryService.CreateTagAsync("tag1", "#FF0000");
        var tag2 = await _categoryService.CreateTagAsync("tag2", "#00FF00");

        var taskId = Guid.NewGuid().ToString();
        await _categoryService.CategorizeTaskAsync(taskId, project1.ProjectId, new List<string> { tag1.TagId });

        await _categoryService.RecategorizeTaskAsync(taskId, project2.ProjectId, new List<string> { tag2.TagId });

        var taskView = await _projectionService.GetTaskViewAsync(taskId);
        Assert.NotNull(taskView);
        Assert.Equal(project2.ProjectId, taskView.ProjectId);
        Assert.Single(taskView.TagIds);
        Assert.Equal(tag2.TagId, taskView.TagIds[0]);
    }

    [Fact]
    public async Task GetProjectHierarchyAsync_ShouldReturnOrganizedProjects()
    {
        var area = await _categoryService.CreateProjectAsync("Area 1", null, 0);
        var project = await _categoryService.CreateProjectAsync("Project 1", area.ProjectId, 1);
        await _categoryService.CreateProjectAsync("Task 1", project.ProjectId, 2);

        var hierarchy = await _categoryService.GetProjectHierarchyAsync();

        var projects = hierarchy.ToList();
        Assert.Equal(3, projects.Count);
        Assert.Equal(0, projects[0].Level);
        Assert.Equal(1, projects[1].Level);
        Assert.Equal(2, projects[2].Level);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
