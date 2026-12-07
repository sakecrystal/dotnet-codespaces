using Microsoft.AspNetCore.Mvc.RazorPages;
using SampleApp.Data;

namespace SampleApp.Pages;

public class WeatherModel(WeatherForecastClient forecastClient, ILogger<WeatherModel> logger) : PageModel
{
    public WeatherForecast[] Forecasts { get; private set; } = [];

    public string? ErrorMessage { get; private set; }

    public async Task OnGetAsync()
    {
        try
        {
            Forecasts = await forecastClient.GetForecastAsync(DateTime.Now);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Failed to get the weather forecast");
            ErrorMessage = "The weather forecast could not be loaded.";
        }
    }
}
