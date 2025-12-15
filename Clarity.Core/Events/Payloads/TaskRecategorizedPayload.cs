namespace Clarity.Core.Events.Payloads;

public class TaskRecategorizedPayload : IEventPayload
{
    public string TaskId { get; set; } = string.Empty;
    public string OldProjectId { get; set; } = string.Empty;
    public string NewProjectId { get; set; } = string.Empty;
    public List<string> OldTagIds { get; set; } = new();
    public List<string> NewTagIds { get; set; } = new();
}
