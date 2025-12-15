namespace Clarity.API.Models;

public class PredictResponse
{
    public double EstimatedDuration { get; set; }
    public double Confidence { get; set; }
    public int SimilarTasksCount { get; set; }
}
