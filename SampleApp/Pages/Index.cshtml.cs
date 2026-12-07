using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SampleApp.Data;
using SampleApp.Services;

namespace SampleApp.Pages;

/// <summary>Home: a dashboard of live values from this app (no fixed or made-up data).</summary>
public class IndexModel(
    OpenMeteoWeatherService weather,
    ApplicationDbContext db,
    WorkerStatus workerStatus,
    IWebHostEnvironment environment,
    ILogger<IndexModel> logger) : PageModel
{
    /// <summary>Today's forecast for the configured location, or null if Open-Meteo is unavailable.</summary>
    public WeatherForecast? Today { get; private set; }

    public string? WeatherLocation { get; private set; }

    public int UserCount { get; private set; }

    public int ContactMessageCount { get; private set; }

    public int GreetingCount { get; private set; }

    public WorkerStatus Worker => workerStatus;

    public DateTimeOffset AppStartedAt { get; } = new(Process.GetCurrentProcess().StartTime);

    public string EnvironmentName => environment.EnvironmentName;

    public string Runtime => RuntimeInformation.FrameworkDescription;

    public async Task OnGetAsync()
    {
        var cancellationToken = HttpContext.RequestAborted;

        UserCount = await db.Users.CountAsync(cancellationToken);
        ContactMessageCount = await db.ContactMessages.CountAsync(cancellationToken);
        GreetingCount = await db.Greetings.CountAsync(cancellationToken);

        try
        {
            var report = await weather.GetReportAsync(cancellationToken);
            Today = report.Forecasts.FirstOrDefault();
            WeatherLocation = report.Location;
        }
        catch (WeatherUnavailableException ex)
        {
            logger.LogWarning(ex, "Weather is unavailable for the home page");
        }
    }
}
