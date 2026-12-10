using System.Diagnostics;
using LyoDiagnostics = LyoMicroServer.Shared.Diagnostics.LockDiagnostics;
using LyoDiagnosticsMode = LyoMicroServer.Shared.Diagnostics.LockDiagnosticsMode;
using RobotDiagnostics = Robot.Core.LockDiagnostics;
using RobotOrderViolationException = Robot.Core.LockOrderViolationException;
using SystemDiagnostics = SystemModule.Common.LockDiagnostics;
using SystemDiagnosticsMode = SystemModule.Common.LockDiagnosticsMode;
using SystemOrderViolationException = SystemModule.Common.LockOrderViolationException;

namespace GameSvr.ScriptCompatibilityTests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class LockDiagnosticsIsolationCollection
{
    public const string Name = "LockDiagnosticsIsolation";
}

[Collection(LockDiagnosticsIsolationCollection.Name)]
public sealed class LockOrderAndLongHoldDiagnosticsTests : IDisposable
{
    public LockOrderAndLongHoldDiagnosticsTests()
    {
        Reset(SystemDiagnosticsMode.OrderOnly);
    }

    public void Dispose()
    {
        Reset(SystemDiagnosticsMode.OrderOnly);
    }

    [Fact]
    public void DistinctLocksRequireStrictlyIncreasingRanks()
    {
        var low = new object();
        var high = new object();

        using var lowScope = SystemDiagnostics.Track(low, 10, "low");
        lock (lowScope.Target)
        {
            lowScope.MarkAcquired();
            using var highScope = SystemDiagnostics.Track(high, 20, "high");
            lock (highScope.Target)
            {
                highScope.MarkAcquired();
            }
        }

        var statistics = SystemDiagnostics.GetStatistics();
        Assert.Equal(2, statistics.Acquisitions);
        Assert.Equal(0, statistics.OrderViolations);
    }

    [Fact]
    public void DescendingAndEqualRanksAreRejectedBeforeWaiting()
    {
        var outerTarget = new object();
        using var outer = SystemDiagnostics.Track(outerTarget, 20, "outer");
        lock (outer.Target)
        {
            outer.MarkAcquired();

            var stopwatch = Stopwatch.StartNew();
            var descending = Assert.Throws<SystemOrderViolationException>(
                () => SystemDiagnostics.Track(new object(), 10, "descending"));
            var equal = Assert.Throws<SystemOrderViolationException>(
                () => SystemDiagnostics.Track(new object(), 20, "equal"));
            stopwatch.Stop();

            Assert.Contains("strictly increasing", descending.Message, StringComparison.Ordinal);
            Assert.Contains("strictly increasing", equal.Message, StringComparison.Ordinal);
            Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(1), "顺序违规必须在进入 Monitor 等待前快速失败。");
        }

        Assert.Equal(2, SystemDiagnostics.GetStatistics().OrderViolations);
    }

    [Fact]
    public void ReentrantLockIsAllowedWithoutLoweringTheHeldRankCeiling()
    {
        var first = new object();
        var second = new object();

        using var firstScope = SystemDiagnostics.Track(first, 10, "first");
        lock (firstScope.Target)
        {
            firstScope.MarkAcquired();
            using var secondScope = SystemDiagnostics.Track(second, 20, "second");
            lock (secondScope.Target)
            {
                secondScope.MarkAcquired();
                using var reentrantScope = SystemDiagnostics.Track(first, 1, "first-alias");
                lock (reentrantScope.Target)
                {
                    reentrantScope.MarkAcquired();
                    Assert.Throws<SystemOrderViolationException>(
                        () => SystemDiagnostics.Track(new object(), 15, "below-ceiling"));

                    using var aboveCeiling = SystemDiagnostics.Track(new object(), 21, "above-ceiling");
                    lock (aboveCeiling.Target)
                    {
                        aboveCeiling.MarkAcquired();
                    }
                }
            }
        }
    }

    [Fact]
    public void ScopeStackIsCleanedAfterLockedCodeThrows()
    {
        var target = new object();
        Assert.Throws<ExpectedFailureException>((Action)(() =>
        {
            using var scope = SystemDiagnostics.Track(target, 30, "throwing");
            lock (scope.Target)
            {
                scope.MarkAcquired();
                throw new ExpectedFailureException();
            }
        }));

        using var next = SystemDiagnostics.Track(new object(), 1, "next");
        lock (next.Target)
        {
            next.MarkAcquired();
        }
    }

    [Fact]
    public void LifetimesMustBeDisposedInLifoOrderEvenAcrossAssemblies()
    {
        var target = new object();
        var systemScope = SystemDiagnostics.Track(target, 10, "system");
        var robotScope = RobotDiagnostics.Track(target, 10, "robot");

        Assert.Throws<InvalidOperationException>(() => systemScope.Dispose());

        robotScope.Dispose();
        systemScope.Dispose();
    }

    [Fact]
    public void AssembliesShareOneThreadOrderStackAndConfiguration()
    {
        SystemDiagnostics.Configure(SystemDiagnosticsMode.OrderOnly, 17, 23);
        Assert.Equal(17, RobotDiagnostics.LongHoldMilliseconds);
        Assert.Equal(23, LyoDiagnostics.RecordCapacity);

        var outerTarget = new object();
        using var outer = SystemDiagnostics.Track(outerTarget, 20, "system-outer");
        lock (outer.Target)
        {
            outer.MarkAcquired();
            Assert.Throws<RobotOrderViolationException>(
                () => RobotDiagnostics.Track(new object(), 10, "robot-inner"));

            using var lyoInner = LyoDiagnostics.Track(new object(), 30, "lyo-inner");
            lock (lyoInner.Target)
            {
                lyoInner.MarkAcquired();
            }
        }
    }

    [Fact]
    public void OrderOnlyChecksOrderWithoutRecordingLongHolds()
    {
        Reset(SystemDiagnosticsMode.OrderOnly);
        var target = new object();
        using (var scope = SystemDiagnostics.Track(target, 1, "order-only"))
        {
            lock (scope.Target)
            {
                scope.MarkAcquired();
                Thread.Sleep(5);
            }
        }

        Assert.Empty(SystemDiagnostics.Snapshot());
        Assert.Equal(0, SystemDiagnostics.GetStatistics().LongHolds);
    }

    [Fact]
    public void DisabledModePreservesMonitorWaitAndSkipsOrderChecks()
    {
        Reset(SystemDiagnosticsMode.Disabled);
        var target = new object();
        using var outer = SystemDiagnostics.Track(target, 20, "disabled-outer");
        lock (outer.Target)
        {
            outer.MarkAcquired();
            using var lower = SystemDiagnostics.Track(new object(), 1, "disabled-lower");
            lock (lower.Target)
            {
                lower.MarkAcquired();
                Assert.False(lower.Wait(0));
                Assert.False(lower.Wait(TimeSpan.Zero));
            }
        }

        var statistics = SystemDiagnostics.GetStatistics();
        Assert.Equal(0, statistics.Acquisitions);
        Assert.Equal(0, statistics.OrderViolations);
        Assert.Empty(SystemDiagnostics.Snapshot());
    }

    [Fact]
    public void FullModeRecordsOnlyAfterMonitorHasBeenReleased()
    {
        Reset(SystemDiagnosticsMode.Full, longHoldMilliseconds: 1);
        var target = new object();
        using (var scope = SystemDiagnostics.Track(target, 1, "long-hold"))
        {
            lock (scope.Target)
            {
                scope.MarkAcquired();
                Thread.Sleep(8);
                Assert.Empty(SystemDiagnostics.Snapshot());
            }
        }

        var record = Assert.Single(SystemDiagnostics.Snapshot());
        Assert.Equal("long-hold", record.Name);
        Assert.Equal(1, record.OrderRank);
        Assert.True(record.WaitMilliseconds >= 0);
        Assert.True(record.HoldMilliseconds >= 1);
        Assert.True(record.Sequence > 0);
        Assert.Equal(1, SystemDiagnostics.GetStatistics().LongHolds);
    }

    [Fact]
    public void FullModeDoesNotRecordHoldsBelowThreshold()
    {
        Reset(SystemDiagnosticsMode.Full, longHoldMilliseconds: 100);
        var target = new object();
        using (var scope = SystemDiagnostics.Track(target, 1, "short-hold"))
        {
            lock (scope.Target)
            {
                scope.MarkAcquired();
            }
        }

        Assert.Empty(SystemDiagnostics.Snapshot());
        Assert.Equal(0, SystemDiagnostics.GetStatistics().LongHolds);
    }

    [Fact]
    public void LongHoldSnapshotIsStrictlyBounded()
    {
        Reset(SystemDiagnosticsMode.Full, longHoldMilliseconds: 1, recordCapacity: 2);
        for (int i = 0; i < 5; i++)
        {
            var target = new object();
            using var scope = SystemDiagnostics.Track(target, i + 1, $"hold-{i}");
            lock (scope.Target)
            {
                scope.MarkAcquired();
                Thread.Sleep(4);
            }
        }

        var snapshot = SystemDiagnostics.Snapshot();
        Assert.Equal(2, snapshot.Length);
        Assert.Equal(new[] { "hold-3", "hold-4" }, snapshot.Select(record => record.Name));
        var statistics = SystemDiagnostics.GetStatistics();
        Assert.Equal(5, statistics.LongHolds);
        Assert.Equal(2, statistics.RecordedEvents);
    }

    [Fact]
    public async Task ConcurrentWritersNeverExposeMoreThanConfiguredCapacity()
    {
        const int capacity = 3;
        Reset(SystemDiagnosticsMode.Full, longHoldMilliseconds: 1, recordCapacity: capacity);
        using var start = new ManualResetEventSlim(false);
        Task[] writers = Enumerable.Range(0, 24).Select(index => Task.Run(() =>
        {
            start.Wait();
            var target = new object();
            using var scope = SystemDiagnostics.Track(target, index + 1, $"concurrent-{index}");
            lock (scope.Target)
            {
                scope.MarkAcquired();
                Thread.Sleep(3);
            }
        })).ToArray();

        Task allWriters = Task.WhenAll(writers);
        start.Set();
        while (!allWriters.IsCompleted)
        {
            Assert.InRange(SystemDiagnostics.Snapshot().Length, 0, capacity);
            await Task.Yield();
        }

        await allWriters;
        Assert.Equal(capacity, SystemDiagnostics.Snapshot().Length);
        Assert.Equal(capacity, SystemDiagnostics.GetStatistics().RecordedEvents);
    }

    [Fact]
    public async Task MonitorWaitTimeIsExcludedFromLongHoldDuration()
    {
        Reset(SystemDiagnosticsMode.Full, longHoldMilliseconds: 40);
        var target = new object();
        var pulser = Task.Run(() =>
        {
            Thread.Sleep(120);
            lock (target)
            {
                Monitor.Pulse(target);
            }
        });

        bool signaled;
        using (var scope = SystemDiagnostics.Track(target, 1, "condition-wait"))
        {
            lock (scope.Target)
            {
                scope.MarkAcquired();
                signaled = scope.Wait(1_000);
            }
        }

        await pulser;
        Assert.True(signaled);
        Assert.Empty(SystemDiagnostics.Snapshot());
    }

    [Fact]
    public async Task InfiniteWaitAndPulsePreserveMonitorSemantics()
    {
        Reset(SystemDiagnosticsMode.Full, longHoldMilliseconds: 100);
        var target = new object();
        var pulser = Task.Run(() =>
        {
            Thread.Sleep(50);
            lock (target)
            {
                Monitor.PulseAll(target);
            }
        });

        using (var scope = SystemDiagnostics.Track(target, 1, "infinite-wait"))
        {
            lock (scope.Target)
            {
                scope.MarkAcquired();
                Assert.True(scope.Wait());
            }
        }

        await pulser;
        Assert.Empty(SystemDiagnostics.Snapshot());
    }

    [Fact]
    public void InvalidTimeSpanWaitThrowsAndScopeStillCleansUp()
    {
        Reset(SystemDiagnosticsMode.Full);
        var target = new object();
        using (var scope = SystemDiagnostics.Track(target, 20, "invalid-wait"))
        {
            lock (scope.Target)
            {
                scope.MarkAcquired();
                Assert.Throws<ArgumentOutOfRangeException>(() => scope.Wait(TimeSpan.FromMilliseconds(-2)));
            }
        }

        using var next = SystemDiagnostics.Track(new object(), 1, "after-invalid-wait");
        lock (next.Target)
        {
            next.MarkAcquired();
        }
    }

    private static void Reset(
        SystemDiagnosticsMode mode,
        int longHoldMilliseconds = 50,
        int recordCapacity = 256)
    {
        SystemDiagnostics.Configure(mode, longHoldMilliseconds, recordCapacity);
        SystemDiagnostics.ClearRecords();
    }

    private sealed class ExpectedFailureException : Exception
    {
    }
}
