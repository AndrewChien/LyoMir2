using System.Reflection;
using SystemModule.Common;

namespace GameSvr.Simulation.Tests;

public sealed class StripedLongCounterSetTests
{
    [Fact]
    public void ConstructorEnforcesFixedBoundedPowerOfTwoShards()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new StripedLongCounterSet(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new StripedLongCounterSet(1, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new StripedLongCounterSet(1, StripedLongCounterSet.MaximumShardCount + 1));

        var counters = new StripedLongCounterSet(3, 5);

        Assert.Equal(3, counters.CounterCount);
        Assert.Equal(8, counters.ShardCount);
        Assert.InRange(counters.ShardCount, 1, StripedLongCounterSet.MaximumShardCount);
        Assert.Equal(0, counters.ShardCount & (counters.ShardCount - 1));
    }

    [Fact]
    public void ConcurrentWritersAggregateExactTotalAfterQuiescence()
    {
        const int workerCount = 64;
        const int writesPerWorker = 20_000;
        var counters = new StripedLongCounterSet(2, StripedLongCounterSet.MaximumShardCount);

        Parallel.For(0, workerCount, worker =>
        {
            for (int index = 0; index < writesPerWorker; index++)
            {
                counters.Increment(0);
                counters.Add(1, worker + 1);
            }
        });

        Assert.Equal((long)workerCount * writesPerWorker, counters.Read(0));
        Assert.Equal((long)writesPerWorker * workerCount * (workerCount + 1) / 2, counters.Read(1));
    }

    [Fact]
    public async Task PositiveConcurrentWritesProduceMonotonicSnapshots()
    {
        var counters = new StripedLongCounterSet(1, 16);
        using var start = new ManualResetEventSlim(false);
        Task[] writers = Enumerable.Range(0, 16)
            .Select(_ => Task.Run(() =>
            {
                start.Wait();
                for (int index = 0; index < 50_000; index++)
                {
                    counters.Increment(0);
                }
            }))
            .ToArray();

        start.Set();
        Task allWriters = Task.WhenAll(writers);
        long previous = 0;
        while (!allWriters.IsCompleted)
        {
            long current = counters.Read(0);
            Assert.True(current >= previous, $"累计快照回退：previous={previous}, current={current}");
            previous = current;
            await Task.Yield();
        }

        await allWriters;
        Assert.Equal(800_000, counters.Read(0));
    }

    [Fact]
    public void CountersAreIndependentAndSupportUncheckedLongArithmetic()
    {
        var counters = new StripedLongCounterSet(2, 1);

        counters.Add(0, long.MaxValue);
        counters.Increment(0);
        counters.Add(1, 25);
        counters.Add(1, -7);

        Assert.Equal(long.MinValue, counters.Read(0));
        Assert.Equal(18, counters.Read(1));
        Assert.Throws<ArgumentOutOfRangeException>(() => counters.Increment(2));
        Assert.Throws<ArgumentOutOfRangeException>(() => counters.Read(-1));
    }

    [Fact]
    public void ResetClearsEveryCounterAndShardAfterWritersStop()
    {
        var counters = new StripedLongCounterSet(4, 8);
        Parallel.For(0, 10_000, index => counters.Add(index & 3, index + 1));
        Assert.Contains(Enumerable.Range(0, 4), index => counters.Read(index) > 0);

        counters.Reset();

        Assert.All(Enumerable.Range(0, 4), index => Assert.Equal(0, counters.Read(index)));
    }

    [Fact]
    public void ShardsHaveGuardCacheLineAndStorageIsStrictlyBounded()
    {
        var counters = new StripedLongCounterSet(17, 8);
        Type type = typeof(StripedLongCounterSet);
        int stride = (int)type.GetField("_shardStride", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(counters)!;
        int firstOffset = (int)type.GetField("_firstValueOffset", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(counters)!;
        long[] values = (long[])type.GetField("_values", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(counters)!;

        Assert.Equal(0, stride & 15);
        Assert.True(stride - counters.CounterCount >= 16, "相邻分片的有效计数区之间至少保留一个 128 字节保护区。");
        Assert.Equal(16, firstOffset);
        Assert.Equal(firstOffset + (counters.ShardCount * stride), values.Length);
    }

    [Fact]
    public void IncrementHotPathAllocatesNothingAfterWarmup()
    {
        var counters = new StripedLongCounterSet(1, 8);
        for (int index = 0; index < 1_000; index++)
        {
            counters.Increment(0);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int index = 0; index < 100_000; index++)
        {
            counters.Increment(0);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        Assert.Equal(101_000, counters.Read(0));
    }
}
