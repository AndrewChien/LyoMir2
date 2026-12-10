using System.Buffers;
using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using GameGate;
using SystemModule;
using GameSvr.Transport;
using SystemModule.Packages;
using SystemModule.Sockets;
using GatewayClientThread = GameGate.ClientThread;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase2PooledReceiveStateMachineTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    [Fact]
    public void StateMachineHandlesEverySplitAndBalancesClearedPoolLeases()
    {
        byte[] frame = InternalGatewayFrameCodec.CreateOwnedFrame(
            CreateLogicalFrame(Grobal2.GM_CHECKSERVER));

        for (int split = 1; split < frame.Length; split++)
        {
            var pool = new TrackingArrayPool();
            using var state = new InternalGatewayReceiveStateMachine(pool);
            var collector = new PayloadCollector();

            Assert.Equal(
                InternalGatewayReceiveStatus.NeedMoreData,
                state.Append(frame.AsSpan(0, split), collector.Accept));
            Assert.Equal(split, state.BufferedBytes);
            Assert.Equal(
                InternalGatewayReceiveStatus.Ready,
                state.Append(frame.AsSpan(split), collector.Accept));

            Assert.Single(collector.Payloads);
            Assert.Equal(frame.AsSpan(4).ToArray(), collector.Payloads[0]);
            Assert.Equal(1, state.CompletedFrameCount);
            Assert.Equal(1, state.FragmentedFrameCount);
            Assert.Equal(0, state.BufferedBytes);
            Assert.Equal(0, state.CurrentRentedCapacity);
            Assert.Equal(state.RentCount, state.ReturnCount);
            Assert.Equal(0, pool.OutstandingCount);
            Assert.True(pool.AllReturnedBuffersWereCleared);
        }
    }

    [Fact]
    public void StateMachineConsumesStickyFramesAcrossDeterministicRandomChunks()
    {
        byte[][] frames =
        {
            InternalGatewayFrameCodec.CreateOwnedFrame(CreateLogicalFrame(Grobal2.GM_CHECKSERVER)),
            InternalGatewayFrameCodec.CreateOwnedFrame(CreateLogicalFrame(Grobal2.GM_RECEIVE_OK)),
            InternalGatewayFrameCodec.CreateOwnedFrame(CreateLogicalFrame(Grobal2.GM_TEST))
        };
        byte[] stream = Combine(frames);
        var pool = new TrackingArrayPool();
        using var state = new InternalGatewayReceiveStateMachine(pool);
        var collector = new PayloadCollector();
        var random = new Random(0x5A17);
        int offset = 0;

        while (offset < stream.Length)
        {
            int length = Math.Min(random.Next(1, 18), stream.Length - offset);
            InternalGatewayReceiveStatus status = state.Append(
                stream.AsSpan(offset, length),
                collector.Accept);
            Assert.True(status is InternalGatewayReceiveStatus.Ready
                or InternalGatewayReceiveStatus.NeedMoreData);
            offset += length;
        }

        Assert.Equal(3, collector.Payloads.Count);
        Assert.Equal(frames.Select(static frame => frame.AsSpan(4).ToArray()), collector.Payloads);
        Assert.Equal(3, state.CompletedFrameCount);
        Assert.True(state.FragmentedFrameCount > 0);
        Assert.Equal(0, state.BufferedBytes);
        Assert.Equal(pool.RentCount, pool.ReturnCount);
        Assert.Equal(0, pool.OutstandingCount);
    }

    [Fact]
    public void MaliciousLengthsFaultBeforePayloadRentAndRequireExplicitReset()
    {
        foreach (int invalidLength in new[]
        {
            int.MinValue,
            -1,
            0,
            PacketHeader.PacketSize - 1,
            InternalGatewayFrameCodec.MaximumPayloadLength + 1,
            int.MaxValue
        })
        {
            var pool = new TrackingArrayPool();
            using var state = new InternalGatewayReceiveStateMachine(pool);
            var collector = new PayloadCollector();
            var prefix = new byte[InternalGatewayFrameCodec.LengthPrefixSize];
            BinaryPrimitives.WriteInt32LittleEndian(prefix, invalidLength);

            Assert.Equal(
                InternalGatewayReceiveStatus.InvalidLength,
                state.Append(prefix, collector.Accept));
            Assert.True(state.IsFaulted);
            Assert.Equal(1, state.ProtocolErrorCount);
            Assert.Equal(0, state.PeakRequestedCapacity);
            Assert.Empty(collector.Payloads);
            Assert.Equal(
                InternalGatewayReceiveStatus.Faulted,
                state.Append(prefix, collector.Accept));

            state.Reset();
            byte[] valid = InternalGatewayFrameCodec.CreateOwnedFrame(
                CreateLogicalFrame(Grobal2.GM_CHECKSERVER));
            Assert.Equal(
                InternalGatewayReceiveStatus.Ready,
                state.Append(valid, collector.Accept));
            Assert.False(state.IsFaulted);
            Assert.Single(collector.Payloads);
        }
    }

    [Fact]
    public void InvalidPayloadFaultsAndDropsFollowingStickyFrame()
    {
        byte[] invalid = InternalGatewayFrameCodec.CreateOwnedFrame(
            new byte[PacketHeader.PacketSize]);
        byte[] valid = InternalGatewayFrameCodec.CreateOwnedFrame(
            CreateLogicalFrame(Grobal2.GM_CHECKSERVER));
        byte[] sticky = Combine(invalid, valid);
        using var state = new InternalGatewayReceiveStateMachine();
        int calls = 0;

        InternalGatewayReceiveStatus status = state.Append(sticky, payload =>
        {
            calls++;
            return payload[0] != 0;
        });

        Assert.Equal(InternalGatewayReceiveStatus.InvalidPayload, status);
        Assert.Equal(1, calls);
        Assert.Equal(0, state.CompletedFrameCount);
        Assert.Equal(1, state.ProtocolErrorCount);
        Assert.True(state.IsFaulted);
    }

    [Fact]
    public void MaximumValidFrameStaysInsideLogicalHardLimitAndReturnsLease()
    {
        var pool = new TrackingArrayPool();
        using var state = new InternalGatewayReceiveStateMachine(pool);
        byte[] frame = new byte[InternalGatewayReceiveStateMachine.MaximumBufferedBytes];
        BinaryPrimitives.WriteInt32LittleEndian(
            frame,
            InternalGatewayFrameCodec.MaximumPayloadLength);
        int acceptedLength = 0;

        Assert.Equal(
            InternalGatewayReceiveStatus.NeedMoreData,
            state.Append(frame.AsSpan(0, 4), payload =>
            {
                acceptedLength = payload.Length;
                return true;
            }));
        for (int offset = 4; offset < frame.Length; offset += 64 * 1024)
        {
            int length = Math.Min(64 * 1024, frame.Length - offset);
            state.Append(frame.AsSpan(offset, length), payload =>
            {
                acceptedLength = payload.Length;
                return true;
            });
        }

        Assert.Equal(InternalGatewayFrameCodec.MaximumPayloadLength, acceptedLength);
        Assert.Equal(
            InternalGatewayReceiveStateMachine.MaximumBufferedBytes,
            state.PeakRequestedCapacity);
        Assert.Equal(1, state.CompletedFrameCount);
        Assert.Equal(state.RentCount, state.ReturnCount);
        Assert.Equal(0, pool.OutstandingCount);
    }

    [Fact]
    public void GameSvrClosesConnectionOnInvalidLengthAndInvalidLogicalPayload()
    {
        AssertGameSvrRejects(CreatePrefix(0));
        AssertGameSvrRejects(InternalGatewayFrameCodec.CreateOwnedFrame(
            new byte[PacketHeader.PacketSize]));
    }

    [Fact]
    public void BothProductionParsersExposeFrameFragmentAndProtocolCounters()
    {
        byte[] valid = InternalGatewayFrameCodec.CreateOwnedFrame(
            CreateLogicalFrame(Grobal2.GM_CHECKSERVER));
        var gateway = CreateGatewayClient(new TrackingArrayPool());
        gateway.ProcessReceiveForValidation(valid.AsSpan(0, 3).ToArray(), 3);
        gateway.ProcessReceiveForValidation(valid.AsSpan(3).ToArray(), valid.Length - 3);

        Assert.Equal(1, gateway.CompletedReceiveFramesForValidation);
        Assert.Equal(1, gateway.FragmentedReceiveFramesForValidation);
        Assert.Equal(0, gateway.ReceiveProtocolErrorsForValidation);

        byte[] invalid = CreatePrefix(int.MaxValue);
        gateway.ProcessReceiveForValidation(invalid, invalid.Length);
        Assert.Equal(1, gateway.ReceiveProtocolErrorsForValidation);
        gateway.Stop();
    }

    [Fact]
    public async Task ModernBorrowedReceiveCompletesLoopbackWithoutOwnedSubscriber()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var client = new IClientScoket(ClientSocketTransportMode.SocketAsyncEventArgs);
        var connected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var received = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        byte[] expected = Enumerable.Range(0, 700).Select(static value => (byte)value).ToArray();
        byte[] actual = new byte[expected.Length];
        int offset = 0;
        client.OnConnected += (_, _) => connected.TrySetResult();
        client.ReceivedData += (_, _, data) =>
        {
            data.CopyTo(actual.AsSpan(offset));
            offset += data.Length;
            if (offset == actual.Length)
            {
                received.TrySetResult(actual);
            }
        };

        client.Connect(
            "127.0.0.1",
            ((IPEndPoint)listener.LocalEndpoint).Port);
        using Socket server = await listener.AcceptSocketAsync().WaitAsync(Timeout);
        await connected.Task.WaitAsync(Timeout);
        await SendAllAsync(server, expected);

        Assert.Equal(expected, await received.Task.WaitAsync(Timeout));
        client.Disconnect();
    }

    [Fact]
    public void SourceUsesPooledModernReceiveAndBorrowedDefaultGatewayContract()
    {
        string state = Read("src", "GameSvr.Transport", "InternalGatewayReceiveStateMachine.cs");
        string modern = Read(
            "src", "SystemModule",
            "Sockets",
            "AsyncSocketClient",
            "IClientScoket.SocketAsyncEventArgs.cs");
        string client = Read("src", "SystemModule", "Sockets", "AsyncSocketClient", "IClientScoket.cs");
        string gateway = Read("src", "GameGate", "Services", "ClientThread.cs");
        string gameServer = Read("src", "GameSvr", "GameGate", "GateService.cs");

        Assert.Contains("ArrayPool<byte>.Shared", modern, StringComparison.Ordinal);
        Assert.Contains("PooledByteBuffer.ClearAndReturn", modern, StringComparison.Ordinal);
        Assert.DoesNotContain("new byte[e.BytesTransferred]", modern, StringComparison.Ordinal);
        Assert.Contains("ownedHandler == null", client, StringComparison.Ordinal);
        Assert.Contains("ClientSocket.ReceivedData += ClientSocketRead", gateway, StringComparison.Ordinal);
        Assert.Contains("_receiveStateMachine.Append", gateway, StringComparison.Ordinal);
        Assert.Contains("_receiveStateMachine.Append", gameServer, StringComparison.Ordinal);
        Assert.Contains("MaximumBufferedBytes", state, StringComparison.Ordinal);
        Assert.Contains("EnterFault", state, StringComparison.Ordinal);
        Assert.DoesNotContain("GC.AllocateUninitializedArray<byte>(remainingLength)", state, StringComparison.Ordinal);
    }

    [Fact]
    public void EvidencePinsSchemaBenchmarkRollbackAndHonestTodoBoundary()
    {
        string adr = Read("docs", "Architecture", "ADR", "ADR-0106-phase2-pooled-receive-state-machine.md");
        string report = Read(
            "tests", "Performance",
            "Baselines",
            "phase2-pooled-receive-state-machine-20260714.md");
        string inventory = Read(
            "docs", "Architecture",
            "Inventories",
            "GameClientGateGameSvrNetworkFlow.json");
        string todo = Read("极致性能与统一假人架构改造TODO.md");

        Assert.Contains("LYOMIR2_INTERNAL_GATEWAY_FRAMING", adr, StringComparison.Ordinal);
        Assert.Contains("LYOMIR2_CLIENT_SOCKET_TRANSPORT", adr, StringComparison.Ordinal);
        Assert.Contains("4,194,308", adr, StringComparison.Ordinal);
        Assert.Contains("24.816 us", report, StringComparison.Ordinal);
        Assert.Contains("678.854 ns", report, StringComparison.Ordinal);
        Assert.Contains("171,816 B", report, StringComparison.Ordinal);
        Assert.Contains("0 B", report, StringComparison.Ordinal);
        Assert.Contains("\"schemaVersion\": 10", inventory, StringComparison.Ordinal);
        Assert.DoesNotContain("\"id\": \"GAP-08\"", inventory, StringComparison.Ordinal);
        Assert.Contains(
            "- [x] 接收采用池化缓冲和状态机，正确处理半包、粘包、恶意长度与协议错误。",
            todo,
            StringComparison.Ordinal);
        Assert.Contains(
            "- [x] 解析器直接消费 Span/Sequence，不按包创建临时数组。",
            todo,
            StringComparison.Ordinal);
        Assert.Contains(
            "- [x] 广播使用共享只读负载，避免对每个观察者复制相同字节。",
            todo,
            StringComparison.Ordinal);
        Assert.Contains(
            "- [x] 可覆盖的移动/外观消息拥塞时合并",
            todo,
            StringComparison.Ordinal);
    }

    private static void AssertGameSvrRejects(byte[] transport)
    {
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        var gateInfo = new TGateInfo
        {
            Socket = socket,
            UserList = new List<TGateUserInfo>()
        };
        var service = new GateService(
            0,
            gateInfo,
            InternalGatewayFramingMode.LengthPrefixed,
            new TrackingArrayPool());

        service.HandleReceiveBuffer(transport);

        Assert.True(socket.SafeHandle.IsClosed);
        Assert.Equal(1, service.ReceiveProtocolErrors);
        Assert.Equal(0, service.BufferedReceiveBytes);
        service.Stop();
    }

    private static GatewayClientThread CreateGatewayClient(ArrayPool<byte> pool) =>
        new(0, new GameGateInfo
        {
            sServerAdress = "127.0.0.1",
            nServerPort = 7000
        }, InternalGatewayFramingMode.LengthPrefixed, pool);

    private static byte[] CreateLogicalFrame(ushort ident)
    {
        var header = new PacketHeader
        {
            PacketCode = Grobal2.RUNGATECODE,
            Ident = ident,
            PackLength = 0
        };
        var frame = new byte[PacketHeader.PacketSize];
        header.Write(frame);
        return frame;
    }

    private static byte[] CreatePrefix(int payloadLength)
    {
        var prefix = new byte[InternalGatewayFrameCodec.LengthPrefixSize];
        BinaryPrimitives.WriteInt32LittleEndian(prefix, payloadLength);
        return prefix;
    }

    private static byte[] Combine(params byte[][] arrays)
    {
        var result = new byte[arrays.Sum(static value => value.Length)];
        int offset = 0;
        foreach (byte[] array in arrays)
        {
            array.CopyTo(result, offset);
            offset += array.Length;
        }
        return result;
    }

    private static async Task SendAllAsync(Socket socket, byte[] buffer)
    {
        int offset = 0;
        while (offset < buffer.Length)
        {
            int sent = await socket.SendAsync(buffer.AsMemory(offset), SocketFlags.None)
                .AsTask()
                .WaitAsync(Timeout);
            Assert.True(sent > 0);
            offset += sent;
        }
    }

    private static string Read(params string[] segments) =>
        File.ReadAllText(Path.Combine(new[] { FindRepositoryRoot() }.Concat(segments).ToArray()));

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Unable to locate the repository root.");
    }

    private sealed class PayloadCollector
    {
        public List<byte[]> Payloads { get; } = new();

        public bool Accept(ReadOnlySpan<byte> payload)
        {
            Payloads.Add(payload.ToArray());
            return true;
        }
    }

    private sealed class TrackingArrayPool : ArrayPool<byte>
    {
        private readonly HashSet<byte[]> _outstanding = new();

        public int RentCount { get; private set; }

        public int ReturnCount { get; private set; }

        public int OutstandingCount => _outstanding.Count;

        public bool AllReturnedBuffersWereCleared { get; private set; } = true;

        public override byte[] Rent(int minimumLength)
        {
            var buffer = new byte[Math.Max(1, minimumLength)];
            Assert.True(_outstanding.Add(buffer));
            RentCount++;
            return buffer;
        }

        public override void Return(byte[] array, bool clearArray = false)
        {
            Assert.True(_outstanding.Remove(array));
            AllReturnedBuffersWereCleared &= array.All(static value => value == 0);
            ReturnCount++;
        }
    }
}
