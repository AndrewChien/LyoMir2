using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class CompactBuffTimerWheelTests
{
    [Fact]
    public void StoresOnlyActiveBuffsAndUpsertRefreshesInPlace()
    {
        var wheel = new CompactBuffTimerWheel(4, maxOwners: 3, bucketCount: 32, resolutionMilliseconds: 20);
        var expired = new CompactBuffExpiration[4];

        Assert.Equal(0, wheel.Count);
        Assert.True(wheel.TryUpsert(1, 7, 2, 0, 100, out CompactBuffHandle first));
        Assert.True(wheel.TryUpsert(1, 7, 2, 0, 250, out CompactBuffHandle refreshed));
        Assert.Equal(first, refreshed);
        Assert.Equal(1, wheel.Count);
        Assert.Equal(1, wheel.CountOwner(1, 7));
        Assert.Equal(0, wheel.Advance(100, expired).Expired);

        CompactBuffAdvanceResult result = wheel.Advance(250, expired);
        Assert.Equal(1, result.Expired);
        Assert.Equal(refreshed, expired[0].Handle);
        Assert.Equal(0, wheel.Count);
    }

    [Fact]
    public void SameOwnerKindsExpireWithoutScanningInactiveOwners()
    {
        var wheel = new CompactBuffTimerWheel(8, maxOwners: 100_000, bucketCount: 64, resolutionMilliseconds: 20);
        var expired = new CompactBuffExpiration[8];
        Assert.True(wheel.TryUpsert(42, 3, 5, 0, 101, out _));
        Assert.True(wheel.TryUpsert(42, 3, 1, 0, 101, out _));

        CompactBuffAdvanceResult result = wheel.Advance(101, expired);

        Assert.Equal(2, result.Expired);
        Assert.Equal(2, result.EntriesInspected);
        Assert.Equal(0, wheel.CountOwner(42, 3));
    }

    [Fact]
    public void CancelOwnerIsGenerationSafeAndSlotReuseAdvancesGeneration()
    {
        var wheel = new CompactBuffTimerWheel(2, maxOwners: 2, bucketCount: 16, resolutionMilliseconds: 10);
        Assert.True(wheel.TryUpsert(0, 1, 0, 0, 100, out CompactBuffHandle old));
        Assert.False(wheel.Cancel(0, 2, 0));
        Assert.Equal(1, wheel.CancelOwner(0, 1));
        Assert.True(wheel.TryUpsert(0, 2, 0, 0, 100, out CompactBuffHandle replacement));

        Assert.Equal(old.Slot, replacement.Slot);
        Assert.NotEqual(old.Generation, replacement.Generation);
        Assert.Equal((uint)2, replacement.OwnerGeneration);
    }

    [Fact]
    public void LargeJumpVisitsEachBucketAtMostOnce()
    {
        var wheel = new CompactBuffTimerWheel(128, maxOwners: 128, bucketCount: 32, resolutionMilliseconds: 20);
        var expired = new CompactBuffExpiration[128];
        for (var index = 0; index < 128; index++)
            Assert.True(wheel.TryUpsert(index, 1, (byte)(index % 19), 0, 100 + index, out _));

        CompactBuffAdvanceResult result = wheel.Advance(60_000, expired);

        Assert.Equal(128, result.Expired);
        Assert.Equal(32, result.BucketsVisited);
        Assert.Equal(128, result.EntriesInspected);
        Assert.False(result.OutputTruncated);
    }

    [Fact]
    public void DueBufferTruncationIsExplicitAndRemainingEntriesExpireOnNextAdvance()
    {
        var wheel = new CompactBuffTimerWheel(3, maxOwners: 3, bucketCount: 16, resolutionMilliseconds: 10);
        var one = new CompactBuffExpiration[1];
        for (var index = 0; index < 3; index++) Assert.True(wheel.TryUpsert(index, 1, 0, 0, 10, out _));

        CompactBuffAdvanceResult first = wheel.Advance(10, one);
        CompactBuffAdvanceResult second = wheel.Advance(10, one);
        CompactBuffAdvanceResult third = wheel.Advance(10, one);

        Assert.True(first.OutputTruncated);
        Assert.True(second.OutputTruncated);
        Assert.False(third.OutputTruncated);
        Assert.Equal(0, wheel.Count);
    }

    [Fact]
    public void EmptyWheelSteadyStateAdvanceAllocatesNothing()
    {
        var wheel = new CompactBuffTimerWheel(64, maxOwners: 100_000, bucketCount: 64, resolutionMilliseconds: 20);
        var expired = new CompactBuffExpiration[64];
        wheel.Advance(20, expired);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (var tick = 2; tick <= 1001; tick++) wheel.Advance(tick * 20L, expired);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        Assert.Equal(0, wheel.Count);
    }
}
