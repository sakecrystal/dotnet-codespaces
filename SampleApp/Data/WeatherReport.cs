namespace SampleApp.Data
{
    /// <summary>A daily forecast for one location, as returned by the weather APIs.</summary>
    public class WeatherReport
    {
        /// <summary>Location name from configuration (Weather:Location).</summary>
        public string Location { get; set; } = "";

        /// <summary>Latitude of the forecast grid point used by Open-Meteo.</summary>
        public double Latitude { get; set; }

        /// <summary>Longitude of the forecast grid point used by Open-Meteo.</summary>
        public double Longitude { get; set; }

        /// <summary>IANA time zone the dates are in (for example Asia/Tokyo).</summary>
        public string TimeZone { get; set; } = "";

        /// <summary>When the data was fetched from Open-Meteo.</summary>
        public DateTimeOffset RetrievedAt { get; set; }

        /// <summary>Where the data comes from (shown as attribution).</summary>
        public string Source { get; set; } = "";

        public string SourceUrl { get; set; } = "";

        public WeatherForecast[] Forecasts { get; set; } = [];
    }
}
