using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SampleApp.Data;
using SampleApp.Greet;
using SampleApp.Services;
using Scalar.AspNetCore;

namespace SampleApp
{
    public partial class Program
    {
        /// <summary>
        /// The configuration key ASP.NET Core reads the HTTPS port from
        /// (set it with the ASPNETCORE_HTTPS_PORT or HTTPS_PORT environment variable).
        /// </summary>
        public const string HttpsPortKey = "HTTPS_PORT";

        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            var configuration = builder.Configuration;

            // ---- Services ----

            // The current time: saved records, greetings, the background worker and the weather cache.
            builder.Services.AddSingleton(TimeProvider.System);

            // SQLite database (app.db): Identity users, contact messages and gRPC greetings.
            // The connection string is read when the DbContext is created, so it can be overridden
            // by configuration added later (for example by the tests).
            builder.Services.AddDbContext<ApplicationDbContext>((provider, options) =>
            {
                var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection")
                    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
                options.UseSqlite(connectionString);
            });
            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            // Login and registration (ASP.NET Core Identity UI under /Identity/Account/...).
            builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = true)
                .AddEntityFrameworkStores<ApplicationDbContext>();

            // Razor Pages (Pages/*.cshtml) and API controllers (Controllers/Api).
            builder.Services.AddRazorPages();
            builder.Services.AddControllers();

            // Weather: real forecasts from Open-Meteo (Weather section of appsettings.json), cached.
            // Used by both weather APIs, the Weather page and the home page.
            builder.Services.AddOptions<WeatherOptions>()
                .Bind(configuration.GetSection(WeatherOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();
            builder.Services.AddMemoryCache();
            builder.Services.AddHttpClient<OpenMeteoWeatherService>(client =>
            {
                var baseUrl = configuration[$"{WeatherOptions.SectionName}:{nameof(WeatherOptions.BaseUrl)}"]
                    ?? throw new InvalidOperationException("Weather:BaseUrl is not set");
                client.BaseAddress = new(baseUrl);
                client.Timeout = TimeSpan.FromSeconds(10);
            });

            // OpenAPI document for the weather APIs. Learn more at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi(options =>
            {
                // current workaround for port forwarding in codespaces
                // https://github.com/dotnet/aspnetcore/issues/57332
                options.AddDocumentTransformer((document, context, ct) =>
                {
                    document.Servers = [];
                    return Task.CompletedTask;
                });
            });

            // gRPC service (Protos/greet.proto, Services/GreeterService.cs) and the client used by the Greeter page.
            builder.Services.AddGrpc();
            builder.Services.AddGrpcClient<Greeter.GreeterClient>(options => options.Address = GrpcAddress(configuration));

            // Background worker (Services/Worker.cs); its status is shown on the Worker page and the home page.
            builder.Services.AddSingleton<WorkerStatus>();
            builder.Services.AddHostedService<Worker>();

            var app = builder.Build();

            // ---- Database ----

            // Create or upgrade app.db by applying the EF Core migrations (in every environment).
            using (var scope = app.Services.CreateScope())
            {
                scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.Migrate();
            }

            // ---- Request pipeline ----

            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
                app.MapOpenApi();                                           // /openapi/v1.json
                app.MapScalarApiReference();                                // /scalar
            }
            else
            {
                app.UseExceptionHandler("/Error");
            }

            // The app itself only serves HTTP (ports 8080/8082). Redirect to HTTPS only when an HTTPS port is
            // configured (for example a TLS reverse proxy in front of the app); otherwise the redirection
            // middleware would log "Failed to determine the https port for redirect" on every request.
            if (!string.IsNullOrEmpty(app.Configuration[HttpsPortKey]))
            {
                if (!app.Environment.IsDevelopment())
                {
                    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                    app.UseHsts();
                }
                app.UseHttpsRedirection();
            }

            app.UseRouting();
            app.UseAuthorization();

            app.MapStaticAssets();

            // ---- Endpoints ----

            app.MapGet("/weatherforecast", GetWeatherForecastAsync)        // minimal API
                .WithName("GetWeatherForecast");
            app.MapControllers();                                           // /api/weatherforecast
            app.MapRazorPages()                                             // pages + Identity UI
                .WithStaticAssets();
            app.MapGrpcService<GreeterService>();                           // gRPC greet.Greeter (HTTP/2 port 8082)

            app.Run();
        }

        /// <summary>GET /weatherforecast: the forecast from Open-Meteo, or 503 if it is unavailable.</summary>
        private static async Task<Results<Ok<WeatherReport>, ProblemHttpResult>> GetWeatherForecastAsync(
            OpenMeteoWeatherService weather, CancellationToken cancellationToken)
        {
            try
            {
                return TypedResults.Ok(await weather.GetReportAsync(cancellationToken));
            }
            catch (WeatherUnavailableException ex)
            {
                return TypedResults.Problem(ex.Message, statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        }

        /// <summary>
        /// Where the Greeter page sends its gRPC calls: GRPC_URL if set (for example when the service runs elsewhere),
        /// otherwise this app's own Kestrel "Grpc" endpoint, with a listen-on-all-interfaces host replaced by localhost.
        /// </summary>
        public static Uri GrpcAddress(IConfiguration configuration)
        {
            if (configuration["GRPC_URL"] is { Length: > 0 } url)
            {
                return new Uri(url);
            }

            var endpoint = configuration["Kestrel:Endpoints:Grpc:Url"]
                ?? throw new InvalidOperationException("Set Kestrel:Endpoints:Grpc:Url or GRPC_URL for the Greeter page's gRPC client.");
            var builder = new UriBuilder(endpoint.Replace("://*", "://localhost", StringComparison.Ordinal)
                                                 .Replace("://+", "://localhost", StringComparison.Ordinal));
            if (builder.Host is "0.0.0.0" or "[::]")
            {
                builder.Host = "localhost";
            }
            return builder.Uri;
        }
    }
}
