using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Threading;
using SystemModule.Common;

namespace GameSvr.Scripting
{
    public static class ScriptRuntimeMetrics
    {
        private const int LatencyBucketCount = 96;
        private const int CountCounterIndex = LatencyBucketCount;
        private const int ExceptionCounterIndex = CountCounterIndex + 1;
        private const int TotalStopwatchTicksCounterIndex = ExceptionCounterIndex + 1;
        private const int TotalAllocatedBytesCounterIndex = TotalStopwatchTicksCounterIndex + 1;
        private const int EntryCounterCount = TotalAllocatedBytesCounterIndex + 1;
        private const int EntryShardCount = 8;
        private const double LatencyBucketGrowthFactor = 1.25;

        private sealed class Entry
        {
            public readonly string Key;
            public readonly StripedLongCounterSet Counters = new StripedLongCounterSet(EntryCounterCount, EntryShardCount);
            public long MaxStopwatchTicks;
            public long LastTicksUtc;

            public Entry(string key)
            {
                Key = key ?? string.Empty;
            }
        }

        public sealed class Snapshot
        {
            public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
            public double StopwatchFrequency { get; set; } = Stopwatch.Frequency;
            public EntrySnapshot Summary { get; set; } = new EntrySnapshot { Key = "summary" };
            public List<EntrySnapshot> Entries { get; set; } = new List<EntrySnapshot>();
        }

        public sealed class EntrySnapshot
        {
            public string Key { get; set; } = string.Empty;
            public long Count { get; set; }
            public long ExceptionCount { get; set; }
            public double ExceptionRate { get; set; }
            public double TotalMilliseconds { get; set; }
            public double AverageMilliseconds { get; set; }
            public double P99Milliseconds { get; set; }
            public double MaxMilliseconds { get; set; }
            public long TotalAllocatedBytes { get; set; }
            public double AverageAllocatedBytes { get; set; }
            public DateTime? LastAtUtc { get; set; }
        }

        private static readonly ConcurrentDictionary<string, Entry> Entries =
            new ConcurrentDictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        private static readonly object EntryAdmissionSync = new object();
        private static readonly long[] LatencyBucketUpperBoundsStopwatchTicks = BuildLatencyBucketUpperBounds();

        private static Timer _autoDumpTimer;
        private static int _regularEntryCount;
        private static int _autoDumpStarted;
        private static int _dumpInProgress;
        private static int _dirty;

        public static long GetTimestamp()
        {
            return Stopwatch.GetTimestamp();
        }

        public static long GetAllocatedBytesForCurrentThread()
        {
            return GC.GetAllocatedBytesForCurrentThread();
        }

        public static void RecordCSharpHandler(string hookKey, long elapsedStopwatchTicks)
        {
            RecordCSharpHandler(hookKey, elapsedStopwatchTicks, 0, exception: false);
        }

        public static void RecordCSharpHandler(string hookKey, long elapsedStopwatchTicks, long allocatedBytes, bool exception)
        {
            if (!(M2Share.g_Config?.ScriptsRuntimeMetricsEnabled ?? false))
            {
                return;
            }

            EnsureAutoDumpTimer();
            RecordCore("csharp/" + NormalizeLogicKeyOrPath(hookKey), elapsedStopwatchTicks, allocatedBytes, exception);
        }

        public static void RecordLegacyNpcPage(string npcFileName, string pageKey, long elapsedStopwatchTicks)
        {
            RecordLegacyNpcPage(npcFileName, pageKey, elapsedStopwatchTicks, 0, exception: false);
        }

        public static void RecordLegacyNpcPage(string npcFileName, string pageKey, long elapsedStopwatchTicks, long allocatedBytes, bool exception)
        {
            if (!(M2Share.g_Config?.ScriptsRuntimeMetricsEnabled ?? false))
            {
                return;
            }

            EnsureAutoDumpTimer();
            RecordCore(
                "legacy/npc-page/" + NormalizeLogicKeyOrPath($"NPCs/{npcFileName}/{pageKey}"),
                elapsedStopwatchTicks,
                allocatedBytes,
                exception);
        }

        public static void Clear()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(EntryAdmissionSync, 48, "GameSvr/Scripting/ScriptRuntimeMetrics.cs :: EntryAdmissionSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    Entries.Clear();
                    _regularEntryCount = 0;
                }
            }
            Interlocked.Exchange(ref _dirty, 0);
        }

        public static Snapshot CreateSnapshot()
        {
            var snapshot = new Snapshot
            {
                GeneratedAtUtc = DateTime.UtcNow,
                StopwatchFrequency = Stopwatch.Frequency
            };

            var items = Entries.Values.ToArray();
            snapshot.Entries = new List<EntrySnapshot>(items.Length);

            var frequency = Stopwatch.Frequency;
            if (frequency <= 0)
            {
                frequency = 1;
            }

            var bucketSnapshot = new long[LatencyBucketCount];
            var summaryBuckets = new long[LatencyBucketCount];
            long summaryCount = 0;
            long summaryExceptionCount = 0;
            long summaryTotalTicks = 0;
            long summaryMaxTicks = 0;
            long summaryAllocatedBytes = 0;
            long summaryLastTicksUtc = 0;

            for (var i = 0; i < items.Length; i++)
            {
                Array.Clear(bucketSnapshot, 0, bucketSnapshot.Length);
                var entry = items[i];
                for (var bucketIndex = 0; bucketIndex < LatencyBucketCount; bucketIndex++)
                {
                    var bucketCount = entry.Counters.Read(bucketIndex);
                    bucketSnapshot[bucketIndex] = bucketCount;
                    summaryBuckets[bucketIndex] += bucketCount;
                }

                var count = entry.Counters.Read(CountCounterIndex);
                var exceptionCount = entry.Counters.Read(ExceptionCounterIndex);
                var totalTicks = entry.Counters.Read(TotalStopwatchTicksCounterIndex);
                var maxTicks = Interlocked.Read(ref entry.MaxStopwatchTicks);
                var allocatedBytes = entry.Counters.Read(TotalAllocatedBytesCounterIndex);
                var lastTicksUtc = Interlocked.Read(ref entry.LastTicksUtc);

                snapshot.Entries.Add(CreateEntrySnapshot(
                    entry.Key,
                    count,
                    exceptionCount,
                    totalTicks,
                    maxTicks,
                    allocatedBytes,
                    lastTicksUtc,
                    bucketSnapshot,
                    frequency));

                summaryCount += count;
                summaryExceptionCount += exceptionCount;
                summaryTotalTicks += totalTicks;
                summaryAllocatedBytes += allocatedBytes;
                if (maxTicks > summaryMaxTicks)
                {
                    summaryMaxTicks = maxTicks;
                }
                if (lastTicksUtc > summaryLastTicksUtc)
                {
                    summaryLastTicksUtc = lastTicksUtc;
                }
            }

            snapshot.Summary = CreateEntrySnapshot(
                "summary",
                summaryCount,
                summaryExceptionCount,
                summaryTotalTicks,
                summaryMaxTicks,
                summaryAllocatedBytes,
                summaryLastTicksUtc,
                summaryBuckets,
                frequency);
            snapshot.Entries.Sort((a, b) => b.TotalMilliseconds.CompareTo(a.TotalMilliseconds));
            return snapshot;
        }

        public static bool DumpLatest(out string filePath, out int entryCount, out string error)
        {
            filePath = string.Empty;
            entryCount = 0;
            error = string.Empty;

            try
            {
                var dir = Path.Combine(".", "Logs", "Scripts");
                Directory.CreateDirectory(dir);

                filePath = Path.Combine(dir, "runtime-metrics-latest.json");
                var tempFilePath = filePath + ".tmp";

                var snapshot = CreateSnapshot();
                entryCount = snapshot.Entries.Count;

                var jsonOptions = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };

                var json = JsonSerializer.Serialize(snapshot, jsonOptions);
                File.WriteAllText(tempFilePath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                File.Move(tempFilePath, filePath, overwrite: true);

                Interlocked.Exchange(ref _dirty, 0);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static void RecordCore(string key, long elapsedStopwatchTicks, long allocatedBytes, bool exception)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return;
            }

            if (elapsedStopwatchTicks < 0)
            {
                elapsedStopwatchTicks = 0;
            }
            if (allocatedBytes < 0)
            {
                allocatedBytes = 0;
            }

            var normalizedKey = key.Trim();
            var maxKeys = M2Share.g_Config?.ScriptsRuntimeMetricsMaxKeys ?? 0;
            if (maxKeys < 0)
            {
                maxKeys = 0;
            }

            var entry = GetOrCreateEntry(normalizedKey, maxKeys);
            var latencyBucket = FindLatencyBucket(elapsedStopwatchTicks);

            entry.Counters.Increment(latencyBucket);
            entry.Counters.Increment(CountCounterIndex);
            if (exception)
            {
                entry.Counters.Increment(ExceptionCounterIndex);
            }
            entry.Counters.Add(TotalStopwatchTicksCounterIndex, elapsedStopwatchTicks);
            entry.Counters.Add(TotalAllocatedBytesCounterIndex, allocatedBytes);
            UpdateMaximum(ref entry.MaxStopwatchTicks, elapsedStopwatchTicks);
            Interlocked.Exchange(ref entry.LastTicksUtc, DateTime.UtcNow.Ticks);
            Volatile.Write(ref _dirty, 1);
        }

        private static Entry GetOrCreateEntry(string normalizedKey, int maxKeys)
        {
            if (Entries.TryGetValue(normalizedKey, out var existing))
            {
                return existing;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(EntryAdmissionSync, 48, "GameSvr/Scripting/ScriptRuntimeMetrics.cs :: EntryAdmissionSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (Entries.TryGetValue(normalizedKey, out existing))
                    {
                        return existing;
                    }

                    if (maxKeys > 0 && _regularEntryCount >= maxKeys)
                    {
                        if (Entries.TryGetValue("overflow", out var overflow))
                        {
                            return overflow;
                        }

                        overflow = new Entry("overflow");
                        Entries[overflow.Key] = overflow;
                        return overflow;
                    }

                    var entry = new Entry(normalizedKey);
                    Entries[normalizedKey] = entry;
                    _regularEntryCount++;
                    return entry;
                }
            }
        }
        private static EntrySnapshot CreateEntrySnapshot(
            string key,
            long count,
            long exceptionCount,
            long totalStopwatchTicks,
            long maxStopwatchTicks,
            long totalAllocatedBytes,
            long lastTicksUtc,
            IReadOnlyList<long> latencyBuckets,
            long frequency)
        {
            var totalMilliseconds = StopwatchTicksToMilliseconds(totalStopwatchTicks, frequency);
            return new EntrySnapshot
            {
                Key = key,
                Count = count,
                ExceptionCount = exceptionCount,
                ExceptionRate = count > 0 ? exceptionCount / (double)count : 0,
                TotalMilliseconds = totalMilliseconds,
                AverageMilliseconds = count > 0 ? totalMilliseconds / count : 0,
                P99Milliseconds = CalculateP99Milliseconds(latencyBuckets, maxStopwatchTicks, frequency),
                MaxMilliseconds = StopwatchTicksToMilliseconds(maxStopwatchTicks, frequency),
                TotalAllocatedBytes = totalAllocatedBytes,
                AverageAllocatedBytes = count > 0 ? totalAllocatedBytes / (double)count : 0,
                LastAtUtc = lastTicksUtc > 0 ? new DateTime(lastTicksUtc, DateTimeKind.Utc) : null
            };
        }

        private static double CalculateP99Milliseconds(IReadOnlyList<long> latencyBuckets, long maxStopwatchTicks, long frequency)
        {
            if (maxStopwatchTicks <= 0)
            {
                return 0;
            }

            long histogramCount = 0;
            for (var i = 0; i < latencyBuckets.Count; i++)
            {
                histogramCount += latencyBuckets[i];
            }
            if (histogramCount <= 0)
            {
                return 0;
            }

            var target = (long)Math.Ceiling(histogramCount * 0.99d);
            long cumulative = 0;
            for (var i = 0; i < latencyBuckets.Count; i++)
            {
                cumulative += latencyBuckets[i];
                if (cumulative < target)
                {
                    continue;
                }

                var upperBoundTicks = LatencyBucketUpperBoundsStopwatchTicks[i];
                if (upperBoundTicks == long.MaxValue)
                {
                    upperBoundTicks = maxStopwatchTicks;
                }
                return StopwatchTicksToMilliseconds(upperBoundTicks, frequency);
            }

            return StopwatchTicksToMilliseconds(maxStopwatchTicks, frequency);
        }

        private static double StopwatchTicksToMilliseconds(long stopwatchTicks, long frequency)
        {
            return stopwatchTicks <= 0 ? 0 : stopwatchTicks * 1000.0 / frequency;
        }

        private static int FindLatencyBucket(long elapsedStopwatchTicks)
        {
            var low = 0;
            var high = LatencyBucketUpperBoundsStopwatchTicks.Length - 1;
            while (low < high)
            {
                var middle = low + ((high - low) / 2);
                if (elapsedStopwatchTicks <= LatencyBucketUpperBoundsStopwatchTicks[middle])
                {
                    high = middle;
                }
                else
                {
                    low = middle + 1;
                }
            }

            return low;
        }

        private static long[] BuildLatencyBucketUpperBounds()
        {
            var bounds = new long[LatencyBucketCount];
            var frequency = Stopwatch.Frequency > 0 ? Stopwatch.Frequency : 1;
            var upperMicroseconds = 1.0d;
            long previous = 0;
            for (var i = 0; i < bounds.Length - 1; i++)
            {
                var ticks = (long)Math.Ceiling(upperMicroseconds * frequency / 1_000_000.0d);
                if (ticks <= previous)
                {
                    ticks = previous + 1;
                }

                bounds[i] = ticks;
                previous = ticks;
                upperMicroseconds *= LatencyBucketGrowthFactor;
            }

            bounds[^1] = long.MaxValue;
            return bounds;
        }

        private static void UpdateMaximum(ref long target, long value)
        {
            var current = Volatile.Read(ref target);
            while (value > current)
            {
                var observed = Interlocked.CompareExchange(ref target, value, current);
                if (observed == current)
                {
                    return;
                }

                current = observed;
            }
        }

        private static string NormalizeLogicKeyOrPath(string key)
        {
            if (LogicKey.TryNormalize(key, out var normalized))
            {
                return normalized;
            }

            return LogicKey.TryNormalizePath(key, out var normalizedPath)
                ? normalizedPath
                : string.Empty;
        }

        private static void EnsureAutoDumpTimer()
        {
            if (!(M2Share.g_Config?.ScriptsRuntimeMetricsEnabled ?? false))
            {
                return;
            }

            var seconds = M2Share.g_Config?.ScriptsRuntimeMetricsAutoDumpSeconds ?? 0;
            if (seconds <= 0)
            {
                return;
            }

            if (seconds < 5)
            {
                seconds = 5;
            }
            if (seconds > 3600)
            {
                seconds = 3600;
            }

            if (Interlocked.CompareExchange(ref _autoDumpStarted, 1, 0) != 0)
            {
                return;
            }

            _autoDumpTimer = new Timer(_ =>
            {
                try
                {
                    if (Volatile.Read(ref _dirty) == 0)
                    {
                        return;
                    }

                    if (Interlocked.CompareExchange(ref _dumpInProgress, 1, 0) != 0)
                    {
                        return;
                    }

                    DumpLatest(out string _, out int _, out string _);
                }
                finally
                {
                    Interlocked.Exchange(ref _dumpInProgress, 0);
                }
            }, null, TimeSpan.FromSeconds(seconds), TimeSpan.FromSeconds(seconds));
        }
    }
}
