using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using SampleApp.Data;
using SampleApp.Services;

namespace SampleApp.Pages
{
    /// <summary>What personal data this app actually stores or sends, with the current counts from the database.</summary>
    public class PrivacyModel(ApplicationDbContext db, IOptions<WeatherOptions> weatherOptions) : PageModel
    {
        public DatabaseCounts Counts { get; private set; } = new(0, 0, 0);

        public WeatherOptions Weather()
        {
            return weatherOptions.Value;
        }

        public async Task OnGetAsync()
        {
            Counts = await DatabaseCounts.ReadAsync(db, HttpContext.RequestAborted);
        }
    }
}
