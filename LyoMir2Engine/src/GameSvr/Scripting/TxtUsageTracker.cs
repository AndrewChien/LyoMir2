using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace GameSvr.Scripting
{
    public static class TxtUsageTracker
    {
        private sealed class Entry
        {
            public readonly string Key;
            public readonly string RelativePath;

            public long ReadCount;
            public long DispatchCount;

            public long LastReadTicksUtc;
            public long LastDispatchTicksUtc;

            public readonly Dictionary<string, long> ReadSources = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, long> DispatchSources = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            public readonly object Gate = new object();

            public Entry(string key, string relativePath)
            {
                Key = key;
                RelativePath = relativePath;
            }
        }

        public sealed class Snapshot
        {
            public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
            public string EnvirRoot { get; set; } = string.Empty;
            public List<EntrySnapshot> Entries { get; set; } = new List<EntrySnapshot>();
        }

        public sealed class EntrySnapshot
        {
            public string Key { get; set; } = string.Empty;
            public string RelativePath { get; set; } = string.Empty;
            public long ReadCount { get; set; }
            public long DispatchCount { get; set; }
            public DateTime? LastReadAtUtc { get; set; }
            public DateTime? LastDispatchAtUtc { get; set; }
            public List<SourceSnapshot> ReadSources { get; set; } = new List<SourceSnapshot>();
            public List<SourceSnapshot> DispatchSources { get; set; } = new List<SourceSnapshot>();
        }

        public sealed class SourceSnapshot
        {
            public string Source { get; set; } = string.Empty;
            public long Count { get; set; }
        }

        public sealed class ForbiddenTxtDiagnosticSnapshot
        {
            public string Operation { get; set; } = string.Empty;
            public string Key { get; set; } = string.Empty;
            public string Source { get; set; } = string.Empty;
        }

        private static readonly ConcurrentDictionary<string, Entry> Entries =
            new ConcurrentDictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        private static readonly ConcurrentDictionary<string, byte> ForbiddenTxtDiagnostics =
            new ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase);
        private static readonly string[] ScriptTxtPathPrefixes =
        {
            "mapquest_def/",
            "market_def/",
            "npc_def/",
            "robot_def/",
            "monitems/"
        };

        private static Timer _autoDumpTimer;
        private static int _autoDumpStarted;
        private static int _dumpInProgress;
        private static int _dirty;

        public static void RecordRead(string path, string source)
        {
            if (!TryGetRelativeEnvirPath(path, out var relativePath))
            {
                return;
            }

            ReportForbiddenTxtScriptUsage(relativePath, source, isDispatch: false);

            if (!(M2Share.g_Config?.TxtScriptsUsageTraceEnabled ?? false))
            {
                return;
            }

            EnsureAutoDumpTimer();
            Record(relativePath, source, isDispatch: false);
        }

        public static void RecordDispatch(string path, string source)
        {
            if (!TryGetRelativeEnvirPath(path, out var relativePath))
            {
                return;
            }

            ReportForbiddenTxtScriptUsage(relativePath, source, isDispatch: true);

            if (!(M2Share.g_Config?.TxtScriptsUsageTraceEnabled ?? false))
            {
                return;
            }

            EnsureAutoDumpTimer();
            Record(relativePath, source, isDispatch: true);
        }

        public static void RecordReadKey(string keyOrRelativePath, string source)
        {
            if (!LogicKey.TryNormalizePath(keyOrRelativePath, out var relative))
            {
                return;
            }

            ReportForbiddenTxtScriptUsage(relative, source, isDispatch: false);

            if (!(M2Share.g_Config?.TxtScriptsUsageTraceEnabled ?? false))
            {
                return;
            }

            EnsureAutoDumpTimer();
            Record(relative, source, isDispatch: false);
        }

        public static void RecordBlockedRead(string path, string source)
        {
            if (!TryGetRelativeEnvirPath(path, out var relativePath))
            {
                return;
            }

            ReportForbiddenTxtScriptUsage(relativePath, source, isDispatch: false);
        }

        public static void RecordBlockedReadKey(string keyOrRelativePath, string source)
        {
            if (!LogicKey.TryNormalizePath(keyOrRelativePath, out var relative))
            {
                return;
            }

            ReportForbiddenTxtScriptUsage(relative, source, isDispatch: false);
        }

        public static void RecordDispatchKey(string keyOrRelativePath, string source)
        {
            if (!LogicKey.TryNormalizePath(keyOrRelativePath, out var relative))
            {
                return;
            }

            ReportForbiddenTxtScriptUsage(relative, source, isDispatch: true);

            if (!(M2Share.g_Config?.TxtScriptsUsageTraceEnabled ?? false))
            {
                return;
            }

            EnsureAutoDumpTimer();
            Record(relative, source, isDispatch: true);
        }

        public static void Clear()
        {
            Entries.Clear();
            ForbiddenTxtDiagnostics.Clear();
            Interlocked.Exchange(ref _dirty, 0);
        }

        public static IReadOnlyList<ForbiddenTxtDiagnosticSnapshot> GetForbiddenDiagnostics()
        {
            var items = new List<ForbiddenTxtDiagnosticSnapshot>();
            foreach (var raw in ForbiddenTxtDiagnostics.Keys)
            {
                var parts = raw.Split('|');
                items.Add(new ForbiddenTxtDiagnosticSnapshot
                {
                    Operation = parts.Length > 0 ? parts[0] : string.Empty,
                    Key = parts.Length > 1 ? parts[1] : string.Empty,
                    Source = parts.Length > 2 ? string.Join("|", parts.Skip(2)) : string.Empty
                });
            }

            items.Sort((a, b) =>
            {
                var keyCompare = string.CompareOrdinal(a.Key, b.Key);
                if (keyCompare != 0)
                {
                    return keyCompare;
                }

                var operationCompare = string.CompareOrdinal(a.Operation, b.Operation);
                return operationCompare != 0
                    ? operationCompare
                    : string.CompareOrdinal(a.Source, b.Source);
            });
            return items;
        }

        public static int ForbiddenDiagnosticCount => ForbiddenTxtDiagnostics.Count;

        public static Snapshot CreateSnapshot()
        {
            var snapshot = new Snapshot
            {
                GeneratedAtUtc = DateTime.UtcNow,
                EnvirRoot = ResolveEnvirRoot().Replace('\\', '/')
            };

            var items = Entries.Values.ToArray();
            var maxSourcesPerKey = M2Share.g_Config?.TxtScriptsUsageTraceMaxSourcesPerKey ?? 0;
            if (maxSourcesPerKey < 0)
            {
                maxSourcesPerKey = 0;
            }
            if (maxSourcesPerKey > 50)
            {
                maxSourcesPerKey = 50;
            }

            snapshot.Entries = new List<EntrySnapshot>(items.Length);
            for (var i = 0; i < items.Length; i++)
            {
                var entry = items[i];
                var readCount = Interlocked.Read(ref entry.ReadCount);
                var dispatchCount = Interlocked.Read(ref entry.DispatchCount);
                var lastReadTicks = Interlocked.Read(ref entry.LastReadTicksUtc);
                var lastDispatchTicks = Interlocked.Read(ref entry.LastDispatchTicksUtc);

                var entrySnapshot = new EntrySnapshot
                {
                    Key = entry.Key,
                    RelativePath = entry.RelativePath,
                    ReadCount = readCount,
                    DispatchCount = dispatchCount,
                    LastReadAtUtc = lastReadTicks > 0 ? new DateTime(lastReadTicks, DateTimeKind.Utc) : null,
                    LastDispatchAtUtc = lastDispatchTicks > 0 ? new DateTime(lastDispatchTicks, DateTimeKind.Utc) : null
                };

                if (maxSourcesPerKey > 0)
                {
                    using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(entry.Gate, 54, "GameSvr/Scripting/TxtUsageTracker.cs :: entry.Gate"))
                    {
                        lock (__lyoLockScope.Target)
                        {
                            __lyoLockScope.MarkAcquired();
                            foreach (var kv in entry.ReadSources.OrderByDescending(kv => kv.Value).Take(maxSourcesPerKey))
                            {
                                entrySnapshot.ReadSources.Add(new SourceSnapshot { Source = kv.Key, Count = kv.Value });
                            }

                            foreach (var kv in entry.DispatchSources.OrderByDescending(kv => kv.Value).Take(maxSourcesPerKey))
                            {
                                entrySnapshot.DispatchSources.Add(new SourceSnapshot { Source = kv.Key, Count = kv.Value });
                            }
                        }
                    }
                }

                snapshot.Entries.Add(entrySnapshot);
            }

            snapshot.Entries.Sort((a, b) => string.CompareOrdinal(a.RelativePath, b.RelativePath));
            return snapshot;
        }

        public static bool DumpLatest(out string filePath, out string error)
        {
            filePath = string.Empty;
            error = string.Empty;

            try
            {
                var dir = Path.Combine(".", "Logs", "TxtUsage");
                Directory.CreateDirectory(dir);

                filePath = Path.Combine(dir, "usage-latest.json");
                var tempFilePath = filePath + ".tmp";

                var snapshot = CreateSnapshot();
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

        private static void Record(string relativePath, string source, bool isDispatch)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return;
            }

            var normalizedKey = LogicKey.TryNormalize(relativePath, out var normalized)
                ? normalized
                : relativePath.Replace('\\', '/');

            var entry = Entries.GetOrAdd(normalizedKey, _ => new Entry(normalizedKey, relativePath.Replace('\\', '/')));

            if (isDispatch)
            {
                Interlocked.Increment(ref entry.DispatchCount);
                Interlocked.Exchange(ref entry.LastDispatchTicksUtc, DateTime.UtcNow.Ticks);
                AddSource(entry, isDispatch: true, source);
            }
            else
            {
                Interlocked.Increment(ref entry.ReadCount);
                Interlocked.Exchange(ref entry.LastReadTicksUtc, DateTime.UtcNow.Ticks);
                AddSource(entry, isDispatch: false, source);
            }

            Volatile.Write(ref _dirty, 1);
        }

        private static void ReportForbiddenTxtScriptUsage(string relativePathOrKey, string source, bool isDispatch)
        {
            if (M2Share.g_Config == null || string.IsNullOrWhiteSpace(relativePathOrKey))
            {
                return;
            }

            var normalizedRelative = NormalizeRelativePath(relativePathOrKey);
            if (!IsScriptTxtUsage(normalizedRelative, isDispatch))
            {
                return;
            }

            var logicKey = LogicKey.TryNormalize(normalizedRelative, out var normalizedKey)
                ? normalizedKey
                : normalizedRelative;
            if (ScriptModePolicy.CanRunTxtScript(logicKey))
            {
                return;
            }

            var sourceText = string.IsNullOrWhiteSpace(source) ? "unknown" : source.Trim();
            var operation = isDispatch ? "执行" : "读取";
            var diagnosticKey = operation + "|" + logicKey + "|" + sourceText;
            if (!ForbiddenTxtDiagnostics.TryAdd(diagnosticKey, 0))
            {
                return;
            }

            M2Share.ErrorMessage("[Scripts][ModeBlock] 当前脚本模式不允许 txt，但仍尝试"
                + operation
                + "脚本 txt。key="
                + logicKey
                + " path="
                + normalizedRelative
                + " source="
                + sourceText);
            M2Share.ErrorMessage("[Scripts][ModeBlock] 调用栈: " + BuildCallerStackTrace());
        }

        private static string NormalizeRelativePath(string pathOrKey)
        {
            return LogicKey.TryNormalizePath(pathOrKey, out var normalizedPath)
                ? normalizedPath
                : string.Empty;
        }

        private static bool IsScriptTxtUsage(string normalizedRelativePathOrKey, bool isDispatch)
        {
            if (string.IsNullOrWhiteSpace(normalizedRelativePathOrKey))
            {
                return false;
            }

            var lower = normalizedRelativePathOrKey.ToLowerInvariant();
            if (RuntimeNameListCatalog.IsRuntimeNameListUsage(lower))
            {
                return true;
            }

            if (lower.StartsWith("namelists/", StringComparison.Ordinal))
            {
                return true;
            }

            if (RuntimeRootConfigCatalog.IsRuntimeRootConfigUsage(lower))
            {
                return true;
            }

            if (lower.StartsWith("values/", StringComparison.Ordinal))
            {
                return true;
            }

            if (lower.StartsWith("routes/", StringComparison.Ordinal))
            {
                return true;
            }

            if (lower == "mapquest" || lower == "mapquest.txt")
            {
                return true;
            }

            if (lower == "makeitem" || lower == "makeitem.txt")
            {
                return true;
            }

            for (var i = 0; i < ScriptTxtPathPrefixes.Length; i++)
            {
                if (lower.StartsWith(ScriptTxtPathPrefixes[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            if (lower.StartsWith("questdiary/", StringComparison.Ordinal))
            {
                return IsRootNumberedQuestDiaryScript(lower);
            }

            return isDispatch && lower.StartsWith("npcs/", StringComparison.Ordinal);
        }

        private static bool IsRootNumberedQuestDiaryScript(string lower)
        {
            const string prefix = "questdiary/";
            var relativeName = lower.Substring(prefix.Length);
            if (relativeName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            {
                relativeName = relativeName.Substring(0, relativeName.Length - 4);
            }

            if (relativeName.Length == 0 || relativeName.Contains("/", StringComparison.Ordinal))
            {
                return false;
            }

            for (var i = 0; i < relativeName.Length; i++)
            {
                if (!char.IsDigit(relativeName[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private static string BuildCallerStackTrace()
        {
            try
            {
                var trace = new StackTrace(skipFrames: 3, fNeedFileInfo: false);
                var frames = trace.GetFrames();
                if (frames == null || frames.Length == 0)
                {
                    return "unknown";
                }

                var parts = new List<string>();
                for (var i = 0; i < frames.Length && parts.Count < 8; i++)
                {
                    var method = frames[i].GetMethod();
                    if (method == null)
                    {
                        continue;
                    }

                    var declaringType = method.DeclaringType?.FullName ?? string.Empty;
                    if (declaringType.StartsWith("GameSvr.Scripting.TxtUsageTracker", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    parts.Add(string.IsNullOrEmpty(declaringType)
                        ? method.Name
                        : declaringType + "." + method.Name);
                }

                return parts.Count == 0 ? "unknown" : string.Join(" <- ", parts);
            }
            catch
            {
                return "unavailable";
            }
        }

        private static void AddSource(Entry entry, bool isDispatch, string source)
        {
            if (entry == null || string.IsNullOrWhiteSpace(source))
            {
                return;
            }

            var maxSourcesPerKey = M2Share.g_Config?.TxtScriptsUsageTraceMaxSourcesPerKey ?? 0;
            if (maxSourcesPerKey <= 0)
            {
                return;
            }
            if (maxSourcesPerKey > 50)
            {
                maxSourcesPerKey = 50;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(entry.Gate, 54, "GameSvr/Scripting/TxtUsageTracker.cs :: entry.Gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    var sources = isDispatch ? entry.DispatchSources : entry.ReadSources;

                    if (sources.TryGetValue(source, out var count))
                    {
                        sources[source] = count + 1;
                        return;
                    }

                    if (sources.Count >= maxSourcesPerKey)
                    {
                        return;
                    }

                    sources[source] = 1;
                }
            }
        }

        private static void EnsureAutoDumpTimer()
        {
            if (!(M2Share.g_Config?.TxtScriptsUsageTraceEnabled ?? false))
            {
                return;
            }

            var seconds = M2Share.g_Config?.TxtScriptsUsageTraceAutoDumpSeconds ?? 0;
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

            _autoDumpTimer = new Timer(_ => TryAutoDump(), null, TimeSpan.FromSeconds(seconds), TimeSpan.FromSeconds(seconds));
        }

        private static void TryAutoDump()
        {
            if (!(M2Share.g_Config?.TxtScriptsUsageTraceEnabled ?? false))
            {
                return;
            }

            if (Volatile.Read(ref _dirty) == 0)
            {
                return;
            }

            if (Interlocked.CompareExchange(ref _dumpInProgress, 1, 0) != 0)
            {
                return;
            }

            try
            {
                DumpLatest(out _, out _);
            }
            finally
            {
                Interlocked.Exchange(ref _dumpInProgress, 0);
            }
        }

        private static string ResolveEnvirRoot()
        {
            var baseDir = string.IsNullOrWhiteSpace(M2Share.sConfigPath)
                ? AppContext.BaseDirectory
                : M2Share.sConfigPath;
            var envirDir = M2Share.g_Config?.sEnvirDir ?? string.Empty;

            try
            {
                var combined = Path.Combine(baseDir, envirDir);
                return Path.GetFullPath(combined);
            }
            catch
            {
                return Path.Combine(baseDir, envirDir);
            }
        }

        private static bool TryGetRelativeEnvirPath(string path, out string relativePath)
        {
            relativePath = string.Empty;

            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            try
            {
                var fullPath = Path.GetFullPath(path);
                var envirRoot = ResolveEnvirRoot();
                var envirRootWithSep = envirRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

                if (fullPath.StartsWith(envirRootWithSep, StringComparison.OrdinalIgnoreCase))
                {
                    relativePath = fullPath.Substring(envirRootWithSep.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Replace('\\', '/');
                    return true;
                }

                relativePath = fullPath.Replace('\\', '/');
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
