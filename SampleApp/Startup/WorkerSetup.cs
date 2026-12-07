using SampleApp.Services;

namespace SampleApp.Startup;

/// <summary>The background <see cref="Worker"/> and the status shown on Pages/Worker.</summary>
public static class WorkerSetup
{
    public static IServiceCollection AddBackgroundWorker(this IServiceCollection services)
    {
        services.AddSingleton<WorkerStatus>();
        services.AddHostedService<Worker>();
        return services;
    }
}
