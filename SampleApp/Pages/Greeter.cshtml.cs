using System.ComponentModel.DataAnnotations;
using Grpc.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SampleApp.Greet;

namespace SampleApp.Pages;

public class GreeterModel(Greeter.GreeterClient greeterClient, ILogger<GreeterModel> logger) : PageModel
{
    [BindProperty]
    [Required]
    [StringLength(50)]
    [Display(Name = "Name")]
    public string Name { get; set; } = "";

    public string? Reply { get; private set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            var reply = await greeterClient.SayHelloAsync(new HelloRequest { Name = Name },
                cancellationToken: HttpContext.RequestAborted);
            Reply = reply.Message;
        }
        catch (RpcException ex)
        {
            logger.LogError(ex, "gRPC call to Greeter failed");
            ModelState.AddModelError(string.Empty, $"The gRPC service could not be reached ({ex.StatusCode}).");
        }

        return Page();
    }
}
