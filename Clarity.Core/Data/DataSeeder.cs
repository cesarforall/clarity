using Clarity.Core.Models;

namespace Clarity.Core.Data;

public class DataSeeder
{
    public static async Task SeedAsync(ClarityDbContext context)
    {
        await context.Database.EnsureCreatedAsync();

        // Seed Projects
        if (!context.Projects.Any())
        {
            var projects = new List<Project>
            {
                new Project
                {
                    ProjectId = Guid.NewGuid().ToString(),
                    Name = "Personal Development",
                    Level = 0,
                    CreatedAt = DateTime.UtcNow
                },
                new Project
                {
                    ProjectId = Guid.NewGuid().ToString(),
                    Name = "Work Projects",
                    Level = 0,
                    CreatedAt = DateTime.UtcNow
                },
                new Project
                {
                    ProjectId = Guid.NewGuid().ToString(),
                    Name = "Health & Fitness",
                    Level = 0,
                    CreatedAt = DateTime.UtcNow
                }
            };

            await context.Projects.AddRangeAsync(projects);
        }

        // Seed Tags
        if (!context.Tags.Any())
        {
            var tags = new List<Tag>
            {
                new Tag { TagId = Guid.NewGuid().ToString(), Name = "Urgent", Color = "#FF0000" },
                new Tag { TagId = Guid.NewGuid().ToString(), Name = "Important", Color = "#FFA500" },
                new Tag { TagId = Guid.NewGuid().ToString(), Name = "Learning", Color = "#0000FF" },
                new Tag { TagId = Guid.NewGuid().ToString(), Name = "Meeting", Color = "#800080" },
                new Tag { TagId = Guid.NewGuid().ToString(), Name = "Review", Color = "#008000" }
            };

            await context.Tags.AddRangeAsync(tags);
        }

        // Seed Pomodoro Config
        if (!context.PomodoroConfigs.Any())
        {
            var config = new PomodoroConfig
            {
                ConfigId = Guid.NewGuid().ToString(),
                WorkDuration = 25,
                ShortBreak = 5,
                LongBreak = 15,
                SessionsUntilLong = 4,
                IsActive = true
            };

            await context.PomodoroConfigs.AddAsync(config);
        }

        await context.SaveChangesAsync();
    }
}
