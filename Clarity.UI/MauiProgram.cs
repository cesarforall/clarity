using Clarity.Core.Data;
using Clarity.Core.Interfaces;
using Clarity.Core.Services;
using Clarity.UI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Reflection;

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

		// Load configuration from appsettings.Development.json
		var assembly = Assembly.GetExecutingAssembly();
		using var stream = assembly.GetManifestResourceStream("Clarity.UI.appsettings.Development.json");
		if (stream != null)
		{
			var config = new ConfigurationBuilder()
				.AddJsonStream(stream)
				.Build();
			builder.Configuration.AddConfiguration(config);
		}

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

		// Register Authentication services
		builder.Services.AddSingleton<IAuthService, AuthService>();
		builder.Services.AddSingleton<AuthGuard>();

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
