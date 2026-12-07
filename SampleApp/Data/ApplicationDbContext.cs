using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace SampleApp.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
{
    /// <summary>Messages sent from the Contact page.</summary>
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    /// <summary>Calls to the gRPC Greeter service.</summary>
    public DbSet<Greeting> Greetings => Set<Greeting>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ContactMessage>().HasIndex(m => m.SentAt);
        builder.Entity<Greeting>().HasIndex(g => g.Name);
    }
}
