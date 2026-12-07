using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SampleApp.Data;

namespace SampleApp.Tests
{
    /// <summary>Environment-dependent behavior: HTTPS redirection and database creation.</summary>
    public class HostingTests(SampleAppFactory factory) : IClassFixture<SampleAppFactory>
    {
        private static readonly WebApplicationFactoryClientOptions NoRedirects = new() { AllowAutoRedirect = false };

        [Fact]
        public async Task No_https_redirect_without_an_https_port()
        {
            var response = await factory.CreateClient(NoRedirects).GetAsync("/Privacy");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task Redirects_to_https_when_an_https_port_is_configured()
        {
            using var https = factory.WithWebHostBuilder(builder => builder.UseSetting("HTTPS_PORT", "8443"));

            var response = await https.CreateClient(NoRedirects).GetAsync("/Privacy");

            Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
            Assert.Equal("https://localhost:8443/Privacy", response.Headers.Location?.ToString());
        }

        [Fact]
        public async Task Production_creates_the_database_and_serves_pages()
        {
            using var production = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));

            var html = await production.CreateClient().GetStringAsync("/Privacy");

            Assert.Contains("hashed password", html);   // the page reads counts from the database
            using var scope = production.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        }

        [Fact]
        public async Task Production_has_no_api_reference()
        {
            using var production = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));

            var response = await production.CreateClient().GetAsync("/openapi/v1.json");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }
}
