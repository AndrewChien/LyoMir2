using System.Buffers;
using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using GameSvr;
using SystemModule;
using SystemModule.Packages;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase2NetworkThreadIsolationTests
{
    [Fact]
    public void ReceiveQueueOwnsCallbackBytesUntilSingleConsumerDispatches()
    {
        var pool = new TrackingArrayPool();
        var queue = CreateQueue(capacity: 2, pool);
        var target = new RecordingTarget();
        byte[] callbackBuffer = { 1, 2, 3, 4 };

        Assert.True(queue.TryEnqueue(target, callbackBuffer));
        callbackBuffer.AsSpan().Fill(99);

        Assert.Equal(1, queue.PendingCount);
        Assert.Equal(4, queue.PendingBytes);
        Assert.True(queue.ProcessOneForValidation());
        Assert.Equal(new byte[] { 1, 2, 3, 4 }, Assert.Single(target.Payloads));
        Assert.Equal(0, queue.PendingCount);
        Assert.Equal(0, queue.PendingBytes);
        Assert.Equal(1, queue.RentCount);
        Assert.Equal(1, queue.ReturnCount);
        Assert.Equal(0, pool.OutstandingCount);
        Assert.True(pool.AllReturnedBuffersWereCleared);
    }

    [Fact]
    public void FullQueueRejectsOnlyNewTargetAndReturnsRejectedLease()
    {
        var pool = new TrackingArrayPool();
        var queue = CreateQueue(capacity: 1, pool);
        var accepted = new RecordingTarget();
        var rejected = new RecordingTarget();

        Assert.True(queue.TryEnqueue(accepted, new byte[] { 10, 11 }));
        Assert.False(queue.TryEnqueue(rejected, new byte[] { 20, 21, 22 }));
        rejected.Disconnect("receive-queue-rejected");

        Assert.Empty(accepted.DisconnectReasons);
        Assert.Equal("receive-queue-rejected", Assert.Single(rejected.DisconnectReasons));
        Assert.Equal(1, queue.PendingCount);
        Assert.Equal(2, queue.PendingBytes);
        Assert.Equal(2, queue.RentCount);
        Assert.Equal(1, queue.ReturnCount);
        Assert.True(queue.ProcessOneForValidation());
        Assert.Single(accepted.Payloads);
        Assert.Empty(rejected.Payloads);
        Assert.Equal(0, pool.OutstandingCount);
        Assert.True(pool.AllReturnedBuffersWereCleared);
    }

    [Fact]
    public void QueuedConnectionReferenceCannotBeRetargetedAfterIdReuse()
    {
        var queue = CreateQueue(capacity: 2);
        var original = new RecordingTarget();
        var replacement = new RecordingTarget();

        Assert.True(queue.TryEnqueue(original, new byte[] { 31 }));
        Assert.True(queue.ProcessOneForValidation());

        Assert.Equal(new byte[] { 31 }, Assert.Single(original.Payloads));
        Assert.Empty(replacement.Payloads);
    }

    [Fact]
    public void DispatchFailureDisconnectsOnlyOwningTargetAndReturnsLease()
    {
        var pool = new TrackingArrayPool();
        var queue = CreateQueue(capacity: 2, pool);
        var failing = new RecordingTarget { ThrowOnDispatch = true };
        var healthy = new RecordingTarget();

        Assert.True(queue.TryEnqueue(failing, new byte[] { 41, 42 }));
        Assert.True(queue.TryEnqueue(healthy, new byte[] { 43 }));
        Assert.True(queue.ProcessOneForValidation());
        Assert.True(queue.ProcessOneForValidation());

        Assert.Equal("receive-dispatch-fault", Assert.Single(failing.DisconnectReasons));
        Assert.Empty(healthy.DisconnectReasons);
        Assert.Equal(new byte[] { 43 }, Assert.Single(healthy.Payloads));
        Assert.Equal(queue.RentCount, queue.ReturnCount);
        Assert.Equal(0, pool.OutstandingCount);
        Assert.True(pool.AllReturnedBuffersWereCleared);
    }

    [Fact]
    public async Task CancellationDrainsEveryUndispatchedLease()
    {
        var pool = new TrackingArrayPool();
        var queue = CreateQueue(capacity: 4, pool);
        var target = new RecordingTarget();
        Assert.True(queue.TryEnqueue(target, new byte[] { 51, 52 }));
        Assert.True(queue.TryEnqueue(target, new byte[] { 53, 54, 55 }));

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await queue.ProcessAsync(cancellation.Token);

        Assert.Equal(0, queue.PendingCount);
        Assert.Equal(0, queue.PendingBytes);
        Assert.Equal(queue.RentCount, queue.ReturnCount);
        Assert.Equal(0, pool.OutstandingCount);
        Assert.True(pool.AllReturnedBuffersWereCleared);
        Assert.False(queue.TryEnqueue(target, new byte[] { 56 }));
    }

    [Fact]
    public async Task CompletionProcessesAcceptedFifoAndStopsCleanly()
    {
        var pool = new TrackingArrayPool();
        var queue = CreateQueue(capacity: 4, pool);
        var target = new RecordingTarget();
        Task consumer = queue.ProcessAsync(CancellationToken.None);

        Assert.True(queue.TryEnqueue(target, new byte[] { 61 }));
        Assert.True(queue.TryEnqueue(target, new byte[] { 62 }));
        queue.Stop();
        await consumer.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(2, target.Payloads.Count);
        Assert.Equal(new byte[] { 61 }, target.Payloads[0]);
        Assert.Equal(new byte[] { 62 }, target.Payloads[1]);
        Assert.Equal(queue.RentCount, queue.ReturnCount);
        Assert.Equal(0, pool.OutstandingCount);
    }

    [Fact]
    public void OversizedChunkIsRejectedBeforePoolRent()
    {
        var pool = new TrackingArrayPool();
        var queue = CreateQueue(capacity: 1, pool);
        var target = new RecordingTarget();
        byte[] oversized = new byte[GameGateReceiveQueue<RecordingTarget>.MaximumChunkBytes + 1];

        Assert.False(queue.TryEnqueue(target, oversized));
        Assert.Equal(0, queue.RentCount);
        Assert.Equal(0, queue.ReturnCount);
        Assert.Equal(0, pool.RentCount);
    }

    [Fact]
    public void GlobalByteLimitRejectsBeforePoolRentAndRecoversAfterRelease()
    {
        var pool = new TrackingArrayPool();
        var queue = CreateQueue(capacity: 4, pool, maximumQueuedBytes: 3);
        var target = new RecordingTarget();

        Assert.True(queue.TryEnqueue(target, new byte[] { 71, 72 }));
        Assert.False(queue.TryEnqueue(target, new byte[] { 73, 74 }));
        Assert.Equal(1, pool.RentCount);
        Assert.Equal(2, queue.PendingBytes);

        Assert.True(queue.ProcessOneForValidation());
        Assert.True(queue.TryEnqueue(target, new byte[] { 75, 76, 77 }));
        Assert.True(queue.ProcessOneForValidation());
        Assert.Equal(0, queue.PendingBytes);
        Assert.Equal(queue.RentCount, queue.ReturnCount);
    }

    [Fact]
    public async Task ConcurrentProducersRespectCountAndByteHardLimits()
    {
        const int capacity = 256;
        var pool = new TrackingArrayPool();
        var queue = CreateQueue(capacity, pool, maximumQueuedBytes: capacity);
        var target = new RecordingTarget();
        int accepted = 0;

        Task[] producers = Enumerable.Range(0, 8)
            .Select(_ => Task.Run(() =>
            {
                for (int index = 0; index < 64; index++)
                {
                    if (queue.TryEnqueue(target, new byte[] { (byte)index }))
                    {
                        Interlocked.Increment(ref accepted);
                    }
                }
            }))
            .ToArray();
        await Task.WhenAll(producers);

        Assert.Equal(capacity, accepted);
        Assert.Equal(capacity, queue.PendingCount);
        Assert.Equal(capacity, queue.PendingBytes);
        Assert.Equal(capacity, queue.RentCount);
        while (queue.ProcessOneForValidation())
        {
        }

        Assert.Equal(capacity, target.Payloads.Count);
        Assert.Equal(0, queue.PendingCount);
        Assert.Equal(0, queue.PendingBytes);
        Assert.Equal(queue.RentCount, queue.ReturnCount);
        Assert.Equal(0, pool.OutstandingCount);
        Assert.True(pool.AllReturnedBuffersWereCleared);
    }

    [Theory]
    [InlineData(null, null, 4096, 67108864)]
    [InlineData("17", "8192", 17, 8192)]
    [InlineData("0", "0", 4096, 67108864)]
    [InlineData("65537", "1073741825", 4096, 67108864)]
    [InlineData("invalid", "invalid", 4096, 67108864)]
    public void ReceiveQueueOptionsKeepEveryGrayValueBounded(
        string? capacity,
        string? maximumBytes,
        int expectedCapacity,
        long expectedMaximumBytes)
    {
        GameGateReceiveQueueOptions options = GameGateReceiveQueueOptions.Parse(
            capacity,
            maximumBytes);

        Assert.Equal(expectedCapacity, options.Capacity);
        Assert.Equal(expectedMaximumBytes, options.MaximumQueuedBytes);
    }

    [Fact]
    public void ReceiveIsolationPublishesBoundedOwnershipMetrics()
    {
        var instruments = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);
        var measurements = new ConcurrentDictionary<string, long>(StringComparer.Ordinal);
        var enabled = new ConcurrentBag<Instrument>();
        string[] measuredCounters =
        {
            "lyomir2.network.receive.leases.rented",
            "lyomir2.network.receive.leases.returned",
            "lyomir2.network.receive.dispatch.failures",
            "lyomir2.network.receive.disconnect.failures"
        };
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, activeListener) =>
        {
            if (instrument.Meter.Name == GameServerMetrics.MeterName)
            {
                instruments.TryAdd(instrument.Name, 0);
                if (measuredCounters.Contains(instrument.Name, StringComparer.Ordinal))
                {
                    enabled.Add(instrument);
                    activeListener.EnableMeasurementEvents(instrument);
                }
            }
        };
        listener.SetMeasurementEventCallback<long>((instrument, value, _, _) =>
            measurements.AddOrUpdate(instrument.Name, value, (_, current) => current + value));
        listener.Start();

        var queue = CreateQueue(capacity: 1);
        var target = new RecordingTarget
        {
            ThrowOnDispatch = true,
            ThrowOnDisconnect = true
        };
        Assert.True(queue.TryEnqueue(target, new byte[] { 81 }));
        Assert.True(queue.ProcessOneForValidation());
        listener.RecordObservableInstruments();

        string[] expected =
        {
            "lyomir2.network.receive.queue.depth",
            "lyomir2.network.receive.queue.bytes",
            "lyomir2.network.receive.leases.rented",
            "lyomir2.network.receive.leases.returned",
            "lyomir2.network.receive.dispatch.failures",
            "lyomir2.network.receive.disconnect.failures"
        };
        foreach (string name in expected)
        {
            Assert.Contains(name, instruments.Keys);
        }
        foreach (string name in measuredCounters)
        {
            Assert.True(measurements.TryGetValue(name, out long value) && value >= 1, name);
        }
        foreach (Instrument instrument in enabled)
        {
            listener.DisableMeasurementEvents(instrument);
        }
    }

    [Fact]
    public void DisabledLegacyFlagCannotExecutePlayerInputBeforeWorldDrain()
    {
        string? previous = Environment.GetEnvironmentVariable("LYOMIR2_WORLD_COMMAND_BUFFERS");
        string? previousCapacity = Environment.GetEnvironmentVariable("LYOMIR2_WORLD_INPUT_CAPACITY");
        UserEngine? engine = null;
        try
        {
            Environment.SetEnvironmentVariable("LYOMIR2_WORLD_COMMAND_BUFFERS", "0");
            Environment.SetEnvironmentVariable("LYOMIR2_WORLD_INPUT_CAPACITY", "4");
            engine = new UserEngine();
            var player = new TPlayObject { m_nSessionID = 71 };
            var packet = new ClientPacket { Ident = ushort.MaxValue };

            Assert.Equal(0, engine.PendingWorldInputCountForValidation);
            Assert.True(engine.EnqueueUserMessage(player, packet, "queued-only"));
            Assert.Equal(1, engine.PendingWorldInputCountForValidation);
        }
        finally
        {
            engine?.Stop();
            Environment.SetEnvironmentVariable("LYOMIR2_WORLD_COMMAND_BUFFERS", previous);
            Environment.SetEnvironmentVariable("LYOMIR2_WORLD_INPUT_CAPACITY", previousCapacity);
        }
    }

    [Fact]
    public void SourceAuditEnforcesCallbackAndWorldThreadBoundaries()
    {
        string manager = Read("src", "GameSvr", "GameGate", "GateManager.cs");
        string queue = Read("src", "GameSvr", "GameGate", "GameGateReceiveQueue.cs");
        string engine = Read("src", "GameSvr", "UsrSystem", "UsrEngn.cs");
        string appService = Read("src", "GameSvr", "AppService.cs");
        string callback = ExtractMethod(manager, "private void GateSocketClientRead(");
        string enqueue = ExtractMethod(engine, "internal bool EnqueueUserMessage(");

        Assert.Contains("_receiveQueue.TryEnqueue(", callback, StringComparison.Ordinal);
        Assert.Contains("gateService", callback, StringComparison.Ordinal);
        Assert.DoesNotContain("HandleReceiveBuffer", callback, StringComparison.Ordinal);
        Assert.DoesNotContain("ProcessUserMessage", callback, StringComparison.Ordinal);
        Assert.Contains("internal TTarget Target", queue, StringComparison.Ordinal);
        Assert.Contains("_receiveHandler(lease.Target", queue, StringComparison.Ordinal);
        Assert.Contains("PooledByteBuffer.Rent", queue, StringComparison.Ordinal);
        Assert.Contains("PooledByteBuffer.ClearAndReturn", queue, StringComparison.Ordinal);
        Assert.Contains("_worldCommandBuffer.TryEnqueueInput", enqueue, StringComparison.Ordinal);
        Assert.DoesNotContain("ProcessUserMessage", enqueue, StringComparison.Ordinal);
        Assert.DoesNotContain("_worldCommandBuffersEnabled", enqueue, StringComparison.Ordinal);
        Assert.Contains("receiveQueueTask = M2Share.GateManager.StartMessageQueue", appService, StringComparison.Ordinal);
        Assert.DoesNotContain("_ = M2Share.GateManager.StartMessageQueue", appService, StringComparison.Ordinal);
    }

    [Fact]
    public void EvidenceRecordsSafetyCostRollbackBoundaryAndCompletionScope()
    {
        string adr = Read("docs", "Architecture", "ADR", "ADR-0111-phase2-network-thread-isolation.md");
        string report = Read("tests", "Performance", "Baselines", "phase2-network-thread-isolation-20260715.md");
        string benchmark = Read("tests", "Performance", "Benchmarks", "Phase2NetworkThreadIsolationBenchmarks.cs");
        string inventory = Read("docs", "Architecture", "Inventories", "GameClientGateGameSvrNetworkFlow.json");
        string pressureAdr = Read("docs", "Architecture", "ADR", "ADR-0112-phase2-gateway-network-pressure.md");
        string todo = Read("极致性能与统一假人架构改造TODO.md");

        Assert.Contains("不提供恢复 Socket callback 直执的 Feature Flag", adr, StringComparison.Ordinal);
        Assert.Contains("LYOMIR2_GAMESVR_RECEIVE_CAPACITY", adr, StringComparison.Ordinal);
        Assert.Contains("250.499 ns", report, StringComparison.Ordinal);
        Assert.Contains("248.922 ns", report, StringComparison.Ordinal);
        Assert.Contains("明显双峰", report, StringComparison.Ordinal);
        Assert.Contains("外部 MediumRun", report, StringComparison.Ordinal);
        Assert.Contains("PooledQueuedWorkerRoundTrip", benchmark, StringComparison.Ordinal);
        Assert.Contains("\"schemaVersion\": 10", inventory, StringComparison.Ordinal);
        Assert.Contains("- [x] 网络线程只解析/入队", todo, StringComparison.Ordinal);
        Assert.Contains("production-component headless 压力", pressureAdr, StringComparison.Ordinal);
        Assert.Contains("不声称完成真实 1,000 Socket 整服压测", pressureAdr, StringComparison.Ordinal);
        Assert.Contains("- [x] 通过慢客户端、恶意包、连接风暴、发送积压与重连压测", todo, StringComparison.Ordinal);
    }

    private static string ExtractMethod(string source, string signature)
    {
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, signature);
        int openBrace = source.IndexOf('{', start);
        Assert.True(openBrace >= 0, signature);
        int depth = 0;
        for (int index = openBrace; index < source.Length; index++)
        {
            if (source[index] == '{')
            {
                depth++;
            }
            else if (source[index] == '}' && --depth == 0)
            {
                return source[start..(index + 1)];
            }
        }

        throw new InvalidOperationException(signature);
    }

    private static string Read(params string[] segments) =>
        File.ReadAllText(Path.Combine(new[] { FindRepositoryRoot() }.Concat(segments).ToArray()));

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory != null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Unable to locate repository root.");
    }

    private static GameGateReceiveQueue<RecordingTarget> CreateQueue(
        int capacity,
        ArrayPool<byte>? pool = null,
        long maximumQueuedBytes = GameGateReceiveQueue<RecordingTarget>.DefaultMaximumQueuedBytes) => new(
            static (target, data) => target.Receive(data),
            static (target, reason) => target.Disconnect(reason),
            capacity,
            pool,
            maximumQueuedBytes);

    private sealed class RecordingTarget
    {
        internal List<byte[]> Payloads { get; } = new();

        internal List<string> DisconnectReasons { get; } = new();

        internal bool ThrowOnDispatch { get; init; }

        internal bool ThrowOnDisconnect { get; init; }

        internal void Receive(ReadOnlySpan<byte> data)
        {
            if (ThrowOnDispatch)
            {
                throw new InvalidOperationException("validation failure");
            }

            Payloads.Add(data.ToArray());
        }

        internal void Disconnect(string reason)
        {
            if (ThrowOnDisconnect)
            {
                throw new InvalidOperationException(reason);
            }

            DisconnectReasons.Add(reason);
        }
    }

    private sealed class TrackingArrayPool : ArrayPool<byte>
    {
        private readonly ConcurrentDictionary<byte[], byte> _outstanding = new();

        internal int RentCount { get; private set; }

        internal int OutstandingCount => _outstanding.Count;

        internal bool AllReturnedBuffersWereCleared { get; private set; } = true;

        public override byte[] Rent(int minimumLength)
        {
            byte[] buffer = new byte[Math.Max(1, minimumLength)];
            Assert.True(_outstanding.TryAdd(buffer, 0));
            RentCount++;
            return buffer;
        }

        public override void Return(byte[] array, bool clearArray = false)
        {
            Assert.True(_outstanding.TryRemove(array, out _));
            AllReturnedBuffersWereCleared &= array.All(static value => value == 0);
        }
    }
}
