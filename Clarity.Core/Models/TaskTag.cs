namespace Clarity.Core.Models;

public class TaskTag
{
    public string TaskId { get; set; } = string.Empty;
    public string TagId { get; set; } = string.Empty;

    // Navigation properties
    public Tag Tag { get; set; } = null!;
}
