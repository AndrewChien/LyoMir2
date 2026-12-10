using System.Net.Sockets;
using GameSvr;
using SystemModule.Sockets;

namespace GameSvr.ScriptCompatibilityTests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class BoundedObjectPoolCollection
{
    public const string Name = "BoundedObjectPool";
}

[Collection(BoundedObjectPoolCollection.Name)]
public sealed class BoundedObjectPoolTests
{
    [Fact]
    public void SocketEventArgsPoolEnforcesHardCapacityOwnershipAndReset()
    {
        int resets = 0;
        var pool = new SocketAsyncEventArgsPool(2, item =>
        {
            item.UserToken = null;
            Interlocked.Increment(ref resets);
        });
        using var first = new SocketAsyncEventArgs { UserToken = new object() };
        using var second = new SocketAsyncEventArgs { UserToken = new object() };
        using var excess = new SocketAsyncEventArgs();

        Assert.True(pool.TryAdd(first));
        Assert.True(pool.TryAdd(second));
        Assert.False(pool.TryAdd(excess));
        Assert.False(pool.TryAdd(first));
        Assert.Equal(2, pool.Capacity);
        Assert.Equal(2, pool.Count);
        Assert.Equal(2, resets);

        Assert.True(pool.TryRent(out SocketAsyncEventArgs rentedFirst));
        Assert.True(pool.TryRent(out SocketAsyncEventArgs rentedSecond));
        Assert.False(pool.TryRent(out _));
        rentedFirst.UserToken = new object();
        rentedSecond.UserToken = new object();

        Assert.True(pool.TryReturn(rentedFirst));
        Assert.Null(rentedFirst.UserToken);
        Assert.False(pool.TryReturn(rentedFirst));
        Assert.False(pool.TryReturn(excess));
        Assert.True(pool.TryReturn(rentedSecond));
        Assert.Equal(2, pool.Count);
        Assert.Equal(4, resets);
    }

    [Fact]
    public void SocketEventArgsPoolConcurrentRentReturnDoesNotLeakOrGrow()
    {
        const int capacity = 8;
        var pool = new SocketAsyncEventArgsPool(capacity, item => item.UserToken = null);
        var owned = new SocketAsyncEventArgs[capacity];
        for (int i = 0; i < owned.Length; i++)
        {
            owned[i] = new SocketAsyncEventArgs();
            Assert.True(pool.TryAdd(owned[i]));
        }

        try
        {
            Parallel.For(0, 20_000, iteration =>
            {
                var spinner = new SpinWait();
                SocketAsyncEventArgs item;
                while (!pool.TryRent(out item)) spinner.SpinOnce();
                item.UserToken = iteration;
                Assert.True(pool.TryReturn(item));
            });

            Assert.Equal(capacity, pool.Count);
            Assert.Equal(capacity, pool.Capacity);
        }
        finally
        {
            foreach (SocketAsyncEventArgs item in owned) item.Dispose();
        }
    }

    [Fact]
    public void HotRentReturnPathsAllocateZeroBytesAfterWarmup()
    {
        var socketPool = new SocketAsyncEventArgsPool(1, item => item.UserToken = null);
        using var eventArgs = new SocketAsyncEventArgs();
        Assert.True(socketPool.TryAdd(eventArgs));
        var aoePool = new AoeTargetBatchPool(lanes: 1, capacity: 16);

        for (int i = 0; i < 2_048; i++)
        {
            Assert.True(socketPool.TryRent(out SocketAsyncEventArgs item));
            Assert.True(socketPool.TryReturn(item));
            AoeTargetBatchLease lease = aoePool.Rent();
            lease.Dispose();
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100_000; i++)
        {
            if (!socketPool.TryRent(out SocketAsyncEventArgs item)) throw new InvalidOperationException();
            if (!socketPool.TryReturn(item)) throw new InvalidOperationException();
            AoeTargetBatchLease lease = aoePool.Rent();
            if (!lease.IsAvailable) throw new InvalidOperationException();
            lease.Dispose();
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        Assert.Equal(1, socketPool.Count);
        Assert.Equal(1, aoePool.AvailableCount);
    }

    [Fact]
    public void SocketTokenPendingReceiveDefersFinalReturn()
    {
        var token = new AsyncUserToken();
        token.ActivateFromPool();

        Assert.True(token.TryBeginReceive());
        Assert.False(token.RequestClose());
        Assert.False(token.TryFinalizeClose());

        token.CompleteReceive();
        Assert.True(token.RequestClose());
        Assert.True(token.TryFinalizeClose());
        Assert.False(token.TryFinalizeClose());

        token.ResetForPool();
        Assert.False(token.TryBeginReceive());
        token.ReadEventArgs.Dispose();
    }

    [Fact]
    public void AoeLeaseCopiesAndStaleDisposeCannotReleaseNewTenant()
    {
        var pool = new AoeTargetBatchPool(lanes: 1, capacity: 16);
        AoeTargetBatchLease first = pool.Rent();
        AoeTargetBatchLease copied = first;
        Assert.True(first.IsAvailable);
        Assert.Equal(0, pool.AvailableCount);

        first.Dispose();
        Assert.Equal(1, pool.AvailableCount);
        AoeTargetBatchLease second = pool.Rent();
        Assert.True(second.IsAvailable);
        Assert.Equal(0, pool.AvailableCount);

        copied.Dispose();
        Assert.Equal(0, pool.AvailableCount);
        Assert.False(pool.Rent().IsAvailable);

        second.Dispose();
        Assert.Equal(1, pool.AvailableCount);
    }
}
