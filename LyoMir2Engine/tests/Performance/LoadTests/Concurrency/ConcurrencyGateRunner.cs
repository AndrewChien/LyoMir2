using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using GameSvr;
using SystemModule.Common;

namespace Performance.LoadTests.Concurrency;

internal sealed partial class ConcurrencyGateRunner
{
    private static readonly RobotPlayObject[] EmptyRobots = Array.Empty<RobotPlayObject>();
    private static readonly Func<RobotPlayObject, bool> AcceptRobot = static _ => true;

    public ConcurrencyGateReport Run(ConcurrencyGateOptions options)
    {
        DateTimeOffset startedAtUtc = DateTimeOffset.UtcNow;
        EnvironmentMetadata environment = EnvironmentMetadata.Capture();
        LockContentionGateResult contention = RunLockContentionGate(options);

        LockDiagnostics.Configure(LockDiagnosticsMode.Full, longHoldMilliseconds: 5_000, recordCapacity: 1_024);
        LockDiagnostics.ClearRecords();
        SerialExecutorStressResult serialExecutor;
        ObjectPoolStressResult pools;
        PathWorkerStressResult pathWorker;
        OwnershipBoundaryResult ownership;
        LockDiagnosticsGateResult diagnostics;
        try
        {
            serialExecutor = RunSerialExecutorStress(options);
            pools = RunObjectPoolStress(options);
            pathWorker = RunPathWorkerStress(options);
            ownership = RunOwnershipBoundaryChecks();
            diagnostics = BuildLockDiagnosticsResult();
        }
        finally
        {
            LockDiagnostics.Configure(LockDiagnosticsMode.OrderOnly);
            LockDiagnostics.ClearRecords();
        }

        var failedChecks = new List<string>();
        AddFailure(failedChecks, "锁竞争", contention.Passed, contention.FailedChecks);
        AddFailure(failedChecks, "串行执行器", serialExecutor.Passed, serialExecutor.FailedChecks);
        AddFailure(failedChecks, "对象池", pools.Passed, pools.FailedChecks);
        AddFailure(failedChecks, "路径工作线程", pathWorker.Passed, pathWorker.FailedChecks);
        AddFailure(failedChecks, "所有权边界", ownership.Passed, ownership.FailedChecks);
        AddFailure(failedChecks, "锁诊断", diagnostics.Passed, diagnostics.FailedChecks);

        return new ConcurrencyGateReport(
            SchemaVersion: 1,
            SourceRevision: ReadSourceRevision(),
            startedAtUtc,
            DateTimeOffset.UtcNow,
            environment,
            options,
            contention,
            serialExecutor,
            pools,
            pathWorker,
            ownership,
            diagnostics,
            Passed: failedChecks.Count == 0,
            failedChecks.ToArray());
    }

    private static ThreadRunResult RunWorkers(
        int workerCount,
        int timeoutSeconds,
        Action<int, CancellationFlag> operation)
    {
        var errors = new ConcurrentQueue<string>();
        var cancelled = new CancellationFlag();
        var start = new ManualResetEventSlim(false);
        var done = new CountdownEvent(workerCount);
        var threads = new Thread[workerCount];
        for (int worker = 0; worker < workerCount; worker++)
        {
            int workerIndex = worker;
            threads[worker] = CreateBackgroundThread(() =>
            {
                try
                {
                    start.Wait();
                    operation(workerIndex, cancelled);
                }
                catch (Exception exception)
                {
                    errors.Enqueue($"worker-{workerIndex}: {exception.GetType().Name}: {exception.Message}");
                }
                finally
                {
                    done.Signal();
                }
            }, $"phase9-stress-{workerIndex}");
        }

        foreach (Thread thread in threads) thread.Start();
        var stopwatch = Stopwatch.StartNew();
        start.Set();
        bool completed = done.Wait(TimeSpan.FromSeconds(timeoutSeconds));
        stopwatch.Stop();
        if (!completed)
        {
            Volatile.Write(ref cancelled.Value, 1);
            done.Wait(TimeSpan.FromSeconds(5));
        }
        foreach (Thread thread in threads) thread.Join(TimeSpan.FromSeconds(1));
        return new ThreadRunResult(completed, stopwatch.Elapsed, errors.ToArray());
    }

    private static Thread CreateBackgroundThread(ThreadStart start, string name) => new(start)
    {
        IsBackground = true,
        Name = name
    };

    private static void UpdateMaximum(ref int target, int value)
    {
        int current;
        while (value > (current = Volatile.Read(ref target))
               && Interlocked.CompareExchange(ref target, value, current) != current)
        {
        }
    }

    private static bool IsValidSnapshot(in RobotDecisionBudgetSnapshot snapshot) =>
        snapshot.MaxDecisionsPerTick == 256
        && snapshot.ScheduledThisTick >= 0
        && snapshot.RemainingThisTick >= 0
        && snapshot.ScheduledThisTick + snapshot.RemainingThisTick == snapshot.MaxDecisionsPerTick
        && snapshot.LifecycleScheduledThisTick == 0
        && snapshot.FastScheduledThisTick == 0
        && snapshot.NormalScheduledThisTick == 0
        && snapshot.SlowScheduledThisTick == 0
        && snapshot.TotalScheduled == 0
        && snapshot.TotalBudgetDeferred == 0
        && snapshot.TotalCadenceDeferred == 0
        && snapshot.TotalScheduleRejected == 0;

    private static ulong HashSnapshot(in RobotDecisionBudgetSnapshot snapshot)
    {
        const ulong offset = 14695981039346656037UL;
        const ulong prime = 1099511628211UL;
        ulong hash = offset;
        Add(snapshot.WorldTick);
        Add(snapshot.MaxDecisionsPerTick);
        Add(snapshot.ScheduledThisTick);
        Add(snapshot.RemainingThisTick);
        Add(snapshot.LifecycleScheduledThisTick);
        Add(snapshot.FastScheduledThisTick);
        Add(snapshot.NormalScheduledThisTick);
        Add(snapshot.SlowScheduledThisTick);
        Add(snapshot.TotalScheduled);
        Add(snapshot.TotalBudgetDeferred);
        Add(snapshot.TotalCadenceDeferred);
        Add(snapshot.TotalScheduleRejected);
        return hash;

        void Add(long value)
        {
            hash ^= unchecked((ulong)value);
            hash *= prime;
        }
    }

    private static double Median(IEnumerable<long> values)
    {
        long[] ordered = values.Order().ToArray();
        if (ordered.Length == 0) return 0;
        int middle = ordered.Length / 2;
        return (ordered.Length & 1) == 0
            ? (ordered[middle - 1] + ordered[middle]) / 2d
            : ordered[middle];
    }

    private static string ReadSourceRevision() =>
        Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion ?? "unknown";

    private static void AddFailure(List<string> target, string area, bool passed, IReadOnlyList<string> failures)
    {
        if (passed) return;
        if (failures.Count == 0)
        {
            target.Add($"{area}未通过。");
            return;
        }
        foreach (string failure in failures) target.Add($"{area}: {failure}");
    }

    private interface IBudgetHarness
    {
        string Name { get; }

        void Publish(long worldTick);

        RobotDecisionBudgetSnapshot Read();
    }

    private sealed class CurrentBudgetHarness : IBudgetHarness
    {
        private readonly RobotDecisionBudgetScheduler _scheduler = new(
            new RobotDecisionBudgetOptions(256, 100, 300, 4, 3, 2, 1));

        public string Name => "current-single-writer-seqlock";

        public void Publish(long worldTick)
        {
            SimulateSchedulingWork();
            _scheduler.Schedule(worldTick, 0, EmptyRobots, AcceptRobot);
        }

        public RobotDecisionBudgetSnapshot Read() => _scheduler.Snapshot();
    }

    // Frozen model of RobotDecisionBudgetScheduler before dc481bc3: mutation and snapshots shared _sync.
    private sealed class LegacyLockedBudgetHarness : IBudgetHarness
    {
        private readonly object _sync = new();
        private readonly int[] _remainingByBucket = new int[4];
        private readonly int[] _scheduledByBucket = new int[4];
        private long _worldTick = long.MinValue;
        private int _remainingTotal;

        public string Name => "legacy-monitor";

        public void Publish(long worldTick)
        {
            lock (_sync)
            {
                SimulateSchedulingWork();
                if (_worldTick == worldTick) return;
                _worldTick = worldTick;
                _remainingTotal = 256;
                Array.Clear(_remainingByBucket);
                Array.Clear(_scheduledByBucket);
                _remainingByBucket[0] = 102;
                _remainingByBucket[1] = 77;
                _remainingByBucket[2] = 51;
                _remainingByBucket[3] = 26;
            }
        }

        public RobotDecisionBudgetSnapshot Read()
        {
            lock (_sync)
            {
                return new RobotDecisionBudgetSnapshot(
                    _worldTick,
                    256,
                    256 - _remainingTotal,
                    _remainingTotal,
                    _scheduledByBucket[0],
                    _scheduledByBucket[1],
                    _scheduledByBucket[2],
                    _scheduledByBucket[3],
                    0,
                    0,
                    0,
                    0);
            }
        }
    }

    private static void SimulateSchedulingWork()
    {
        // The removed implementation held _sync across robot classification and budget scans.
        Thread.SpinWait(64);
    }

    private sealed class CancellationFlag
    {
        public int Value;
    }

    private readonly record struct ThreadRunResult(bool Completed, TimeSpan Elapsed, string[] Errors);
}
