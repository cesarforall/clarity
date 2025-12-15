namespace Clarity.Core.Events.Payloads;

public class TaskCategorizedPayload : IEventPayload
{
    public string TaskId { get; set; } = string.Empty;
    public string ProjectId { get; set; } = string.Empty;
    public List<string> TagIds { get; set; } = new();
}
