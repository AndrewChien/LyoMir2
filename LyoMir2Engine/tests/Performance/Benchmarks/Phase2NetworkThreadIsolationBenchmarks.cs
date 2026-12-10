using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using GameSvr;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase2NetworkThreadIsolationBenchmarks
{
    private const int Operations = 64;
    private readonly byte[] _callback = Enumerable.Range(0, 1024)
        .Select(static value => (byte)(value * 31))
        .ToArray();
    private readonly ReceiveTarget _target = new();
    private GameGateReceiveQueue<ReceiveTarget> _queue = null!;

    [GlobalSetup]
    public void Setup()
    {
        _queue = new GameGateReceiveQueue<ReceiveTarget>(
            static (target, data) => target.Receive(data),
            static (target, reason) => target.Disconnect(reason),
            capacity: 128);
        DirectBorrowedCallbackDispatch();
        PooledQueuedWorkerRoundTrip();
    }

    [GlobalCleanup]
    public void Cleanup() => _queue.Stop();

    [Benchmark(Baseline = true, OperationsPerInvoke = Operations)]
    public int DirectBorrowedCallbackDispatch()
    {
        for (int index = 0; index < Operations; index++)
        {
            _target.Receive(_callback);
        }
        return _target.Checksum;
    }

    [Benchmark(OperationsPerInvoke = Operations)]
    public int PooledQueuedWorkerRoundTrip()
    {
        for (int index = 0; index < Operations; index++)
        {
            if (!_queue.TryEnqueue(_target, _callback)
                || !_queue.ProcessOneForValidation())
            {
                throw new InvalidOperationException("Receive queue round trip failed.");
            }
        }
        return _target.Checksum;
    }

    private sealed class ReceiveTarget
    {
        internal int Checksum { get; private set; }

        internal void Receive(ReadOnlySpan<byte> data) =>
            Checksum = unchecked(Checksum + data[0] + data[^1]);

        internal void Disconnect(string reason) =>
            throw new InvalidOperationException(reason);
    }
}
