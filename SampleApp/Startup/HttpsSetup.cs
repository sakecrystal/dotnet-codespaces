namespace SampleApp.Startup;

/// <summary>HTTPS redirection and HSTS, used only when the app has an HTTPS port to redirect to.</summary>
public static class HttpsSetup
{
    /// <summary>
    /// The configuration key ASP.NET Core reads the HTTPS port from
    /// (set it with the ASPNETCORE_HTTPS_PORT or HTTPS_PORT environment variable).
    /// </summary>
    public const string HttpsPortKey = "HTTPS_PORT";

    /// <summary>
    /// The app itself only serves HTTP (ports 8080/8082). Redirecting to HTTPS only makes sense when an
    /// HTTPS port is configured (for example a TLS reverse proxy in front of the app); otherwise the
    /// redirection middleware would log "Failed to determine the https port for redirect" on every request.
    /// </summary>
    public static WebApplication UseHttpsWhenConfigured(this WebApplication app)
    {
        if (string.IsNullOrEmpty(app.Configuration[HttpsPortKey]))
        {
            return app;
        }

        if (!app.Environment.IsDevelopment())
        {
            // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
            app.UseHsts();
        }
        app.UseHttpsRedirection();
        return app;
    }
}
