using SampleApp.Greet;
using SampleApp.Services;

namespace SampleApp.Startup;

/// <summary>The gRPC Greeter service and the client used by Pages/Greeter.</summary>
public static class GreeterSetup
{
    public static IServiceCollection AddGreeter(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddGrpc();
        services.AddGrpcClient<Greeter.GreeterClient>(options =>
        {
            var url = configuration["GRPC_URL"]
                ?? throw new InvalidOperationException("GRPC_URL is not set");
            options.Address = new(url);
        });
        return services;
    }

    /// <summary>Maps greet.Greeter (HTTP/2 only; served on the Kestrel "Grpc" endpoint, port 8082 by default).</summary>
    public static IEndpointRouteBuilder MapGreeter(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGrpcService<GreeterService>();
        return endpoints;
    }
}
