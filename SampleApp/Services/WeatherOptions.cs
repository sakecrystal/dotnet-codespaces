using System.ComponentModel.DataAnnotations;

namespace SampleApp.Services
{
    /// <summary>The "Weather" section of appsettings.json: where to get the forecast for.</summary>
    public class WeatherOptions
    {
        public const string SectionName = "Weather";

        /// <summary>Name shown on the pages (for example "Tokyo").</summary>
        [Required]
        public string Location { get; set; } = "";

        [Range(-90, 90)]
        public double Latitude { get; set; }

        [Range(-180, 180)]
        public double Longitude { get; set; }

        /// <summary>IANA time zone for the daily values (for example "Asia/Tokyo").</summary>
        [Required]
        public string TimeZone { get; set; } = "";

        /// <summary>Number of days to forecast (Open-Meteo allows 1-16).</summary>
        [Range(1, 16)]
        public int Days { get; set; } = 5;

        /// <summary>How long a fetched forecast is reused before asking Open-Meteo again.</summary>
        [Range(0, 1440)]
        public int CacheMinutes { get; set; } = 10;

        /// <summary>Open-Meteo forecast API base URL.</summary>
        [Required, Url]
        public string BaseUrl { get; set; } = "";
    }
}
