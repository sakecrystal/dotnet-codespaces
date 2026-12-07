using System.ComponentModel.DataAnnotations;

namespace SampleApp.Data
{
    /// <summary>A message sent from the Contact page.</summary>
    public class ContactMessage
    {
        public int Id { get; set; }

        [MaxLength(50)]
        public required string Name { get; set; }

        [MaxLength(256)]
        public required string Email { get; set; }

        [MaxLength(2000)]
        public required string Message { get; set; }

        public DateTimeOffset SentAt { get; set; }
    }
}
