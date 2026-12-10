namespace GameSvr.Simulation.Tests;

public sealed class FixedTickSchedulerTelemetryTests
{
    [Fact]
    public void CoreReportsTickAndSkippedWorkThroughInjectedTelemetry()
    {
        var clock = new ManualClock();
        var telemetry = new RecordingTelemetry();
        var scheduler = new FixedTickScheduler(
            new FixedTickSchedulerOptions(
                TimeSpan.FromMilliseconds(10),
                1,
                TimeSpan.FromMilliseconds(20),
                TimeSpan.FromSeconds(1),
                TimeSpan.Zero),
            clock,
            new AdvancingWait(clock),
            telemetry: telemetry);
        int ticks = 0;

        scheduler.Run(
            () => ticks < 2,
            _ =>
            {
                ticks++;
                if (ticks == 1)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(35));
                }
            });

        Assert.Equal(2, telemetry.TickCount);
        Assert.Equal(2, telemetry.SkippedTicks);
    }

    private sealed class RecordingTelemetry : IFixedTickSchedulerTelemetry
    {
        public int TickCount;
        public int SkippedTicks;

        public void RecordTick(TimeSpan schedulingLag, TimeSpan executionDuration, bool isCatchUp) =>
            Interlocked.Increment(ref TickCount);

        public void RecordSkippedTicks(int count) => Interlocked.Add(ref SkippedTicks, count);
    }

    private sealed class ManualClock : IMonotonicClock
    {
        private long _timestamp;
        public long Frequency => 1_000;
        public long GetTimestamp() => _timestamp;
        public void Advance(TimeSpan duration) => _timestamp += (long)duration.TotalMilliseconds;
    }

    private sealed class AdvancingWait(ManualClock clock) : ITickWaitStrategy
    {
        public void Wait(TimeSpan duration) => clock.Advance(duration);
    }
}
