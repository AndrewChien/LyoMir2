using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using SystemModule;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class ProtocolSpanBenchmarks
{
    private const int ParsesPerOperation = 1024;

    private byte[] _frame = null!;

    [GlobalSetup]
    public void Setup()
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
        _frame = new byte[encoded.Length + 3];
        _frame[0] = (byte)'#';
        _frame[1] = (byte)'1';
        encoded.CopyTo(_frame, 2);
        _frame[^1] = (byte)'!';
    }

    [Benchmark(Baseline = true)]
    public int LegacySliceDecodePacket()
    {
        int checksum = 0;
        for (int index = 0; index < ParsesPerOperation; index++)
        {
            byte[] encoded = _frame[2..^1];
            int decodedLength = 0;
            byte[] decoded = Misc.DecodeBuf(encoded, encoded.Length, ref decodedLength);
            ClientPacket packet = Packets.ToPacket<ClientPacket>(decoded);
            checksum += packet.Recog + packet.Ident;
        }
        return checksum;
    }

    [Benchmark]
    public int SpanDecodePacket()
    {
        int checksum = 0;
        for (int index = 0; index < ParsesPerOperation; index++)
        {
            EDcode.TryDecodePacket(
                _frame.AsSpan(2, _frame.Length - 3),
                out ClientPacket packet);
            checksum += packet.Recog + packet.Ident;
        }
        return checksum;
    }
}
