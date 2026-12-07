using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using SampleApp.Data;
using SampleApp.Greet;
using SampleApp.Services;

namespace SampleApp.Tests;

/// <summary>
/// Runs SampleApp in memory (TestServer) for the integration tests.
/// - Uses a temporary SQLite database instead of SampleApp/app.db.
/// - Sends the weather pages' HTTP calls and the Greeter page's gRPC calls to the
///   in-memory server, so no real ports (8080/8082) are needed.
/// - Replaces Open-Meteo with <see cref="OpenMeteoStub"/>.
/// </summary>
public class SampleAppFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"sampleapp-tests-{Guid.NewGuid():N}.db");

    public OpenMeteoStub OpenMeteo { get; }

    public SampleAppFactory() : this(new OpenMeteoStub())
    {
    }

    protected SampleAppFactory(OpenMeteoStub openMeteo)
    {
        OpenMeteo = openMeteo;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", $"DataSource={_databasePath}");

        builder.ConfigureServices(services =>
        {
            services.AddHttpClient<OpenMeteoWeatherService>()
                .ConfigurePrimaryHttpMessageHandler(() => OpenMeteo);
            services.AddHttpClient<WeatherForecastClient>()
                .ConfigurePrimaryHttpMessageHandler(() => Server.CreateHandler());
            services.AddGrpcClient<Greeter.GreeterClient>()
                .ConfigurePrimaryHttpMessageHandler(() => Server.CreateHandler());
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            SqliteConnection.ClearAllPools();
            File.Delete(_databasePath);
        }
    }
}

/// <summary>The app with Open-Meteo returning errors.</summary>
public sealed class WeatherUnavailableFactory() : SampleAppFactory(new OpenMeteoStub(fail: true));
