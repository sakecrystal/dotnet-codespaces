using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;

namespace SampleApp.Tests
{
    /// <summary>When Open-Meteo fails, the app reports it instead of showing made-up values.</summary>
    public class WeatherUnavailableTests(WeatherUnavailableFactory factory) : IClassFixture<WeatherUnavailableFactory>
    {
        [Theory]
        [InlineData("/weatherforecast")]
        [InlineData("/api/weatherforecast")]
        public async Task Weather_api_returns_503_problem(string url)
        {
            var response = await factory.CreateClient().GetAsync(url);

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
            Assert.Equal("The weather forecast could not be loaded from Open-Meteo.", problem?.Detail);
        }

        [Fact]
        public async Task Weather_page_shows_an_error_and_no_table()
        {
            var html = await factory.CreateClient().GetStringAsync("/weather");

            Assert.Contains("The weather forecast could not be loaded.", html);
            Assert.DoesNotContain("<table", html);
        }

        [Fact]
        public async Task Home_still_works_without_weather()
        {
            var html = await factory.CreateClient().GetStringAsync("/");

            Assert.Contains("The weather forecast is not available right now.", html);
            Assert.Contains("Registered users", html);
        }

        [Fact]
        public async Task Failures_are_not_cached()
        {
            var client = factory.CreateClient();
            await client.GetAsync("/weatherforecast");
            var before = factory.OpenMeteo.RequestCount();

            await client.GetAsync("/weatherforecast");

            Assert.Equal(before + 1, factory.OpenMeteo.RequestCount());
        }
    }
}
