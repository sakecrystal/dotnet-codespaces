using Microsoft.AspNetCore.Http.HttpResults;
using SampleApp.Data;
using SampleApp.Services;
using Scalar.AspNetCore;

namespace SampleApp.Startup;

/// <summary>
/// The weather APIs (real forecasts from Open-Meteo), their OpenAPI document / Scalar UI,
/// and the client the weather pages use to call the APIs.
/// </summary>
public static class WeatherSetup
{
    public static IServiceCollection AddWeather(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<WeatherOptions>()
            .Bind(configuration.GetSection(WeatherOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddMemoryCache();
        services.AddSingleton(TimeProvider.System);

        // Calls Open-Meteo (Weather:BaseUrl).
        services.AddHttpClient<OpenMeteoWeatherService>(client =>
        {
            var baseUrl = configuration[$"{WeatherOptions.SectionName}:{nameof(WeatherOptions.BaseUrl)}"]
                ?? throw new InvalidOperationException("Weather:BaseUrl is not set");
            client.BaseAddress = new(baseUrl);
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        // Client used by Pages/Weather and Pages/WeatherApi to call this app's APIs.
        services.AddHttpClient<WeatherForecastClient>(client =>
        {
            var url = configuration["WEATHER_URL"]
                ?? throw new InvalidOperationException("WEATHER_URL is not set");
            client.BaseAddress = new(url);
        });

        // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
        services.AddOpenApi(options =>
        {
            // current workaround for port forwarding in codespaces
            // https://github.com/dotnet/aspnetcore/issues/57332
            options.AddDocumentTransformer((document, context, ct) =>
            {
                document.Servers = [];
                return Task.CompletedTask;
            });
        });

        return services;
    }

    /// <summary>Maps the minimal weather API (/weatherforecast).</summary>
    public static IEndpointRouteBuilder MapWeatherApi(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/weatherforecast", GetForecastAsync)
            .WithName("GetWeatherForecast");
        return endpoints;
    }

    private static async Task<Results<Ok<WeatherReport>, ProblemHttpResult>> GetForecastAsync(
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

    /// <summary>Maps the OpenAPI document (/openapi/v1.json) and the Scalar UI (/scalar).</summary>
    public static IEndpointRouteBuilder MapApiDocumentation(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapOpenApi();
        endpoints.MapScalarApiReference();
        return endpoints;
    }
}
