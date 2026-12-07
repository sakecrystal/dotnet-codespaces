namespace SampleApp.Data;

/// <summary>One day of a weather forecast from Open-Meteo.</summary>
public class WeatherForecast
{
    public DateOnly Date { get; set; }

    /// <summary>Highest temperature of the day, in °C.</summary>
    public double TemperatureC { get; set; }

    /// <summary>Lowest temperature of the day, in °C.</summary>
    public double TemperatureMinC { get; set; }

    /// <summary>Highest temperature of the day, in °F.</summary>
    public double TemperatureF => ToFahrenheit(TemperatureC);

    /// <summary>Lowest temperature of the day, in °F.</summary>
    public double TemperatureMinF => ToFahrenheit(TemperatureMinC);

    /// <summary>Highest chance of precipitation during the day, in % (null if not available).</summary>
    public int? PrecipitationProbability { get; set; }

    /// <summary>WMO weather interpretation code.</summary>
    public int WeatherCode { get; set; }

    /// <summary>Description of <see cref="WeatherCode"/>.</summary>
    public string? Summary { get; set; }

    public static double ToFahrenheit(double celsius) => Math.Round(celsius * 9 / 5 + 32, 1);
}
