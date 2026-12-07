using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SampleApp.Data;
using SampleApp.Services;
using Scalar.AspNetCore;

namespace SampleApp;

public partial class Program
{
    private static readonly string[] Summaries =
    [
        "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
    ];

    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Identity (login/registration) backed by SQLite
        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
        builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlite(connectionString));
        builder.Services.AddDatabaseDeveloperPageExceptionFilter();
        builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = true)
            .AddEntityFrameworkStores<ApplicationDbContext>();

        // Razor Pages (Pages/*.cshtml) and API controllers (Controllers/Api)
        builder.Services.AddRazorPages();
        builder.Services.AddControllers();

        // gRPC (Protos/greet.proto, Services/GreeterService.cs)
        builder.Services.AddGrpc();

        // gRPC client used by the Greeter page (Pages/Greeter.cshtml) to call the service above.
        builder.Services.AddGrpcClient<SampleApp.Greet.Greeter.GreeterClient>(o =>
        {
            var url = builder.Configuration["GRPC_URL"]
                ?? throw new InvalidOperationException("GRPC_URL is not set");

            o.Address = new(url);
        });

        // Background worker (Services/Worker.cs); its status is shown on the Worker page.
        builder.Services.AddSingleton<WorkerStatus>();
        builder.Services.AddHostedService<Worker>();

        // Client used by the Weather page (Pages/Weather.cshtml) to call the weather API below.
        builder.Services.AddHttpClient<WeatherForecastClient>(c =>
        {
            var url = builder.Configuration["WEATHER_URL"]
                ?? throw new InvalidOperationException("WEATHER_URL is not set");

            c.BaseAddress = new(url);
        });

        // OpenAPI document for the weather API.
        // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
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

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.UseMigrationsEndPoint();
            app.MapOpenApi();
            app.MapScalarApiReference();

            // Create/upgrade the SQLite database (app.db) for Identity.
            using var scope = app.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.Migrate();
        }
        else
        {
            app.UseExceptionHandler("/Error");
            // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseRouting();

        app.UseAuthorization();

        app.MapStaticAssets();

        // Weather API
        app.MapGet("/weatherforecast", () =>
            Enumerable.Range(1, 5).Select(index => new WeatherForecast
            {
                Date = DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
                TemperatureC = Random.Shared.Next(-20, 55),
                Summary = Summaries[Random.Shared.Next(Summaries.Length)]
            })
            .ToArray())
            .WithName("GetWeatherForecast");

        // API controllers (/api/weatherforecast)
        app.MapControllers();

        // Razor Pages: Pages/*.cshtml and the Identity UI under /Identity/Account/...
        app.MapRazorPages()
            .WithStaticAssets();

        // gRPC (HTTP/2 on the port configured as Kestrel:Endpoints:Grpc, 8082 by default)
        app.MapGrpcService<GreeterService>();

        app.Run();
    }
}
