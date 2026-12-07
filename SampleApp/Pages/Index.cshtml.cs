using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SampleApp.Data;
using SampleApp.Services;

namespace SampleApp.Pages
{
    /// <summary>Home: a dashboard of live values from this app (no fixed or made-up data).</summary>
    public class IndexModel(
        OpenMeteoWeatherService weather,
        ApplicationDbContext db,
        WorkerStatus workerStatus,
        IWebHostEnvironment environment) : PageModel
    {
        /// <summary>Today's forecast for the configured location, or null if Open-Meteo is unavailable.</summary>
        public WeatherForecast? Today { get; private set; }

        public string? WeatherLocation { get; private set; }

        public DatabaseCounts Counts { get; private set; } = new(0, 0, 0);

        public WorkerStatus Worker()
        {
            return workerStatus;
        }

        public DateTimeOffset AppStartedAt { get; } = new(Process.GetCurrentProcess().StartTime);

        public string EnvironmentName()
        {
            return environment.EnvironmentName;
        }

        public string Runtime()
        {
            return RuntimeInformation.FrameworkDescription;
        }

        public async Task OnGetAsync()
        {
            var cancellationToken = HttpContext.RequestAborted;

            Counts = await DatabaseCounts.ReadAsync(db, cancellationToken);

            try
            {
                var report = await weather.GetReportAsync(cancellationToken);
                Today = report.Forecasts.FirstOrDefault();
                WeatherLocation = report.Location;
            }
            catch (WeatherUnavailableException)
            {
                // OpenMeteoWeatherService has already logged the cause; the page shows that the weather is unavailable.
            }
        }
    }
}
