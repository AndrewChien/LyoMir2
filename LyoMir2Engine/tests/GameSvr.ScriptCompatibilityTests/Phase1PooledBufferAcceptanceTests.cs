using System.Buffers;
using System.Collections.Concurrent;
using GameSvr.Simulation;
using SystemModule;
using SystemModule.Common;
using SystemModule.Packages;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase1PooledBufferAcceptanceTests
{
    [Fact]
    public void PooledByteBufferClearsOnlyWrittenRegionAndReturnsLeaseOnce()
    {
        var pool = new TrackingArrayPool();
        byte[] buffer = PooledByteBuffer.Rent(pool, 8, 8, "payload");
        buffer.AsSpan(0, 3).Fill(0x5A);

        PooledByteBuffer.ClearAndReturn(pool, buffer, 3);

        ReturnSnapshot returned = Assert.Single(pool.Returned);
        Assert.Equal(0, pool.Outstanding);
        Assert.All(returned.Buffer.Take(3), static value => Assert.Equal((byte)0, value));
        Assert.All(returned.Buffer.Skip(3), static value => Assert.Equal(TrackingArrayPool.Sentinel, value));
        Assert.False(returned.ClearArray);
    }

    [Fact]
    public void PooledByteBufferRejectsOversizedRequestBeforeCallingPool()
    {
        var pool = new TrackingArrayPool();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            PooledByteBuffer.Rent(pool, 17, 16, "payload"));

        Assert.Equal(0, pool.RentAttempts);
        Assert.Equal(0, pool.Outstanding);
    }

    [Fact]
    public void QueueStopClearsQueuedPayloadBeforeReturningIt()
    {
        var pool = new TrackingArrayPool();
        var queue = CreateQueue(pool, static (buffer, _) => ValueTask.FromResult(buffer.Length));

        Assert.True(queue.TryAddToQueue(new byte[] { 1, 2, 3, 4 }));
        queue.Stop();

        ReturnSnapshot returned = Assert.Single(pool.Returned);
        Assert.All(returned.Buffer, static value => Assert.Equal((byte)0, value));
        Assert.Equal(0, queue.GetQueueCount);
        Assert.Equal(0, queue.QueuedBytes);
        Assert.Equal(0, pool.Outstanding);
    }

    [Fact]
    public void QueueFullRejectionClearsRejectedLeaseAndStopClearsQueuedLease()
    {
        var pool = new TrackingArrayPool();
        var queue = new SendQueue(
            static (buffer, _) => ValueTask.FromResult(buffer.Length),
            pool,
            queueCapacity: 1,
            maxQueuedBytes: SendQueue.DefaultMaxQueuedBytes,
            maxBatchBytes: 64,
            maxBatchMessages: 8,
            batchingEnabled: true);

        Assert.True(queue.TryAddToQueue(new byte[] { 1, 2, 3 }));
        Assert.False(queue.TryAddToQueue(new byte[] { 4, 5, 6 }));
        ReturnSnapshot rejected = Assert.Single(pool.Returned);
        Assert.All(rejected.Buffer, static value => Assert.Equal((byte)0, value));

        queue.Stop();

        Assert.Equal(2, pool.Returned.Length);
        Assert.All(pool.Returned, static returned =>
            Assert.All(returned.Buffer, static value => Assert.Equal((byte)0, value)));
        Assert.Equal(0, pool.Outstanding);
    }

    [Fact]
    public async Task QueueBatchClearsSourceLeasesAndWrittenBatchRegion()
    {
        var pool = new TrackingArrayPool();
        var sent = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var queue = CreateQueue(
            pool,
            (buffer, _) =>
            {
                sent.TrySetResult();
                return ValueTask.FromResult(buffer.Length);
            });

        Assert.True(queue.TryAddToQueue(new byte[] { 1, 2 }));
        Assert.True(queue.TryAddToQueue(new byte[] { 3, 4, 5 }));
        Task processing = queue.ProcessSendQueue();
        await sent.Task.WaitAsync(TimeSpan.FromSeconds(5));
        queue.Stop();
        await processing.WaitAsync(TimeSpan.FromSeconds(5));

        ReturnSnapshot[] returned = pool.Returned.OrderBy(static item => item.Buffer.Length).ToArray();
        Assert.Equal(3, returned.Length);
        Assert.All(returned[0].Buffer, static value => Assert.Equal((byte)0, value));
        Assert.All(returned[1].Buffer, static value => Assert.Equal((byte)0, value));
        Assert.All(returned[2].Buffer.Take(5), static value => Assert.Equal((byte)0, value));
        Assert.All(returned[2].Buffer.Skip(5), static value => Assert.Equal(TrackingArrayPool.Sentinel, value));
        Assert.Equal(0, pool.Outstanding);
    }

    [Fact]
    public async Task QueueCancellationReturnsAndClearsInFlightPayload()
    {
        var pool = new TrackingArrayPool();
        var sending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var queue = CreateQueue(
            pool,
            async (buffer, cancellationToken) =>
            {
                sending.TrySetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
                return buffer.Length;
            });

        Assert.True(queue.TryAddToQueue(new byte[] { 9, 8, 7 }));
        Task processing = queue.ProcessSendQueue();
        await sending.Task.WaitAsync(TimeSpan.FromSeconds(5));
        queue.Stop();
        await processing.WaitAsync(TimeSpan.FromSeconds(5));

        ReturnSnapshot returned = Assert.Single(pool.Returned);
        Assert.All(returned.Buffer, static value => Assert.Equal((byte)0, value));
        Assert.Equal(0, pool.Outstanding);
    }

    [Fact]
    public async Task QueueSendFailureReturnsAndClearsInFlightPayload()
    {
        var pool = new TrackingArrayPool();
        var queue = CreateQueue(
            pool,
            static (_, _) => throw new IOException("Injected send failure."));

        Assert.True(queue.TryAddToQueue(new byte[] { 6, 7, 8, 9 }));
        Task processing = queue.ProcessSendQueue();
        await processing.WaitAsync(TimeSpan.FromSeconds(5));

        ReturnSnapshot returned = Assert.Single(pool.Returned);
        Assert.All(returned.Buffer, static value => Assert.Equal((byte)0, value));
        Assert.Equal(0, pool.Outstanding);
    }

    [Fact]
    public void QueueRejectsMessageAboveHardLimitWithoutRenting()
    {
        var pool = new TrackingArrayPool();
        var queue = CreateQueue(pool, static (buffer, _) => ValueTask.FromResult(buffer.Length));
        byte[] oversized = new byte[SendQueue.MaximumMessageBytes + 1];

        Assert.False(queue.TryAddToQueue(oversized));
        queue.Stop();

        Assert.Equal(0, pool.RentAttempts);
        Assert.Equal(0, pool.Outstanding);
    }

    [Fact]
    public void QueueReleasesReservationWhenPoolRentFails()
    {
        var pool = new TrackingArrayPool { ThrowOnRent = true };
        var queue = CreateQueue(pool, static (buffer, _) => ValueTask.FromResult(buffer.Length));

        Assert.Throws<InvalidOperationException>(() => queue.TryAddToQueue(new byte[] { 1, 2, 3 }));
        queue.Stop();

        Assert.Equal(0, queue.GetQueueCount);
        Assert.Equal(0, queue.QueuedBytes);
        Assert.Equal(0, pool.Outstanding);
    }

    [Fact]
    public void BatcherSingleFrameClearsCompleteWireRegion()
    {
        var pool = new TrackingArrayPool();
        using var batcher = new WorldOutputBatcher(512, 8, pool);
        var payload = new SharedWorldOutputPayload(301, new byte[ClientPacket.PackSize]);

        batcher.ExecuteSingle(2, new WorldClientOutput(7, 9, payload), static (_, batch) =>
        {
            batch.Dispose();
            return true;
        });

        ReturnSnapshot returned = Assert.Single(pool.Returned);
        Assert.All(returned.Buffer, static value => Assert.Equal((byte)0, value));
        Assert.Equal(0, pool.Outstanding);
    }

    [Fact]
    public void BatcherReturnsAndClearsMetadataAcrossDrains()
    {
        var pool = new TrackingArrayPool();
        using var commands = new WorldCommandBuffer(2, 4, 4096);
        var batcher = new WorldOutputBatcher(512, 8, pool);
        byte[] largeBody = Enumerable.Repeat((byte)0x5A, 96).ToArray();
        var largePayload = new SharedWorldOutputPayload(401, largeBody);
        var smallPayload = new SharedWorldOutputPayload(401, new byte[ClientPacket.PackSize]);

        Assert.True(commands.TryEnqueueClientOutput(1, 3, new WorldClientOutput(10, 1, largePayload)));
        Assert.Equal(1, batcher.Drain(
            commands,
            4,
            static (_, _) => { },
            static (_, batch) =>
            {
                batch.Dispose();
                return true;
            }));
        Assert.True(commands.TryEnqueueClientOutput(2, 3, new WorldClientOutput(11, 2, smallPayload)));
        Assert.Equal(1, batcher.Drain(
            commands,
            4,
            static (_, _) => { },
            static (_, batch) =>
            {
                batch.Dispose();
                return true;
            }));
        Assert.Equal(0, pool.Outstanding);

        batcher.Dispose();

        Assert.Equal(2, pool.Returned.Length);
        Assert.All(pool.Returned, static returned =>
            Assert.All(returned.Buffer, static value => Assert.Equal((byte)0, value)));
        Assert.Equal(0, pool.Outstanding);
    }

    [Fact]
    public void EveryPoolDomainDefinesCapacityAndClearPolicy()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new BoundedLatencySampleWindow(
                BoundedLatencySampleWindow.MaximumSampleCapacity + 1,
                TimeSpan.FromSeconds(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WorldOutputBatcher(WorldOutputBatcher.MaximumBatchBytes + 1, 8));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WorldOutputBatcher(512, WorldOutputBatcher.MaximumBatchMessages + 1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SendQueue(
                static (buffer, _) => ValueTask.FromResult(buffer.Length),
                ArrayPool<byte>.Shared,
                SendQueue.MaximumQueueCapacity + 1,
                SendQueue.DefaultMaxQueuedBytes,
                SendQueue.DefaultMaxBatchBytes,
                SendQueue.DefaultMaxBatchMessages,
                true));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new MirLog(
                new GameAdminLogBuffer(1),
                new NoOpLogBatchSink(),
                MirLog.MaximumQueueCapacity + 1,
                MirLog.DefaultBatchSize,
                flushInterval: Timeout.InfiniteTimeSpan));

        string root = FindRepositoryRoot();
        foreach (string relativePath in new[]
        {
            Path.Combine("GameSvr", "GameGate", "SendQueue.cs"),
            Path.Combine("GameSvr", "Simulation", "BroadcastOutputPipeline.cs"),
            Path.Combine("Performance", "LoadTests", "Protocol", "TcpProtocolTransport.cs"),
            Path.Combine("RobotSvr", "Host", "ProtocolGatewayConnection.cs"),
            Path.Combine("SystemModule", "EDcode.cs")
        })
        {
            string source = File.ReadAllText(Path.Combine(root, relativePath));
            Assert.Contains("PooledByteBuffer.Rent", source, StringComparison.Ordinal);
            Assert.Contains("PooledByteBuffer.ClearAndReturn", source, StringComparison.Ordinal);
            Assert.DoesNotContain("ArrayPool<byte>.Shared.Rent", source, StringComparison.Ordinal);
        }

        string latency = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Diagnostics", "BoundedLatencySampleWindow.cs"));
        Assert.Contains("MaximumSampleCapacity = 65_536", latency, StringComparison.Ordinal);
        Assert.Contains("Return(samples, clearArray: false)", latency, StringComparison.Ordinal);
        string logging = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "MirLog.cs"));
        Assert.Contains("Return(singleRecord, clearArray: true)", logging, StringComparison.Ordinal);
        Assert.Contains("Return(batch, clearArray: true)", logging, StringComparison.Ordinal);
        Assert.Contains("MaximumQueueCapacity = 65_536", logging, StringComparison.Ordinal);
        Assert.Contains("MaximumBatchSize = 4096", logging, StringComparison.Ordinal);
    }

    private static SendQueue CreateQueue(
        TrackingArrayPool pool,
        Func<ReadOnlyMemory<byte>, CancellationToken, ValueTask<int>> sendAsync)
    {
        return new SendQueue(
            sendAsync,
            pool,
            queueCapacity: 8,
            maxQueuedBytes: SendQueue.DefaultMaxQueuedBytes,
            maxBatchBytes: 64,
            maxBatchMessages: 8,
            batchingEnabled: true);
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
        {
            directory = directory.Parent;
        }
        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }

    private readonly record struct ReturnSnapshot(byte[] Buffer, bool ClearArray);

    private sealed class NoOpLogBatchSink : ILogBatchSink
    {
        public void Write(ReadOnlySpan<LogRecord> records)
        {
        }
    }

    private sealed class TrackingArrayPool : ArrayPool<byte>
    {
        internal const byte Sentinel = 0xCC;

        private readonly ConcurrentDictionary<byte[], byte> _rented = new(ReferenceEqualityComparer.Instance);
        private readonly ConcurrentQueue<ReturnSnapshot> _returned = new();
        private int _rentAttempts;

        public bool ThrowOnRent { get; init; }
        public int Outstanding => _rented.Count;
        public int RentAttempts => Volatile.Read(ref _rentAttempts);
        public ReturnSnapshot[] Returned => _returned.ToArray();

        public override byte[] Rent(int minimumLength)
        {
            Interlocked.Increment(ref _rentAttempts);
            if (ThrowOnRent)
            {
                throw new InvalidOperationException("Injected pool rent failure.");
            }

            var buffer = new byte[Math.Max(1, minimumLength)];
            Array.Fill(buffer, Sentinel);
            if (!_rented.TryAdd(buffer, 0))
            {
                throw new InvalidOperationException("Duplicate pool lease.");
            }
            return buffer;
        }

        public override void Return(byte[] array, bool clearArray = false)
        {
            if (!_rented.TryRemove(array, out _))
            {
                throw new InvalidOperationException("Unknown or duplicate pool return.");
            }
            if (clearArray)
            {
                Array.Clear(array);
            }
            _returned.Enqueue(new ReturnSnapshot(array.ToArray(), clearArray));
        }
    }
}
