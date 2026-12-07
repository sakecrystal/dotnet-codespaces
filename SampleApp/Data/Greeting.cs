using System.ComponentModel.DataAnnotations;

namespace SampleApp.Data
{
    /// <summary>One call to the gRPC Greeter service (greet.Greeter/SayHello).</summary>
    public class Greeting
    {
        public int Id { get; set; }

        [MaxLength(50)]
        public required string Name { get; set; }

        public DateTimeOffset GreetedAt { get; set; }
    }
}
