using Microsoft.AspNetCore.Mvc.RazorPages;
using SampleApp.Services;

namespace SampleApp.Pages;

public class WorkerModel(WorkerStatus status) : PageModel
{
    public WorkerStatus Status { get; } = status;

    public TimeSpan Interval => Worker.Interval;

    public DateTimeOffset? NextRunAt => Status.LastRunAt + Interval;

    public void OnGet()
    {
    }
}
