using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using SystemModule;
using GameSvr.Transport;
using SystemModule.Packages;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase2EnvelopeCopyBenchmarks
{
    private PacketHeader _header = null!;
    private ClientPacket _packet = null!;
    private byte[] _payload = null!;

    [GlobalSetup]
    public void Setup()
    {
        _payload = Enumerable.Range(0, 256).Select(static value => (byte)value).ToArray();
        _header = new PacketHeader
        {
            PacketCode = Grobal2.RUNGATECODE,
            Socket = 12345,
            SocketIdx = 17,
            Ident = Grobal2.GM_DATA,
            UserIndex = 31,
            PackLength = ClientPacket.PackSize + _payload.Length
        };
        _packet = new ClientPacket
        {
            Recog = 0x12345678,
            Ident = 301,
            Param = 41,
            Tag = 52,
            Series = 63
        };
    }

    [Benchmark(Baseline = true)]
    public byte[] LegacyStreamAndFinalArray()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(PacketHeader.PacketSize + Math.Abs(_header.PackLength));
        writer.Write(_header.GetBuffer());
        writer.Write(_packet.GetBuffer());
        writer.Write(_payload);
        stream.Seek(0, SeekOrigin.Begin);
        var result = new byte[stream.Length];
        stream.ReadExactly(result);
        return result;
    }

    [Benchmark]
    public byte[] DirectProductionEnvelope() =>
        GateOutputEnvelope.Create(_header, _packet, _payload);
}

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase2CallbackCopyBenchmarks
{
    private byte[] _callback = null!;

    [GlobalSetup]
    public void Setup()
    {
        byte[] payload = GC.AllocateUninitializedArray<byte>(4092);
        new PacketHeader
        {
            PacketCode = Grobal2.RUNGATECODE,
            Ident = Grobal2.GM_TEST,
            PackLength = payload.Length - PacketHeader.PacketSize
        }.Write(payload);
        _callback = InternalGatewayFrameCodec.CreateOwnedFrame(payload);
    }

    [Benchmark(Baseline = true)]
    public int LegacyCallbackCloneThenParse()
    {
        byte[] owned = GC.AllocateUninitializedArray<byte>(_callback.Length);
        _callback.CopyTo(owned, 0);
        InternalGatewayFrameCodec.TryReadFrame(owned, out ReadOnlySpan<byte> payload, out _);
        return PacketHeader.Read(payload).PackLength;
    }

    [Benchmark]
    public int BorrowedSpanDirectParse()
    {
        InternalGatewayFrameCodec.TryReadFrame(_callback, out ReadOnlySpan<byte> payload, out _);
        return PacketHeader.Read(payload).PackLength;
    }
}

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase2InternalFramingSendBenchmarks
{
    private byte[] _logicalFrame = null!;

    [GlobalSetup]
    public void Setup()
    {
        const int bodyLength = 256;
        _logicalFrame = GC.AllocateUninitializedArray<byte>(PacketHeader.PacketSize + bodyLength);
        new PacketHeader
        {
            PacketCode = Grobal2.RUNGATECODE,
            Ident = Grobal2.GM_DATA,
            PackLength = bodyLength
        }.Write(_logicalFrame);
    }

    [Benchmark(Baseline = true)]
    public byte[] LegacyReuseOwnedLogicalFrame() => _logicalFrame;

    [Benchmark]
    public byte[] LengthPrefixedOwnedTransportFrame() =>
        InternalGatewayFrameCodec.CreateOwnedFrame(_logicalFrame);
}

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase2InternalFramingParseBenchmarks
{
    private byte[] _logicalFrame = null!;
    private byte[] _transportFrame = null!;

    [GlobalSetup]
    public void Setup()
    {
        const int bodyLength = 256;
        _logicalFrame = GC.AllocateUninitializedArray<byte>(PacketHeader.PacketSize + bodyLength);
        new PacketHeader
        {
            PacketCode = Grobal2.RUNGATECODE,
            Ident = Grobal2.GM_DATA,
            PackLength = bodyLength
        }.Write(_logicalFrame);
        _transportFrame = InternalGatewayFrameCodec.CreateOwnedFrame(_logicalFrame);
    }

    [Benchmark(Baseline = true)]
    public int LegacyLogicalFrameParse() => PacketHeader.Read(_logicalFrame).PackLength;

    [Benchmark]
    public int LengthPrefixedTransportFrameParse()
    {
        InternalGatewayFrameCodec.TryReadFrame(
            _transportFrame,
            out ReadOnlySpan<byte> payload,
            out _);
        return PacketHeader.Read(payload).PackLength;
    }
}
