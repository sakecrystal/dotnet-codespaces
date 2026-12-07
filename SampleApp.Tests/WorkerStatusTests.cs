using SampleApp.Services;

namespace SampleApp.Tests
{
    public class WorkerStatusTests
    {
        [Fact]
        public void New_status_has_no_runs()
        {
            var status = new WorkerStatus(TimeProvider.System);

            Assert.Equal(0, status.RunCount());
            Assert.Null(status.LastRunAt());
        }

        [Fact]
        public void RecordRun_updates_count_and_last_run()
        {
            var status = new WorkerStatus(TimeProvider.System);
            var first = DateTimeOffset.Now;
            var second = first.AddMinutes(1);

            status.RecordRun(first);
            status.RecordRun(second);

            Assert.Equal(2, status.RunCount());
            Assert.Equal(second, status.LastRunAt());
        }
    }
}
