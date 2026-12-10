using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using SystemModule;
using GameSvr.Transport;
using SystemModule.Packages;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase2DirectSpanPacketParserBenchmarks
{
    private const int PacketCount = 64;
    private const int BodyLength = 256;
    private byte[] _payload = null!;
    private InternalGatewayPacketHandler _handler = null!;
    private int _checksum;

    [GlobalSetup]
    public void Setup()
    {
        _payload = new byte[PacketCount * (PacketHeader.PacketSize + BodyLength)];
        for (int packetIndex = 0; packetIndex < PacketCount; packetIndex++)
        {
            int offset = packetIndex * (PacketHeader.PacketSize + BodyLength);
            var header = new PacketHeader
            {
                PacketCode = Grobal2.RUNGATECODE,
                Socket = packetIndex + 1,
                SocketIdx = (ushort)packetIndex,
                Ident = Grobal2.GM_DATA,
                UserIndex = packetIndex + 100,
                PackLength = BodyLength
            };
            header.Write(_payload.AsSpan(offset, PacketHeader.PacketSize));
            Span<byte> body = _payload.AsSpan(offset + PacketHeader.PacketSize, BodyLength);
            for (int i = 0; i < body.Length; i++)
            {
                body[i] = (byte)(packetIndex * 31 + i);
            }
        }
        _handler = ConsumeBorrowedPacket;

        _ = LegacyClassHeaderAndPerPacketBodyArray();
        _ = DirectSpanValueParser();
    }

    [Benchmark(Baseline = true)]
    public int LegacyClassHeaderAndPerPacketBodyArray()
    {
        int offset = 0;
        while (_payload.Length - offset >= PacketHeader.PacketSize)
        {
            PacketHeader header = PacketHeader.Read(_payload.AsSpan(offset));
            if (header.PacketCode != Grobal2.RUNGATECODE || header.PackLength == int.MinValue)
            {
                return -1;
            }
            int frameLength = PacketHeader.PacketSize + Math.Abs(header.PackLength);
            if (frameLength > _payload.Length - offset)
            {
                return -1;
            }
            offset += frameLength;
        }
        if (offset != _payload.Length)
        {
            return -1;
        }

        int checksum = 0;
        offset = 0;
        while (offset < _payload.Length)
        {
            PacketHeader header = PacketHeader.Read(_payload.AsSpan(offset));
            int bodyLength = Math.Abs(header.PackLength);
            byte[] body = _payload.AsSpan(
                offset + PacketHeader.PacketSize,
                bodyLength).ToArray();
            checksum = unchecked(checksum + header.Socket + body[0] + body[^1] + body.Length);
            offset += PacketHeader.PacketSize + bodyLength;
        }
        return checksum;
    }

    [Benchmark]
    public int DirectSpanValueParser()
    {
        _checksum = 0;
        InternalGatewayPacketParseStatus status =
            InternalGatewayLogicalPacketParser.Consume(_payload, _handler);
        return status == InternalGatewayPacketParseStatus.Complete
            ? _checksum
            : -1;
    }

    private bool ConsumeBorrowedPacket(
        InternalGatewayPacketHeader header,
        ReadOnlySpan<byte> body)
    {
        _checksum = unchecked(
            _checksum + header.Socket + body[0] + body[^1] + body.Length);
        return true;
    }
}
