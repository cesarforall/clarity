using Clarity.Core.Data;
using Clarity.Core.Interfaces;
using Clarity.Core.Models;
using Clarity.Core.Services;
using Clarity.UI.Services;
using Clarity.UI.ViewModels;
using Clarity.UI.Views;
using LiveChartsCore.SkiaSharpView.Maui;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SkiaSharp.Views.Maui.Controls.Hosting;
using System.Reflection;

namespace Clarity.UI;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseSkiaSharp()
			.UseLiveCharts()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		// Load configuration
		LoadConfiguration(builder);

		// Bind configuration to strongly-typed settings
		var appConfig = new AppConfiguration();
		builder.Configuration.Bind(appConfig);
		builder.Services.AddSingleton(appConfig);

		// Configure SQLite database
		var dbName = appConfig.Database.DatabaseName;
		var dbPath = Path.Combine(FileSystem.AppDataDirectory, dbName);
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

		// Register Sync services
		builder.Services.AddSyncServices(
			apiBaseUrl: appConfig.Api.BaseUrl,
			getTokenAsync: async () => await SecureStorage.GetAsync("jwt_token")
		);

		// Register Shell
		builder.Services.AddSingleton<AppShell>();

		// Register Pages and ViewModels
		builder.Services.AddTransient<TimerPage>();
		builder.Services.AddTransient<TimerViewModel>();
		builder.Services.AddTransient<HistoryPage>();
		builder.Services.AddTransient<HistoryViewModel>();
		builder.Services.AddTransient<SettingsPage>();
		builder.Services.AddTransient<SettingsViewModel>();

		// Initialize database and seed data
		var app = builder.Build();

		using (var scope = app.Services.CreateScope())
		{
			var context = scope.ServiceProvider.GetRequiredService<ClarityDbContext>();

			// Auto-migrate if enabled
			if (appConfig.Database.EnableAutoMigration)
			{
				context.Database.Migrate();
			}

			DataSeeder.SeedAsync(context).Wait();
		}

		return app;
	}

	private static void LoadConfiguration(MauiAppBuilder builder)
	{
		var assembly = Assembly.GetExecutingAssembly();

		// Load base appsettings.json
		using var baseStream = assembly.GetManifestResourceStream("Clarity.UI.appsettings.json");
		if (baseStream != null)
		{
			var baseConfig = new ConfigurationBuilder()
				.AddJsonStream(baseStream)
				.Build();
			builder.Configuration.AddConfiguration(baseConfig);
		}

		// Load environment-specific appsettings (Development, Production, etc.)
		var environment = GetEnvironment();
		var envResourceName = $"Clarity.UI.appsettings.{environment}.json";
		using var envStream = assembly.GetManifestResourceStream(envResourceName);
		if (envStream != null)
		{
			var envConfig = new ConfigurationBuilder()
				.AddJsonStream(envStream)
				.Build();
			builder.Configuration.AddConfiguration(envConfig);
		}
	}

	private static string GetEnvironment()
	{
		#if DEBUG
			return "Development";
		#else
			return "Production";
		#endif
	}
}
