using Grpc.Core;
using SampleApp.Greet;

namespace SampleApp.Services;

public class GreeterService(ILogger<GreeterService> logger) : Greeter.GreeterBase
{
    public override Task<HelloReply> SayHello(HelloRequest request, ServerCallContext context)
    {
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("The message is received from {Name}", request.Name);
        }

        return Task.FromResult(new HelloReply
        {
            Message = "Hello " + request.Name
        });
    }
}
