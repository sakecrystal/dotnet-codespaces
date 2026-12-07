using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SampleApp.Data;
using SampleApp.Services;

namespace SampleApp.Pages;

/// <summary>What personal data this app actually stores or sends, with the current counts from the database.</summary>
public class PrivacyModel(ApplicationDbContext db, IOptions<WeatherOptions> weatherOptions) : PageModel
{
    public int UserCount { get; private set; }

    public int ContactMessageCount { get; private set; }

    public int GreetingCount { get; private set; }

    public WeatherOptions Weather => weatherOptions.Value;

    public async Task OnGetAsync()
    {
        var cancellationToken = HttpContext.RequestAborted;
        UserCount = await db.Users.CountAsync(cancellationToken);
        ContactMessageCount = await db.ContactMessages.CountAsync(cancellationToken);
        GreetingCount = await db.Greetings.CountAsync(cancellationToken);
    }
}
