using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace SampleApp.Data
{
    // DbSets are properties (not methods) so that EF Core finds them; EF Core sets them when the context is created.
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
    {
        /// <summary>Messages sent from the Contact page.</summary>
        public DbSet<ContactMessage> ContactMessages { get; set; } = null!;

        /// <summary>Calls to the gRPC Greeter service.</summary>
        public DbSet<Greeting> Greetings { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ContactMessage>().HasIndex(m => m.SentAt);
            builder.Entity<Greeting>().HasIndex(g => g.Name);
        }
    }
}
