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

        // MVC (Controllers/Views) and API controllers (Controllers/Api)
        builder.Services.AddControllersWithViews();

        // gRPC (Protos/greet.proto, Services/GreeterService.cs)
        builder.Services.AddGrpc();

        // Background worker (Services/Worker.cs)
        builder.Services.AddHostedService<Worker>();

        // Blazor Server (Pages/_Host.cshtml, *.razor)
        builder.Services.AddRazorPages();
        builder.Services.AddServerSideBlazor();

        // Client used by the Blazor page to call the weather API below.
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
            app.UseExceptionHandler("/Home/Error");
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

        // MVC and API controllers (/api/weatherforecast)
        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}")
            .WithStaticAssets();
        app.MapControllers();

        // Razor Pages (Identity UI under /Identity/Account/...)
        app.MapRazorPages()
            .WithStaticAssets();

        // gRPC (HTTP/2 on the port configured as Kestrel:Endpoints:Grpc, 8082 by default)
        app.MapGrpcService<GreeterService>();

        // Blazor
        app.MapBlazorHub();
        app.MapFallbackToPage("/_Host");

        app.Run();
    }
}
