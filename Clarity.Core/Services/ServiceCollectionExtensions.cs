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
}
