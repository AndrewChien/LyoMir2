using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using GameSvr.Simulation;
using SystemModule;
using GameSvr.Transport;
using SystemModule.Packages;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase2SharedBroadcastPayloadTests
{
    [Fact]
    public void BatchUsesSameReadOnlyBodyForEveryObserverAndPreservesWire()
    {
        var metadataPool = new TrackingArrayPool<byte>();
        var outputPool = new TrackingArrayPool<WorldClientOutput>();
        byte[] body = CreateBody(37, 0x5A);
        SharedWorldOutputPayload payload = new(611, body);
        WorldClientOutput[] outputs = CreateOutputs(payload, 3);

        using SharedGateSendBatch batch = SharedGateSendBatch.Create(outputs, metadataPool, outputPool);

        Assert.Equal(typeof(ReadOnlyMemory<byte>), typeof(SharedWorldOutputPayload)
            .GetProperty(nameof(SharedWorldOutputPayload.Body))!.PropertyType);
        Assert.Equal(6, batch.Count);
        Assert.Same(body, batch[1].Array);
        Assert.Same(body, batch[3].Array);
        Assert.Same(body, batch[5].Array);

        byte[] wire = CopyWire(batch);
        Assert.Equal(wire.Length - sizeof(int), BinaryPrimitives.ReadInt32LittleEndian(wire));
        AssertWire(wire, outputs, includeLengthPrefix: true);
    }

    [Fact]
    public void VectorWindowNeverExceedsWindowsLimitAndAdvanceCrossesAllSegments()
    {
        var metadataPool = new TrackingArrayPool<byte>();
        var outputPool = new TrackingArrayPool<WorldClientOutput>();
        SharedWorldOutputPayload payload = new(612, CreateBody(12, 0x33));
        WorldClientOutput[] outputs = CreateOutputs(payload, 20);
        using SharedGateSendBatch batch = SharedGateSendBatch.Create(outputs, metadataPool, outputPool);

        int total = 0;
        int calls = 0;
        while (batch.RemainingLength > 0)
        {
            Assert.InRange(batch.Count, 1, SharedGateSendBatch.MaximumSocketSegments);
            int windowLength = Enumerable.Range(0, batch.Count).Sum(index => batch[index].Count);
            total += windowLength;
            calls++;
            batch.Advance(windowLength);
        }

        Assert.Equal(batch.SendLength, total);
        Assert.Equal(3, calls);
        Assert.Empty(batch);
    }

    [Fact]
    public void LegacyViewOnlyOmitsTransportLengthPrefix()
    {
        var metadataPool = new TrackingArrayPool<byte>();
        var outputPool = new TrackingArrayPool<WorldClientOutput>();
        SharedWorldOutputPayload payload = new(613, CreateBody(19, 0x44));
        WorldClientOutput[] outputs = CreateOutputs(payload, 4);
        byte[] prefixed;
        using (SharedGateSendBatch batch = SharedGateSendBatch.Create(outputs, metadataPool, outputPool))
        {
            prefixed = CopyWire(batch);
        }

        using SharedGateSendBatch legacy = SharedGateSendBatch.Create(outputs, metadataPool, outputPool);
        legacy.DisableLengthPrefix();
        byte[] raw = CopyWire(legacy);

        Assert.Equal(prefixed.AsSpan(sizeof(int)).ToArray(), raw);
        AssertWire(raw, outputs, includeLengthPrefix: false);
    }

    [Fact]
    public async Task SendQueueUsesVectorPartialSendsWithoutContiguousBodyCopy()
    {
        var metadataPool = new TrackingArrayPool<byte>();
        var outputPool = new TrackingArrayPool<WorldClientOutput>();
        SharedWorldOutputPayload payload = new(614, CreateBody(31, 0x66));
        SharedGateSendBatch batch = SharedGateSendBatch.Create(
            CreateOutputs(payload, 18),
            metadataPool,
            outputPool);
        byte[] expected = CopyWire(batch);
        var received = new List<byte>(expected.Length);
        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int contiguousCalls = 0;
        int vectorCalls = 0;
        var queue = CreateQueue(
            metadataPool,
            (_, _) =>
            {
                Interlocked.Increment(ref contiguousCalls);
                throw new InvalidOperationException("共享批次不应进入连续发送委托。");
            },
            (segments, _) =>
            {
                Interlocked.Increment(ref vectorCalls);
                int length = Math.Min(7, segments.Sum(static segment => segment.Count));
                AppendPrefix(segments, length, received);
                if (received.Count == expected.Length)
                {
                    completed.TrySetResult();
                }
                return ValueTask.FromResult(length);
            });

        Assert.True(queue.TryAddSharedBatch(batch));
        Task processing = queue.ProcessSendQueue();
        await completed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        queue.Stop();
        await processing.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(expected, received);
        Assert.Equal(0, contiguousCalls);
        Assert.True(vectorCalls > 1);
        AssertBalanced(metadataPool, outputPool);
        Assert.Equal(0, queue.GetQueueCount);
        Assert.Equal(0, queue.QueuedBytes);
    }

    [Fact]
    public void QueueStopDisposesEveryQueuedSharedBatch()
    {
        var metadataPool = new TrackingArrayPool<byte>();
        var outputPool = new TrackingArrayPool<WorldClientOutput>();
        SharedWorldOutputPayload payload = new(615, CreateBody(24, 0x77));
        var queue = CreateQueue(metadataPool);

        Assert.True(queue.TryAddSharedBatch(SharedGateSendBatch.Create(
            CreateOutputs(payload, 2), metadataPool, outputPool)));
        Assert.True(queue.TryAddSharedBatch(SharedGateSendBatch.Create(
            CreateOutputs(payload, 3), metadataPool, outputPool)));

        queue.Stop();

        AssertBalanced(metadataPool, outputPool);
        Assert.Equal(0, queue.GetQueueCount);
        Assert.Equal(0, queue.QueuedBytes);
    }

    [Fact]
    public void QueueRejectionLeavesOwnershipWithCaller()
    {
        var metadataPool = new TrackingArrayPool<byte>();
        var outputPool = new TrackingArrayPool<WorldClientOutput>();
        SharedWorldOutputPayload payload = new(616, CreateBody(24, 0x22));
        var queue = CreateQueue(metadataPool, queueCapacity: 1);
        SharedGateSendBatch accepted = SharedGateSendBatch.Create(
            CreateOutputs(payload, 2), metadataPool, outputPool);
        SharedGateSendBatch rejected = SharedGateSendBatch.Create(
            CreateOutputs(payload, 2), metadataPool, outputPool);

        Assert.True(queue.TryAddSharedBatch(accepted));
        Assert.False(queue.TryAddSharedBatch(rejected));
        Assert.True(rejected.RemainingLength > 0);

        rejected.Dispose();
        queue.Stop();
        AssertBalanced(metadataPool, outputPool);
    }

    [Fact]
    public async Task VectorFailureDisposesInFlightAndDrainsRemainingBatches()
    {
        var metadataPool = new TrackingArrayPool<byte>();
        var outputPool = new TrackingArrayPool<WorldClientOutput>();
        SharedWorldOutputPayload payload = new(617, CreateBody(24, 0x11));
        var queue = CreateQueue(
            metadataPool,
            sendSegmentsAsync: static (_, _) => throw new IOException("Injected vector failure."));

        Assert.True(queue.TryAddSharedBatch(SharedGateSendBatch.Create(
            CreateOutputs(payload, 2), metadataPool, outputPool)));
        Assert.True(queue.TryAddSharedBatch(SharedGateSendBatch.Create(
            CreateOutputs(payload, 3), metadataPool, outputPool)));

        await queue.ProcessSendQueue().WaitAsync(TimeSpan.FromSeconds(5));

        AssertBalanced(metadataPool, outputPool);
        Assert.Equal(0, queue.GetQueueCount);
        Assert.Equal(0, queue.QueuedBytes);
    }

    [Fact]
    public void WorldBatcherTransfersSharedBodySegmentsWithoutPerObserverBodyCopy()
    {
        var metadataPool = new TrackingArrayPool<byte>();
        var outputPool = new TrackingArrayPool<WorldClientOutput>();
        byte[] body = CreateBody(48, 0x7C);
        SharedWorldOutputPayload payload = new(618, body);
        using var commands = new WorldCommandBuffer(2, 128, 1024 * 1024);
        using var batcher = new WorldOutputBatcher(4096, 64, metadataPool, outputPool);
        for (int index = 0; index < 100; index++)
        {
            Assert.True(commands.TryEnqueueClientOutput(
                17,
                4,
                new WorldClientOutput(1000 + index, (ushort)index, payload)));
        }

        int delivered = 0;
        int batches = 0;
        Assert.Equal(100, batcher.Drain(
            commands,
            128,
            static (_, _) => throw new InvalidOperationException("不应回退到连续批次。"),
            (_, batch) =>
            {
                using (batch)
                {
                    for (int segment = 1; segment < batch.OutputCount * 2; segment += 2)
                    {
                        int absoluteWindow = segment;
                        if (absoluteWindow < batch.Count)
                        {
                            Assert.Same(body, batch[absoluteWindow].Array);
                        }
                    }
                    delivered += batch.OutputCount;
                    batches++;
                }
                return true;
            }));

        Assert.Equal(100, delivered);
        Assert.Equal(2, batches);
        AssertBalanced(metadataPool, outputPool);
    }

    [Fact]
    public async Task RealLoopbackSocketSendsMoreThanOneVectorWindowExactly()
    {
        using var listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        listener.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        listener.Listen(1);
        using var client = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        Task connect = client.ConnectAsync(listener.LocalEndPoint!);
        using Socket server = await listener.AcceptAsync();
        await connect;

        var metadataPool = new TrackingArrayPool<byte>();
        var outputPool = new TrackingArrayPool<WorldClientOutput>();
        SharedWorldOutputPayload payload = new(619, CreateBody(53, 0x2D));
        SharedGateSendBatch batch = SharedGateSendBatch.Create(
            CreateOutputs(payload, 20), metadataPool, outputPool);
        byte[] expected = CopyWire(batch);
        var queue = new SendQueue(server);
        Assert.True(queue.TryAddSharedBatch(batch));
        Task processing = queue.ProcessSendQueue();

        var received = new byte[expected.Length];
        int offset = 0;
        while (offset < received.Length)
        {
            int count = await client.ReceiveAsync(received.AsMemory(offset), SocketFlags.None)
                .AsTask()
                .WaitAsync(TimeSpan.FromSeconds(5));
            Assert.True(count > 0);
            offset += count;
        }

        queue.Stop();
        await processing.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(expected, received);
        AssertBalanced(metadataPool, outputPool);
    }

    [Fact]
    public void DefaultProductionSourceHasNoPerObserverBodyCopy()
    {
        string root = FindRepositoryRoot();
        string broadcast = Read(root, "GameSvr", "Simulation", "BroadcastOutputPipeline.cs");
        string queue = Read(root, "GameSvr", "GameGate", "SendQueue.cs");
        string gate = Read(root, "GameSvr", "GameGate", "GateService.cs");
        string engine = Read(root, "GameSvr", "UsrSystem", "UsrEngn.cs");
        string inventory = Read(root, "Architecture", "Inventories", "GameClientGateGameSvrNetworkFlow.json");
        string adr = Read(root, "Architecture", "ADR", "ADR-0108-phase2-shared-readonly-broadcast-payload.md");
        string report = Read(root, "Performance", "Baselines", "phase2-shared-broadcast-payload-20260714.md");
        string todo = Read(root, "极致性能与统一假人架构改造TODO.md");

        Assert.Contains("public ReadOnlyMemory<byte> Body", broadcast, StringComparison.Ordinal);
        Assert.Contains("SharedGateSendBatch : IList<ArraySegment<byte>>", broadcast, StringComparison.Ordinal);
        Assert.DoesNotContain("output.Payload.Body.CopyTo", broadcast, StringComparison.Ordinal);
        Assert.Contains("socket.SendAsync(buffers, SocketFlags.None)", queue, StringComparison.Ordinal);
        Assert.Contains("TryAddSharedBatch", gate, StringComparison.Ordinal);
        Assert.Contains("ExecuteSharedWorldOutputBatch", engine, StringComparison.Ordinal);
        Assert.Contains("LYOMIR2_BROADCAST_BATCHING", broadcast, StringComparison.Ordinal);
        Assert.Contains("\"schemaVersion\": 10", inventory, StringComparison.Ordinal);
        Assert.Contains("\"id\": \"CP-OUT-02\"", inventory, StringComparison.Ordinal);
        Assert.Contains("\"removedAnchor\": \"output.Payload.Body.CopyTo\"", inventory, StringComparison.Ordinal);
        Assert.Contains("不得把本决策表述为端到端零复制", adr, StringComparison.Ordinal);
        Assert.Contains("4.153 us", report, StringComparison.Ordinal);
        Assert.Contains("1.390 us", report, StringComparison.Ordinal);
        Assert.Contains("两组均多峰", report, StringComparison.Ordinal);
        Assert.Contains("- [x] 广播使用共享只读负载，避免对每个观察者复制相同字节。", todo, StringComparison.Ordinal);
        Assert.Contains("- [x] 可覆盖的移动/外观消息拥塞时合并", todo, StringComparison.Ordinal);
        Assert.Contains("- [x] 限制每连接入站命令、出站字节、最大帧和积压时间", todo, StringComparison.Ordinal);
        Assert.Contains("- [x] 网络线程只解析/入队", todo, StringComparison.Ordinal);
    }

    private static SendQueue CreateQueue(
        ArrayPool<byte> pool,
        Func<ReadOnlyMemory<byte>, CancellationToken, ValueTask<int>>? sendAsync = null,
        Func<IList<ArraySegment<byte>>, CancellationToken, ValueTask<int>>? sendSegmentsAsync = null,
        int queueCapacity = 8)
    {
        return new SendQueue(
            sendAsync ?? (static (buffer, _) => ValueTask.FromResult(buffer.Length)),
            pool,
            queueCapacity,
            maxQueuedBytes: 1024 * 1024,
            maxBatchBytes: 4096,
            maxBatchMessages: 64,
            batchingEnabled: true,
            sendSegmentsAsync ?? (static (segments, _) =>
                ValueTask.FromResult(segments.Sum(static segment => segment.Count))));
    }

    private static WorldClientOutput[] CreateOutputs(
        SharedWorldOutputPayload payload,
        int count)
    {
        return Enumerable.Range(0, count)
            .Select(index => new WorldClientOutput(7000 + index, (ushort)(100 + index), payload))
            .ToArray();
    }

    private static byte[] CreateBody(int extraLength, byte value)
    {
        var body = new byte[ClientPacket.PackSize + extraLength];
        BinaryPrimitives.WriteUInt16LittleEndian(body.AsSpan(4), 611);
        body.AsSpan(ClientPacket.PackSize).Fill(value);
        return body;
    }

    private static byte[] CopyWire(SharedGateSendBatch batch)
    {
        var wire = new byte[batch.RemainingLength];
        batch.CopyTo(wire);
        return wire;
    }

    private static void AssertWire(
        byte[] wire,
        IReadOnlyList<WorldClientOutput> outputs,
        bool includeLengthPrefix)
    {
        int offset = includeLengthPrefix ? sizeof(int) : 0;
        foreach (WorldClientOutput output in outputs)
        {
            InternalGatewayPacketHeader header = InternalGatewayPacketHeader.Read(
                wire.AsSpan(offset, PacketHeader.PacketSize));
            Assert.Equal(Grobal2.RUNGATECODE, header.PacketCode);
            Assert.Equal(output.Socket, header.Socket);
            Assert.Equal(output.SocketIndex, header.SocketIdx);
            Assert.Equal(Grobal2.GM_DATA, header.Ident);
            Assert.Equal(output.Payload.Body.Length, header.PackLength);
            offset += PacketHeader.PacketSize;
            Assert.Equal(
                output.Payload.Body.ToArray(),
                wire.AsSpan(offset, header.PackLength).ToArray());
            offset += header.PackLength;
        }
        Assert.Equal(wire.Length, offset);
    }

    private static void AppendPrefix(
        IList<ArraySegment<byte>> segments,
        int length,
        List<byte> destination)
    {
        int remaining = length;
        for (int index = 0; index < segments.Count && remaining > 0; index++)
        {
            ArraySegment<byte> segment = segments[index];
            int take = Math.Min(remaining, segment.Count);
            destination.AddRange(segment.AsSpan(0, take).ToArray());
            remaining -= take;
        }
        Assert.Equal(0, remaining);
    }

    private static void AssertBalanced(
        TrackingArrayPool<byte> metadataPool,
        TrackingArrayPool<WorldClientOutput> outputPool)
    {
        Assert.Equal(0, metadataPool.Outstanding);
        Assert.Equal(metadataPool.RentCount, metadataPool.ReturnCount);
        Assert.All(metadataPool.Returned, static buffer =>
            Assert.All(buffer, static value => Assert.Equal((byte)0, value)));
        Assert.Equal(0, outputPool.Outstanding);
        Assert.Equal(outputPool.RentCount, outputPool.ReturnCount);
        Assert.All(outputPool.Returned, static buffer =>
            Assert.All(buffer, static value => Assert.Null(value.Payload)));
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
        {
            directory = directory.Parent;
        }
        return directory?.FullName ?? throw new DirectoryNotFoundException();
    }

    private static string Read(string root, params string[] path) =>
        File.ReadAllText(Path.Combine(new[] { root }.Concat(path).ToArray()));

    private sealed class TrackingArrayPool<T> : ArrayPool<T>
    {
        private readonly ConcurrentDictionary<T[], byte> _outstanding =
            new(ReferenceEqualityComparer.Instance);
        private readonly ConcurrentQueue<T[]> _returned = new();
        private int _rentCount;
        private int _returnCount;

        public int Outstanding => _outstanding.Count;
        public int RentCount => Volatile.Read(ref _rentCount);
        public int ReturnCount => Volatile.Read(ref _returnCount);
        public T[][] Returned => _returned.ToArray();

        public override T[] Rent(int minimumLength)
        {
            var buffer = new T[Math.Max(1, minimumLength)];
            if (!_outstanding.TryAdd(buffer, 0))
            {
                throw new InvalidOperationException("重复租用跟踪数组。");
            }
            Interlocked.Increment(ref _rentCount);
            return buffer;
        }

        public override void Return(T[] array, bool clearArray = false)
        {
            if (!_outstanding.TryRemove(array, out _))
            {
                throw new InvalidOperationException("重复归还或归还未知数组。");
            }
            if (clearArray)
            {
                Array.Clear(array);
            }
            _returned.Enqueue(array);
            Interlocked.Increment(ref _returnCount);
        }
    }
}
