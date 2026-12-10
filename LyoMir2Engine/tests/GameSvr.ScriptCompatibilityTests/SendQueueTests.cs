using System.Buffers;
using System.Collections.Concurrent;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class SendQueueTests
{
    [Fact]
    public void QueueRejectsMessageCountOverflowAndReturnsEveryRentedBuffer()
    {
        var pool = new TrackingArrayPool();
        var queue = CreateQueue(pool, queueCapacity: 2, maxQueuedBytes: 1024);

        Assert.True(queue.TryAddToQueue(new byte[] { 1, 2, 3 }));
        Assert.True(queue.TryAddToQueue(new byte[] { 4, 5, 6 }));
        Assert.False(queue.TryAddToQueue(new byte[] { 7, 8, 9 }));
        Assert.Equal(2, queue.GetQueueCount);
        Assert.Equal(6, queue.QueuedBytes);

        queue.Stop();

        Assert.Equal(0, queue.GetQueueCount);
        Assert.Equal(0, queue.QueuedBytes);
        Assert.Equal(0, pool.Outstanding);
    }

    [Fact]
    public void QueueRejectsByteOverflowWithoutRentingRejectedPayload()
    {
        var pool = new TrackingArrayPool();
        var queue = CreateQueue(pool, queueCapacity: 8, maxQueuedBytes: 5);

        Assert.True(queue.TryAddToQueue(new byte[] { 1, 2, 3, 4 }));
        int rentCount = pool.RentCount;
        Assert.False(queue.TryAddToQueue(new byte[] { 5, 6 }));
        Assert.Equal(rentCount, pool.RentCount);

        queue.Stop();
        Assert.Equal(0, pool.Outstanding);
    }

    [Fact]
    public async Task ConsumerBatchesQueuedSmallMessagesIntoOneSend()
    {
        var pool = new TrackingArrayPool();
        var sends = new ConcurrentQueue<byte[]>();
        var sent = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var queue = new SendQueue(
            (buffer, _) =>
            {
                sends.Enqueue(buffer.ToArray());
                sent.TrySetResult();
                return ValueTask.FromResult(buffer.Length);
            },
            pool,
            queueCapacity: 16,
            maxQueuedBytes: 1024,
            maxBatchBytes: 64,
            maxBatchMessages: 16,
            batchingEnabled: true);

        Assert.True(queue.TryAddToQueue(new byte[] { 1, 2 }));
        Assert.True(queue.TryAddToQueue(new byte[] { 3, 4, 5 }));
        Assert.True(queue.TryAddToQueue(new byte[] { 6 }));

        Task processing = queue.ProcessSendQueue();
        await sent.Task.WaitAsync(TimeSpan.FromSeconds(5));
        queue.Stop();
        await processing.WaitAsync(TimeSpan.FromSeconds(5));

        byte[] combined = Assert.Single(sends);
        Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 6 }, combined);
        Assert.Equal(0, queue.GetQueueCount);
        Assert.Equal(0, queue.QueuedBytes);
        Assert.Equal(0, pool.Outstanding);
    }

    [Fact]
    public async Task BatchingCanBeDisabledForRollback()
    {
        var pool = new TrackingArrayPool();
        int sendCalls = 0;
        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var queue = new SendQueue(
            (buffer, _) =>
            {
                if (Interlocked.Increment(ref sendCalls) == 3)
                {
                    completed.TrySetResult();
                }
                return ValueTask.FromResult(buffer.Length);
            },
            pool,
            queueCapacity: 8,
            maxQueuedBytes: 1024,
            maxBatchBytes: 64,
            maxBatchMessages: 8,
            batchingEnabled: false);

        Assert.True(queue.TryAddToQueue(new byte[] { 1 }));
        Assert.True(queue.TryAddToQueue(new byte[] { 2 }));
        Assert.True(queue.TryAddToQueue(new byte[] { 3 }));

        Task processing = queue.ProcessSendQueue();
        await completed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        queue.Stop();
        await processing.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(3, sendCalls);
        Assert.Equal(0, pool.Outstanding);
    }

    [Fact]
    public async Task ConsumerBatchesOneHundredTwentyEightMessagesIntoTwoSends()
    {
        var pool = new TrackingArrayPool();
        int sendCalls = 0;
        int sentBytes = 0;
        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var queue = new SendQueue(
            (buffer, _) =>
            {
                Interlocked.Increment(ref sendCalls);
                if (Interlocked.Add(ref sentBytes, buffer.Length) == 128 * 64)
                {
                    completed.TrySetResult();
                }
                return ValueTask.FromResult(buffer.Length);
            },
            pool,
            queueCapacity: 256,
            maxQueuedBytes: 128 * 64,
            maxBatchBytes: 64 * 64,
            maxBatchMessages: 64,
            batchingEnabled: true);

        byte[] payload = new byte[64];
        for (int i = 0; i < 128; i++)
        {
            payload[0] = (byte)i;
            Assert.True(queue.TryAddToQueue(payload));
        }

        Task processing = queue.ProcessSendQueue();
        await completed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        queue.Stop();
        await processing.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(2, sendCalls);
        Assert.Equal(128 * 64, sentBytes);
        Assert.Equal(0, pool.Outstanding);
    }

    [Fact]
    public async Task ConsumerRetriesPartialSocketSendsUntilPayloadIsComplete()
    {
        var pool = new TrackingArrayPool();
        var received = new List<byte>();
        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        byte[] payload = Enumerable.Range(1, 11).Select(static value => (byte)value).ToArray();
        int sendCalls = 0;
        var queue = new SendQueue(
            (buffer, _) =>
            {
                int length = Math.Min(3, buffer.Length);
                received.AddRange(buffer.Span[..length].ToArray());
                sendCalls++;
                if (received.Count == payload.Length)
                {
                    completed.TrySetResult();
                }
                return ValueTask.FromResult(length);
            },
            pool,
            queueCapacity: 4,
            maxQueuedBytes: 1024,
            maxBatchBytes: 64,
            maxBatchMessages: 4,
            batchingEnabled: true);

        Assert.True(queue.TryAddToQueue(payload));
        Task processing = queue.ProcessSendQueue();
        await completed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        queue.Stop();
        await processing.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(payload, received);
        Assert.Equal(4, sendCalls);
        Assert.Equal(0, pool.Outstanding);
    }

    [Fact]
    public async Task ConsumerFailureInvokesDisconnectCallbackAndRejectsFurtherMessages()
    {
        var pool = new TrackingArrayPool();
        var expected = new IOException("send failed");
        var failure = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        var queue = new SendQueue(
            (_, _) => ValueTask.FromException<int>(expected),
            pool,
            queueCapacity: 4,
            maxQueuedBytes: 1024,
            maxBatchBytes: 64,
            maxBatchMessages: 4,
            batchingEnabled: true,
            sendFailureHandler: exception => failure.TrySetResult(exception));

        Assert.True(queue.TryAddToQueue(new byte[] { 1, 2, 3 }));
        Task processing = queue.ProcessSendQueue();

        Assert.Same(expected, await failure.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        await processing.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(queue.TryAddToQueue(new byte[] { 4 }));
        Assert.Equal(0, queue.GetQueueCount);
        Assert.Equal(0, queue.QueuedBytes);
        Assert.Equal(0, pool.Outstanding);
    }

    private static SendQueue CreateQueue(TrackingArrayPool pool, int queueCapacity, long maxQueuedBytes)
    {
        return new SendQueue(
            static (buffer, _) => ValueTask.FromResult(buffer.Length),
            pool,
            queueCapacity,
            maxQueuedBytes,
            maxBatchBytes: 64,
            maxBatchMessages: 16,
            batchingEnabled: true);
    }

    private sealed class TrackingArrayPool : ArrayPool<byte>
    {
        private readonly ConcurrentDictionary<byte[], byte> _rented = new(ReferenceEqualityComparer.Instance);
        private int _rentCount;

        public int Outstanding => _rented.Count;
        public int RentCount => Volatile.Read(ref _rentCount);

        public override byte[] Rent(int minimumLength)
        {
            var buffer = new byte[Math.Max(1, minimumLength)];
            if (!_rented.TryAdd(buffer, 0))
            {
                throw new InvalidOperationException("???????????");
            }
            Interlocked.Increment(ref _rentCount);
            return buffer;
        }

        public override void Return(byte[] array, bool clearArray = false)
        {
            if (!_rented.TryRemove(array, out _))
            {
                throw new InvalidOperationException("????????????????");
            }
            if (clearArray)
            {
                Array.Clear(array);
            }
        }
    }
}
