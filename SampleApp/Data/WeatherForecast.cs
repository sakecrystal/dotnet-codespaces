namespace SampleApp.Data
{
    /// <summary>One day of a weather forecast from Open-Meteo.</summary>
    public class WeatherForecast
    {
        public DateOnly Date { get; set; }

        /// <summary>Highest temperature of the day, in °C. Setting it also sets <see cref="TemperatureF"/>.</summary>
        public double TemperatureC
        {
            get;
            set
            {
                field = value;
                TemperatureF = ToFahrenheit(value);
            }
        }

        /// <summary>Lowest temperature of the day, in °C. Setting it also sets <see cref="TemperatureMinF"/>.</summary>
        public double TemperatureMinC
        {
            get;
            set
            {
                field = value;
                TemperatureMinF = ToFahrenheit(value);
            }
        }

        // The °F values are properties (not methods) so that the weather APIs include them in the JSON.

        /// <summary>Highest temperature of the day, in °F.</summary>
        public double TemperatureF { get; private set; } = ToFahrenheit(0);

        /// <summary>Lowest temperature of the day, in °F.</summary>
        public double TemperatureMinF { get; private set; } = ToFahrenheit(0);

        /// <summary>Highest chance of precipitation during the day, in % (null if not available).</summary>
        public int? PrecipitationProbability { get; set; }

        /// <summary>WMO weather interpretation code.</summary>
        public int WeatherCode { get; set; }

        /// <summary>Description of <see cref="WeatherCode"/>.</summary>
        public string? Summary { get; set; }

        public static double ToFahrenheit(double celsius)
        {
            return Math.Round(celsius * 9 / 5 + 32, 1);
        }
    }
}
