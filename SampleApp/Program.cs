using SampleApp.Startup;

namespace SampleApp;

public partial class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Each feature is set up in Startup/*.cs.
        builder.Services.AddSampleIdentity();                           // Startup/IdentitySetup.cs
        builder.Services.AddRazorPages();                               // Pages/*.cshtml
        builder.Services.AddControllers();                              // Controllers/Api
        builder.Services.AddWeather(builder.Configuration);             // Startup/WeatherSetup.cs
        builder.Services.AddGreeter(builder.Configuration);             // Startup/GreeterSetup.cs
        builder.Services.AddBackgroundWorker();                         // Startup/WorkerSetup.cs

        var app = builder.Build();

        if (app.Environment.IsDevelopment())
        {
            app.UseMigrationsEndPoint();
            app.MapApiDocumentation();                                  // /openapi/v1.json, /scalar
            app.MigrateIdentityDatabase();                              // creates/updates app.db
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
        app.MapWeatherApi();                                            // /weatherforecast
        app.MapControllers();                                           // /api/weatherforecast
        app.MapRazorPages()                                             // pages + Identity UI
            .WithStaticAssets();
        app.MapGreeter();                                               // gRPC greet.Greeter

        app.Run();
    }
}
