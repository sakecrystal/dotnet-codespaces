using Microsoft.AspNetCore.Mvc.RazorPages;
using SampleApp.Data;
using SampleApp.Services;

namespace SampleApp.Pages.Weather
{
    /// <summary>Shows the forecast rendered on the server, straight from <see cref="OpenMeteoWeatherService"/>.</summary>
    public class WeatherModel(OpenMeteoWeatherService weather) : PageModel
    {
        public WeatherReport? Report { get; private set; }

        public string? ErrorMessage { get; private set; }

        public async Task OnGetAsync()
        {
            try
            {
                Report = await weather.GetReportAsync(HttpContext.RequestAborted);
            }
            catch (WeatherUnavailableException)
            {
                // OpenMeteoWeatherService has already logged the cause.
                ErrorMessage = "The weather forecast could not be loaded. Please try again later.";
            }
        }
    }
}
