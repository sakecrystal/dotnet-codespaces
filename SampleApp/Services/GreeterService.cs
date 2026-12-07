using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using SampleApp.Data;
using SampleApp.Greet;

namespace SampleApp.Services
{
    /// <summary>gRPC greet.Greeter. Records every greeting in the database and replies with the real count and server time.</summary>
    public class GreeterService(ApplicationDbContext db, TimeProvider timeProvider, ILogger<GreeterService> logger)
        : Greeter.GreeterBase
    {
        public const int MaxNameLength = 50;

        public override async Task<HelloReply> SayHello(HelloRequest request, ServerCallContext context)
        {
            var name = request.Name.Trim();
            if (name.Length is 0 or > MaxNameLength)
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, $"Name must be 1-{MaxNameLength} characters."));
            }

            var now = timeProvider.GetUtcNow();
            db.Greetings.Add(new Greeting { Name = name, GreetedAt = now });
            await db.SaveChangesAsync(context.CancellationToken);

            var count = await db.Greetings.CountAsync(g => g.Name == name, context.CancellationToken);

            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Greeting #{Count} for {Name}", count, name);
            }

            return new HelloReply
            {
                Message = "Hello " + name,
                GreetingCount = count,
                ServerTime = Timestamp.FromDateTimeOffset(now),
            };
        }
    }
}
