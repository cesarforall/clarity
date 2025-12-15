using Clarity.Core.Models;

namespace Clarity.Core.Interfaces;

public interface ICategoryService
{
    Task CategorizeTaskAsync(string taskId, string projectId, List<string> tagIds);
    Task RecategorizeTaskAsync(string taskId, string newProjectId, List<string> newTagIds);
    Task<IEnumerable<Project>> GetProjectHierarchyAsync();
    Task<Project> CreateProjectAsync(string name, string? parentId = null, int level = 0);
    Task<Tag> CreateTagAsync(string name, string color);
    Task<IEnumerable<Tag>> GetAllTagsAsync();
}
