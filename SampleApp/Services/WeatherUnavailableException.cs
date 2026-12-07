namespace SampleApp.Services
{
    /// <summary>The forecast could not be fetched from Open-Meteo (network error, timeout or unexpected response).</summary>
    public class WeatherUnavailableException(string message, Exception? innerException = null)
        : Exception(message, innerException)
    {
    }
}
