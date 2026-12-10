using System.Buffers.Binary;
using System.Text;
using SystemModule;
using SystemModule.Packages;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase1ProtocolSpanAcceptanceTests
{
    static Phase1ProtocolSpanAcceptanceTests()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    [Fact]
    public void ClientPacketSpanCodecMatchesLegacyAcrossRandomInputs()
    {
        var random = new Random(0x434C4E54);
        var raw = new byte[ClientPacket.PackSize];
        var written = new byte[ClientPacket.PackSize];

        for (int iteration = 0; iteration < 10_000; iteration++)
        {
            random.NextBytes(raw);
            ClientPacket legacy = Assert.IsType<ClientPacket>(Packets.ToPacket<ClientPacket>(raw));
            ClientPacket span = ClientPacket.Read(raw);

            AssertClientPacketEqual(legacy, span);
            span.Write(written);
            Assert.Equal(raw, written);
        }
    }

    [Fact]
    public void PacketHeaderSpanCodecMatchesLegacyAcrossRandomInputs()
    {
        var random = new Random(0x48445232);
        var raw = new byte[PacketHeader.PacketSize];
        var written = new byte[PacketHeader.PacketSize];

        for (int iteration = 0; iteration < 10_000; iteration++)
        {
            random.NextBytes(raw);
            PacketHeader legacy = Assert.IsType<PacketHeader>(Packets.ToPacket<PacketHeader>(raw));
            PacketHeader span = PacketHeader.Read(raw);

            Assert.Equal(legacy.PacketCode, span.PacketCode);
            Assert.Equal(legacy.Socket, span.Socket);
            Assert.Equal(legacy.SocketIdx, span.SocketIdx);
            Assert.Equal(legacy.Ident, span.Ident);
            Assert.Equal(legacy.UserIndex, span.UserIndex);
            Assert.Equal(legacy.PackLength, span.PackLength);
            span.Write(written);
            Assert.Equal(raw, written);
        }
    }

    [Fact]
    public void EncodedDefaultPacketParsesFromByteAndCharacterSpans()
    {
        var expected = new ClientPacket
        {
            Recog = -123456789,
            Ident = 301,
            Param = 41,
            Tag = 52,
            Series = 63
        };
        Span<byte> raw = stackalloc byte[ClientPacket.PackSize];
        expected.Write(raw);
        byte[] encoded = EDcode.EncodeBuffer(raw);
        var framed = new byte[encoded.Length + 7];
        encoded.CopyTo(framed, 3);

        Assert.True(EDcode.TryDecodePacket(framed.AsSpan(3, encoded.Length), out ClientPacket fromBytes));
        string encodedText = HUtil32.GetString(encoded);
        Assert.True(EDcode.TryDecodePacket(encodedText.AsSpan(), out ClientPacket fromChars));

        AssertClientPacketEqual(ClientPacket.Read(raw), fromBytes);
        AssertClientPacketEqual(fromBytes, fromChars);
        Assert.False(EDcode.TryDecodePacket(encoded.AsSpan(0, encoded.Length - 1), out _));
        Assert.False(EDcode.TryDecodePacket("中文中文中文中文中文中文中文中文".AsSpan(), out _));
    }

    [Fact]
    public void RequestServerPacketSpanParserMatchesLegacyAndRejectsTruncation()
    {
        Span<byte> check = stackalloc byte[sizeof(int)];
        check[0] = 0x78;
        check[1] = 0x56;
        check[2] = 0x34;
        check[3] = 0x12;
        var expected = new RequestServerPacket
        {
            QueryId = 917,
            Message = EDcode.EncodeBuffer(new byte[] { 1, 2, 3, 4, 5 }),
            Packet = EDcode.EncodeBuffer(new byte[] { 6, 7, 8 }),
            CheckKey = EDcode.EncodeBuffer(check)
        };
        byte[] wire = expected.GetBuffer();

        RequestServerPacket legacy = Assert.IsType<RequestServerPacket>(
            Packets.ToPacket<RequestServerPacket>(wire));
        Assert.True(RequestServerPacket.TryRead(wire, out RequestServerPacket span));

        Assert.Equal(legacy.QueryId, span.QueryId);
        Assert.Equal(legacy.Message, span.Message);
        Assert.Equal(legacy.Packet, span.Packet);
        Assert.Equal(legacy.CheckKey, span.CheckKey);
        for (int length = 0; length < wire.Length; length++)
        {
            Assert.False(RequestServerPacket.TryRead(wire.AsSpan(0, length), out _));
        }
    }

    [Fact]
    public void RequestServerPacketSpanParserMatchesLegacyAcrossVariableFields()
    {
        var random = new Random(0x4442504B);
        for (int iteration = 0; iteration < 1_000; iteration++)
        {
            var expected = new RequestServerPacket
            {
                QueryId = random.Next(1, int.MaxValue),
                Message = CreateRandomBytes(random, random.Next(0, 257)),
                Packet = CreateRandomBytes(random, random.Next(0, 513)),
                CheckKey = EDcode.EncodeBuffer(CreateRandomBytes(random, sizeof(int)))
            };
            byte[] wire = expected.GetBuffer();

            RequestServerPacket legacy = Assert.IsType<RequestServerPacket>(
                Packets.ToPacket<RequestServerPacket>(wire));
            Assert.True(RequestServerPacket.TryRead(wire, out RequestServerPacket span));

            Assert.Equal(legacy.QueryId, span.QueryId);
            Assert.Equal(legacy.Message ?? Array.Empty<byte>(), span.Message);
            Assert.Equal(legacy.Packet ?? Array.Empty<byte>(), span.Packet);
            Assert.Equal(legacy.CheckKey ?? Array.Empty<byte>(), span.CheckKey);
        }
    }

    [Fact]
    public void RequestServerPacketSpanParserRejectsBrokenFrameStructure()
    {
        var expected = new RequestServerPacket
        {
            QueryId = 73,
            Message = new byte[] { 1, 2 },
            Packet = new byte[] { 3, 4, 5 },
            CheckKey = EDcode.EncodeBuffer(new byte[] { 6, 7, 8, 9 })
        };
        byte[] wire = expected.GetBuffer();

        AssertRejected(wire, bytes => bytes[0] = (byte)'?');
        AssertRejected(wire, bytes => bytes[^1] = (byte)'?');
        AssertRejected(
            wire,
            bytes => BinaryPrimitives.WriteInt32LittleEndian(
                bytes.AsSpan(1, sizeof(int)),
                bytes.Length - 1));

        var trailing = new byte[wire.Length + 1];
        wire.CopyTo(trailing, 0);
        BinaryPrimitives.WriteInt32LittleEndian(
            trailing.AsSpan(1, sizeof(int)),
            trailing.Length);
        trailing[^1] = (byte)'!';
        Assert.False(RequestServerPacket.TryRead(trailing, out _));
    }

    [Fact]
    public void FixedCodecsRejectShortBuffersWithoutPartialObjects()
    {
        Assert.False(ClientPacket.TryRead(new byte[ClientPacket.PackSize - 1], out _));
        Assert.Throws<ArgumentException>(() => ClientPacket.Read(new byte[ClientPacket.PackSize - 1]));
        Assert.False(PacketHeader.TryRead(new byte[PacketHeader.PacketSize - 1], out _));
        Assert.Throws<ArgumentException>(() => PacketHeader.Read(new byte[PacketHeader.PacketSize - 1]));
    }

    [Fact]
    public void SpanDefaultPacketParsingAllocatesLessThanLegacySlicePipeline()
    {
        byte[] frame = CreateFramedPacket();
        _ = LegacyParse(frame, 100);
        _ = SpanParse(frame, 100);

        long beforeLegacy = GC.GetAllocatedBytesForCurrentThread();
        int legacyChecksum = LegacyParse(frame, 10_000);
        long legacyAllocated = GC.GetAllocatedBytesForCurrentThread() - beforeLegacy;

        long beforeSpan = GC.GetAllocatedBytesForCurrentThread();
        int spanChecksum = SpanParse(frame, 10_000);
        long spanAllocated = GC.GetAllocatedBytesForCurrentThread() - beforeSpan;

        Assert.Equal(legacyChecksum, spanChecksum);
        Assert.True(spanAllocated < legacyAllocated,
            $"Span parser allocated {spanAllocated:N0} B, legacy allocated {legacyAllocated:N0} B.");
        Assert.True(legacyAllocated - spanAllocated > 1_000_000,
            $"Expected at least 1 MB allocation reduction, actual {legacyAllocated - spanAllocated:N0} B.");
    }

    [Fact]
    public void ActiveProtocolIngressUsesSpanCodecsWithoutRangeCopies()
    {
        string root = FindRepositoryRoot();
        string login = Read(root, "LoginGate", "ClientSession.cs");
        string select = Read(root, "SelGate", "ClientSession.cs");
        string game = Read(root, "GameGate", "ClientSession.cs");
        string gameUpstream = Read(root, "GameGate", "Services", "ClientThread.cs");
        string serverGate = Read(root, "GameSvr", "GameGate", "GateService.cs");
        string database = Read(root, "GameSvr", "Services", "DBService.cs");
        string databaseServer = Read(root, "DBSvr", "Services", "HumDataService.cs");
        string robotConnection = Read(root, "RobotSvr", "Host", "ProtocolGatewayConnection.cs");
        string robotMessage = Read(root, "RobotSvr", "Host", "ProtocolGatewayMessage.cs");
        string ability = Read(root, "SystemModule", "Packet", "TAbility.cs");

        Assert.Contains("EDcode.TryDecodePacket", login, StringComparison.Ordinal);
        Assert.Contains("EDcode.TryDecodePacket", select, StringComparison.Ordinal);
        Assert.Contains("EDcode.TryDecodePacket", game, StringComparison.Ordinal);
        Assert.DoesNotContain("[2..^1]", login, StringComparison.Ordinal);
        Assert.DoesNotContain("[2..^1]", select, StringComparison.Ordinal);
        Assert.DoesNotContain("[2..^1]", game, StringComparison.Ordinal);
        Assert.DoesNotContain("Packets.ToPacket<ClientPacket>", game, StringComparison.Ordinal);
        Assert.Contains("PacketHeader.Read", gameUpstream, StringComparison.Ordinal);
        Assert.Contains("ReadOnlySpan<byte> body", serverGate, StringComparison.Ordinal);
        Assert.DoesNotContain("new byte[msgHeader.PackLength]", serverGate, StringComparison.Ordinal);
        Assert.Contains("RequestServerPacket.TryRead", database, StringComparison.Ordinal);
        Assert.DoesNotContain("data[1..5]", database, StringComparison.Ordinal);
        Assert.Contains("RequestServerPacket.TryRead", databaseServer, StringComparison.Ordinal);
        Assert.DoesNotContain("Packets.ToPacket<RequestServerPacket>", databaseServer, StringComparison.Ordinal);
        Assert.DoesNotContain("data[1..5]", databaseServer, StringComparison.Ordinal);
        Assert.DoesNotContain("serverInfo.Data[..serverInfo.DataLen]", databaseServer, StringComparison.Ordinal);
        Assert.Contains("CollectionsMarshal.AsSpan", robotConnection, StringComparison.Ordinal);
        Assert.DoesNotContain("GetRange(1, end - 1).ToArray", robotConnection, StringComparison.Ordinal);
        Assert.Contains("payload.AsSpan(0, Grobal2.DEFBLOCKSIZE)", robotMessage, StringComparison.Ordinal);
        Assert.DoesNotContain("payload[..Grobal2.DEFBLOCKSIZE]", robotMessage, StringComparison.Ordinal);
        Assert.Contains("payload.AsMemory(Grobal2.DEFBLOCKSIZE)", robotMessage, StringComparison.Ordinal);
        Assert.DoesNotContain("payload[Grobal2.DEFBLOCKSIZE..]", robotMessage, StringComparison.Ordinal);
        Assert.Contains("BinaryPrimitives.Read", ability, StringComparison.Ordinal);
        Assert.DoesNotContain("BitConverter.To", ability, StringComparison.Ordinal);
    }

    [Fact]
    public void ProtocolSpanEvidenceDocumentsMeasuredScopeAndPhaseTwoBoundary()
    {
        string root = FindRepositoryRoot();
        string decision = Read(root, "Architecture", "ADR", "ADR-0100-phase1-span-protocol-parsing.md");
        string report = Read(root, "Performance", "Baselines", "phase1-span-protocol-parsing-20260714.md");
        string todo = Read(root, "极致性能与统一假人架构改造TODO.md");

        Assert.Contains("39.81 μs", decision, StringComparison.Ordinal);
        Assert.Contains("112 KB", decision, StringComparison.Ordinal);
        Assert.Contains("剩余的 112 KB", decision, StringComparison.Ordinal);
        Assert.Contains("本项不代表 Phase 2 网络迁移完成", decision, StringComparison.Ordinal);
        Assert.Contains("1,000 组随机", report, StringComparison.Ordinal);
        Assert.Contains("分配约下降 76.3%", report, StringComparison.Ordinal);
        Assert.Contains("仍未完成且未勾选", report, StringComparison.Ordinal);
        Assert.Contains("- [x] 协议解析使用 `Span<T>`", todo, StringComparison.Ordinal);
        Assert.Contains("仍属于 Phase 2，未提前勾选", todo, StringComparison.Ordinal);
    }

    private static byte[] CreateFramedPacket()
    {
        var packet = new ClientPacket
        {
            Recog = 0x12345678,
            Ident = 301,
            Param = 41,
            Tag = 52,
            Series = 63
        };
        var raw = new byte[ClientPacket.PackSize + 24];
        packet.Write(raw);
        for (int index = ClientPacket.PackSize; index < raw.Length; index++)
        {
            raw[index] = (byte)index;
        }
        byte[] encoded = EDcode.EncodeBuffer(raw);
        var frame = new byte[encoded.Length + 3];
        frame[0] = (byte)'#';
        frame[1] = (byte)'1';
        encoded.CopyTo(frame, 2);
        frame[^1] = (byte)'!';
        return frame;
    }

    private static byte[] CreateRandomBytes(Random random, int length)
    {
        var bytes = new byte[length];
        random.NextBytes(bytes);
        return bytes;
    }

    private static void AssertRejected(byte[] source, Action<byte[]> mutate)
    {
        byte[] malformed = source.ToArray();
        mutate(malformed);
        Assert.False(RequestServerPacket.TryRead(malformed, out _));
    }

    private static int LegacyParse(byte[] frame, int iterations)
    {
        int checksum = 0;
        for (int index = 0; index < iterations; index++)
        {
            byte[] encoded = frame[2..^1];
            int decodedLength = 0;
            byte[] decoded = Misc.DecodeBuf(encoded, encoded.Length, ref decodedLength);
            ClientPacket packet = Packets.ToPacket<ClientPacket>(decoded);
            checksum += packet.Recog + packet.Ident;
        }
        return checksum;
    }

    private static int SpanParse(byte[] frame, int iterations)
    {
        int checksum = 0;
        for (int index = 0; index < iterations; index++)
        {
            Assert.True(EDcode.TryDecodePacket(frame.AsSpan(2, frame.Length - 3), out ClientPacket packet));
            checksum += packet.Recog + packet.Ident;
        }
        return checksum;
    }

    private static void AssertClientPacketEqual(ClientPacket expected, ClientPacket actual)
    {
        Assert.Equal(expected.Recog, actual.Recog);
        Assert.Equal(expected.Ident, actual.Ident);
        Assert.Equal(expected.Param, actual.Param);
        Assert.Equal(expected.Tag, actual.Tag);
        Assert.Equal(expected.Series, actual.Series);
        Assert.Equal(expected.UID, actual.UID);
        Assert.Equal(expected.Cmd, actual.Cmd);
        Assert.Equal(expected.X, actual.X);
        Assert.Equal(expected.Y, actual.Y);
        Assert.Equal(expected.Direct, actual.Direct);
        Assert.Equal(expected.IDLo, actual.IDLo);
        Assert.Equal(expected.Magic, actual.Magic);
        Assert.Equal(expected.IDHi, actual.IDHi);
        Assert.Equal(expected.Command, actual.Command);
        Assert.Equal(expected.Pos, actual.Pos);
        Assert.Equal(expected.Dir, actual.Dir);
        Assert.Equal(expected.WID, actual.WID);
    }

    private static string Read(string root, params string[] segments) =>
        File.ReadAllText(Path.Combine(new[] { root }.Concat(segments).ToArray()), Encoding.UTF8);

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
        {
            directory = directory.Parent;
        }
        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }
}
