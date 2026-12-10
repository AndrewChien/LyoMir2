using GameSvr.Scripting;

namespace GameSvr
{
    public partial class NormNpc
    {
        private object _legacyScriptLookupGate = new object();
        private LegacyScriptLookup _legacyScriptLookup = LegacyScriptLookup.Empty;

        internal void RebuildLegacyScriptLookup()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(GetLegacyScriptLookupGate(), 27, "GameSvr/Npcs/NormNpc.ScriptLookupCache.cs :: GetLegacyScriptLookupGate()"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    var previous = _legacyScriptLookup ?? LegacyScriptLookup.Empty;
                    Volatile.Write(ref _legacyScriptLookup, LegacyScriptLookup.Create(m_ScriptList));
                    if (previous.ScriptCount > 0)
                    {
                        ScriptCacheMetrics.RecordInvalidation(ScriptCacheArea.Label);
                    }
                }
            }
        }

        private void ResetLegacyScriptLookup()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(GetLegacyScriptLookupGate(), 27, "GameSvr/Npcs/NormNpc.ScriptLookupCache.cs :: GetLegacyScriptLookupGate()"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if ((_legacyScriptLookup?.ScriptCount ?? 0) > 0)
                    {
                        ScriptCacheMetrics.RecordInvalidation(ScriptCacheArea.Label);
                    }

                    Volatile.Write(ref _legacyScriptLookup, LegacyScriptLookup.Empty);
                }
            }
        }

        private LegacyScriptLookup GetLegacyScriptLookup()
        {
            if (m_ScriptList == null)
            {
                return ScriptMainTickIsolation.ShouldIsolateCurrentTick ? LegacyScriptLookup.Empty : null;
            }

            var snapshot = Volatile.Read(ref _legacyScriptLookup) ?? LegacyScriptLookup.Empty;
            if (ScriptMainTickIsolation.ShouldIsolateCurrentTick)
            {
                return snapshot.Matches(m_ScriptList) ? snapshot : LegacyScriptLookup.Empty;
            }

            if (!(M2Share.g_Config?.TxtScriptsLookupCacheEnabled ?? true))
            {
                return null;
            }
            if (snapshot.Matches(m_ScriptList))
            {
                return snapshot;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(GetLegacyScriptLookupGate(), 27, "GameSvr/Npcs/NormNpc.ScriptLookupCache.cs :: GetLegacyScriptLookupGate()"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    snapshot = _legacyScriptLookup ?? LegacyScriptLookup.Empty;
                    if (!snapshot.Matches(m_ScriptList))
                    {
                        if (snapshot.ScriptCount > 0)
                        {
                            ScriptCacheMetrics.RecordInvalidation(ScriptCacheArea.Label);
                        }

                        snapshot = LegacyScriptLookup.Create(m_ScriptList);
                        Volatile.Write(ref _legacyScriptLookup, snapshot);
                    }

                    return snapshot;
                }
            }
        }

        private object GetLegacyScriptLookupGate()
        {
            var gate = Volatile.Read(ref _legacyScriptLookupGate);
            if (gate != null)
            {
                return gate;
            }

            var created = new object();
            return Interlocked.CompareExchange(ref _legacyScriptLookupGate, created, null) ?? created;
        }

        private sealed class LegacyScriptLookup
        {
            public static readonly LegacyScriptLookup Empty = new LegacyScriptLookup(
                null,
                0,
                new HashSet<string>(StringComparer.OrdinalIgnoreCase),
                new Dictionary<string, TScript>(StringComparer.OrdinalIgnoreCase),
                new HashSet<TScript>(ReferenceEqualityComparer.Instance));

            private LegacyScriptLookup(
                IList<TScript> source,
                int scriptCount,
                HashSet<string> labels,
                Dictionary<string, TScript> firstScriptsByLabel,
                HashSet<TScript> scripts)
            {
                Source = source;
                ScriptCount = scriptCount;
                Labels = labels;
                FirstScriptsByLabel = firstScriptsByLabel;
                Scripts = scripts;
            }

            public IList<TScript> Source { get; }
            public int ScriptCount { get; }
            public HashSet<string> Labels { get; }
            public Dictionary<string, TScript> FirstScriptsByLabel { get; }
            public HashSet<TScript> Scripts { get; }

            public bool Matches(IList<TScript> source)
            {
                return ReferenceEquals(Source, source) && ScriptCount == (source?.Count ?? 0);
            }

            public static LegacyScriptLookup Create(IList<TScript> source)
            {
                var labels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var firstScriptsByLabel = new Dictionary<string, TScript>(StringComparer.OrdinalIgnoreCase);
                var scripts = new HashSet<TScript>(ReferenceEqualityComparer.Instance);
                if (source != null)
                {
                    for (var i = 0; i < source.Count; i++)
                    {
                        var script = source[i];
                        if (script == null)
                        {
                            continue;
                        }

                        scripts.Add(script);
                        if (script.RecordList == null)
                        {
                            continue;
                        }

                        foreach (var label in script.RecordList.Keys)
                        {
                            labels.Add(label);
                            firstScriptsByLabel.TryAdd(label, script);
                        }
                    }
                }

                return new LegacyScriptLookup(source, source?.Count ?? 0, labels, firstScriptsByLabel, scripts);
            }
        }
    }
}
