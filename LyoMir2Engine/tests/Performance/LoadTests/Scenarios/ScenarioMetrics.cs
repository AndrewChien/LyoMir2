using System.Diagnostics;

namespace Performance.LoadTests.Scenarios;

internal sealed record ScenarioMetrics(
    double TicksPerSecond,
    double OperationsPerSecond,
    int EntityCount,
    double TickP50Milliseconds,
    double TickP95Milliseconds,
    double TickP99Milliseconds,
    double TickP999Milliseconds,
    double CpuPercent,
    long AllocatedBytes,
    int Gen0Collections,
    int Gen1Collections,
    int Gen2Collections,
    long LockContentions,
    int MaxQueueDepth,
    double DatabaseLatencyP50Milliseconds,
    double DatabaseLatencyP95Milliseconds,
    double DatabaseLatencyP99Milliseconds);

internal sealed class ScenarioMetricsCollector
{
    private readonly double[] _tickMilliseconds;
    private readonly List<double> _databaseLatencyMilliseconds = [];
    private int _tickCount;
    private int _maxQueueDepth;

    public ScenarioMetricsCollector(int expectedTicks)
    {
        _tickMilliseconds = new double[expectedTicks];
    }

    public static long GetTimestamp() => Stopwatch.GetTimestamp();

    public void RecordTick(long startedTimestamp)
    {
        if (_tickCount < _tickMilliseconds.Length)
        {
            _tickMilliseconds[_tickCount++] = Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds;
        }
    }

    public void RecordDatabaseLatency(long startedTimestamp)
    {
        _databaseLatencyMilliseconds.Add(Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds);
    }

    public void ObserveQueueDepth(int depth)
    {
        if (depth > _maxQueueDepth)
        {
            _maxQueueDepth = depth;
        }
    }

    public ScenarioMetrics Build(
        int entityCount,
        int ticks,
        long operations,
        TimeSpan elapsed,
        TimeSpan processCpuDelta,
        long allocatedBytes,
        int gen0Collections,
        int gen1Collections,
        int gen2Collections,
        long lockContentions)
    {
        double[] ticksCopy = _tickMilliseconds.AsSpan(0, _tickCount).ToArray();
        Array.Sort(ticksCopy);
        double[] databaseCopy = _databaseLatencyMilliseconds.ToArray();
        Array.Sort(databaseCopy);
        double seconds = Math.Max(elapsed.TotalSeconds, double.Epsilon);
        double cpuPercent = processCpuDelta.TotalSeconds / seconds / Environment.ProcessorCount * 100d;

        return new ScenarioMetrics(
            ticks / seconds,
            operations / seconds,
            entityCount,
            Percentile(ticksCopy, 0.50),
            Percentile(ticksCopy, 0.95),
            Percentile(ticksCopy, 0.99),
            Percentile(ticksCopy, 0.999),
            cpuPercent,
            allocatedBytes,
            gen0Collections,
            gen1Collections,
            gen2Collections,
            lockContentions,
            _maxQueueDepth,
            Percentile(databaseCopy, 0.50),
            Percentile(databaseCopy, 0.95),
            Percentile(databaseCopy, 0.99));
    }

    private static double Percentile(double[] sortedValues, double percentile)
    {
        if (sortedValues.Length == 0)
        {
            return 0;
        }

        int index = (int)Math.Ceiling(percentile * sortedValues.Length) - 1;
        return sortedValues[Math.Clamp(index, 0, sortedValues.Length - 1)];
    }
}
