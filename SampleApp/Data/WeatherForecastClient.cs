namespace SampleApp.Data;

/// <summary>Calls this app's weather APIs over HTTP (used by the weather pages).</summary>
public class WeatherForecastClient(HttpClient httpClient)
{
    /// <summary>Calls the minimal API (/weatherforecast).</summary>
    public async Task<WeatherReport> GetReportAsync(CancellationToken cancellationToken = default)
    {
        return await GetAsync("weatherforecast", cancellationToken);
    }

    /// <summary>Calls the API controller (/api/weatherforecast, Controllers/Api/WeatherForecastController.cs).</summary>
    public async Task<WeatherReport> GetReportFromControllerAsync(CancellationToken cancellationToken = default)
    {
        return await GetAsync("api/weatherforecast", cancellationToken);
    }

    private async Task<WeatherReport> GetAsync(string path, CancellationToken cancellationToken)
    {
        // Throws HttpRequestException for non-success codes (for example 503 when Open-Meteo is unavailable).
        return await httpClient.GetFromJsonAsync<WeatherReport>(path, cancellationToken)
            ?? throw new HttpRequestException($"The API at {path} returned no data.");
    }
}
