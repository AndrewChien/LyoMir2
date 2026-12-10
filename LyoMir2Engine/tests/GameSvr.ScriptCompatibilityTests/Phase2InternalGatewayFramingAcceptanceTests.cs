using System.Buffers.Binary;
using System.Net.Sockets;
using GameGate;
using SystemModule;
using GameSvr.Transport;
using SystemModule.Packages;
using GatewayClientThread = GameGate.ClientThread;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase2InternalGatewayFramingAcceptanceTests
{
    [Fact]
    public void FeatureDefaultsToLengthPrefixAndRetainsExplicitLegacyRollback()
    {
        Assert.Equal(
            InternalGatewayFramingMode.LengthPrefixed,
            InternalGatewayFramingFeature.Parse(null));
        Assert.Equal(
            InternalGatewayFramingMode.LengthPrefixed,
            InternalGatewayFramingFeature.Parse("length-prefixed"));
        foreach (string value in new[] { "legacy", "0", "false", "off" })
        {
            Assert.Equal(
                InternalGatewayFramingMode.Legacy,
                InternalGatewayFramingFeature.Parse(value));
        }
    }

    [Fact]
    public void OwnedFrameIsolatedFromSourceAndBorrowedPayloadRoundTrips()
    {
        byte[] payload = CreateLogicalFrame(Grobal2.GM_DATA, new byte[] { 7, 8, 9 });
        byte[] expected = payload.ToArray();

        byte[] owned = InternalGatewayFrameCodec.CreateOwnedFrame(payload);
        payload.AsSpan().Fill(0xCC);
        InternalGatewayFrameReadStatus status = InternalGatewayFrameCodec.TryReadFrame(
            owned,
            out ReadOnlySpan<byte> borrowed,
            out int consumedLength);

        Assert.Equal(InternalGatewayFrameReadStatus.Complete, status);
        Assert.Equal(owned.Length, consumedLength);
        Assert.Equal(expected, borrowed.ToArray());
        Assert.Equal(expected.Length, BinaryPrimitives.ReadInt32LittleEndian(owned));
    }

    [Fact]
    public void ReaderHandlesEverySplitAndTwoConcatenatedTransportFrames()
    {
        byte[] first = InternalGatewayFrameCodec.CreateOwnedFrame(
            CreateLogicalFrame(Grobal2.GM_CHECKCLIENT, ReadOnlySpan<byte>.Empty));
        byte[] second = InternalGatewayFrameCodec.CreateOwnedFrame(
            CreateLogicalFrame(Grobal2.GM_RECEIVE_OK, ReadOnlySpan<byte>.Empty));

        for (int length = 0; length < first.Length; length++)
        {
            Assert.Equal(
                InternalGatewayFrameReadStatus.NeedMoreData,
                InternalGatewayFrameCodec.TryReadFrame(
                    first.AsSpan(0, length),
                    out _,
                    out int consumed));
            Assert.Equal(0, consumed);
        }

        byte[] combined = new byte[first.Length + second.Length];
        first.CopyTo(combined, 0);
        second.CopyTo(combined, first.Length);
        Assert.Equal(
            InternalGatewayFrameReadStatus.Complete,
            InternalGatewayFrameCodec.TryReadFrame(combined, out ReadOnlySpan<byte> firstPayload, out int firstConsumed));
        Assert.Equal(first.Length, firstConsumed);
        Assert.Equal(Grobal2.GM_CHECKCLIENT, PacketHeader.Read(firstPayload).Ident);
        Assert.Equal(
            InternalGatewayFrameReadStatus.Complete,
            InternalGatewayFrameCodec.TryReadFrame(
                combined.AsSpan(firstConsumed),
                out ReadOnlySpan<byte> secondPayload,
                out int secondConsumed));
        Assert.Equal(second.Length, secondConsumed);
        Assert.Equal(Grobal2.GM_RECEIVE_OK, PacketHeader.Read(secondPayload).Ident);
    }

    [Fact]
    public void ReaderRejectsLengthsOutsideOwnedFrameContract()
    {
        foreach (int invalid in new[]
        {
            int.MinValue,
            -1,
            0,
            PacketHeader.PacketSize - 1,
            InternalGatewayFrameCodec.MaximumPayloadLength + 1
        })
        {
            var prefix = new byte[InternalGatewayFrameCodec.LengthPrefixSize];
            BinaryPrimitives.WriteInt32LittleEndian(prefix, invalid);
            Assert.Equal(
                InternalGatewayFrameReadStatus.InvalidLength,
                InternalGatewayFrameCodec.TryReadFrame(prefix, out _, out int consumed));
            Assert.Equal(0, consumed);
        }

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            InternalGatewayFrameCodec.CreateOwnedFrame(new byte[PacketHeader.PacketSize - 1]));
    }

    [Fact]
    public void GameSvrSendSelectionIncludesPrefixOnlyInLengthPrefixedMode()
    {
        byte[] logicalFrame = CreateLogicalFrame(Grobal2.GM_CHECKSERVER, ReadOnlySpan<byte>.Empty);
        byte[] envelope = InternalGatewayFrameCodec.CreateOwnedFrame(logicalFrame);

        ReadOnlySpan<byte> current = GateService.SelectSocketFrame(
            envelope,
            InternalGatewayFramingMode.LengthPrefixed);
        ReadOnlySpan<byte> rollback = GateService.SelectSocketFrame(
            envelope,
            InternalGatewayFramingMode.Legacy);

        Assert.True(current.SequenceEqual(envelope));
        Assert.True(rollback.SequenceEqual(logicalFrame));
        Assert.Equal(logicalFrame.Length, BinaryPrimitives.ReadInt32LittleEndian(current));
        Assert.Throws<ArgumentException>(() => GateService.SelectSocketFrame(
            envelope.AsSpan(0, envelope.Length - 1),
            InternalGatewayFramingMode.LengthPrefixed));
    }

    [Fact]
    public void GameSvrLengthPrefixedParserHandlesEveryCrossCallbackSplit()
    {
        byte[] frame = InternalGatewayFrameCodec.CreateOwnedFrame(
            CreateLogicalFrame(Grobal2.GM_CHECKCLIENT, ReadOnlySpan<byte>.Empty));
        for (int split = 1; split < frame.Length; split++)
        {
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            var gateInfo = new TGateInfo
            {
                Socket = socket,
                UserList = new List<TGateUserInfo>()
            };
            var service = new GateService(0, gateInfo, InternalGatewayFramingMode.LengthPrefixed);

            service.HandleReceiveBuffer(frame.AsSpan(0, split));
            Assert.Equal(split, service.BufferedReceiveBytes);
            Assert.False(gateInfo.boSendKeepAlive);

            service.HandleReceiveBuffer(frame.AsSpan(split));
            Assert.Equal(0, service.BufferedReceiveBytes);
            Assert.True(gateInfo.boSendKeepAlive);
            service.Stop();
        }
    }

    [Fact]
    public void GameSvrLegacyRollbackStillConsumesRawPacketHeader()
    {
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        var gateInfo = new TGateInfo
        {
            Socket = socket,
            UserList = new List<TGateUserInfo>()
        };
        var service = new GateService(0, gateInfo, InternalGatewayFramingMode.Legacy);
        byte[] legacy = CreateLogicalFrame(Grobal2.GM_CHECKCLIENT, ReadOnlySpan<byte>.Empty);

        service.HandleReceiveBuffer(legacy);

        Assert.Equal(InternalGatewayFramingMode.Legacy, service.FramingMode);
        Assert.Equal(0, service.BufferedReceiveBytes);
        Assert.True(gateInfo.boSendKeepAlive);
        service.Stop();
    }

    [Fact]
    public void BothParsersAcceptMultipleLogicalFramesInOneTransportFrame()
    {
        byte[] serverLogicalFrames = Combine(
            CreateLogicalFrame(Grobal2.GM_CHECKCLIENT, ReadOnlySpan<byte>.Empty),
            CreateLogicalFrame(Grobal2.GM_CHECKCLIENT, ReadOnlySpan<byte>.Empty));
        byte[] serverTransport = InternalGatewayFrameCodec.CreateOwnedFrame(serverLogicalFrames);
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        var gateInfo = new TGateInfo
        {
            Socket = socket,
            UserList = new List<TGateUserInfo>()
        };
        var service = new GateService(0, gateInfo, InternalGatewayFramingMode.LengthPrefixed);

        service.HandleReceiveBuffer(serverTransport);

        Assert.True(gateInfo.boSendKeepAlive);
        Assert.Equal(0, service.BufferedReceiveBytes);
        service.Stop();

        byte[] gatewayLogicalFrames = Combine(
            CreateLogicalFrame(Grobal2.GM_CHECKSERVER, ReadOnlySpan<byte>.Empty),
            CreateLogicalFrame(Grobal2.GM_CHECKSERVER, ReadOnlySpan<byte>.Empty));
        byte[] gatewayTransport = InternalGatewayFrameCodec.CreateOwnedFrame(gatewayLogicalFrames);
        var client = CreateGatewayClient(InternalGatewayFramingMode.LengthPrefixed);
        client.CheckServerFail = true;

        client.ProcessReceiveForValidation(gatewayTransport, gatewayTransport.Length);

        Assert.False(client.CheckServerFail);
        Assert.Equal(0, client.BufferedReceiveBytesForValidation);
    }

    [Fact]
    public void GameGateLengthPrefixedParserHandlesEveryCrossCallbackSplit()
    {
        byte[] frame = InternalGatewayFrameCodec.CreateOwnedFrame(
            CreateLogicalFrame(Grobal2.GM_CHECKSERVER, ReadOnlySpan<byte>.Empty));
        for (int split = 1; split < frame.Length; split++)
        {
            var client = CreateGatewayClient(InternalGatewayFramingMode.LengthPrefixed);
            client.CheckServerFail = true;
            byte[] first = frame.AsSpan(0, split).ToArray();
            byte[] second = frame.AsSpan(split).ToArray();

            client.ProcessReceiveForValidation(first, first.Length);
            Assert.Equal(split, client.BufferedReceiveBytesForValidation);
            Assert.True(client.CheckServerFail);

            client.ProcessReceiveForValidation(second, second.Length);
            Assert.Equal(0, client.BufferedReceiveBytesForValidation);
            Assert.False(client.CheckServerFail);
        }
    }

    [Fact]
    public void GameGateLegacyRollbackStillConsumesRawPacketHeader()
    {
        var client = CreateGatewayClient(InternalGatewayFramingMode.Legacy);
        client.CheckServerFail = true;
        byte[] legacy = CreateLogicalFrame(Grobal2.GM_CHECKSERVER, ReadOnlySpan<byte>.Empty);

        client.ProcessReceiveForValidation(legacy, legacy.Length);

        Assert.Equal(InternalGatewayFramingMode.Legacy, client.FramingModeForValidation);
        Assert.Equal(0, client.BufferedReceiveBytesForValidation);
        Assert.False(client.CheckServerFail);
    }

    [Fact]
    public void SourceAuditCoversBothDirectionsAndPreservesClientDelimiters()
    {
        string clientThread = Read("src", "GameGate", "Services", "ClientThread.cs");
        string gateService = Read("src", "GameSvr", "GameGate", "GateService.cs");
        string gateManager = Read("src", "GameSvr", "GameGate", "GateManager.cs");
        string clientSession = Read("src", "GameGate", "ClientSession.cs");

        Assert.Contains("InternalGatewayFrameCodec.CreateOwnedFrame(sendBuffer)", clientThread, StringComparison.Ordinal);
        Assert.Contains("ProcLengthPrefixedReceiveBuffer", clientThread, StringComparison.Ordinal);
        Assert.Contains("SelectSocketFrame(buffer, _framingMode)", gateService, StringComparison.Ordinal);
        Assert.Contains("HandleLengthPrefixedReceiveBuffer", gateService, StringComparison.Ordinal);
        Assert.Contains("SendDirectFrame(Socket, msgHeader)", gateService, StringComparison.Ordinal);
        Assert.Contains("SendDirectFrame(Socket, MsgHeader)", gateService, StringComparison.Ordinal);
        Assert.Contains("GateService.SelectSocketFrame(envelope, _framingMode)", gateManager, StringComparison.Ordinal);
        Assert.DoesNotContain("lastGameSvr.SendBuffer(pszSendBuf);", clientSession, StringComparison.Ordinal);
        Assert.Contains("_sendQueue.AddToQueue(_session, pszSendBuf);", clientSession, StringComparison.Ordinal);
        Assert.Contains("pzsSendBuf[0] = (byte)'#';", clientSession, StringComparison.Ordinal);
        Assert.Contains("pzsSendBuf[^1] = (byte)'!';", clientSession, StringComparison.Ordinal);
    }

    [Fact]
    public void EvidenceRecordsRolloutOwnershipAndMeasuredFramingCost()
    {
        string adr = Read("docs", "Architecture", "ADR", "ADR-0104-phase2-internal-length-prefixed-framing.md");
        string report = Read("tests", "Performance", "Baselines", "phase2-internal-gateway-framing-20260714.md");
        string flow = Read("tests", "Performance", "Baselines", "phase2-network-flow-inventory-20260714.md");
        string todo = Read("极致性能与统一假人架构改造TODO.md");

        Assert.Contains("LYOMIR2_INTERNAL_GATEWAY_FRAMING", adr, StringComparison.Ordinal);
        Assert.Contains("4 B little-endian payload length", adr, StringComparison.Ordinal);
        Assert.Contains("CreateOwnedFrame", adr, StringComparison.Ordinal);
        Assert.Contains("TryReadFrame", adr, StringComparison.Ordinal);
        Assert.Contains("30.449 ns", report, StringComparison.Ordinal);
        Assert.Contains("304 B", report, StringComparison.Ordinal);
        Assert.Contains("14.270 ns", report, StringComparison.Ordinal);
        Assert.Contains("客户端 `#...!` 线协议完全未改", flow, StringComparison.Ordinal);
        Assert.Contains("`CP-IN-07`", flow, StringComparison.Ordinal);
        Assert.Contains("历史 `GAP-07` 已", flow, StringComparison.Ordinal);
        Assert.Contains("现代 transport", report, StringComparison.Ordinal);
        Assert.Contains("- [x] 客户端线协议保持不变；内部统一长度前缀二进制帧和缓冲所有权。", todo, StringComparison.Ordinal);
        Assert.Contains("现代 Socket、池化 remainder、无界 Channel、共享广播、背压与压力测试仍为后续未完成项", todo, StringComparison.Ordinal);
    }

    private static GatewayClientThread CreateGatewayClient(InternalGatewayFramingMode mode) =>
        new(0, new GameGateInfo
        {
            sServerAdress = "127.0.0.1",
            nServerPort = 7000
        }, mode);

    private static byte[] CreateLogicalFrame(ushort ident, ReadOnlySpan<byte> body)
    {
        var header = new PacketHeader
        {
            PacketCode = Grobal2.RUNGATECODE,
            Ident = ident,
            PackLength = body.Length
        };
        var frame = new byte[PacketHeader.PacketSize + body.Length];
        header.Write(frame);
        body.CopyTo(frame.AsSpan(PacketHeader.PacketSize));
        return frame;
    }

    private static byte[] Combine(byte[] first, byte[] second)
    {
        var combined = new byte[first.Length + second.Length];
        first.CopyTo(combined, 0);
        second.CopyTo(combined, first.Length);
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
}
