using System.Diagnostics;
using System.Globalization;
using Robot.Core;
using RobotSvr.Host;

namespace Performance.LoadTests.Robots;

internal sealed class RobotStaircaseLoadRunner
{
    private static readonly RobotVisibleActor[] NearbyActors =
    [
        new RobotVisibleActor(7001, 11, 10, IsAlive: true, IsAttackable: true)
    ];

    private static readonly RobotVisibleItem[] NearbyItems =
    [
        new RobotVisibleItem(8001, 10, 11, CanPickUp: true)
    ];

    public async Task<RobotStaircaseReport> RunAsync(
        RobotStaircaseOptions options,
        CancellationToken cancellationToken = default)
    {
        Validate(options);
        await WarmUpAsync(cancellationToken).ConfigureAwait(false);
        EnvironmentMetadata environment = EnvironmentMetadata.Capture();
        DateTimeOffset startedAtUtc = DateTimeOffset.UtcNow;
        var tiers = new List<RobotStaircaseTierResult>(options.RobotCounts.Length);
        foreach (int robotCount in options.RobotCounts)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RobotStaircaseTierResult tier = await RunTierAsync(robotCount, options, cancellationToken)
                .ConfigureAwait(false);
            tiers.Add(tier);
            Console.WriteLine(
                $"robots={tier.RobotCount}, processed={tier.ProcessedDecisions}, " +
                $"elapsedMs={tier.ElapsedMilliseconds:F1}, decisionsPerSec={tier.DecisionsPerSecond:F1}, " +
                $"latencyP99Ms={tier.DecisionLatencyP99Milliseconds:F6}, cpu={tier.CpuPercent:F1}%, " +
                $"peakPrivateMiB={tier.PeakPrivateMemoryBytes / 1024d / 1024d:F2}, " +
                $"threads={tier.ThreadCountBefore}/{tier.PeakThreadCount}/{tier.ThreadCountAfter}, " +
                $"queue={tier.PeakQueueDepth}/{tier.QueueCapacity}, passed={tier.Passed}");
        }

        return new RobotStaircaseReport(
            SchemaVersion: 1,
            SourceRevision: ReadSourceRevision(),
            startedAtUtc,
            DateTimeOffset.UtcNow,
            environment,
            options,
            tiers,
            tiers.All(static tier => tier.Passed));
    }

    public static void WriteCsv(string path, RobotStaircaseReport report)
    {
        using var writer = new StreamWriter(path, append: false, new System.Text.UTF8Encoding(false));
        writer.NewLine = "\n";
        writer.WriteLine(
            "robotCount,targetDecisions,processedDecisions,commandsProduced,schedulerTicks,elapsedMilliseconds," +
            "decisionsPerSecond,decisionLatencyP50Milliseconds,decisionLatencyP95Milliseconds," +
            "decisionLatencyP99Milliseconds,decisionLatencyP999Milliseconds,cpuPercent,allocatedBytes," +
            "privateMemoryBeforeBytes,privateMemoryAfterSetupBytes,peakPrivateMemoryBytes,estimatedSetupBytesPerRobot," +
            "threadCountBefore,peakThreadCount,threadCountAfter,schedulerTimerCount,queueCapacity,peakQueueDepth," +
            "finalQueueDepth,throttledActionCount,targetReached,passed");
        foreach (RobotStaircaseTierResult tier in report.Tiers)
        {
            writer.WriteLine(string.Join(',',
                tier.RobotCount, tier.TargetDecisions, tier.ProcessedDecisions, tier.CommandsProduced,
                tier.SchedulerTicks, Format(tier.ElapsedMilliseconds), Format(tier.DecisionsPerSecond),
                Format(tier.DecisionLatencyP50Milliseconds), Format(tier.DecisionLatencyP95Milliseconds),
                Format(tier.DecisionLatencyP99Milliseconds), Format(tier.DecisionLatencyP999Milliseconds),
                Format(tier.CpuPercent), tier.AllocatedBytes, tier.PrivateMemoryBeforeBytes,
                tier.PrivateMemoryAfterSetupBytes, tier.PeakPrivateMemoryBytes,
                Format(tier.EstimatedSetupBytesPerRobot), tier.ThreadCountBefore, tier.PeakThreadCount,
                tier.ThreadCountAfter, tier.SchedulerTimerCount, tier.QueueCapacity, tier.PeakQueueDepth,
                tier.FinalQueueDepth, tier.ThrottledActionCount, tier.TargetReached, tier.Passed));
        }
    }

    private static async Task<RobotStaircaseTierResult> RunTierAsync(
        int robotCount,
        RobotStaircaseOptions options,
        CancellationToken cancellationToken)
    {
        ForceCollection();
        using Process process = Process.GetCurrentProcess();
        Refresh(process);
        long privateBefore = process.PrivateMemorySize64;
        int threadCountBefore = process.Threads.Count;
        var latency = new DecisionLatencyRecorder(checked(robotCount * (options.DecisionsPerRobot + 2)));
        var scheduler = new ProtocolRobotFleetScheduler(
            options.DecisionIntervalMilliseconds,
            options.ActionRatePerSecond,
            queueCapacity: robotCount);
        LoadRobotSession[] sessions = new LoadRobotSession[robotCount];
        ProtocolRobotFleetScheduler.ProtocolRobotFleetRegistration[] registrations =
            new ProtocolRobotFleetScheduler.ProtocolRobotFleetRegistration[robotCount];
        for (int index = 0; index < robotCount; index++)
        {
            sessions[index] = new LoadRobotSession(index + 1, latency);
            registrations[index] = scheduler.Register(sessions[index]);
        }

        Refresh(process);
        long privateAfterSetup = process.PrivateMemorySize64;
        long peakPrivateMemory = privateAfterSetup;
        int peakThreadCount = process.Threads.Count;
        long targetDecisions = checked((long)robotCount * options.DecisionsPerRobot);
        TimeSpan cpuBefore = process.TotalProcessorTime;
        long allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
        int gen0Before = GC.CollectionCount(0);
        int gen1Before = GC.CollectionCount(1);
        int gen2Before = GC.CollectionCount(2);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using var abort = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using var monitorStop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Stopwatch stopwatch = Stopwatch.StartNew();
        Task schedulerTask = scheduler.RunAsync(stop.Token, abort.Token);
        Task monitorTask = MonitorProcessAsync(
            process,
            sample => peakPrivateMemory = Math.Max(peakPrivateMemory, sample.PrivateMemoryBytes),
            sample => peakThreadCount = Math.Max(peakThreadCount, sample.ThreadCount),
            monitorStop.Token);
        bool targetReached = false;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(options.TimeoutSeconds));
            while (scheduler.ProcessedDecisionCount < targetDecisions)
            {
                await Task.Delay(10, timeout.Token).ConfigureAwait(false);
            }

            targetReached = true;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            stop.Cancel();
            if (!targetReached)
            {
                abort.CancelAfter(TimeSpan.FromSeconds(5));
            }

            await schedulerTask.ConfigureAwait(false);
            monitorStop.Cancel();
            await ObserveCancellationAsync(monitorTask).ConfigureAwait(false);
            stopwatch.Stop();
        }

        Refresh(process);
        TimeSpan cpuDelta = process.TotalProcessorTime - cpuBefore;
        long allocatedBytes = GC.GetTotalAllocatedBytes(precise: true) - allocatedBefore;
        int threadCountAfter = process.Threads.Count;
        int activeBeforeShutdown = scheduler.ActiveSessionCount;
        long commandsProduced = sessions.Sum(static session => session.CommandCount);
        for (int index = registrations.Length - 1; index >= 0; index--)
        {
            await registrations[index].DisposeAsync().ConfigureAwait(false);
            await sessions[index].DisposeAsync().ConfigureAwait(false);
        }

        int activeAfterShutdown = scheduler.ActiveSessionCount;
        string[] failedChecks = BuildFailedChecks(
            robotCount, targetDecisions, scheduler, activeBeforeShutdown, activeAfterShutdown, targetReached);
        double seconds = Math.Max(stopwatch.Elapsed.TotalSeconds, double.Epsilon);
        long processed = scheduler.ProcessedDecisionCount;
        return new RobotStaircaseTierResult(
            robotCount, targetDecisions, processed, commandsProduced, scheduler.TickCount,
            stopwatch.Elapsed.TotalMilliseconds, processed / seconds,
            latency.Percentile(0.50), latency.Percentile(0.95), latency.Percentile(0.99), latency.Percentile(0.999),
            cpuDelta.TotalSeconds / seconds / Environment.ProcessorCount * 100d,
            allocatedBytes, GC.CollectionCount(0) - gen0Before, GC.CollectionCount(1) - gen1Before,
            GC.CollectionCount(2) - gen2Before, privateBefore, privateAfterSetup, peakPrivateMemory,
            Math.Max(0, privateAfterSetup - privateBefore) / (double)robotCount,
            threadCountBefore, peakThreadCount, threadCountAfter, scheduler.TimerCreationCount,
            robotCount, scheduler.PeakQueueDepth, scheduler.QueueDepth, scheduler.ThrottledActionCount,
            activeBeforeShutdown, activeAfterShutdown, targetReached, failedChecks.Length == 0, failedChecks);
    }

    private static string[] BuildFailedChecks(
        int robotCount,
        long targetDecisions,
        ProtocolRobotFleetScheduler scheduler,
        int activeBeforeShutdown,
        int activeAfterShutdown,
        bool targetReached)
    {
        var failures = new List<string>();
        if (!targetReached || scheduler.ProcessedDecisionCount < targetDecisions)
        {
            failures.Add("未在超时前完成目标决策数");
        }

        if (scheduler.TimerCreationCount != 1)
        {
            failures.Add("共享调度器 Timer 数不等于 1");
        }

        if (scheduler.PeakQueueDepth > robotCount || scheduler.QueueDepth != 0)
        {
            failures.Add("动作队列越界或未排空");
        }

        if (activeBeforeShutdown != robotCount || activeAfterShutdown != 0)
        {
            failures.Add("会话注册或释放数量不一致");
        }

        return failures.ToArray();
    }

    private static async Task MonitorProcessAsync(
        Process process,
        Action<ProcessSample> memoryObserver,
        Action<ProcessSample> threadObserver,
        CancellationToken cancellationToken)
    {
        try
        {
            while (true)
            {
                Refresh(process);
                var sample = new ProcessSample(process.PrivateMemorySize64, process.Threads.Count);
                memoryObserver(sample);
                threadObserver(sample);
                await Task.Delay(20, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private static async Task ObserveCancellationAsync(Task task)
    {
        try
        {
            await task.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
    }

    private static async Task WarmUpAsync(CancellationToken cancellationToken)
    {
        const int sessionCount = 64;
        var latency = new DecisionLatencyRecorder(256);
        var scheduler = new ProtocolRobotFleetScheduler(
            decisionIntervalMilliseconds: 10,
            actionRatePerSecond: 100_000,
            queueCapacity: sessionCount);
        LoadRobotSession[] sessions = new LoadRobotSession[sessionCount];
        ProtocolRobotFleetScheduler.ProtocolRobotFleetRegistration[] registrations =
            new ProtocolRobotFleetScheduler.ProtocolRobotFleetRegistration[sessionCount];
        for (int index = 0; index < 64; index++)
        {
            sessions[index] = new LoadRobotSession(index + 1, latency);
            registrations[index] = scheduler.Register(sessions[index]);
        }

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task schedulerTask = scheduler.RunAsync(stop.Token, stop.Token);
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            while (scheduler.ProcessedDecisionCount < sessionCount * 2)
            {
                await Task.Delay(5, timeout.Token).ConfigureAwait(false);
            }
        }
        finally
        {
            stop.Cancel();
            await schedulerTask.ConfigureAwait(false);
            for (int index = registrations.Length - 1; index >= 0; index--)
            {
                await registrations[index].DisposeAsync().ConfigureAwait(false);
                await sessions[index].DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    private static void ForceCollection()
    {
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
    }

    private static void Refresh(Process process) => process.Refresh();

    private static string ReadSourceRevision()
    {
        return typeof(RobotStaircaseLoadRunner).Assembly
            .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
            .FirstOrDefault()?.InformationalVersion ?? "unknown";
    }

    private static string Format(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);

    private static void Validate(RobotStaircaseOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.RobotCounts.Length == 0 || options.RobotCounts.Any(static count => count is < 1 or > 10000))
        {
            throw new ArgumentOutOfRangeException(nameof(options.RobotCounts));
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(options.DecisionsPerRobot, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(options.DecisionsPerRobot, 1000);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.DecisionIntervalMilliseconds, 10);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(options.DecisionIntervalMilliseconds, 60000);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.ActionRatePerSecond, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(options.ActionRatePerSecond, 100000);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.TimeoutSeconds, 1);
    }

    private readonly record struct ProcessSample(long PrivateMemoryBytes, int ThreadCount);

    private sealed class DecisionLatencyRecorder
    {
        private readonly List<long> _samples;

        public DecisionLatencyRecorder(int capacity) => _samples = new List<long>(capacity);

        public void Record(long elapsedTimestampTicks) => _samples.Add(elapsedTimestampTicks);

        public double Percentile(double percentile)
        {
            if (_samples.Count == 0)
            {
                return 0;
            }

            long[] sorted = _samples.ToArray();
            Array.Sort(sorted);
            int index = Math.Clamp((int)Math.Ceiling(percentile * sorted.Length) - 1, 0, sorted.Length - 1);
            return sorted[index] * 1000d / Stopwatch.Frequency;
        }
    }

    private sealed class LoadRobotSession : IProtocolRobotSession
    {
        private readonly RobotRuntime _runtime;
        private readonly DecisionLatencyRecorder _latency;
        private long _tick;
        private long _commandCount;
        private bool _disposed;

        public LoadRobotSession(int identity, DecisionLatencyRecorder latency)
        {
            _latency = latency;
            _runtime = new RobotRuntime(new RobotConfiguration(
                new RobotIdentity(identity),
                randomSeed: checked((uint)(20260713 + identity)),
                new RobotBehaviorConfig
                {
                    HealthItemThresholdPercent = 35,
                    HealthItemCooldownTicks = 3,
                    WanderIntervalTicks = 4
                }));
            _runtime.Start();
        }

        public long CommandCount => Interlocked.Read(ref _commandCount);

        public Task RunReceiveAsync(CancellationToken cancellationToken = default) =>
            Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);

        public Task<bool> RunDecisionOnceAsync(CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            cancellationToken.ThrowIfCancellationRequested();
            long tick = Interlocked.Increment(ref _tick);
            RobotObservation observation = CreateObservation(tick);
            long started = Stopwatch.GetTimestamp();
            RobotDecision decision = _runtime.Decide(observation);
            _latency.Record(Stopwatch.GetTimestamp() - started);
            if (decision.Kind != RobotDecisionKind.None)
            {
                Interlocked.Increment(ref _commandCount);
            }

            return Task.FromResult(decision.Kind != RobotDecisionKind.None);
        }

        public ValueTask DisposeAsync()
        {
            if (!_disposed)
            {
                _disposed = true;
                _runtime.Stop();
            }

            return ValueTask.CompletedTask;
        }

        private static RobotObservation CreateObservation(long tick)
        {
            return (tick % 4) switch
            {
                0 => new RobotObservation(tick,
                    new RobotSelfState(10, 10, 25, 100, 2, 4, true, true), NearbyActors,
                    ReadOnlyMemory<RobotVisibleItem>.Empty),
                1 => new RobotObservation(tick,
                    new RobotSelfState(10, 10, 80, 100, 2, 4, true, true), NearbyActors,
                    ReadOnlyMemory<RobotVisibleItem>.Empty),
                2 => new RobotObservation(tick,
                    new RobotSelfState(10, 10, 80, 100, 2, 4, true, true),
                    ReadOnlyMemory<RobotVisibleActor>.Empty, NearbyItems),
                _ => new RobotObservation(tick,
                    new RobotSelfState(10, 10, 80, 100, 2, 4, true, true),
                    ReadOnlyMemory<RobotVisibleActor>.Empty, ReadOnlyMemory<RobotVisibleItem>.Empty)
            };
        }
    }
}
