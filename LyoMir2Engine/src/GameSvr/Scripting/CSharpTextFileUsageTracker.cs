using System.Collections.Concurrent;

namespace GameSvr.Scripting
{
    public static class CSharpTextFileUsageTracker
    {
        public sealed class Snapshot
        {
            public string Key { get; set; } = string.Empty;
            public string Source { get; set; } = string.Empty;
            public long Count { get; set; }
            public int LineCount { get; set; }
        }

        private sealed class Entry
        {
            public Entry(string key, string source, int lineCount)
            {
                Key = key;
                Source = source;
                LineCount = lineCount;
            }

            public string Key { get; }
            public string Source { get; }
            public int LineCount { get; }
            public long Count;
        }

        private static readonly ConcurrentDictionary<string, Entry> Entries =
            new ConcurrentDictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);

        public static void Clear()
        {
            Entries.Clear();
        }

        public static void Record(string key, string source, int lineCount)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return;
            }

            var sourceText = string.IsNullOrWhiteSpace(source) ? "unknown" : source.Trim();
            var entryKey = key.Trim() + "|" + sourceText;
            var entry = Entries.GetOrAdd(entryKey, _ => new Entry(key.Trim(), sourceText, Math.Max(0, lineCount)));
            Interlocked.Increment(ref entry.Count);
        }

        public static IReadOnlyList<Snapshot> GetSnapshots()
        {
            var items = new List<Snapshot>();
            foreach (var entry in Entries.Values)
            {
                items.Add(new Snapshot
                {
                    Key = entry.Key,
                    Source = entry.Source,
                    Count = Interlocked.Read(ref entry.Count),
                    LineCount = entry.LineCount
                });
            }

            items.Sort((a, b) =>
            {
                var keyCompare = string.CompareOrdinal(a.Key, b.Key);
                return keyCompare != 0 ? keyCompare : string.CompareOrdinal(a.Source, b.Source);
            });
            return items;
        }
    }
}
