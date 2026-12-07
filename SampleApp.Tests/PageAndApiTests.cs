using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SampleApp.Data;

namespace SampleApp.Tests
{
    public class PageAndApiTests(SampleAppFactory factory) : IClassFixture<SampleAppFactory>
    {
        [Theory]
        [InlineData("/")]
        [InlineData("/Privacy")]
        [InlineData("/weather")]
        [InlineData("/weather/api")]
        [InlineData("/Greeter")]
        [InlineData("/Worker")]
        [InlineData("/Contact")]
        [InlineData("/Error")]
        [InlineData("/Identity/Account/Login")]
        [InlineData("/Identity/Account/Register")]
        public async Task Page_returns_html(string url)
        {
            var response = await factory.CreateClient().GetAsync(url);

            response.EnsureSuccessStatusCode();
            Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
            Assert.Contains("navbar-brand", await response.Content.ReadAsStringAsync());   // uses the shared layout
        }

        [Fact]
        public async Task Unknown_url_returns_404()
        {
            var response = await factory.CreateClient().GetAsync("/no-such-page");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Theory]
        [InlineData("/weatherforecast")]        // minimal API
        [InlineData("/api/weatherforecast")]    // API controller
        public async Task Weather_api_returns_the_open_meteo_forecast(string url)
        {
            var report = await factory.CreateClient().GetFromJsonAsync<WeatherReport>(url);

            Assert.NotNull(report);
            Assert.Equal("Tokyo", report.Location);
            Assert.Equal("Asia/Tokyo", report.TimeZone);
            Assert.Equal("Open-Meteo.com", report.Source);
            Assert.Equal(5, report.Forecasts.Length);

            var first = report.Forecasts[0];
            Assert.Equal(new DateOnly(2026, 12, 7), first.Date);
            Assert.Equal(12.0, first.TemperatureC);
            Assert.Equal(11.1, first.TemperatureMinC);
            Assert.Equal(53.6, first.TemperatureF);
            Assert.Equal(100, first.PrecipitationProbability);
            Assert.Equal(61, first.WeatherCode);
            Assert.Equal("Slight rain", first.Summary);

            Assert.Null(report.Forecasts[4].PrecipitationProbability);   // null in the source data
            Assert.Equal("Overcast", report.Forecasts[4].Summary);
        }

        [Fact]
        public async Task Weather_api_asks_open_meteo_for_the_configured_location()
        {
            await factory.CreateClient().GetAsync("/weatherforecast");

            var query = factory.OpenMeteo.LastRequestUri?.Query;
            Assert.NotNull(query);
            Assert.Contains("latitude=35.6895", query);
            Assert.Contains("longitude=139.6917", query);
            Assert.Contains("timezone=Asia%2FTokyo", query);
            Assert.Contains("forecast_days=5", query);
        }

        [Fact]
        public async Task Weather_is_cached_between_requests()
        {
            var client = factory.CreateClient();
            await client.GetAsync("/weatherforecast");
            var before = factory.OpenMeteo.RequestCount();

            await client.GetAsync("/weatherforecast");
            await client.GetAsync("/api/weatherforecast");

            Assert.Equal(before, factory.OpenMeteo.RequestCount());
        }

        [Fact]
        public async Task Weather_page_shows_a_row_per_day_from_the_service()
        {
            var before = factory.OpenMeteo.RequestCount();
            var html = await factory.CreateClient().GetStringAsync("/weather");

            Assert.DoesNotContain("could not be loaded", html);
            Assert.Equal(5, CountOccurrences(html, "<tr>") - 1);   // minus the header row
            Assert.Contains("Slight rain", html);
            Assert.Contains("Weather data by", html);              // attribution required by Open-Meteo
            Assert.True(factory.OpenMeteo.RequestCount() <= before + 1);   // at most one call to Open-Meteo, none to the app's own API
        }

        [Fact]
        public async Task Weather_api_page_calls_both_apis_from_the_browser()
        {
            var html = await factory.CreateClient().GetStringAsync("/weather/api");

            // The page loads no data on the server; its script fetches the selected endpoint.
            Assert.Contains("value=\"/weatherforecast\"", html);
            Assert.Contains("value=\"/api/weatherforecast\"", html);
            Assert.Contains("/js/weather-api.js", html);
            Assert.Contains("Weather data by", html);
            Assert.Equal(0, CountOccurrences(html, "<tr>") - 1);   // only the header row until the script runs
        }

        [Theory]
        [InlineData("/js/weather-api.js", "fetch(url")]
        [InlineData("/js/max-words.js", "addSingleVal(\"maxwords\"")]
        public async Task Page_scripts_are_served(string url, string expected)
        {
            var response = await factory.CreateClient().GetAsync(url);

            response.EnsureSuccessStatusCode();
            Assert.Contains(expected, await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task Error_page_is_written_for_users()
        {
            var html = await factory.CreateClient().GetStringAsync("/Error");

            Assert.Contains("Something went wrong", html);
            Assert.Contains("request ID", html);
            Assert.DoesNotContain("ASPNETCORE_ENVIRONMENT", html);
        }

        [Fact]
        public async Task OpenApi_document_lists_both_weather_endpoints()
        {
            var json = await factory.CreateClient().GetStringAsync("/openapi/v1.json");

            Assert.Contains("/weatherforecast", json);
            Assert.Contains("/api/WeatherForecast", json, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Greeter_counts_greetings_per_name_and_saves_them()
        {
            var client = factory.CreateClient();
            var name = $"Tester-{Guid.NewGuid():N}"[..20];

            var first = await HtmlForms.PostFormAsync(client, "/Greeter", new Dictionary<string, string> { ["Name"] = name });
            var second = await HtmlForms.PostFormAsync(client, "/Greeter", new Dictionary<string, string> { ["Name"] = name });

            var firstHtml = await first.Content.ReadAsStringAsync();
            Assert.Contains($"Hello {name}", firstHtml);
            Assert.Contains("Greeting #1 for this name.", firstHtml);
            Assert.Contains("Server time:", firstHtml);
            Assert.Contains("Greeting #2 for this name.", await second.Content.ReadAsStringAsync());
            Assert.Equal(2, await CountAsync(db => db.Greetings.CountAsync(g => g.Name == name)));
        }

        [Fact]
        public async Task Greeter_page_requires_a_name()
        {
            var client = factory.CreateClient();

            var response = await HtmlForms.PostFormAsync(client, "/Greeter", new Dictionary<string, string> { ["Name"] = "" });

            Assert.Contains("The Name field is required.", await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task Contact_form_rejects_more_than_100_words()
        {
            var client = factory.CreateClient();
            var fields = ContactFields(message: string.Join(' ', Enumerable.Repeat("word", 101)));

            var response = await HtmlForms.PostFormAsync(client, "/Contact", fields);

            response.EnsureSuccessStatusCode();
            Assert.Contains("The Message field must have 100 words or fewer.", await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task Contact_form_saves_the_message_and_thanks()
        {
            var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            var text = $"Hello there {Guid.NewGuid():N}";

            var response = await HtmlForms.PostFormAsync(client, "/Contact", ContactFields(message: text));

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal("/Contact", response.Headers.Location?.OriginalString);
            Assert.Contains("Thank you, Taro. Your message has been saved (No. ", await client.GetStringAsync("/Contact"));
            Assert.Equal(1, await CountAsync(db => db.ContactMessages.CountAsync(m => m.Message == text && m.Email == "taro@example.com")));
        }

        [Fact]
        public async Task Contact_messages_require_sign_in()
        {
            var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

            var response = await client.GetAsync("/Contact/Messages");

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.StartsWith("/Identity/Account/Login", response.Headers.Location?.PathAndQuery);
        }

        [Fact]
        public async Task Contact_messages_are_listed_for_signed_in_users()
        {
            var client = factory.CreateClient();
            var text = $"Listed message {Guid.NewGuid():N}";
            await HtmlForms.PostFormAsync(client, "/Contact", ContactFields(message: text));

            await SignInAsync(client);
            var html = await client.GetStringAsync("/Contact/Messages");

            Assert.Contains(text, html);
            Assert.Contains("taro@example.com", html);
        }

        [Fact]
        public async Task Contact_page_loads_the_max_words_validation()
        {
            var html = await factory.CreateClient().GetStringAsync("/Contact");

            Assert.Contains("additional-methods", html);
            Assert.Contains("data-val-maxwords-max=\"100\"", html);
            Assert.Contains("/js/max-words", html);
            Assert.DoesNotContain("<script>", html);   // no inline scripts
        }

        [Fact]
        public async Task Home_shows_live_values()
        {
            var html = await factory.CreateClient().GetStringAsync("/");
            var users = await CountAsync(db => db.Users.CountAsync());

            Assert.Contains("Today's weather in Tokyo", html);
            Assert.Contains("Slight rain", html);
            Assert.Contains("High 12.0 °C / Low 11.1 °C", html);
            Assert.Contains($"<dd class=\"col-5\">{users}</dd>", html);
            Assert.Contains("Development", html);
            Assert.Contains(".NET", html);
        }

        [Fact]
        public async Task Privacy_shows_record_counts_and_weather_coordinates()
        {
            var html = await factory.CreateClient().GetStringAsync("/Privacy");

            Assert.Contains("latitude 35.6895, longitude 139.6917", html);
            Assert.Contains("hashed password", html);
        }

        [Fact]
        public async Task Footer_shows_the_current_year()
        {
            var html = await factory.CreateClient().GetStringAsync("/Privacy");

            Assert.Contains($"&copy; {DateTime.Now.Year} - SampleApp", html);
        }

        [Fact]
        public async Task Worker_page_shows_runs()
        {
            var html = await factory.CreateClient().GetStringAsync("/Worker");

            Assert.Contains("Runs so far", html);
            Assert.DoesNotContain("Not run yet", html);   // the worker runs once as soon as the app starts
        }

        private async Task<int> CountAsync(Func<ApplicationDbContext, Task<int>> query)
        {
            using var scope = factory.Services.CreateScope();
            return await query(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
        }

        /// <summary>Creates a confirmed user and signs in through the Identity login page.</summary>
        private async Task SignInAsync(HttpClient client)
        {
            var email = $"user-{Guid.NewGuid():N}@example.com";
            const string password = "Passw0rd!";
            using (var scope = factory.Services.CreateScope())
            {
                var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
                var result = await users.CreateAsync(new IdentityUser { UserName = email, Email = email, EmailConfirmed = true }, password);
                Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(e => e.Description)));
            }

            var response = await HtmlForms.PostFormAsync(client, "/Identity/Account/Login", new Dictionary<string, string>
            {
                ["Input.Email"] = email,
                ["Input.Password"] = password,
            });
            response.EnsureSuccessStatusCode();
            Assert.Contains($"Hello {email}!", await response.Content.ReadAsStringAsync());
        }

        private static Dictionary<string, string> ContactFields(string message)
        {
            return new()
            {
                ["Input.Name"] = "Taro",
                ["Input.Email"] = "taro@example.com",
                ["Input.Message"] = message,
            };
        }

        private static int CountOccurrences(string text, string value)
        {
            var count = 0;
            for (var i = text.IndexOf(value, StringComparison.Ordinal); i >= 0; i = text.IndexOf(value, i + value.Length, StringComparison.Ordinal))
            {
                count++;
            }
            return count;
        }
    }
}
