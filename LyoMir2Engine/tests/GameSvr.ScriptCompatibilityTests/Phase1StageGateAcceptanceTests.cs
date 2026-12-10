using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using GameSvr.Simulation;
using SystemModule;
using SystemModule.Common;
using SystemModule.Packages;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase1StageGateAcceptanceTests
{
    [Fact]
    public void PooledByteBufferConcurrentStressReturnsEveryLeaseExactlyOnce()
    {
        var pool = new BalanceTrackingArrayPool();
        const int workerCount = 8;
        const int iterationsPerWorker = 4_096;

        Parallel.For(0, workerCount, worker =>
        {
            for (int iteration = 0; iteration < iterationsPerWorker; iteration++)
            {
                int length = 1 + ((worker * 131 + iteration * 17) & 1023);
                byte[] buffer = PooledByteBuffer.Rent(pool, length, 1024, "stressLength");
                buffer.AsSpan(0, length).Fill((byte)(worker + 1));
                PooledByteBuffer.ClearAndReturn(pool, buffer, length);
            }
        });

        Assert.Equal(workerCount * iterationsPerWorker, pool.RentCount);
        AssertBalanced(pool);
    }

    [Fact]
    public async Task SendQueueCompositeStressReturnsLeasesOnEveryTerminalPath()
    {
        var pool = new BalanceTrackingArrayPool();

        await RunSuccessfulQueueStress(pool);
        AssertBalanced(pool);

        RunRejectedAndStoppedQueueStress(pool);
        AssertBalanced(pool);

        await RunCancelledQueueStress(pool);
        AssertBalanced(pool);

        await RunFailedQueueStress(pool);
        AssertBalanced(pool);
    }

    [Fact]
    public void WorldOutputBatcherCompositeStressReturnsLongAndShortLeases()
    {
        var pool = new BalanceTrackingArrayPool();
        var payload = new SharedWorldOutputPayload(501, new byte[ClientPacket.PackSize]);
        int frameLength = PacketHeader.PacketSize + payload.Body.Length;
        const int rounds = 64;
        const int outputsPerRound = 96;

        for (int round = 0; round < rounds; round++)
        {
            using var commands = new WorldCommandBuffer(2, 128, 1024 * 1024);
            using (var batcher = new WorldOutputBatcher(512, 8, pool))
            {
                for (int index = 0; index < outputsPerRound; index++)
                {
                    Assert.True(commands.TryEnqueueClientOutput(
                        round * 100L + index / 12,
                        index & 3,
                        new WorldClientOutput(round * outputsPerRound + index, (ushort)index, payload)));
                }

                int delivered = 0;
                while (commands.OutputCount != 0)
                {
                    int processed = batcher.Drain(
                        commands,
                        7,
                        static (_, _) => { },
                        (_, batch) =>
                        {
                            using (batch)
                            {
                                var wire = new byte[batch.SendLength];
                                batch.CopyTo(wire);
                                Assert.Equal(
                                    wire.Length - sizeof(int),
                                    BinaryPrimitives.ReadInt32LittleEndian(wire));
                                Assert.Equal(0, (wire.Length - sizeof(int)) % frameLength);
                                delivered += (wire.Length - sizeof(int)) / frameLength;
                            }
                            return true;
                        });
                    Assert.InRange(processed, 1, 7);
                }

                Assert.Equal(outputsPerRound, delivered);
                Assert.Equal(0, commands.OutputCount);
                Assert.Equal(0, commands.QueuedOutputBytes);
                Assert.Equal(0, pool.Outstanding);
            }

            AssertBalanced(pool);
        }

        VerifyBatcherFailureCleanup(pool, payload);
        AssertBalanced(pool);
    }

    private static async Task RunSuccessfulQueueStress(BalanceTrackingArrayPool pool)
    {
        var queue = CreateQueue(
            pool,
            static (buffer, _) => ValueTask.FromResult(Math.Min(buffer.Length, 7)),
            queueCapacity: 64);
        Task processing = queue.ProcessSendQueue();
        int accepted = 0;

        for (int index = 0; index < 2_048; index++)
        {
            var message = new byte[1 + index % 47];
            message.AsSpan().Fill((byte)index);
            if (queue.TryAddToQueue(message))
            {
                accepted++;
            }

            if ((index & 63) == 0)
            {
                await Task.Yield();
            }
        }

        queue.Stop();
        await processing.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.True(accepted > 0);
        Assert.Equal(0, queue.GetQueueCount);
        Assert.Equal(0, queue.QueuedBytes);
    }

    private static void RunRejectedAndStoppedQueueStress(BalanceTrackingArrayPool pool)
    {
        var queue = CreateQueue(
            pool,
            static (buffer, _) => ValueTask.FromResult(buffer.Length),
            queueCapacity: 8);
        int accepted = 0;
        int rejected = 0;

        for (int index = 0; index < 256; index++)
        {
            if (queue.TryAddToQueue(new byte[] { 1, 2, 3, (byte)index }))
            {
                accepted++;
            }
            else
            {
                rejected++;
            }
        }

        Assert.Equal(8, accepted);
        Assert.Equal(248, rejected);
        Assert.Equal(8, pool.Outstanding);

        queue.Stop();
        Assert.Equal(0, queue.GetQueueCount);
        Assert.Equal(0, queue.QueuedBytes);
    }

    private static async Task RunCancelledQueueStress(BalanceTrackingArrayPool pool)
    {
        var sending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var queue = CreateQueue(
            pool,
            async (buffer, cancellationToken) =>
            {
                sending.TrySetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
                return buffer.Length;
            },
            queueCapacity: 32);

        Assert.True(queue.TryAddToQueue(new byte[] { 9, 8, 7 }));
        Task processing = queue.ProcessSendQueue();
        await sending.Task.WaitAsync(TimeSpan.FromSeconds(5));
        for (int index = 0; index < 31; index++)
        {
            Assert.True(queue.TryAddToQueue(new byte[] { (byte)index, 5, 4 }));
        }

        queue.Stop();
        await processing.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(0, queue.GetQueueCount);
        Assert.Equal(0, queue.QueuedBytes);
    }

    private static async Task RunFailedQueueStress(BalanceTrackingArrayPool pool)
    {
        var queue = CreateQueue(
            pool,
            static (_, _) => throw new IOException("Injected stage-gate send failure."),
            queueCapacity: 64);

        for (int index = 0; index < 32; index++)
        {
            Assert.True(queue.TryAddToQueue(new byte[] { 6, 7, 8, (byte)index }));
        }

        await queue.ProcessSendQueue().WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(0, queue.GetQueueCount);
        Assert.Equal(0, queue.QueuedBytes);
    }

    private static void VerifyBatcherFailureCleanup(
        BalanceTrackingArrayPool pool,
        SharedWorldOutputPayload payload)
    {
        using var commands = new WorldCommandBuffer(2, 8, 4096);
        var batcher = new WorldOutputBatcher(512, 8, pool);
        Assert.True(commands.TryEnqueueClientOutput(1, 2, new WorldClientOutput(3, 4, payload)));

        Assert.Throws<IOException>(() =>
            batcher.Drain(
                commands,
                8,
                static (_, _) => { },
                static (_, _) => throw new IOException("Injected stage-gate batch failure.")));
        Assert.Equal(0, pool.Outstanding);

        var oversizedPayload = new SharedWorldOutputPayload(502, new byte[600]);
        Assert.Throws<IOException>(() =>
            batcher.ExecuteSingle(3, new WorldClientOutput(4, 5, oversizedPayload), static (_, _) =>
                throw new IOException("Injected stage-gate single-frame failure.")));
        Assert.Equal(0, pool.Outstanding);

        batcher.Dispose();
        Assert.Throws<ObjectDisposedException>(() =>
            batcher.ExecuteSingle(3, new WorldClientOutput(4, 5, payload), static (_, batch) =>
            {
                batch.Dispose();
                return true;
            }));
    }

    private static SendQueue CreateQueue(
        BalanceTrackingArrayPool pool,
        Func<ReadOnlyMemory<byte>, CancellationToken, ValueTask<int>> sendAsync,
        int queueCapacity)
    {
        return new SendQueue(
            sendAsync,
            pool,
            queueCapacity,
            maxQueuedBytes: 4096,
            maxBatchBytes: 256,
            maxBatchMessages: 8,
            batchingEnabled: true);
    }

    private static void AssertBalanced(BalanceTrackingArrayPool pool)
    {
        Assert.Equal(0, pool.Outstanding);
        Assert.Equal(pool.RentCount, pool.ReturnCount);
    }

    private sealed class BalanceTrackingArrayPool : ArrayPool<byte>
    {
        private readonly ConcurrentDictionary<byte[], byte> _rented = new(ReferenceEqualityComparer.Instance);
        private int _rentCount;
        private int _returnCount;

        public int Outstanding => _rented.Count;
        public int RentCount => Volatile.Read(ref _rentCount);
        public int ReturnCount => Volatile.Read(ref _returnCount);

        public override byte[] Rent(int minimumLength)
        {
            var buffer = new byte[Math.Max(1, minimumLength)];
            if (!_rented.TryAdd(buffer, 0))
            {
                throw new InvalidOperationException("Duplicate stage-gate pool lease.");
            }

            Interlocked.Increment(ref _rentCount);
            return buffer;
        }

        public override void Return(byte[] array, bool clearArray = false)
        {
            if (!_rented.TryRemove(array, out _))
            {
                throw new InvalidOperationException("Unknown or duplicate stage-gate pool return.");
            }

            if (clearArray)
            {
                Array.Clear(array);
            }

            Interlocked.Increment(ref _returnCount);
        }
    }
}
