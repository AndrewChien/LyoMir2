using System.Diagnostics;

namespace GameSvr.Simulation;

public readonly record struct FixedTickSchedulerOptions(
    TimeSpan TickInterval,
    int MaxCatchUpTicks,
    TimeSpan TickBudget,
    TimeSpan OverloadLagThreshold,
    TimeSpan WarningCooldown)
{
    public static FixedTickSchedulerOptions FromEnvironment()
    {
        var interval = TimeSpan.FromMilliseconds(ReadPositiveInt("LYOMIR2_WORLD_TICK_MS", 20));
        return new FixedTickSchedulerOptions(
            interval,
            ReadPositiveInt("LYOMIR2_WORLD_MAX_CATCH_UP_TICKS", 4),
            TimeSpan.FromMilliseconds(ReadPositiveInt("LYOMIR2_WORLD_TICK_BUDGET_MS", (int)interval.TotalMilliseconds)),
            TimeSpan.FromMilliseconds(ReadPositiveInt("LYOMIR2_WORLD_OVERLOAD_LAG_MS", 100)),
            TimeSpan.FromMilliseconds(ReadPositiveInt("LYOMIR2_WORLD_TICK_WARNING_COOLDOWN_MS", 5000)));
    }

    public void Validate()
    {
        if (TickInterval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(TickInterval));
        }

        if (MaxCatchUpTicks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MaxCatchUpTicks));
        }

        if (TickBudget <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(TickBudget));
        }

        if (OverloadLagThreshold < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(OverloadLagThreshold));
        }

        if (WarningCooldown < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(WarningCooldown));
        }
    }

    private static int ReadPositiveInt(string name, int fallback)
    {
        return int.TryParse(Environment.GetEnvironmentVariable(name), out var value) && value > 0
            ? value
            : fallback;
    }
}

public readonly record struct FixedTickContext(
    long TickIndex,
    TimeSpan FixedDelta,
    TimeSpan SchedulingLag,
    bool IsCatchUp);

public enum FixedTickSchedulerEventKind
{
    TickOverBudget,
    CatchUpLimited,
    OverloadDetected
}

public readonly record struct FixedTickSchedulerEvent(
    FixedTickSchedulerEventKind Kind,
    long TickIndex,
    TimeSpan Duration,
    TimeSpan SchedulingLag,
    int SkippedTicks);

public interface IMonotonicClock
{
    long Frequency { get; }

    long GetTimestamp();
}

public interface ITickWaitStrategy
{
    void Wait(TimeSpan duration);
}

public sealed class StopwatchMonotonicClock : IMonotonicClock
{
    public static readonly StopwatchMonotonicClock Instance = new();

    private StopwatchMonotonicClock()
    {
    }

    public long Frequency => Stopwatch.Frequency;

    public long GetTimestamp() => Stopwatch.GetTimestamp();
}

public sealed class HybridTickWaitStrategy : ITickWaitStrategy
{
    public static readonly HybridTickWaitStrategy Instance = new();
    private static readonly TimeSpan SleepReserve = TimeSpan.FromMilliseconds(1);

    private HybridTickWaitStrategy()
    {
    }

    public void Wait(TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero)
        {
            Thread.Yield();
            return;
        }

        if (duration > SleepReserve)
        {
            Thread.Sleep(duration - SleepReserve);
            return;
        }

        Thread.SpinWait(64);
    }
}

public interface IFixedTickSchedulerTelemetry
{
    void RecordTick(TimeSpan schedulingLag, TimeSpan executionDuration, bool isCatchUp);

    void RecordSkippedTicks(int count);
}

public sealed class FixedTickScheduler
{
    private readonly FixedTickSchedulerOptions _options;
    private readonly IMonotonicClock _clock;
    private readonly ITickWaitStrategy _waitStrategy;
    private readonly Action<FixedTickSchedulerEvent> _eventObserver;
    private readonly IFixedTickSchedulerTelemetry? _telemetry;
    private readonly long _intervalTimestampTicks;
    private readonly long _warningCooldownTimestampTicks;
    private long _nextWarningTimestamp;

    public FixedTickScheduler(
        FixedTickSchedulerOptions options,
        IMonotonicClock? clock = null,
        ITickWaitStrategy? waitStrategy = null,
        Action<FixedTickSchedulerEvent>? eventObserver = null,
        IFixedTickSchedulerTelemetry? telemetry = null)
    {
        options.Validate();
        _options = options;
        _clock = clock ?? StopwatchMonotonicClock.Instance;
        _waitStrategy = waitStrategy ?? HybridTickWaitStrategy.Instance;
        _eventObserver = eventObserver ?? (_ => { });
        _telemetry = telemetry;
        _intervalTimestampTicks = ToTimestampTicks(options.TickInterval, _clock.Frequency);
        _warningCooldownTimestampTicks = ToTimestampTicks(options.WarningCooldown, _clock.Frequency, allowZero: true);
    }

    public void Run(Func<bool> shouldContinue, Action<FixedTickContext> executeTick)
    {
        ArgumentNullException.ThrowIfNull(shouldContinue);
        ArgumentNullException.ThrowIfNull(executeTick);

        var nextDeadline = _clock.GetTimestamp();
        var tickIndex = 0L;
        _nextWarningTimestamp = nextDeadline;

        while (shouldContinue())
        {
            var now = _clock.GetTimestamp();
            if (now < nextDeadline)
            {
                _waitStrategy.Wait(ToTimeSpan(nextDeadline - now, _clock.Frequency));
                continue;
            }

            var dueTicks = 1L + ((now - nextDeadline) / _intervalTimestampTicks);
            var ticksToRun = (int)Math.Min(dueTicks, _options.MaxCatchUpTicks);
            for (var catchUpIndex = 0; catchUpIndex < ticksToRun && shouldContinue(); catchUpIndex++)
            {
                var started = _clock.GetTimestamp();
                var schedulingLag = ToTimeSpan(Math.Max(0, started - nextDeadline), _clock.Frequency);
                var context = new FixedTickContext(
                    tickIndex,
                    _options.TickInterval,
                    schedulingLag,
                    catchUpIndex > 0 || schedulingLag >= _options.TickInterval);

                executeTick(context);
                var completed = _clock.GetTimestamp();
                var duration = ToTimeSpan(Math.Max(0, completed - started), _clock.Frequency);
                _telemetry?.RecordTick(schedulingLag, duration, context.IsCatchUp);
                if (duration > _options.TickBudget)
                {
                    PublishWarning(new FixedTickSchedulerEvent(
                        FixedTickSchedulerEventKind.TickOverBudget,
                        tickIndex,
                        duration,
                        schedulingLag,
                        0), completed);
                }

                tickIndex++;
                nextDeadline = checked(nextDeadline + _intervalTimestampTicks);
            }

            if (dueTicks > ticksToRun)
            {
                var skippedTicks = checked((int)Math.Min(int.MaxValue, dueTicks - ticksToRun));
                nextDeadline = checked(nextDeadline + ((long)skippedTicks * _intervalTimestampTicks));
                _telemetry?.RecordSkippedTicks(skippedTicks);
                PublishWarning(new FixedTickSchedulerEvent(
                    FixedTickSchedulerEventKind.CatchUpLimited,
                    tickIndex,
                    TimeSpan.Zero,
                    ToTimeSpan(Math.Max(0, now - nextDeadline + ((long)skippedTicks * _intervalTimestampTicks)), _clock.Frequency),
                    skippedTicks), now);
            }

            var remainingLagTicks = _clock.GetTimestamp() - nextDeadline;
            if (remainingLagTicks > 0)
            {
                var remainingLag = ToTimeSpan(remainingLagTicks, _clock.Frequency);
                if (remainingLag >= _options.OverloadLagThreshold)
                {
                    PublishWarning(new FixedTickSchedulerEvent(
                        FixedTickSchedulerEventKind.OverloadDetected,
                        tickIndex,
                        TimeSpan.Zero,
                        remainingLag,
                        0), _clock.GetTimestamp());
                }
            }
        }
    }

    private void PublishWarning(FixedTickSchedulerEvent schedulerEvent, long now)
    {
        if (now < _nextWarningTimestamp)
        {
            return;
        }

        _nextWarningTimestamp = checked(now + _warningCooldownTimestampTicks);
        _eventObserver(schedulerEvent);
    }

    private static long ToTimestampTicks(TimeSpan duration, long frequency, bool allowZero = false)
    {
        var ticks = (long)Math.Ceiling(duration.TotalSeconds * frequency);
        return allowZero ? Math.Max(0, ticks) : Math.Max(1, ticks);
    }

    private static TimeSpan ToTimeSpan(long timestampTicks, long frequency)
    {
        return TimeSpan.FromSeconds((double)timestampTicks / frequency);
    }
}
