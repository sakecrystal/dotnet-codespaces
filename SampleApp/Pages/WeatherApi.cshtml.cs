using Microsoft.AspNetCore.Mvc.RazorPages;
using SampleApp.Data;

namespace SampleApp.Pages;

public class WeatherApiModel(WeatherForecastClient forecastClient, ILogger<WeatherApiModel> logger) : PageModel
{
    public WeatherForecast[] Forecasts { get; private set; } = [];

    public string? ErrorMessage { get; private set; }

    public async Task OnGetAsync()
    {
        try
        {
            Forecasts = await forecastClient.GetForecastFromControllerAsync();
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Failed to get the weather forecast from the API controller");
            ErrorMessage = "The weather forecast could not be loaded.";
        }
    }
}
