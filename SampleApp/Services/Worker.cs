namespace SampleApp.Services;

public class Worker(ILogger<Worker> logger, WorkerStatus status) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTimeOffset.Now;
            status.RecordRun(now);

            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Worker running at: {time}", now);
            }
            await Task.Delay(Interval, stoppingToken);
        }
    }
}
