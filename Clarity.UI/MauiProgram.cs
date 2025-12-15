using Clarity.Core.Data;
using Clarity.Core.Interfaces;
using Clarity.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Clarity.UI;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		// Configure SQLite database
		var dbPath = Path.Combine(FileSystem.AppDataDirectory, "clarity.db");
		builder.Services.AddDbContext<ClarityDbContext>(options =>
			options.UseSqlite($"Data Source={dbPath}"));

		// Register repositories
		builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

		// Register Event Sourcing services
		builder.Services.AddEventSourcing();

		// Register Business services
		builder.Services.AddBusinessServices();

		// Initialize database and seed data
		var app = builder.Build();

		using (var scope = app.Services.CreateScope())
		{
			var context = scope.ServiceProvider.GetRequiredService<ClarityDbContext>();
			DataSeeder.SeedAsync(context).Wait();
		}

		return app;
	}
}
