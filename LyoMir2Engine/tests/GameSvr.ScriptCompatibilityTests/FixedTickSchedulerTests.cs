using GameSvr.Simulation;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class FixedTickSchedulerTests
{
    [Fact]
    public void SchedulerUsesFixedDeadlinesWithoutAccumulatingExecutionDrift()
    {
        var clock = new FakeClock();
        var contexts = new List<FixedTickContext>();
        var scheduler = CreateScheduler(clock, maxCatchUpTicks: 4);

        scheduler.Run(
            () => contexts.Count < 5,
            context =>
            {
                contexts.Add(context);
                clock.Advance(TimeSpan.FromMilliseconds(3));
            });

        Assert.Equal(5, contexts.Count);
        Assert.All(contexts, context => Assert.Equal(TimeSpan.Zero, context.SchedulingLag));
        Assert.All(contexts, context => Assert.False(context.IsCatchUp));
        Assert.Equal(TimeSpan.FromMilliseconds(83), clock.Elapsed);
    }

    [Fact]
    public void SchedulerCapsCatchUpAndReportsSkippedTicks()
    {
        var clock = new FakeClock();
        var contexts = new List<FixedTickContext>();
        var events = new List<FixedTickSchedulerEvent>();
        var scheduler = CreateScheduler(clock, maxCatchUpTicks: 3, observer: events.Add);

        scheduler.Run(
            () => contexts.Count < 5,
            context =>
            {
                contexts.Add(context);
                if (context.TickIndex == 0)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(200));
                }
            });

        var catchUpLimited = Assert.Single(events, item => item.Kind == FixedTickSchedulerEventKind.CatchUpLimited);
        Assert.Equal(7, catchUpLimited.SkippedTicks);
        Assert.Equal(5, contexts.Count);
        Assert.True(contexts.Count(item => item.IsCatchUp) >= 3);
    }

    [Fact]
    public void SchedulerReportsTicksThatExceedTheirBudget()
    {
        var clock = new FakeClock();
        var events = new List<FixedTickSchedulerEvent>();
        var options = new FixedTickSchedulerOptions(
            TimeSpan.FromMilliseconds(20),
            2,
            TimeSpan.FromMilliseconds(5),
            TimeSpan.FromMilliseconds(100),
            TimeSpan.Zero);
        var scheduler = new FixedTickScheduler(options, clock, new AdvancingWaitStrategy(clock), events.Add);
        var count = 0;

        scheduler.Run(
            () => count < 1,
            _ =>
            {
                count++;
                clock.Advance(TimeSpan.FromMilliseconds(6));
            });

        var overBudget = Assert.Single(events, item => item.Kind == FixedTickSchedulerEventKind.TickOverBudget);
        Assert.Equal(TimeSpan.FromMilliseconds(6), overBudget.Duration);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void SchedulerRejectsNonPositiveCatchUpLimit(int maxCatchUpTicks)
    {
        var options = new FixedTickSchedulerOptions(
            TimeSpan.FromMilliseconds(20),
            maxCatchUpTicks,
            TimeSpan.FromMilliseconds(20),
            TimeSpan.FromMilliseconds(100),
            TimeSpan.Zero);

        Assert.Throws<ArgumentOutOfRangeException>(() => new FixedTickScheduler(options));
    }

    private static FixedTickScheduler CreateScheduler(
        FakeClock clock,
        int maxCatchUpTicks,
        Action<FixedTickSchedulerEvent>? observer = null)
    {
        var options = new FixedTickSchedulerOptions(
            TimeSpan.FromMilliseconds(20),
            maxCatchUpTicks,
            TimeSpan.FromMilliseconds(500),
            TimeSpan.FromMilliseconds(100),
            TimeSpan.Zero);
        return new FixedTickScheduler(options, clock, new AdvancingWaitStrategy(clock), observer);
    }

    private sealed class FakeClock : IMonotonicClock
    {
        public long Frequency => TimeSpan.TicksPerSecond;

        public long Timestamp { get; private set; }

        public TimeSpan Elapsed => TimeSpan.FromTicks(Timestamp);

        public long GetTimestamp() => Timestamp;

        public void Advance(TimeSpan duration)
        {
            Timestamp += duration.Ticks;
        }
    }

    private sealed class AdvancingWaitStrategy : ITickWaitStrategy
    {
        private readonly FakeClock _clock;

        public AdvancingWaitStrategy(FakeClock clock)
        {
            _clock = clock;
        }

        public void Wait(TimeSpan duration)
        {
            _clock.Advance(duration);
        }
    }
}
