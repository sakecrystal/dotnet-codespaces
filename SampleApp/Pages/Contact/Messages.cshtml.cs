using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SampleApp.Data;

namespace SampleApp.Pages.Contact
{
    /// <summary>Lists the messages saved from the Contact page. They contain personal data, so sign-in is required.</summary>
    [Authorize]
    public class ContactMessagesModel(ApplicationDbContext db) : PageModel
    {
        public const int PageSize = 50;

        public IReadOnlyList<ContactMessage> Messages { get; private set; } = [];

        public int TotalCount { get; private set; }

        public async Task OnGetAsync()
        {
            TotalCount = await db.ContactMessages.CountAsync(HttpContext.RequestAborted);
            // SQLite can't ORDER BY DateTimeOffset, so the newest are found by Id (assigned in order of saving).
            Messages = await db.ContactMessages
                .OrderByDescending(m => m.Id)
                .Take(PageSize)
                .AsNoTracking()
                .ToListAsync(HttpContext.RequestAborted);
        }
    }
}
