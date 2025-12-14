namespace Clarity.Core.Models;

public class Project
{
    public string ProjectId { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string? ParentId { get; set; }
    public int Level { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Project? Parent { get; set; }
    public ICollection<Project> Children { get; set; } = new List<Project>();
}
