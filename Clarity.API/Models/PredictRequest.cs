namespace Clarity.API.Models;

public class PredictRequest
{
    public string? ProjectId { get; set; }
    public List<string> TagIds { get; set; } = new();
    public string? Context { get; set; }
}
