using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using GameSvr.Transport;
using SystemModule.Packages;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase2PooledReceiveStateMachineBenchmarks
{
    private const int PayloadLength = 16 * 1024;
    private const int CallbackLength = 1024;
    private byte[] _frame = null!;
    private InternalGatewayReceiveStateMachine _stateMachine = null!;
    private InternalGatewayPayloadHandler _payloadHandler = null!;
    private int _checksum;

    [GlobalSetup]
    public void Setup()
    {
        byte[] payload = new byte[PayloadLength];
        for (int i = 0; i < payload.Length; i++)
        {
            payload[i] = (byte)(i * 31);
        }
        _frame = InternalGatewayFrameCodec.CreateOwnedFrame(payload);
        _stateMachine = new InternalGatewayReceiveStateMachine();
        _payloadHandler = AcceptPayload;

        PooledBorrowedStateMachine();
        _stateMachine.Reset();
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _stateMachine.Dispose();
    }

    [Benchmark(Baseline = true)]
    public int LegacyOwnedDatagramAndExactFragmentMerge()
    {
        byte[]? remainder = null;
        int checksum = 0;
        for (int offset = 0; offset < _frame.Length; offset += CallbackLength)
        {
            int length = Math.Min(CallbackLength, _frame.Length - offset);
            byte[] datagram = _frame.AsSpan(offset, length).ToArray();
            byte[] working;
            if (remainder == null)
            {
                working = datagram;
            }
            else
            {
                working = new byte[remainder.Length + datagram.Length];
                remainder.CopyTo(working, 0);
                datagram.CopyTo(working, remainder.Length);
            }

            InternalGatewayFrameReadStatus status = InternalGatewayFrameCodec.TryReadFrame(
                working,
                out ReadOnlySpan<byte> payload,
                out _);
            if (status == InternalGatewayFrameReadStatus.Complete)
            {
                checksum = payload[0] + payload[^1] + payload.Length;
                remainder = null;
            }
            else
            {
                remainder = working;
            }
        }

        return checksum;
    }

    [Benchmark]
    public int PooledBorrowedStateMachine()
    {
        _stateMachine.Reset();
        _checksum = 0;
        for (int offset = 0; offset < _frame.Length; offset += CallbackLength)
        {
            int length = Math.Min(CallbackLength, _frame.Length - offset);
            _stateMachine.Append(_frame.AsSpan(offset, length), _payloadHandler);
        }
        return _checksum;
    }

    private bool AcceptPayload(ReadOnlySpan<byte> payload)
    {
        _checksum = payload[0] + payload[^1] + payload.Length;
        return true;
    }
}
