using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using GameSvr.Simulation;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase3MapShardWorkStealingEvaluationBenchmarks
{
    private MapShardLoadObservation[] _balanced = null!;
    private MapShardLoadObservation[] _skewed = null!;

    [GlobalSetup]
    public void Setup()
    {
        _balanced = Enumerable.Range(0, 64)
            .Select(index => new MapShardLoadObservation($"balanced-{index:D2}", index % 4, 64, 100d))
            .ToArray();
        _skewed = Enumerable.Range(0, 64)
            .Select(index => new MapShardLoadObservation(
                $"skewed-{index:D2}",
                index < 32 ? 0 : 1 + ((index - 32) % 3),
                64,
                index < 32 ? 140d : 60d))
            .ToArray();
    }

    [Benchmark(Baseline = true)]
    public double LegacyMaximumWorkerLoadOnly()
    {
        Span<double> workers = stackalloc double[4];
        for (int index = 0; index < _balanced.Length; index++)
        {
            MapShardLoadObservation observation = _balanced[index];
            workers[observation.WorkerIndex] += observation.BusyMilliseconds;
        }
        double maximum = 0d;
        for (int index = 0; index < workers.Length; index++)
        {
            maximum = Math.Max(maximum, workers[index]);
        }
        return maximum;
    }

    [Benchmark]
    public double EvaluateBalancedWindow()
    {
        return MapShardWorkStealingPolicy.Evaluate(4, _balanced).WorkerImbalanceRatio;
    }

    [Benchmark]
    public double EvaluateSkewedWindow()
    {
        return MapShardWorkStealingPolicy.Evaluate(4, _skewed).WorkerImbalanceRatio;
    }
}