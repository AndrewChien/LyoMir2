using Robot.Core;

namespace Robot.Core.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class LockDiagnosticsCollection
{
    public const string Name = "RobotLockDiagnostics";
}

[Collection(LockDiagnosticsCollection.Name)]
public sealed class LockDiagnosticsTests : IDisposable
{
    public LockDiagnosticsTests()
    {
        Reset(LockDiagnosticsMode.OrderOnly);
    }

    public void Dispose()
    {
        Reset(LockDiagnosticsMode.OrderOnly);
    }

    [Fact]
    public void ConfigureRejectsInvalidValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LockDiagnostics.Configure((LockDiagnosticsMode)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => LockDiagnostics.Configure(LockDiagnosticsMode.Full, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => LockDiagnostics.Configure(LockDiagnosticsMode.Full, 1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => LockDiagnostics.Configure(LockDiagnosticsMode.Full, 1, 16_385));
    }

    [Fact]
    public void TrackRejectsInvalidMetadata()
    {
        Assert.Throws<ArgumentNullException>(() => LockDiagnostics.Track(null!, 1, "valid"));
        Assert.Throws<ArgumentOutOfRangeException>(() => LockDiagnostics.Track(new object(), 0, "valid"));
        Assert.Throws<ArgumentException>(() => LockDiagnostics.Track(new object(), 1, " "));
    }

    [Fact]
    public void SameObjectCanReenterButDistinctLowerRankCannot()
    {
        var target = new object();
        using var outer = LockDiagnostics.Track(target, 10, "outer");
        lock (outer.Target)
        {
            outer.MarkAcquired();
            using var reentrant = LockDiagnostics.Track(target, 1, "alias");
            lock (reentrant.Target)
            {
                reentrant.MarkAcquired();
                Assert.Throws<LockOrderViolationException>(
                    () => LockDiagnostics.Track(new object(), 9, "lower"));
            }
        }
    }

    [Fact]
    public void FullModePublishesBoundedNonNegativeRecords()
    {
        Reset(LockDiagnosticsMode.Full, longHoldMilliseconds: 1, recordCapacity: 1);
        for (int i = 0; i < 2; i++)
        {
            var target = new object();
            using var scope = LockDiagnostics.Track(target, i + 1, $"robot-{i}");
            lock (scope.Target)
            {
                scope.MarkAcquired();
                Thread.Sleep(4);
                Assert.Equal(Math.Min(i, 1), LockDiagnostics.Snapshot().Length);
            }
        }

        var record = Assert.Single(LockDiagnostics.Snapshot());
        Assert.Equal("robot-1", record.Name);
        Assert.True(record.WaitMilliseconds >= 0);
        Assert.True(record.HoldMilliseconds >= 1);
        Assert.Equal(1, LockDiagnostics.GetStatistics().RecordedEvents);
        Assert.Equal(2, LockDiagnostics.GetStatistics().LongHolds);
    }

    [Fact]
    public void DisabledModeWaitUsesOriginalMonitorBehavior()
    {
        Reset(LockDiagnosticsMode.Disabled);
        var target = new object();
        using var scope = LockDiagnostics.Track(target, 1, "disabled");
        lock (scope.Target)
        {
            scope.MarkAcquired();
            Assert.False(scope.Wait(0));
            Assert.False(scope.Wait(TimeSpan.Zero));
        }

        Assert.Equal(0, LockDiagnostics.GetStatistics().Acquisitions);
        Assert.Empty(LockDiagnostics.Snapshot());
    }

    private static void Reset(
        LockDiagnosticsMode mode,
        int longHoldMilliseconds = 50,
        int recordCapacity = 256)
    {
        LockDiagnostics.Configure(mode, longHoldMilliseconds, recordCapacity);
        LockDiagnostics.ClearRecords();
    }
}
