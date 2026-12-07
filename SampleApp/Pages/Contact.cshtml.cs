using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SampleApp.Validation;

namespace SampleApp.Pages;

public class ContactModel(ILogger<ContactModel> logger) : PageModel
{
    public const int MaxWords = 100;

    public int MaxMessageWords => MaxWords;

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

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        // This sample has nowhere to send the message, so it is only written to the log.
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Contact message from {Name} <{Email}>: {Message}", Input.Name, Input.Email, Input.Message);
        }

        SentMessage = $"Thank you, {Input.Name}. Your message has been sent.";
        return RedirectToPage();
    }
}
