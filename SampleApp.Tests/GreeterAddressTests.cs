using Microsoft.Extensions.Configuration;

namespace SampleApp.Tests
{
    /// <summary>The Greeter page's gRPC client calls the app's own Kestrel "Grpc" endpoint unless GRPC_URL is set.</summary>
    public class GreeterAddressTests
    {
        [Theory]
        [InlineData("http://*:8082", "http://localhost:8082/")]
        [InlineData("http://+:9000", "http://localhost:9000/")]
        [InlineData("http://0.0.0.0:8082", "http://localhost:8082/")]
        [InlineData("http://localhost:8082", "http://localhost:8082/")]
        public void Uses_the_kestrel_grpc_endpoint(string endpoint, string expected)
        {
            var address = Program.GrpcAddress(Configuration(("Kestrel:Endpoints:Grpc:Url", endpoint)));

            Assert.Equal(expected, address.ToString());
        }

        [Fact]
        public void GRPC_URL_overrides_the_endpoint()
        {
            var address = Program.GrpcAddress(Configuration(
                ("Kestrel:Endpoints:Grpc:Url", "http://*:8082"),
                ("GRPC_URL", "http://greeter.internal:5000")));

            Assert.Equal("http://greeter.internal:5000/", address.ToString());
        }

        [Fact]
        public void Fails_without_an_address()
        {
            Assert.Throws<InvalidOperationException>(() => Program.GrpcAddress(Configuration()));
        }

        private static IConfiguration Configuration(params (string Key, string Value)[] values)
        {
            return new ConfigurationBuilder()
                .AddInMemoryCollection(values.Select(v => new KeyValuePair<string, string?>(v.Key, v.Value)))
                .Build();
        }
    }
}
