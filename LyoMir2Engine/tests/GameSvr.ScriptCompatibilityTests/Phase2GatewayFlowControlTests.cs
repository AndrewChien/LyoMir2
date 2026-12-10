using System.Buffers;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Net;
using System.Net.Sockets;
using GameGate;
using GameSvr.Transport;
using SystemModule.Packages;
using GatewaySendQueue = GameGate.SendQueue;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase2GatewayFlowControlTests
{
    [Fact]
    public void IngressRejectsOversizedFrameBeforeQueueingAndDisconnectsOnlyTarget()
    {
        GatewayFlowControlOptions options = CreateOptions() with
        {
            IngressMaxFrameBytes = 4
        };
        var manager = new ServerManager(options);
        var rejected = new TSessionInfo { SessionId = 11 };
        var healthy = new TSessionInfo { SessionId = 12 };

        Assert.False(manager.TrySendQueue(rejected, new byte[5]));
        Assert.Equal("ingress-frame-too-large", rejected.FlowControlDisconnectReason);
        Assert.Equal(0, healthy.FlowControlDisconnected);
        Assert.Equal(0, manager.PendingIngressMessages);
        Assert.Equal(0, manager.PendingIngressBytes);

        manager.Stop();
    }

    [Fact]
    public void IngressPerConnectionQuotaIsHardAndStopReleasesEveryReservation()
    {
        GatewayFlowControlOptions options = CreateOptions() with
        {
            IngressQueueCapacity = 8,
            IngressCommandsPerConnection = 2,
            IngressMaxFrameBytes = 16
        };
        var manager = new ServerManager(options);
        var first = new TSessionInfo { SessionId = 21 };
        var second = new TSessionInfo { SessionId = 22 };

        Assert.True(manager.TrySendQueue(first, new byte[8]));
        Assert.True(manager.TrySendQueue(first, new byte[8]));
        Assert.True(manager.TrySendQueue(second, new byte[8]));
        Assert.False(manager.TrySendQueue(first, new byte[1]));
        Assert.Equal("ingress-quota-exceeded", first.FlowControlDisconnectReason);
        Assert.Equal(0, second.FlowControlDisconnected);
        Assert.Equal(3, manager.PendingIngressMessages);
        Assert.Equal(24, manager.PendingIngressBytes);

        manager.Stop();

        Assert.Equal(0, manager.PendingIngressMessages);
        Assert.Equal(0, manager.PendingIngressBytes);
        Assert.Equal(0, first.PendingIngressCommands);
        Assert.Equal(0, first.PendingIngressBytes);
        Assert.Equal(0, second.PendingIngressCommands);
        Assert.Equal(0, second.PendingIngressBytes);
    }

    [Fact]
    public void IngressBacklogAgeExpiresDeterministically()
    {
        long now = 0;
        GatewayFlowControlOptions options = CreateOptions() with
        {
            BacklogTimeout = TimeSpan.FromSeconds(1)
        };
        var manager = new ServerManager(options, timestampProvider: () => now);
        var session = new TSessionInfo { SessionId = 31 };

        Assert.True(manager.TrySendQueue(session, new byte[8]));
        now = Stopwatch.Frequency + 1;

        Assert.True(manager.ProcessOneForValidation());
        Assert.Equal("ingress-backlog-expired", session.FlowControlDisconnectReason);
        Assert.Equal(0, manager.PendingIngressMessages);
        Assert.Equal(0, session.PendingIngressCommands);
        manager.Stop();
    }

    [Fact]
    public void RollbackModeKeepsGlobalHardBoundButDisablesPerConnectionLimitAndAge()
    {
        long now = 0;
        GatewayFlowControlOptions options = CreateOptions() with
        {
            Enabled = false,
            IngressQueueCapacity = 3,
            IngressCommandsPerConnection = 1,
            IngressMaxFrameBytes = 4,
            BacklogTimeout = TimeSpan.FromMilliseconds(1)
        };
        var manager = new ServerManager(options, timestampProvider: () => now);
        var session = new TSessionInfo { SessionId = 41 };

        Assert.True(manager.TrySendQueue(session, new byte[4]));
        Assert.True(manager.TrySendQueue(session, new byte[4]));
        Assert.True(manager.TrySendQueue(session, new byte[4]));
        Assert.False(manager.TrySendQueue(session, new byte[4]));
        Assert.Equal(3, manager.PendingIngressMessages);

        manager.Stop();
        Assert.Equal(0, manager.PendingIngressMessages);
        Assert.Equal(0, manager.PendingIngressBytes);
    }

    [Fact]
    public void ServerOutputQuotaRejectsWithoutRentingAndStopReturnsAcceptedLease()
    {
        var pool = new TrackingArrayPool();
        GatewayFlowControlOptions options = CreateOptions() with
        {
            ServerMessageQueueCapacity = 4,
            OutboundMessagesPerConnection = 4,
            OutboundBytesPerConnection = 6,
            OutboundGlobalBytes = 32,
            OutboundMaxFrameBytes = 16
        };
        var manager = new SessionManager(
            pool,
            options,
            acceptMissingSessionsForValidation: false);
        TSessionInfo session = new() { SessionId = 51 };
        ClientFixture fixture = AddClient(manager, session, options);

        Assert.True(manager.TryAddPooledToQueue(51, 4, new byte[4]));
        Assert.True(manager.TryAddPooledToQueue(51, 4, new byte[4]));
        Assert.Equal("server-output-quota-exceeded", session.FlowControlDisconnectReason);
        Assert.Equal(1, manager.PooledRentCount);
        Assert.Equal(1, manager.OutstandingPooledMessages);
        Assert.Equal(4, manager.PendingServerOutputBytes);

        manager.Stop();
        fixture.Dispose();

        Assert.Equal(1, manager.PooledReturnCount);
        Assert.Equal(0, manager.OutstandingPooledMessages);
        Assert.Equal(0, manager.PendingServerOutputMessages);
        Assert.Equal(0, manager.PendingServerOutputBytes);
        Assert.Equal(0, pool.OutstandingCount);
        Assert.True(pool.AllReturnedBuffersWereCleared);
    }

    [Fact]
    public void ServerOutputBacklogAndConnectionGenerationDoNotAffectReplacementSession()
    {
        long now = 0;
        var pool = new TrackingArrayPool();
        GatewayFlowControlOptions options = CreateOptions() with
        {
            BacklogTimeout = TimeSpan.FromSeconds(10)
        };
        var manager = new SessionManager(
            pool,
            options,
            acceptMissingSessionsForValidation: false,
            timestampProvider: () => now);
        TSessionInfo oldSession = new() { SessionId = 61 };
        ClientFixture oldFixture = AddClient(manager, oldSession, options);

        Assert.True(manager.TryAddPooledToQueue(61, 4, new byte[4]));
        manager.CloseSession(61);
        TSessionInfo replacement = new() { SessionId = 61 };
        ClientFixture replacementFixture = AddClient(manager, replacement, options);

        Assert.True(manager.ProcessOneForValidation());
        Assert.Equal(0, replacement.FlowControlDisconnected);
        Assert.Equal(0, oldSession.PendingServerOutputMessages);
        Assert.Equal(0, manager.PendingServerOutputMessages);
        Assert.Equal(0, pool.OutstandingCount);

        manager.Stop();
        oldFixture.Dispose();
        replacementFixture.Dispose();
    }

    [Fact]
    public void ServerOutputBacklogExpiryDisconnectsTargetAndReturnsPoolLease()
    {
        long now = 0;
        var pool = new TrackingArrayPool();
        GatewayFlowControlOptions options = CreateOptions() with
        {
            BacklogTimeout = TimeSpan.FromSeconds(1)
        };
        var manager = new SessionManager(
            pool,
            options,
            acceptMissingSessionsForValidation: false,
            timestampProvider: () => now);
        TSessionInfo session = new() { SessionId = 71 };
        ClientFixture fixture = AddClient(manager, session, options);

        Assert.True(manager.TryAddPooledToQueue(71, 8, new byte[8]));
        now = Stopwatch.Frequency + 1;

        Assert.True(manager.ProcessOneForValidation());
        Assert.Equal(
            "server-output-backlog-expired",
            session.FlowControlDisconnectReason);
        Assert.Equal(0, manager.PendingServerOutputBytes);
        Assert.Equal(0, pool.OutstandingCount);

        manager.Stop();
        fixture.Dispose();
    }

    [Fact]
    public async Task ClientSendLoopsPartialWritesAndPreservesPerConnectionFifo()
    {
        var received = new ConcurrentQueue<byte>();
        var complete = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        GatewayFlowControlOptions options = CreateOptions();
        var queue = new GatewaySendQueue(
            (session, buffer, token) =>
            {
                int length = Math.Min(2, buffer.Length);
                foreach (byte value in buffer.Span[..length])
                {
                    received.Enqueue(value);
                }
                if (received.Count == 7)
                {
                    complete.TrySetResult();
                }
                return ValueTask.FromResult(length);
            },
            options);
        var session = new TSessionInfo { SessionId = 81 };
        Task processing = queue.ProcessSendQueue();

        Assert.True(queue.AddToQueue(session, new byte[] { 1, 2, 3 }));
        Assert.True(queue.AddToQueue(session, new byte[] { 4, 5, 6, 7 }));
        await complete.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await WaitUntil(() => queue.GetQueueCount == 0);
        queue.Stop();
        await processing.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 6, 7 }, received.ToArray());
        Assert.Equal(0, queue.QueuedBytes);
        Assert.Equal(0, session.PendingClientSendMessages);
    }

    [Fact]
    public async Task SlowClientDoesNotBlockAnotherConnectionsSingleSender()
    {
        var releaseSlow = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var fastSent = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var slow = new TSessionInfo { SessionId = 91 };
        var fast = new TSessionInfo { SessionId = 92 };
        var queue = new GatewaySendQueue(
            async (session, buffer, token) =>
            {
                if (ReferenceEquals(session, slow))
                {
                    await releaseSlow.Task.WaitAsync(token);
                }
                else
                {
                    fastSent.TrySetResult();
                }
                return buffer.Length;
            },
            CreateOptions());
        Task processing = queue.ProcessSendQueue();

        Assert.True(queue.AddToQueue(slow, new byte[] { 1 }));
        Assert.True(queue.AddToQueue(fast, new byte[] { 2 }));
        await fastSent.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(1, queue.PendingForConnection(slow));

        releaseSlow.TrySetResult();
        await WaitUntil(() => queue.GetQueueCount == 0);
        queue.Stop();
        await processing.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task ClientSendQuotaRejectionDisconnectsAndDrainsWithoutSilentDrop()
    {
        var enteredSend = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        GatewayFlowControlOptions options = CreateOptions() with
        {
            ClientSendQueueCapacity = 4,
            OutboundMessagesPerConnection = 2,
            OutboundBytesPerConnection = 8,
            OutboundGlobalBytes = 32
        };
        var queue = new GatewaySendQueue(
            async (session, buffer, token) =>
            {
                enteredSend.TrySetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, token);
                return buffer.Length;
            },
            options);
        var session = new TSessionInfo { SessionId = 101 };
        Task processing = queue.ProcessSendQueue();

        Assert.True(queue.AddToQueue(session, new byte[4]));
        await enteredSend.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(queue.AddToQueue(session, new byte[4]));
        Assert.False(queue.AddToQueue(session, new byte[1]));
        Assert.Equal("client-send-quota-exceeded", session.FlowControlDisconnectReason);

        await WaitUntil(() => queue.GetQueueCount == 0);
        Assert.Equal(0, queue.QueuedBytes);
        Assert.Equal(0, session.PendingClientSendMessages);
        queue.Stop();
        await processing.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task ClientSendBacklogAgeIsCheckedAcrossPartialWrites()
    {
        long now = 0;
        int calls = 0;
        GatewayFlowControlOptions options = CreateOptions() with
        {
            BacklogTimeout = TimeSpan.FromSeconds(1)
        };
        var queue = new GatewaySendQueue(
            (session, buffer, token) =>
            {
                calls++;
                now = Stopwatch.Frequency + 1;
                return ValueTask.FromResult(1);
            },
            options,
            () => now);
        var session = new TSessionInfo { SessionId = 111 };
        Task processing = queue.ProcessSendQueue();

        Assert.True(queue.AddToQueue(session, new byte[4]));
        await WaitUntil(() => session.FlowControlDisconnected != 0);

        Assert.Equal(1, calls);
        Assert.Equal(
            "client-send-backlog-expired",
            session.FlowControlDisconnectReason);
        Assert.Equal(0, queue.GetQueueCount);
        Assert.Equal(0, queue.QueuedBytes);
        queue.Stop();
        await processing.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task ConcurrentClientSendProducersCannotExceedExactPerConnectionCap()
    {
        var enteredSend = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        GatewayFlowControlOptions options = CreateOptions() with
        {
            ClientSendQueueCapacity = 256,
            OutboundMessagesPerConnection = 128,
            OutboundBytesPerConnection = 128,
            OutboundGlobalBytes = 256
        };
        var queue = new GatewaySendQueue(
            async (session, buffer, token) =>
            {
                enteredSend.TrySetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, token);
                return buffer.Length;
            },
            options);
        var session = new TSessionInfo { SessionId = 121 };
        int accepted = 1;
        Task processing = queue.ProcessSendQueue();

        Assert.True(queue.AddToQueue(session, new byte[1]));
        await enteredSend.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Parallel.For(
            0,
            127,
            _ =>
            {
                if (queue.AddToQueue(session, new byte[1]))
                {
                    Interlocked.Increment(ref accepted);
                }
            });

        Assert.Equal(128, accepted);
        Assert.Equal(128, queue.PendingForConnection(session));
        Parallel.For(
            0,
            128,
            _ => Assert.False(queue.AddToQueue(session, new byte[1])));
        Assert.Equal("client-send-quota-exceeded", session.FlowControlDisconnectReason);
        await WaitUntil(() => queue.GetQueueCount == 0);
        Assert.Equal(0, queue.QueuedBytes);
        queue.Stop();
        await processing.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void FixedSeedIngressQuotaModelBalancesEveryRound()
    {
        var random = new Random(0x5EED_2015);
        for (int round = 0; round < 64; round++)
        {
            int perConnection = random.Next(1, 17);
            int frameLength = random.Next(1, 33);
            GatewayFlowControlOptions options = CreateOptions() with
            {
                IngressQueueCapacity = perConnection + 2,
                IngressCommandsPerConnection = perConnection,
                IngressMaxFrameBytes = frameLength
            };
            var manager = new ServerManager(options);
            var session = new TSessionInfo { SessionId = 200 + round };

            for (int index = 0; index < perConnection; index++)
            {
                Assert.True(manager.TrySendQueue(session, new byte[frameLength]));
            }
            Assert.False(manager.TrySendQueue(session, new byte[frameLength]));
            Assert.Equal(perConnection, manager.PendingIngressMessages);

            int drained = 0;
            while (manager.TryReadForValidation(out _))
            {
                drained++;
            }
            Assert.Equal(perConnection, drained);
            Assert.Equal(0, manager.PendingIngressMessages);
            Assert.Equal(0, manager.PendingIngressBytes);
            Assert.Equal(0, session.PendingIngressCommands);
            Assert.Equal(0, session.PendingIngressBytes);
            manager.Stop();
        }
    }

    [Fact]
    public void OutboundMaximumFrameRejectsBeforePoolRentOrSocketSend()
    {
        var pool = new TrackingArrayPool();
        GatewayFlowControlOptions options = CreateOptions() with
        {
            OutboundMaxFrameBytes = 4
        };
        var manager = new SessionManager(
            pool,
            options,
            acceptMissingSessionsForValidation: false);
        TSessionInfo serverOutputSession = new() { SessionId = 301 };
        ClientFixture fixture = AddClient(manager, serverOutputSession, options);

        Assert.True(manager.TryAddPooledToQueue(301, 5, new byte[5]));
        Assert.Equal(
            "server-output-frame-too-large",
            serverOutputSession.FlowControlDisconnectReason);
        Assert.Equal(0, manager.PooledRentCount);
        Assert.Equal(0, manager.PendingServerOutputMessages);

        int sendCalls = 0;
        var clientOutputSession = new TSessionInfo { SessionId = 302 };
        var queue = new GatewaySendQueue(
            (session, buffer, token) =>
            {
                Interlocked.Increment(ref sendCalls);
                return ValueTask.FromResult(buffer.Length);
            },
            options);
        Assert.False(queue.AddToQueue(clientOutputSession, new byte[5]));
        Assert.Equal(
            "client-send-frame-too-large",
            clientOutputSession.FlowControlDisconnectReason);
        Assert.Equal(0, sendCalls);
        Assert.Equal(0, queue.GetQueueCount);

        queue.Stop();
        manager.Stop();
        fixture.Dispose();
    }

    [Fact]
    public async Task RealLoopbackSendsExactLargeFrameAndNormalCloseRemovesState()
    {
        const int payloadLength = 256 * 1024;
        GatewayFlowControlOptions options = CreateOptions() with
        {
            ClientSendQueueCapacity = 8,
            OutboundMessagesPerConnection = 4,
            OutboundBytesPerConnection = payloadLength * 2L,
            OutboundGlobalBytes = payloadLength * 2L,
            OutboundMaxFrameBytes = payloadLength,
            BacklogTimeout = TimeSpan.FromSeconds(10)
        };
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var receiver = new Socket(
            AddressFamily.InterNetwork,
            SocketType.Stream,
            ProtocolType.Tcp);
        Task connect = receiver.ConnectAsync(IPAddress.Loopback, port);
        using Socket sender = await listener.AcceptSocketAsync();
        await connect;
        sender.SendBufferSize = 1_024;
        var session = new TSessionInfo
        {
            SessionId = 311,
            Socket = sender
        };
        var queue = new GatewaySendQueue(
            static (target, buffer, token) => target.Socket.SendAsync(
                buffer,
                SocketFlags.None,
                token),
            options);
        Task processing = queue.ProcessSendQueue();
        byte[] payload = Enumerable.Range(0, payloadLength)
            .Select(static value => (byte)(value * 31))
            .ToArray();
        byte[] received = new byte[payload.Length];

        Assert.True(queue.AddToQueue(session, payload));
        int offset = 0;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (offset < received.Length)
        {
            int count = await receiver.ReceiveAsync(
                received.AsMemory(offset),
                SocketFlags.None,
                timeout.Token);
            Assert.True(count > 0);
            offset += count;
        }
        await WaitUntil(() => queue.GetQueueCount == 0);

        Assert.Equal(payload, received);
        Assert.Equal(1, queue.ConnectionStateCount);
        queue.CloseSession(session);
        Assert.Equal(0, queue.ConnectionStateCount);
        queue.Stop();
        await processing.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void FlowControlPublishesLowCardinalityRejectionAndDisconnectMetrics()
    {
        var measurements = new ConcurrentDictionary<string, long>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, meterListener) =>
        {
            if (instrument.Meter.Name == GatewayMetrics.MeterName)
            {
                meterListener.EnableMeasurementEvents(instrument);
            }
        };
        listener.SetMeasurementEventCallback<long>(
            (instrument, measurement, tags, state) =>
                measurements.AddOrUpdate(
                    instrument.Name,
                    measurement,
                    (_, current) => current + measurement));
        listener.Start();

        GatewayFlowControlOptions options = CreateOptions() with
        {
            IngressMaxFrameBytes = 4
        };
        var manager = new ServerManager(options);
        var session = new TSessionInfo { SessionId = 131 };
        Assert.False(manager.TrySendQueue(session, new byte[5]));
        manager.Stop();

        Assert.Equal(1, measurements["lyomir2.gateway.flow.rejections"]);
        Assert.Equal(5, measurements["lyomir2.gateway.flow.rejected.bytes"]);
        Assert.Equal(1, measurements["lyomir2.gateway.flow.disconnects"]);
    }

    [Fact]
    public void EvidencePinsSchemaSafetyCostAndHonestTodoBoundary()
    {
        string inventory = Read("docs", "Architecture", "Inventories", "GameClientGateGameSvrNetworkFlow.json");
        string adr = Read("docs", "Architecture", "ADR", "ADR-0110-phase2-gateway-flow-control.md");
        string report = Read("tests", "Performance", "Baselines", "phase2-gateway-flow-control-20260715.md");
        string pressureReport = Read("tests", "Performance", "Baselines", "phase2-gateway-network-pressure-20260715.md");
        string todo = Read("极致性能与统一假人架构改造TODO.md");

        Assert.Contains("\"schemaVersion\": 10", inventory, StringComparison.Ordinal);
        Assert.Contains("\"gatewayFlowControl\"", inventory, StringComparison.Ordinal);
        Assert.Contains("全局字节硬上限始终保留", adr, StringComparison.Ordinal);
        Assert.Contains("每连接独立 FIFO", report, StringComparison.Ordinal);
        Assert.Contains("80.926 ns", report, StringComparison.Ordinal);
        Assert.Contains("197.473 ns", report, StringComparison.Ordinal);
        Assert.Contains("116.547 ns", report, StringComparison.Ordinal);
        Assert.Contains("安全成本，不是性能提升", report, StringComparison.Ordinal);
        Assert.Contains("- [x] 限制每连接入站命令、出站字节、最大帧和积压时间", todo, StringComparison.Ordinal);
        Assert.Contains("- [x] 网络线程只解析/入队", todo, StringComparison.Ordinal);
        Assert.Contains("387,609", pressureReport, StringComparison.Ordinal);
        Assert.Contains("LeakedConnectionStates=0", pressureReport, StringComparison.Ordinal);
        Assert.Contains("- [x] 通过慢客户端、恶意包、连接风暴", todo, StringComparison.Ordinal);
    }

    private static GatewayFlowControlOptions CreateOptions() => new()
    {
        Enabled = true,
        IngressQueueCapacity = 32,
        IngressCommandsPerConnection = 8,
        IngressMaxFrameBytes = 64,
        ServerMessageQueueCapacity = 32,
        ClientSendQueueCapacity = 32,
        OutboundMessagesPerConnection = 8,
        OutboundBytesPerConnection = 1_024,
        OutboundGlobalBytes = 4_096,
        OutboundMaxFrameBytes = 1_024,
        BacklogTimeout = TimeSpan.FromSeconds(5)
    };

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

        throw new DirectoryNotFoundException("Unable to locate the repository root.");
    }

    private static ClientFixture AddClient(
        SessionManager manager,
        TSessionInfo session,
        GatewayFlowControlOptions options)
    {
        var sendQueue = new GatewaySendQueue(
            static (target, buffer, token) => ValueTask.FromResult(buffer.Length),
            options);
        var clientThread = new ClientThread(
            0,
            new GameGateInfo
            {
                sServerAdress = "127.0.0.1",
                nServerPort = 0,
                nGatePort = 0
            },
            InternalGatewayFramingMode.LengthPrefixed,
            sessionManager: manager);
        var client = new ClientSession(session, clientThread, sendQueue);
        manager.AddSession(session.SessionId, client);
        return new ClientFixture(clientThread, sendQueue);
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!condition())
        {
            await Task.Delay(10, timeout.Token);
        }
    }

    private sealed class TrackingArrayPool : ArrayPool<byte>
    {
        private readonly ConcurrentDictionary<byte[], byte> _outstanding =
            new(ReferenceEqualityComparer.Instance);
        private int _allReturnedBuffersWereCleared = 1;

        internal int OutstandingCount => _outstanding.Count;

        internal bool AllReturnedBuffersWereCleared =>
            Volatile.Read(ref _allReturnedBuffersWereCleared) != 0;

        public override byte[] Rent(int minimumLength)
        {
            byte[] buffer = new byte[Math.Max(1, minimumLength)];
            if (!_outstanding.TryAdd(buffer, 0))
            {
                throw new InvalidOperationException("重复租用测试缓冲区。");
            }
            return buffer;
        }

        public override void Return(byte[] array, bool clearArray = false)
        {
            if (!_outstanding.TryRemove(array, out _))
            {
                throw new InvalidOperationException("重复归还测试缓冲区。");
            }
            if (array.Any(static value => value != 0))
            {
                Volatile.Write(ref _allReturnedBuffersWereCleared, 0);
            }
        }
    }

    private readonly struct ClientFixture : IDisposable
    {
        internal ClientFixture(ClientThread clientThread, GatewaySendQueue sendQueue)
        {
            ClientThread = clientThread;
            SendQueue = sendQueue;
        }

        private ClientThread ClientThread { get; }

        private GatewaySendQueue SendQueue { get; }

        public void Dispose()
        {
            SendQueue.Stop();
            ClientThread.Stop();
        }
    }
}
