using System.Diagnostics;

namespace Performance.LoadTests.Scenarios;

internal interface ILoadScenario
{
    string Id { get; }

    string Name { get; }

    int DefaultActors { get; }

    int DefaultTicks { get; }

    ScenarioResult Run(ScenarioRunOptions options);
}

internal readonly record struct ScenarioRunOptions(int Actors, int Ticks, int Seed);

internal readonly record struct ScenarioResult(
    string ScenarioId,
    string Name,
    int Actors,
    int Ticks,
    long Operations,
    TimeSpan Elapsed,
    ulong StateHash,
    ScenarioMetrics Metrics);

internal abstract class LoadScenarioBase : ILoadScenario
{
    public abstract string Id { get; }

    public abstract string Name { get; }

    public abstract int DefaultActors { get; }

    public abstract int DefaultTicks { get; }

    public ScenarioResult Run(ScenarioRunOptions options)
    {
        if (options.Actors <= 0 || options.Ticks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "actors 和 ticks 必须大于零。");
        }

        ScenarioMetricsCollector collector = new(options.Ticks);
        using Process process = Process.GetCurrentProcess();
        TimeSpan cpuBefore = process.TotalProcessorTime;
        long allocatedBefore = GC.GetTotalAllocatedBytes(false);
        int gen0Before = GC.CollectionCount(0);
        int gen1Before = GC.CollectionCount(1);
        int gen2Before = GC.CollectionCount(2);
        long contentionBefore = Monitor.LockContentionCount;
        Stopwatch stopwatch = Stopwatch.StartNew();
        (long operations, ulong stateHash) = Execute(options, collector);
        stopwatch.Stop();
        process.Refresh();

        ScenarioMetrics metrics = collector.Build(
            options.Actors,
            options.Ticks,
            operations,
            stopwatch.Elapsed,
            process.TotalProcessorTime - cpuBefore,
            GC.GetTotalAllocatedBytes(false) - allocatedBefore,
            GC.CollectionCount(0) - gen0Before,
            GC.CollectionCount(1) - gen1Before,
            GC.CollectionCount(2) - gen2Before,
            Monitor.LockContentionCount - contentionBefore);
        return new ScenarioResult(Id, Name, options.Actors, options.Ticks, operations, stopwatch.Elapsed, stateHash, metrics);
    }

    protected abstract (long Operations, ulong StateHash) Execute(
        ScenarioRunOptions options,
        ScenarioMetricsCollector metrics);
}

internal static class StateHasher
{
    private const ulong OffsetBasis = 14695981039346656037UL;
    private const ulong Prime = 1099511628211UL;

    public static ulong Start => OffsetBasis;

    public static ulong Add(ulong hash, int value)
    {
        hash ^= unchecked((uint)value);
        return hash * Prime;
    }

    public static ulong Add(ulong hash, long value)
    {
        hash = Add(hash, unchecked((int)value));
        return Add(hash, unchecked((int)(value >> 32)));
    }
}
