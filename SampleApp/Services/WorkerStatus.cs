namespace SampleApp.Services
{
    /// <summary>
    /// What the background <see cref="Worker"/> has done so far, shown on the Worker page.
    /// Registered as a singleton and shared between the worker and the page.
    /// </summary>
    public class WorkerStatus(TimeProvider timeProvider)
    {
        private int _runCount;
        private long _lastRunTicks;

        public DateTimeOffset StartedAt { get; } = timeProvider.GetLocalNow();

        public int RunCount()
        {
            return Volatile.Read(ref _runCount);
        }

        public DateTimeOffset? LastRunAt()
        {
            var ticks = Interlocked.Read(ref _lastRunTicks);
            return ticks == 0 ? null : new DateTimeOffset(ticks, StartedAt.Offset);
        }

        public void RecordRun(DateTimeOffset at)
        {
            Interlocked.Exchange(ref _lastRunTicks, at.Ticks);
            Interlocked.Increment(ref _runCount);
        }
    }
}
