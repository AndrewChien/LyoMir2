using SystemModule.Common;

namespace GameSvr.Scripting
{
    internal enum ScriptCacheArea
    {
        CompileResult,
        Symbol,
        SyntaxTree,
        Label,
        Variable
    }

    internal sealed class ScriptCacheAreaSnapshot
    {
        public long Hits { get; init; }
        public long Misses { get; init; }
        public long Evictions { get; init; }
        public long Invalidations { get; init; }
    }

    internal sealed class ScriptCacheSnapshot
    {
        public IReadOnlyDictionary<string, ScriptCacheAreaSnapshot> Areas { get; init; }
            = new Dictionary<string, ScriptCacheAreaSnapshot>(StringComparer.Ordinal);

        public long CompileSkipped { get; init; }
    }

    internal static class ScriptCacheMetrics
    {
        private static readonly int AreaCount = Enum.GetValues(typeof(ScriptCacheArea)).Length;
        private static readonly int MissesOffset = AreaCount;
        private static readonly int EvictionsOffset = AreaCount * 2;
        private static readonly int InvalidationsOffset = AreaCount * 3;
        private static readonly int CompileSkippedIndex = AreaCount * 4;
        private static readonly StripedLongCounterSet Counters = new(CompileSkippedIndex + 1);

        public static void RecordHit(ScriptCacheArea area)
        {
            Counters.Increment((int)area);
        }

        public static void RecordMiss(ScriptCacheArea area)
        {
            Counters.Increment(MissesOffset + (int)area);
        }

        public static void RecordEvictions(ScriptCacheArea area, int count)
        {
            if (count > 0)
            {
                Counters.Add(EvictionsOffset + (int)area, count);
            }
        }

        public static void RecordInvalidation(ScriptCacheArea area)
        {
            Counters.Increment(InvalidationsOffset + (int)area);
        }

        public static void RecordCompileSkipped()
        {
            Counters.Increment(CompileSkippedIndex);
        }

        public static ScriptCacheSnapshot Snapshot()
        {
            var areas = new Dictionary<string, ScriptCacheAreaSnapshot>(StringComparer.Ordinal);
            foreach (ScriptCacheArea area in Enum.GetValues(typeof(ScriptCacheArea)))
            {
                var index = (int)area;
                areas[area.ToString()] = new ScriptCacheAreaSnapshot
                {
                    Hits = Counters.Read(index),
                    Misses = Counters.Read(MissesOffset + index),
                    Evictions = Counters.Read(EvictionsOffset + index),
                    Invalidations = Counters.Read(InvalidationsOffset + index)
                };
            }

            return new ScriptCacheSnapshot
            {
                Areas = areas,
                CompileSkipped = Counters.Read(CompileSkippedIndex)
            };
        }

        internal static void ResetForTests()
        {
            Counters.Reset();
        }
    }
}
