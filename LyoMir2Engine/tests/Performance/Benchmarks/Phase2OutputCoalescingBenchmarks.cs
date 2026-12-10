using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using GameSvr.Simulation;
using SystemModule;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase2OutputCoalescingBenchmarks
{
    private const int StateCount = 64;
    private WorldClientOutput[] _states = null!;
    private WorldCommandBuffer _legacy = null!;
    private WorldCommandBuffer _coalescing = null!;
    private WorldOutputBatcher _batcher = null!;
    private Func<int, SharedGateSendBatch, bool> _consumeShared = null!;
    private int _stateIndex;
    private int _fallbackBytes;

    [GlobalSetup]
    public void Setup()
    {
        _states = Enumerable.Range(0, StateCount)
            .Select(index => CreateOutput((ushort)index))
            .ToArray();
        _legacy = new WorldCommandBuffer(1, 1, 4096, outputCoalescingEnabled: false);
        _coalescing = new WorldCommandBuffer(1, 1, 4096, outputCoalescingEnabled: true, 50);
        _batcher = new WorldOutputBatcher(4096, 8);
        _consumeShared = ConsumeShared;
        _legacy.TryEnqueueClientOutput(1, 1, _states[0]);
        _coalescing.TryEnqueueClientOutput(1, 1, _states[0]);

        LegacyRejectedThenSynchronousFallback();
        CoalescedInFixedOutputSlot();
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _legacy.Dispose();
        _coalescing.Dispose();
        _batcher.Dispose();
    }

    [Benchmark(Baseline = true)]
    public int LegacyRejectedThenSynchronousFallback()
    {
        WorldClientOutput output = NextState();
        if (_legacy.TryEnqueueClientOutput(2, 1, output))
        {
            throw new InvalidOperationException("Legacy full buffer unexpectedly accepted output.");
        }

        _batcher.ExecuteSingle(1, output, _consumeShared);
        return _fallbackBytes;
    }

    [Benchmark]
    public long CoalescedInFixedOutputSlot()
    {
        WorldClientOutput output = NextState();
        if (!_coalescing.TryEnqueueClientOutput(2, 1, output))
        {
            throw new InvalidOperationException("Coalescing buffer unexpectedly rejected output.");
        }

        return _coalescing.CoalescedOutputCount + _coalescing.QueuedOutputBytes;
    }

    private WorldClientOutput NextState()
    {
        int index = Interlocked.Increment(ref _stateIndex) & (StateCount - 1);
        return _states[index];
    }

    private bool ConsumeShared(int gateIndex, SharedGateSendBatch batch)
    {
        _fallbackBytes = batch.SendLength + gateIndex;
        batch.Dispose();
        return true;
    }

    private static WorldClientOutput CreateOutput(ushort marker)
    {
        var body = new byte[ClientPacket.PackSize + 32];
        new ClientPacket
        {
            Recog = 7001,
            Ident = Grobal2.SM_WALK,
            Param = marker
        }.Write(body);
        var payload = new SharedWorldOutputPayload(Grobal2.SM_WALK, 7001, body);
        return new WorldClientOutput(9001, 77, payload);
    }
}
