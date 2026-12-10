using System.Buffers;
using System.Buffers.Binary;
using System.Net.Sockets;
using GameGate;
using SystemModule;
using GameSvr.Transport;
using SystemModule.Packages;
using GatewayClientThread = GameGate.ClientThread;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase2DirectSpanPacketParserTests
{
    [Fact]
    public void ParserConsumesPositiveNegativeAndEmptyBodiesWithoutMaterializingArrays()
    {
        byte[] positiveBody = { 1, 2, 3, 4 };
        byte[] negativeBody = { 5, 6, 7 };
        byte[] payload = Combine(
            CreateLogicalFrame(Grobal2.GM_DATA, positiveBody.Length, positiveBody),
            CreateLogicalFrame(Grobal2.GM_DATA, -negativeBody.Length, negativeBody),
            CreateLogicalFrame(Grobal2.GM_TEST, 0, ReadOnlySpan<byte>.Empty));
        var collector = new PacketCollector();

        InternalGatewayPacketParseStatus status =
            InternalGatewayLogicalPacketParser.Consume(payload, collector.Accept);

        Assert.Equal(InternalGatewayPacketParseStatus.Complete, status);
        Assert.Equal(3, collector.Count);
        Assert.Equal(positiveBody.Length, collector.SignedLengths[0]);
        Assert.Equal(-negativeBody.Length, collector.SignedLengths[1]);
        Assert.Equal(0, collector.SignedLengths[2]);
        Assert.Equal(28, collector.Checksum);
    }

    [Fact]
    public void InvalidTrailingPacketPreventsAnyEarlierPacketFromExecuting()
    {
        byte[] valid = CreateLogicalFrame(
            Grobal2.GM_CHECKSERVER,
            0,
            ReadOnlySpan<byte>.Empty);
        byte[] invalid = CreateLogicalFrame(
            Grobal2.GM_TEST,
            0,
            ReadOnlySpan<byte>.Empty,
            packetCode: 0xDEADBEEF);
        var collector = new PacketCollector();

        InternalGatewayPacketParseStatus status =
            InternalGatewayLogicalPacketParser.Consume(
                Combine(valid, invalid),
                collector.Accept);

        Assert.Equal(InternalGatewayPacketParseStatus.InvalidHeader, status);
        Assert.Equal(0, collector.Count);
    }

    [Fact]
    public void ParserRejectsExtremeTruncatedOversizedAndTrailingLengths()
    {
        byte[] minimumHeader = CreateLogicalFrame(
            Grobal2.GM_TEST,
            0,
            ReadOnlySpan<byte>.Empty);

        BinaryPrimitives.WriteInt32LittleEndian(minimumHeader.AsSpan(16), int.MinValue);
        Assert.Equal(
            InternalGatewayPacketParseStatus.InvalidLength,
            InternalGatewayLogicalPacketParser.Consume(
                minimumHeader,
                static (_, _) => true));

        BinaryPrimitives.WriteInt32LittleEndian(minimumHeader.AsSpan(16), 1);
        Assert.Equal(
            InternalGatewayPacketParseStatus.InvalidLength,
            InternalGatewayLogicalPacketParser.Consume(
                minimumHeader,
                static (_, _) => true));

        byte[] body = new byte[32];
        byte[] oversized = CreateLogicalFrame(Grobal2.GM_DATA, body.Length, body);
        Assert.Equal(
            InternalGatewayPacketParseStatus.InvalidLength,
            InternalGatewayLogicalPacketParser.Consume(
                oversized,
                static (_, _) => true,
                maximumPacketLength: PacketHeader.PacketSize + body.Length - 1));

        Assert.Equal(
            InternalGatewayPacketParseStatus.InvalidLength,
            InternalGatewayLogicalPacketParser.Consume(
                Combine(
                    CreateLogicalFrame(Grobal2.GM_TEST, 0, ReadOnlySpan<byte>.Empty),
                    new byte[] { 0xAA }),
                static (_, _) => true));
    }

    [Fact]
    public void HandlerRejectionStopsFollowingValidatedPackets()
    {
        byte[] payload = Combine(
            CreateLogicalFrame(Grobal2.GM_TEST, 0, ReadOnlySpan<byte>.Empty),
            CreateLogicalFrame(Grobal2.GM_CHECKSERVER, 0, ReadOnlySpan<byte>.Empty));
        int calls = 0;

        InternalGatewayPacketParseStatus status =
            InternalGatewayLogicalPacketParser.Consume(
                payload,
                (_, _) => ++calls < 1);

        Assert.Equal(InternalGatewayPacketParseStatus.HandlerRejected, status);
        Assert.Equal(1, calls);
    }

    [Fact]
    public void WarmDirectSpanParserAllocatesZeroBytes()
    {
        byte[] body = new byte[128];
        byte[] payload = Combine(Enumerable.Range(0, 16)
            .Select(index => CreateLogicalFrame(
                Grobal2.GM_DATA,
                body.Length,
                body,
                socket: index))
            .ToArray());
        var collector = new ChecksumCollector();
        InternalGatewayPacketHandler handler = collector.Accept;

        for (int i = 0; i < 100; i++)
        {
            Assert.Equal(
                InternalGatewayPacketParseStatus.Complete,
                InternalGatewayLogicalPacketParser.Consume(payload, handler));
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10_000; i++)
        {
            _ = InternalGatewayLogicalPacketParser.Consume(payload, handler);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        Assert.NotEqual(0, collector.Checksum);
    }

    [Theory]
    [InlineData(96)]
    [InlineData(-96)]
    public void DefaultGameGatePathQueuesPooledOwnedLeaseAndReturnsItCleared(
        int signedLength)
    {
        var pool = new TrackingArrayPool();
        var manager = new SessionManager(pool);
        var client = CreateGatewayClient(
            InternalGatewayFramingMode.LengthPrefixed,
            manager);
        byte[] body = Enumerable.Range(0, Math.Abs(signedLength))
            .Select(static value => (byte)(value * 17))
            .ToArray();
        byte[] transport = InternalGatewayFrameCodec.CreateOwnedFrame(
            CreateLogicalFrame(Grobal2.GM_DATA, signedLength, body, socketIdx: 73));

        client.ProcessReceiveForValidation(transport, transport.Length);

        Assert.True(manager.TryReadForValidation(out GatewayServerMessage message));
        Assert.Equal(73, message.MessageId);
        Assert.Equal(signedLength, message.SignedLength);
        Assert.True(message.Payload.SequenceEqual(body));
        Assert.Equal(1, manager.PooledRentCount);
        Assert.Equal(1, manager.OutstandingPooledMessages);
        Assert.Equal(body.Length, manager.PeakRequestedCapacity);

        message.Dispose();
        Assert.Equal(1, manager.PooledReturnCount);
        Assert.Equal(0, manager.OutstandingPooledMessages);
        Assert.Equal(0, pool.OutstandingCount);
        Assert.True(pool.AllReturnedBuffersWereCleared);
        manager.Stop();
        client.Stop();
    }

    [Fact]
    public void StopAndRejectedWriteReturnEveryPooledLease()
    {
        var pool = new TrackingArrayPool();
        var manager = new SessionManager(pool);
        byte[] body = new byte[64];
        for (int i = 0; i < 3; i++)
        {
            Assert.True(manager.TryAddPooledToQueue(i, body.Length, body));
        }

        manager.Stop();

        Assert.Equal(3, manager.PooledRentCount);
        Assert.Equal(3, manager.PooledReturnCount);
        Assert.Equal(0, manager.OutstandingPooledMessages);
        Assert.False(manager.TryAddPooledToQueue(4, body.Length, body));
        Assert.Equal(3, manager.PooledRentCount);
        Assert.Equal(3, manager.PooledReturnCount);
        Assert.Equal(0, pool.OutstandingCount);
        Assert.True(pool.AllReturnedBuffersWereCleared);
    }

    [Fact]
    public void LegacyRollbackRetainsOwnedBodyWithoutUsingThePool()
    {
        var pool = new TrackingArrayPool();
        var manager = new SessionManager(pool);
        var client = CreateGatewayClient(InternalGatewayFramingMode.Legacy, manager);
        byte[] body = Enumerable.Range(0, 48).Select(static value => (byte)value).ToArray();
        byte[] logical = CreateLogicalFrame(
            Grobal2.GM_DATA,
            body.Length,
            body,
            socketIdx: 9);

        client.ProcessReceiveForValidation(logical, logical.Length);

        Assert.True(manager.TryReadForValidation(out GatewayServerMessage message));
        Assert.Equal(body.Length, message.SignedLength);
        Assert.True(message.Payload.SequenceEqual(body));
        Assert.Equal(0, manager.PooledRentCount);
        Assert.Equal(0, pool.OutstandingCount);
        message.Dispose();
        manager.Stop();
        client.Stop();
    }

    [Fact]
    public void GameSvrDoesNotPartiallyExecutePayloadWithInvalidTrailingPacket()
    {
        byte[] valid = CreateLogicalFrame(
            Grobal2.GM_CHECKCLIENT,
            0,
            ReadOnlySpan<byte>.Empty);
        byte[] invalid = CreateLogicalFrame(
            Grobal2.GM_TEST,
            0,
            ReadOnlySpan<byte>.Empty,
            packetCode: 0xDEADBEEF);
        byte[] transport = InternalGatewayFrameCodec.CreateOwnedFrame(
            Combine(valid, invalid));
        using var socket = new Socket(
            AddressFamily.InterNetwork,
            SocketType.Stream,
            ProtocolType.Tcp);
        var gateInfo = new TGateInfo
        {
            Socket = socket,
            UserList = new List<TGateUserInfo>()
        };
        var service = new GateService(
            0,
            gateInfo,
            InternalGatewayFramingMode.LengthPrefixed);

        service.HandleReceiveBuffer(transport);

        Assert.False(gateInfo.boSendKeepAlive);
        Assert.True(socket.SafeHandle.IsClosed);
        Assert.Equal(1, service.ReceiveProtocolErrors);
        service.Stop();
    }

    [Fact]
    public void SourceUsesSharedSpanParserAndPooledAsyncOwnershipBoundary()
    {
        string parser = Read(
            "src", "GameSvr.Transport",
            "InternalGatewayLogicalPacketParser.cs");
        string clientThread = Read("src", "GameGate", "Services", "ClientThread.cs");
        string gateService = Read("src", "GameSvr", "GameGate", "GateService.cs");
        string sessionManager = Read("src", "GameGate", "Services", "SessionManager.cs");
        string clientSession = Read("src", "GameGate", "ClientSession.cs");

        Assert.Contains("ReadOnlySpan<byte> payload", parser, StringComparison.Ordinal);
        Assert.Contains("InternalGatewayPacketHeader", parser, StringComparison.Ordinal);
        Assert.DoesNotContain("new byte[", parser, StringComparison.Ordinal);
        Assert.DoesNotContain("ToArray()", parser, StringComparison.Ordinal);
        Assert.Contains("InternalGatewayLogicalPacketParser.Consume(", clientThread, StringComparison.Ordinal);
        Assert.Contains("TryAddPooledToQueue", clientThread, StringComparison.Ordinal);
        Assert.DoesNotContain("ValidateServerPayload", clientThread, StringComparison.Ordinal);
        Assert.DoesNotContain("ProcessServerPayload", clientThread, StringComparison.Ordinal);
        Assert.Contains("InternalGatewayLogicalPacketParser.Consume(", gateService, StringComparison.Ordinal);
        Assert.DoesNotContain("ValidateGatePayload", gateService, StringComparison.Ordinal);
        Assert.DoesNotContain("ExecuteGatePayload", gateService, StringComparison.Ordinal);
        Assert.Contains("PooledByteBuffer.Rent(", sessionManager, StringComparison.Ordinal);
        Assert.Contains("PooledByteBuffer.ClearAndReturn", sessionManager, StringComparison.Ordinal);
        Assert.Contains("finally", sessionManager, StringComparison.Ordinal);
        Assert.Contains(
            "ProcessSvrData(int bufferLength, ReadOnlySpan<byte> buffer)",
            clientSession,
            StringComparison.Ordinal);
        Assert.Contains("EnqueueLegacyServerMessage", clientThread, StringComparison.Ordinal);
        Assert.DoesNotContain("var msgBuff = GC.AllocateUninitializedArray", clientThread, StringComparison.Ordinal);
    }

    private static GatewayClientThread CreateGatewayClient(
        InternalGatewayFramingMode mode,
        SessionManager sessionManager) =>
        new(
            0,
            new GameGateInfo
            {
                sServerAdress = "127.0.0.1",
                nServerPort = 7000
            },
            mode,
            receiveBufferPool: null,
            sessionManager: sessionManager);

    private static byte[] CreateLogicalFrame(
        ushort ident,
        int signedLength,
        ReadOnlySpan<byte> body,
        uint packetCode = Grobal2.RUNGATECODE,
        int socket = 0,
        ushort socketIdx = 0)
    {
        Assert.NotEqual(int.MinValue, signedLength);
        Assert.Equal(Math.Abs(signedLength), body.Length);
        var header = new PacketHeader
        {
            PacketCode = packetCode,
            Socket = socket,
            SocketIdx = socketIdx,
            Ident = ident,
            PackLength = signedLength
        };
        var frame = new byte[PacketHeader.PacketSize + body.Length];
        header.Write(frame);
        body.CopyTo(frame.AsSpan(PacketHeader.PacketSize));
        return frame;
    }

    private static byte[] Combine(params byte[][] arrays)
    {
        var combined = new byte[arrays.Sum(static value => value.Length)];
        int offset = 0;
        foreach (byte[] array in arrays)
        {
            array.CopyTo(combined, offset);
            offset += array.Length;
        }
        return combined;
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

    private sealed class PacketCollector
    {
        public int Count { get; private set; }

        public int Checksum { get; private set; }

        public List<int> SignedLengths { get; } = new();

        public bool Accept(
            InternalGatewayPacketHeader header,
            ReadOnlySpan<byte> body)
        {
            Count++;
            SignedLengths.Add(header.PackLength);
            for (int i = 0; i < body.Length; i++)
            {
                Checksum += body[i];
            }
            return true;
        }
    }

    private sealed class ChecksumCollector
    {
        public int Checksum { get; private set; }

        public bool Accept(
            InternalGatewayPacketHeader header,
            ReadOnlySpan<byte> body)
        {
            Checksum = unchecked(Checksum + header.Socket + body.Length);
            return true;
        }
    }

    private sealed class TrackingArrayPool : ArrayPool<byte>
    {
        private readonly HashSet<byte[]> _outstanding = new();

        public int OutstandingCount => _outstanding.Count;

        public bool AllReturnedBuffersWereCleared { get; private set; } = true;

        public override byte[] Rent(int minimumLength)
        {
            var buffer = new byte[Math.Max(1, minimumLength)];
            Assert.True(_outstanding.Add(buffer));
            return buffer;
        }

        public override void Return(byte[] array, bool clearArray = false)
        {
            Assert.True(_outstanding.Remove(array));
            AllReturnedBuffersWereCleared &= array.All(static value => value == 0);
        }
    }
}
