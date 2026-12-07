using Microsoft.AspNetCore.Mvc.RazorPages;
using SampleApp.Data;

namespace SampleApp.Pages;

public class WeatherModel(WeatherForecastClient forecastClient, ILogger<WeatherModel> logger) : PageModel
{
    public WeatherReport? Report { get; private set; }

    public string? ErrorMessage { get; private set; }

    public async Task OnGetAsync()
    {
        try
        {
            Report = await forecastClient.GetReportAsync(HttpContext.RequestAborted);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Failed to get the weather forecast");
            ErrorMessage = "The weather forecast could not be loaded. Please try again later.";
        }
    }
}
