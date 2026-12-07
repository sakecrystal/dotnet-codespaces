namespace SampleApp.Data;

public class WeatherForecastClient(HttpClient httpClient)
{
    /// <summary>Calls the minimal API (/weatherforecast).</summary>
    public async Task<WeatherForecast[]> GetForecastAsync(DateTime? startDate)
    {
        return await httpClient.GetFromJsonAsync<WeatherForecast[]>($"WeatherForecast?startDate={startDate}") ?? [];
    }

    /// <summary>Calls the API controller (/api/weatherforecast, Controllers/Api/WeatherForecastController.cs).</summary>
    public async Task<WeatherForecast[]> GetForecastFromControllerAsync()
    {
        return await httpClient.GetFromJsonAsync<WeatherForecast[]>("api/weatherforecast") ?? [];
    }
}
