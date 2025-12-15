using Clarity.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace Clarity.Core.Services;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddEventSourcing(this IServiceCollection services)
    {
        services.AddSingleton<EventSerializer>();

        services.AddScoped<IEventStore, EventStore>();
        services.AddScoped<IProjectionService, ProjectionService>();

        return services;
    }

    public static IServiceCollection AddBusinessServices(this IServiceCollection services)
    {
        services.AddScoped<ITimerService, TimerService>();
        services.AddScoped<IPomodoroService, PomodoroService>();
        services.AddScoped<ICategoryService, CategoryService>();

        return services;
    }

    public static IServiceCollection AddSyncServices(
        this IServiceCollection services,
        string apiBaseUrl,
        Func<Task<string?>> getTokenAsync)
    {
        // Register HttpClient with authentication handler
        services.AddHttpClient<ISyncService, SyncService>(client =>
        {
            client.BaseAddress = new Uri(apiBaseUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
        })
        .AddHttpMessageHandler(() => new AuthenticatedHttpClientHandler(getTokenAsync))
        .SetHandlerLifetime(TimeSpan.FromMinutes(5));

        services.AddScoped<ISyncService, SyncService>();

        return services;
    }
}
