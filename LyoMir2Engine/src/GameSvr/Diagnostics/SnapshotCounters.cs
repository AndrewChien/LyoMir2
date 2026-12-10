using SystemModule.Common;

namespace GameSvr;

internal static class SnapshotCounters
{
    private static readonly StripedLongCounterSet Counters = new(GameServerMetrics.SnapshotCounterCount, 8);

    public static void Increment(int index)
    {
        Counters.Increment(index);
    }

    public static void Add(int index, long value)
    {
        Counters.Add(index, value);
    }

    public static long Read(int index)
    {
        return Counters.Read(index);
    }
}
