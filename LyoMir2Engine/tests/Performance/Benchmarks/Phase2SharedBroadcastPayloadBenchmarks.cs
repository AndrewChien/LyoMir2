using System.Buffers;
using System.Buffers.Binary;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using GameSvr.Simulation;
using SystemModule;
using SystemModule.Packages;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase2SharedBroadcastPayloadBenchmarks
{
    private const int ObserverCount = 256;
    private const int MessageBytes = 256;
    private byte[] _body = null!;
    private byte[] _legacyWire = null!;
    private WorldClientOutput[] _outputs = null!;

    [GlobalSetup]
    public void Setup()
    {
        _body = new byte[ClientPacket.PackSize + MessageBytes];
        BinaryPrimitives.WriteUInt16LittleEndian(_body.AsSpan(4), 701);
        for (int index = ClientPacket.PackSize; index < _body.Length; index++)
        {
            _body[index] = (byte)(index * 31);
        }

        var payload = new SharedWorldOutputPayload(701, _body);
        _outputs = Enumerable.Range(0, ObserverCount)
            .Select(index => new WorldClientOutput(
                10_000 + index,
                (ushort)index,
                payload))
            .ToArray();
        _legacyWire = new byte[
            sizeof(int) + ObserverCount * (PacketHeader.PacketSize + _body.Length)];

        _ = LegacyPerObserverBodyCopy();
        _ = SharedReadonlyScatterGather();
    }

    [Benchmark(Baseline = true)]
    public int LegacyPerObserverBodyCopy()
    {
        BinaryPrimitives.WriteInt32LittleEndian(
            _legacyWire,
            _legacyWire.Length - sizeof(int));
        int offset = sizeof(int);
        for (int index = 0; index < _outputs.Length; index++)
        {
            WorldClientOutput output = _outputs[index];
            Span<byte> header = _legacyWire.AsSpan(offset, PacketHeader.PacketSize);
            BinaryPrimitives.WriteUInt32LittleEndian(header, Grobal2.RUNGATECODE);
            BinaryPrimitives.WriteInt32LittleEndian(header[4..], output.Socket);
            BinaryPrimitives.WriteUInt16LittleEndian(header[8..], output.SocketIndex);
            BinaryPrimitives.WriteUInt16LittleEndian(header[10..], Grobal2.GM_DATA);
            BinaryPrimitives.WriteInt32LittleEndian(header[12..], 0);
            BinaryPrimitives.WriteInt32LittleEndian(header[16..], _body.Length);
            _body.CopyTo(_legacyWire, offset + PacketHeader.PacketSize);
            offset += PacketHeader.PacketSize + _body.Length;
        }
        return offset + _legacyWire[^1];
    }

    [Benchmark]
    public int SharedReadonlyScatterGather()
    {
        using SharedGateSendBatch batch = SharedGateSendBatch.Create(
            _outputs,
            ArrayPool<byte>.Shared,
            ArrayPool<WorldClientOutput>.Shared);
        return batch.SendLength + batch.OutputCount + batch[1].Count;
    }
}
