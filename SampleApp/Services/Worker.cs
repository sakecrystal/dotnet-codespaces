namespace SampleApp.Services
{
    /// <summary>Background service that runs every <see cref="Interval"/> and records each run in <see cref="WorkerStatus"/>.</summary>
    public class Worker(ILogger<Worker> logger, WorkerStatus status, TimeProvider timeProvider) : BackgroundService
    {
        public static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var now = timeProvider.GetLocalNow();
                status.RecordRun(now);

                if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation("Worker running at: {Time}", now);
                }
                await Task.Delay(Interval, timeProvider, stoppingToken);
            }
        }
    }
}
