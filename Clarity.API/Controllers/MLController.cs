using Clarity.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clarity.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MLController : ControllerBase
{
    private readonly ILogger<MLController> _logger;

    public MLController(ILogger<MLController> logger)
    {
        _logger = logger;
    }

    [HttpPost("predict")]
    public IActionResult Predict([FromBody] PredictRequest request)
    {
        try
        {
            // Mock prediction for now
            // Real ML implementation will be added in ML step
            var random = new Random();
            var estimatedMinutes = random.Next(15, 120);
            var confidence = 0.5 + (random.NextDouble() * 0.4); // 0.5 - 0.9
            var similarTasks = random.Next(3, 20);

            _logger.LogInformation(
                "Mock prediction for project {ProjectId}: {Minutes} minutes",
                request.ProjectId ?? "none", estimatedMinutes);

            return Ok(new PredictResponse
            {
                EstimatedDuration = estimatedMinutes * 60, // Convert to seconds
                Confidence = confidence,
                SimilarTasksCount = similarTasks
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during prediction");
            return StatusCode(500, new { error = "An error occurred during prediction" });
        }
    }
}
