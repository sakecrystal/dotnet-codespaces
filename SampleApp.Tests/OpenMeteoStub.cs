using System.Net;
using System.Text;

namespace SampleApp.Tests
{
    /// <summary>
    /// Stands in for the Open-Meteo API in tests, so they don't need the internet and always see the same input.
    /// The JSON has the same shape as a real /v1/forecast response for Tokyo.
    /// </summary>
    public sealed class OpenMeteoStub(bool fail = false) : HttpMessageHandler
    {
        public const string ForecastJson = """
            {"latitude":35.7,"longitude":139.6875,"generationtime_ms":0.3,"utc_offset_seconds":32400,
             "timezone":"Asia/Tokyo","timezone_abbreviation":"GMT+9","elevation":40.0,
             "daily_units":{"time":"iso8601","weather_code":"wmo code","temperature_2m_max":"°C","temperature_2m_min":"°C","precipitation_probability_max":"%"},
             "daily":{"time":["2026-12-07","2026-12-08","2026-12-09","2026-12-10","2026-12-11"],
                      "weather_code":[61,63,61,80,3],
                      "temperature_2m_max":[12.0,20.2,12.4,8.9,12.1],
                      "temperature_2m_min":[11.1,10.6,9.0,7.2,7.6],
                      "precipitation_probability_max":[100,100,88,75,null]}}
            """;

        private int _requestCount;

        /// <summary>Number of requests sent to Open-Meteo.</summary>
        public int RequestCount()
        {
            return Volatile.Read(ref _requestCount);
        }

        /// <summary>The last request URI sent to Open-Meteo.</summary>
        public Uri? LastRequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _requestCount);
            LastRequestUri = request.RequestUri;

            var response = fail
                ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                : new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(ForecastJson, Encoding.UTF8, "application/json")
                };
            return Task.FromResult(response);
        }
    }
}
