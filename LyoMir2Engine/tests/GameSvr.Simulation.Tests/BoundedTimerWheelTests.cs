using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class BoundedTimerWheelTests
{
    [Fact]
    public void TimersExpireAtExactBoundariesWithoutScanningUnrelatedBuckets()
    {
        var wheel = new BoundedTimerWheel(4, bucketCount: 64, resolutionMilliseconds: 20);
        var expired = new TimerWheelExpiration[4];
        Assert.True(wheel.TrySchedule(1, 1, 0, 0, 101, out TimerWheelHandle first));
        Assert.True(wheel.TrySchedule(2, 1, 1, 0, 500, out TimerWheelHandle second));

        TimerWheelAdvanceResult before = wheel.Advance(100, expired);
        Assert.Equal(0, before.Expired);
        TimerWheelAdvanceResult atFirst = wheel.Advance(101, expired);
        Assert.Equal(1, atFirst.Expired);
        Assert.Equal(first, expired[0].Handle);
        Assert.True(wheel.TryGetRemainingMilliseconds(second, 101, out int remaining));
        Assert.Equal(399, remaining);
        Assert.Equal(1, wheel.Count);
    }

    [Fact]
    public void FirstAdvanceProcessesSubResolutionTimersInTheInitialBucket()
    {
        var wheel = new BoundedTimerWheel(1, bucketCount: 16, resolutionMilliseconds: 20);
        var expired = new TimerWheelExpiration[1];
        Assert.True(wheel.TrySchedule(1, 1, 0, 0, 1, out TimerWheelHandle handle));

        TimerWheelAdvanceResult result = wheel.Advance(20, expired);

        Assert.Equal(1, result.Expired);
        Assert.Equal(handle, expired[0].Handle);
        Assert.Equal(0, wheel.Count);
    }

    [Fact]
    public void RescheduleCancelAndGenerationRejectStaleHandles()
    {
        var wheel = new BoundedTimerWheel(1, bucketCount: 16, resolutionMilliseconds: 10);
        var expired = new TimerWheelExpiration[1];
        Assert.True(wheel.TrySchedule(7, 3, 0, 0, 100, out TimerWheelHandle oldHandle));
        Assert.True(wheel.TryReschedule(oldHandle, 0, 250));
        Assert.Equal(0, wheel.Advance(100, expired).Expired);
        Assert.True(wheel.Cancel(oldHandle));
        Assert.False(wheel.Cancel(oldHandle));

        Assert.True(wheel.TrySchedule(8, 4, 1, 100, 50, out TimerWheelHandle replacement));
        Assert.Equal(oldHandle.Slot, replacement.Slot);
        Assert.NotEqual(oldHandle.Generation, replacement.Generation);
        Assert.False(wheel.TryReschedule(oldHandle, 100, 10));
        Assert.Equal(1, wheel.Advance(150, expired).Expired);
        Assert.Equal(replacement, expired[0].Handle);
    }

    [Fact]
    public void LargeTimeJumpVisitsEachBucketOnceAndExpiresAllDueTimers()
    {
        var wheel = new BoundedTimerWheel(128, bucketCount: 32, resolutionMilliseconds: 20);
        var expired = new TimerWheelExpiration[128];
        for (var index = 0; index < 128; index++)
            Assert.True(wheel.TrySchedule(index, 1, (byte)(index & 1), 0, 100 + index, out _));

        TimerWheelAdvanceResult result = wheel.Advance(60_000, expired);

        Assert.Equal(128, result.Expired);
        Assert.Equal(32, result.BucketsVisited);
        Assert.Equal(128, result.EntriesInspected);
        Assert.Equal(0, wheel.Count);
    }

    [Fact]
    public void CapacityIsHardBoundedAndSteadyStateAdvanceAllocatesNothing()
    {
        var wheel = new BoundedTimerWheel(64, bucketCount: 64, resolutionMilliseconds: 20);
        var expired = new TimerWheelExpiration[64];
        for (var index = 0; index < 64; index++)
            Assert.True(wheel.TrySchedule(index, 1, 0, 0, 1_000_000, out _));
        Assert.False(wheel.TrySchedule(65, 1, 0, 0, 1_000_000, out _));
        wheel.Advance(20, expired);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (var tick = 2; tick <= 1001; tick++) wheel.Advance(tick * 20L, expired);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        Assert.Equal(64, wheel.Count);
    }
}
