using System.Buffers.Binary;
using System.Net.Sockets;
using SystemModule;
using GameSvr.Transport;
using SystemModule.Packages;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase2NetworkCopyAcceptanceTests
{
    [Fact]
    public void ProductionEnvelopeMatchesFrozenLegacyBytesForRandomFrames()
    {
        var random = new Random(20260714);
        for (int index = 0; index < 10_000; index++)
        {
            bool includesPacket = (index & 1) == 0;
            int payloadLength = includesPacket ? random.Next(0, 257) : random.Next(1, 257);
            byte[] payload = GC.AllocateUninitializedArray<byte>(payloadLength);
            random.NextBytes(payload);
            var packet = includesPacket ? RandomClientPacket(random) : null;
            var header = RandomHeader(random);
            header.PackLength = includesPacket
                ? ClientPacket.PackSize + payload.Length
                : -payload.Length;

            byte[] expected = CreateLegacyEnvelope(header, packet, payload);
            byte[] actual = GateOutputEnvelope.Create(header, packet, payload);

            Assert.Equal(expected, actual);
            Assert.Equal(
                PacketHeader.PacketSize + Math.Abs(header.PackLength),
                BinaryPrimitives.ReadInt32LittleEndian(actual));
        }
    }

    [Fact]
    public void DiagnosticTestEnvelopeRetainsHistoricalDeclaredLength()
    {
        var header = new PacketHeader
        {
            PacketCode = Grobal2.RUNGATECODE,
            Ident = Grobal2.GM_TEST,
            PackLength = 100
        };

        byte[] padding = new byte[header.PackLength - ClientPacket.PackSize];
        byte[] actual = GateOutputEnvelope.Create(header, new ClientPacket(), padding);

        Assert.Equal(
            GateOutputEnvelope.LengthPrefixSize + PacketHeader.PacketSize + header.PackLength,
            actual.Length);
        Assert.Equal(120, BinaryPrimitives.ReadInt32LittleEndian(actual));
        Assert.Equal(header.GetBuffer(), actual.AsSpan(4, PacketHeader.PacketSize).ToArray());
    }

    [Fact]
    public void DirectEnvelopeHasOneOwnedArrayAndAllocatesLessThanLegacyStream()
    {
        var header = new PacketHeader
        {
            PacketCode = Grobal2.RUNGATECODE,
            Socket = 1234,
            SocketIdx = 7,
            Ident = Grobal2.GM_DATA,
            UserIndex = 99,
            PackLength = ClientPacket.PackSize + 128
        };
        var packet = RandomClientPacket(new Random(17));
        var payload = new byte[128];

        _ = CreateLegacyEnvelope(header, packet, payload);
        _ = GateOutputEnvelope.Create(header, packet, payload);
        long legacyAllocated = MeasureAllocated(10_000, () => CreateLegacyEnvelope(header, packet, payload));
        long directAllocated = MeasureAllocated(10_000, () => GateOutputEnvelope.Create(header, packet, payload));

        Assert.True(directAllocated < legacyAllocated * 0.45,
            $"legacy={legacyAllocated}, direct={directAllocated}");
    }

    [Fact]
    public void GateServiceConsumesBorrowedSpanAndOnlyOwnsCrossCallbackRemainder()
    {
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        var gateInfo = new TGateInfo
        {
            Socket = socket,
            UserList = new List<TGateUserInfo>()
        };
        var service = new GateService(0, gateInfo, InternalGatewayFramingMode.LengthPrefixed);
        byte[] payload = new byte[PacketHeader.PacketSize];
        new PacketHeader
        {
            PacketCode = Grobal2.RUNGATECODE,
            Ident = Grobal2.GM_CHECKCLIENT,
            PackLength = 0
        }.Write(payload);
        byte[] frame = InternalGatewayFrameCodec.CreateOwnedFrame(payload);
        byte[] callback = new byte[frame.Length + 8];
        frame.CopyTo(callback, 4);

        service.HandleReceiveBuffer(callback.AsSpan(4, 7));
        Assert.Equal(7, service.BufferedReceiveBytes);
        Assert.False(gateInfo.boSendKeepAlive);

        service.HandleReceiveBuffer(callback.AsSpan(11, frame.Length - 7));
        Assert.Equal(0, service.BufferedReceiveBytes);
        Assert.True(gateInfo.boSendKeepAlive);
        service.Stop();
    }

    [Fact]
    public void GateServiceConsumesMultipleFramesFromOffsetBorrowedSpanInOrder()
    {
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        var gateInfo = new TGateInfo
        {
            Socket = socket,
            UserList = new List<TGateUserInfo>(),
            nSendChecked = 1,
            nSendBlockCount = 4096
        };
        var service = new GateService(0, gateInfo, InternalGatewayFramingMode.LengthPrefixed);
        byte[] payload = new byte[PacketHeader.PacketSize * 2];
        new PacketHeader
        {
            PacketCode = Grobal2.RUNGATECODE,
            Ident = Grobal2.GM_CHECKCLIENT
        }.Write(payload.AsSpan(0, PacketHeader.PacketSize));
        new PacketHeader
        {
            PacketCode = Grobal2.RUNGATECODE,
            Ident = Grobal2.GM_RECEIVE_OK
        }.Write(payload.AsSpan(PacketHeader.PacketSize, PacketHeader.PacketSize));
        byte[] frame = InternalGatewayFrameCodec.CreateOwnedFrame(payload);
        byte[] callback = new byte[3 + frame.Length + 5];
        frame.CopyTo(callback, 3);

        service.HandleReceiveBuffer(callback.AsSpan(3, frame.Length));

        Assert.True(gateInfo.boSendKeepAlive);
        Assert.Equal(0, gateInfo.nSendChecked);
        Assert.Equal(0, gateInfo.nSendBlockCount);
        Assert.Equal(0, service.BufferedReceiveBytes);
        service.Stop();
    }

    [Fact]
    public void BorrowedSpanCallbackAllocatesLessThanFrozenWholeCallbackCopy()
    {
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        var service = new GateService(0, new TGateInfo
        {
            Socket = socket,
            UserList = new List<TGateUserInfo>()
        }, InternalGatewayFramingMode.LengthPrefixed);
        byte[] payload = GC.AllocateUninitializedArray<byte>(4092);
        new PacketHeader
        {
            PacketCode = Grobal2.RUNGATECODE,
            Ident = Grobal2.GM_TEST,
            PackLength = payload.Length - PacketHeader.PacketSize
        }.Write(payload);
        byte[] callback = InternalGatewayFrameCodec.CreateOwnedFrame(payload);

        service.HandleReceiveBuffer(callback);
        long directAllocated = MeasureAllocated(10_000, () =>
        {
            service.HandleReceiveBuffer(callback);
            return Array.Empty<byte>();
        });
        long copiedAllocated = MeasureAllocated(10_000, () =>
        {
            byte[] owned = GC.AllocateUninitializedArray<byte>(callback.Length);
            callback.CopyTo(owned, 0);
            service.HandleReceiveBuffer(owned.Length, owned);
            return owned;
        });

        Assert.Equal(0, service.BufferedReceiveBytes);
        Assert.True(copiedAllocated - directAllocated >= 40_000_000,
            $"copied={copiedAllocated}, direct={directAllocated}");
        service.Stop();
    }

    [Fact]
    public void SourceAuditRemovesRedundantCopiesButRetainsOwnershipBoundaries()
    {
        string gateManager = Read("src", "GameSvr", "GameGate", "GateManager.cs");
        string gateService = Read("src", "GameSvr", "GameGate", "GateService.cs");
        string clientThread = Read("src", "GameGate", "Services", "ClientThread.cs");
        string playObject = Read("src", "GameSvr", "Players", "TPlayObject.cs");

        Assert.DoesNotContain("var data = new byte[e.BytesReceived];", gateManager, StringComparison.Ordinal);
        Assert.Contains("_receiveQueue.TryEnqueue(", gateManager, StringComparison.Ordinal);
        Assert.DoesNotContain("HandleReceiveBuffer(e.ReceiveBuffer.AsSpan(e.Offset, e.BytesReceived))", gateManager, StringComparison.Ordinal);
        string receiveQueue = Read("src", "GameSvr", "GameGate", "GameGateReceiveQueue.cs");
        Assert.Contains("PooledByteBuffer.Rent", receiveQueue, StringComparison.Ordinal);
        Assert.Contains("PooledByteBuffer.ClearAndReturn", receiveQueue, StringComparison.Ordinal);
        Assert.DoesNotContain("using var memoryStream = new MemoryStream();", gateManager, StringComparison.Ordinal);
        Assert.DoesNotContain("using var memoryStream = new MemoryStream();", playObject, StringComparison.Ordinal);
        Assert.Contains("GateOutputEnvelope.Create", playObject, StringComparison.Ordinal);

        Assert.Contains("internal void HandleReceiveBuffer(ReadOnlySpan<byte> data)", gateService, StringComparison.Ordinal);
        Assert.DoesNotContain("Buffer.BlockCopy", gateService, StringComparison.Ordinal);
        Assert.DoesNotContain("var tempBuff = new byte[nLen];", clientThread, StringComparison.Ordinal);
        Assert.DoesNotContain("var messageBuff = new byte[dataBuff.Length - 1];", clientThread, StringComparison.Ordinal);
        Assert.DoesNotContain("var sendBuffer = GateMsg.GetBuffer();", clientThread, StringComparison.Ordinal);
        Assert.Contains("workingBuffer.AsSpan(bufferOffset, remainingLength).CopyTo(workingBuffer)", clientThread, StringComparison.Ordinal);

        string serverService = Read("src", "GameGate", "Services", "ServerService.cs");
        string serverManager = Read("src", "GameGate", "Services", "ServerManager.cs");
        Assert.DoesNotContain("var data = new byte[token.BytesReceived];", serverService, StringComparison.Ordinal);
        Assert.Contains("_serverManager.TrySendQueue(", serverService, StringComparison.Ordinal);
        Assert.Contains("TryReserveIngress", serverManager, StringComparison.Ordinal);
        Assert.Contains("GC.AllocateUninitializedArray<byte>(payload.Length)", serverManager, StringComparison.Ordinal);
        Assert.Contains("byte[] destinationArray = new byte[length]",
            Read("src", "SystemModule", "Sockets", "AsyncSocketClient", "IClientScoket.cs"), StringComparison.Ordinal);
        Assert.Contains("_sessionManager.TryAddPooledToQueue(", clientThread, StringComparison.Ordinal);
        Assert.DoesNotContain("var msgBuff = GC.AllocateUninitializedArray<byte>(body.Length);", clientThread, StringComparison.Ordinal);
        Assert.Contains("PooledByteBuffer.ClearAndReturn",
            Read("src", "GameGate", "Services", "SessionManager.cs"), StringComparison.Ordinal);
        Assert.Contains("buffer.CopyTo(rented);",
            Read("src", "GameSvr", "GameGate", "SendQueue.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void EvidenceRecordsProductionBenchmarkAndIncompleteNetworkBoundaries()
    {
        string report = Read("tests", "Performance", "Baselines", "phase2-network-copy-audit-20260714.md");
        string adr = Read("docs", "Architecture", "ADR", "ADR-0103-phase2-network-copy-ownership.md");
        string benchmarks = Read("tests", "Performance", "Benchmarks", "Phase2NetworkCopyBenchmarks.cs");

        Assert.Contains("10 个 retained、3 个 optimized、3 个 removed", report, StringComparison.Ordinal);
        Assert.Contains("304.72 ns", report, StringComparison.Ordinal);
        Assert.Contains("4,168 B", report, StringComparison.Ordinal);
        Assert.Contains("355.59 ns", report, StringComparison.Ordinal);
        Assert.Contains("2,096 B", report, StringComparison.Ordinal);
        Assert.Contains("后续 Phase 2 条目保持未勾选", report, StringComparison.Ordinal);
        Assert.Contains("不代表内部线上长度前缀迁移完成", adr, StringComparison.Ordinal);
        Assert.Contains("GateOutputEnvelope.Create", benchmarks, StringComparison.Ordinal);
        Assert.Contains("InternalGatewayFrameCodec.TryReadFrame", benchmarks, StringComparison.Ordinal);
    }

    private static PacketHeader RandomHeader(Random random) => new()
    {
        PacketCode = Grobal2.RUNGATECODE,
        Socket = random.Next(int.MinValue, int.MaxValue),
        SocketIdx = (ushort)random.Next(ushort.MaxValue + 1),
        Ident = (ushort)random.Next(ushort.MaxValue + 1),
        UserIndex = random.Next(int.MinValue, int.MaxValue)
    };

    private static ClientPacket RandomClientPacket(Random random) => new()
    {
        Recog = random.Next(int.MinValue, int.MaxValue),
        Ident = (ushort)random.Next(ushort.MaxValue + 1),
        Param = (ushort)random.Next(ushort.MaxValue + 1),
        Tag = (ushort)random.Next(ushort.MaxValue + 1),
        Series = (ushort)random.Next(ushort.MaxValue + 1)
    };

    private static byte[] CreateLegacyEnvelope(
        PacketHeader header,
        ClientPacket? packet,
        ReadOnlySpan<byte> payload)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(PacketHeader.PacketSize + Math.Abs(header.PackLength));
        writer.Write(header.GetBuffer());
        if (packet != null)
        {
            writer.Write(packet.GetBuffer());
        }
        writer.Write(payload);
        stream.Seek(0, SeekOrigin.Begin);
        var result = new byte[stream.Length];
        stream.ReadExactly(result);
        return result;
    }

    private static long MeasureAllocated(int iterations, Func<byte[]> operation)
    {
        long before = GC.GetAllocatedBytesForCurrentThread();
        int checksum = 0;
        for (int index = 0; index < iterations; index++)
        {
            checksum += operation().Length;
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        GC.KeepAlive(checksum);
        return allocated;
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
}
