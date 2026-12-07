using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SampleApp.Data;
using SampleApp.Validation;

namespace SampleApp.Pages.Contact
{
    public class ContactModel(ApplicationDbContext db, TimeProvider timeProvider, ILogger<ContactModel> logger) : PageModel
    {
        public const int MaxWords = 100;

        public int MaxMessageWords()
        {
            return MaxWords;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        [TempData]
        public string? SentMessage { get; set; }

        public class InputModel
        {
            [Required]
            [StringLength(50)]
            [Display(Name = "Name")]
            public string Name { get; set; } = "";

            [Required]
            [EmailAddress]
            [StringLength(256)]
            [Display(Name = "Email")]
            public string Email { get; set; } = "";

            [Required]
            [StringLength(2000)]
            [MaxWords(MaxWords)]
            [Display(Name = "Message")]
            public string Message { get; set; } = "";
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var message = new ContactMessage
            {
                Name = Input.Name.Trim(),
                Email = Input.Email.Trim(),
                Message = Input.Message.Trim(),
                SentAt = timeProvider.GetUtcNow(),
            };
            db.ContactMessages.Add(message);
            await db.SaveChangesAsync(HttpContext.RequestAborted);

            // Don't write the name, email or message to the log (personal data); the ID is enough to find it.
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Contact message {Id} saved", message.Id);
            }

            SentMessage = $"Thank you, {message.Name}. Your message has been saved (No. {message.Id}).";
            return RedirectToPage();
        }
    }
}
