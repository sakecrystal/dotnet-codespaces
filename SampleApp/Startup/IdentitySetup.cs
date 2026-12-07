using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SampleApp.Data;

namespace SampleApp.Startup;

/// <summary>Login and registration (ASP.NET Core Identity) stored in SQLite.</summary>
public static class IdentitySetup
{
    public static IServiceCollection AddSampleIdentity(this IServiceCollection services)
    {
        // The connection string is read when the DbContext is created, so it can be overridden
        // by configuration added later (for example by the tests).
        services.AddDbContext<ApplicationDbContext>((provider, options) =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
            options.UseSqlite(connectionString);
        });
        services.AddDatabaseDeveloperPageExceptionFilter();
        services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = true)
            .AddEntityFrameworkStores<ApplicationDbContext>();

        return services;
    }

    /// <summary>Creates or upgrades the SQLite database (app.db) by applying the EF Core migrations.</summary>
    public static WebApplication MigrateIdentityDatabase(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.Migrate();
        return app;
    }
}
