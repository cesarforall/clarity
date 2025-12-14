using Clarity.Core.Data;
using Clarity.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Clarity.Tests;

public class RepositoryTests : IDisposable
{
    private readonly ClarityDbContext _context;
    private readonly Repository<Project> _projectRepository;
    private readonly Repository<Tag> _tagRepository;
    private readonly Repository<PomodoroConfig> _pomodoroRepository;

    public RepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ClarityDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ClarityDbContext(options);
        _projectRepository = new Repository<Project>(_context);
        _tagRepository = new Repository<Tag>(_context);
        _pomodoroRepository = new Repository<PomodoroConfig>(_context);
    }

    [Fact]
    public async Task AddAsync_ShouldAddEntity()
    {
        // Arrange
        var project = new Project
        {
            ProjectId = Guid.NewGuid().ToString(),
            Name = "Test Project",
            Level = 0
        };

        // Act
        var result = await _projectRepository.AddAsync(project);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(project.Name, result.Name);
        var retrieved = await _projectRepository.GetByIdAsync(project.ProjectId);
        Assert.NotNull(retrieved);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllEntities()
    {
        // Arrange
        var project1 = new Project { ProjectId = Guid.NewGuid().ToString(), Name = "Project 1", Level = 0 };
        var project2 = new Project { ProjectId = Guid.NewGuid().ToString(), Name = "Project 2", Level = 0 };
        await _projectRepository.AddAsync(project1);
        await _projectRepository.AddAsync(project2);

        // Act
        var results = await _projectRepository.GetAllAsync();

        // Assert
        Assert.Equal(2, results.Count());
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdateEntity()
    {
        // Arrange
        var project = new Project
        {
            ProjectId = Guid.NewGuid().ToString(),
            Name = "Original Name",
            Level = 0
        };
        await _projectRepository.AddAsync(project);

        // Act
        project.Name = "Updated Name";
        var result = await _projectRepository.UpdateAsync(project);

        // Assert
        Assert.Equal("Updated Name", result.Name);
        var retrieved = await _projectRepository.GetByIdAsync(project.ProjectId);
        Assert.Equal("Updated Name", retrieved?.Name);
    }

    [Fact]
    public async Task DeleteAsync_ShouldRemoveEntity()
    {
        // Arrange
        var project = new Project
        {
            ProjectId = Guid.NewGuid().ToString(),
            Name = "To Delete",
            Level = 0
        };
        await _projectRepository.AddAsync(project);

        // Act
        var result = await _projectRepository.DeleteAsync(project.ProjectId);

        // Assert
        Assert.True(result);
        var retrieved = await _projectRepository.GetByIdAsync(project.ProjectId);
        Assert.Null(retrieved);
    }

    [Fact]
    public async Task DeleteAsync_NonExistentEntity_ShouldReturnFalse()
    {
        // Act
        var result = await _projectRepository.DeleteAsync("non-existent-id");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void Tag_UniqueConstraint_ShouldBeConfigured()
    {
        // Arrange
        var entityType = _context.Model.FindEntityType(typeof(Tag));

        // Act
        var index = entityType?.GetIndexes()
            .FirstOrDefault(i => i.Properties.Any(p => p.Name == "Name"));

        // Assert
        Assert.NotNull(index);
        Assert.True(index.IsUnique);
    }

    [Fact]
    public async Task Project_SelfReference_ShouldWork()
    {
        // Arrange
        var parent = new Project
        {
            ProjectId = Guid.NewGuid().ToString(),
            Name = "Parent Project",
            Level = 0
        };
        await _projectRepository.AddAsync(parent);

        var child = new Project
        {
            ProjectId = Guid.NewGuid().ToString(),
            Name = "Child Task",
            ParentId = parent.ProjectId,
            Level = 1
        };

        // Act
        await _projectRepository.AddAsync(child);

        // Assert
        var retrievedChild = await _context.Projects
            .Include(p => p.Parent)
            .FirstOrDefaultAsync(p => p.ProjectId == child.ProjectId);

        Assert.NotNull(retrievedChild?.Parent);
        Assert.Equal(parent.Name, retrievedChild.Parent.Name);
    }

    [Fact]
    public async Task PomodoroConfig_DefaultValues_ShouldBeSet()
    {
        // Arrange & Act
        var config = new PomodoroConfig
        {
            ConfigId = Guid.NewGuid().ToString(),
            IsActive = true
        };
        await _pomodoroRepository.AddAsync(config);

        // Assert
        var retrieved = await _pomodoroRepository.GetByIdAsync(config.ConfigId);
        Assert.NotNull(retrieved);
        Assert.Equal(25, retrieved.WorkDuration);
        Assert.Equal(5, retrieved.ShortBreak);
        Assert.Equal(15, retrieved.LongBreak);
        Assert.Equal(4, retrieved.SessionsUntilLong);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
