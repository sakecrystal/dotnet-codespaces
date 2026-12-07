using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using SampleApp.Data;

namespace SampleApp.Services
{
    /// <summary>
    /// Gets the real daily forecast for the configured location from the Open-Meteo API
    /// (https://open-meteo.com, free for non-commercial use, no API key, data under CC BY 4.0).
    /// Results are cached for Weather:CacheMinutes. Failures are not cached and raise
    /// <see cref="WeatherUnavailableException"/>; no made-up values are ever returned.
    /// </summary>
    public class OpenMeteoWeatherService(
        HttpClient httpClient,
        IOptions<WeatherOptions> options,
        IMemoryCache cache,
        TimeProvider timeProvider,
        ILogger<OpenMeteoWeatherService> logger)
    {
        private const string CacheKey = nameof(OpenMeteoWeatherService);

        public async Task<WeatherReport> GetReportAsync(CancellationToken cancellationToken = default)
        {
            if (cache.TryGetValue(CacheKey, out WeatherReport? cached) && cached is not null)
            {
                return cached;
            }

            var report = await FetchAsync(cancellationToken);
            var settings = options.Value;
            if (settings.CacheMinutes > 0)
            {
                cache.Set(CacheKey, report, TimeSpan.FromMinutes(settings.CacheMinutes));
            }
            return report;
        }

        private async Task<WeatherReport> FetchAsync(CancellationToken cancellationToken)
        {
            var settings = options.Value;
            var url = string.Create(CultureInfo.InvariantCulture,
                $"v1/forecast?latitude={settings.Latitude}&longitude={settings.Longitude}" +
                $"&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max" +
                $"&timezone={Uri.EscapeDataString(settings.TimeZone)}&forecast_days={settings.Days}");

            OpenMeteoResponse? response;
            try
            {
                response = await httpClient.GetFromJsonAsync<OpenMeteoResponse>(url, cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException
                                          || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
            {
                logger.LogWarning(ex, "Failed to get the forecast from Open-Meteo");
                throw new WeatherUnavailableException("The weather forecast could not be loaded from Open-Meteo.", ex);
            }

            var daily = response?.Daily;
            if (response is null || daily is null || daily.Time.Length == 0
                || daily.WeatherCode.Length != daily.Time.Length
                || daily.TemperatureMax.Length != daily.Time.Length
                || daily.TemperatureMin.Length != daily.Time.Length)
            {
                throw new WeatherUnavailableException("Open-Meteo returned an unexpected response.");
            }

            var forecasts = new WeatherForecast[daily.Time.Length];
            for (var i = 0; i < forecasts.Length; i++)
            {
                if (daily.TemperatureMax[i] is not { } max || daily.TemperatureMin[i] is not { } min || daily.WeatherCode[i] is not { } code)
                {
                    throw new WeatherUnavailableException($"Open-Meteo returned no data for {daily.Time[i]:yyyy-MM-dd}.");
                }

                forecasts[i] = new WeatherForecast
                {
                    Date = daily.Time[i],
                    TemperatureC = max,
                    TemperatureMinC = min,
                    PrecipitationProbability = i < daily.PrecipitationProbabilityMax.Length ? daily.PrecipitationProbabilityMax[i] : null,
                    WeatherCode = code,
                    Summary = WeatherCodes.Describe(code),
                };
            }

            return new WeatherReport
            {
                Location = settings.Location,
                Latitude = response.Latitude,
                Longitude = response.Longitude,
                TimeZone = response.TimeZone ?? settings.TimeZone,
                RetrievedAt = timeProvider.GetUtcNow(),
                Source = "Open-Meteo.com",
                SourceUrl = "https://open-meteo.com/",
                Forecasts = forecasts,
            };
        }

        // Shape of the Open-Meteo /v1/forecast response (only the fields used here).
        private sealed class OpenMeteoResponse
        {
            [JsonPropertyName("latitude")] public double Latitude { get; set; }
            [JsonPropertyName("longitude")] public double Longitude { get; set; }
            [JsonPropertyName("timezone")] public string? TimeZone { get; set; }
            [JsonPropertyName("daily")] public OpenMeteoDaily? Daily { get; set; }
        }

        private sealed class OpenMeteoDaily
        {
            [JsonPropertyName("time")] public DateOnly[] Time { get; set; } = [];
            [JsonPropertyName("weather_code")] public int?[] WeatherCode { get; set; } = [];
            [JsonPropertyName("temperature_2m_max")] public double?[] TemperatureMax { get; set; } = [];
            [JsonPropertyName("temperature_2m_min")] public double?[] TemperatureMin { get; set; } = [];
            [JsonPropertyName("precipitation_probability_max")] public int?[] PrecipitationProbabilityMax { get; set; } = [];
        }
    }
}
