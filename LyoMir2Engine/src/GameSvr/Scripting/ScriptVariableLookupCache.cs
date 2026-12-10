namespace GameSvr.Scripting
{
    internal readonly struct NamedScriptVariablePlan
    {
        public NamedScriptVariablePlan(bool success, char kind, string key)
        {
            Success = success;
            Kind = kind;
            Key = key ?? string.Empty;
        }
        public bool Success { get; }
        public char Kind { get; }
        public string Key { get; }
    }
    internal static class ScriptVariableLookupCache
    {
        private static readonly BoundedLruCache<string, int> ValNameNumbers =
            new BoundedLruCache<string, int>(StringComparer.OrdinalIgnoreCase);
        private static readonly BoundedLruCache<string, NamedScriptVariablePlan> NamedVariables =
            new BoundedLruCache<string, NamedScriptVariablePlan>(StringComparer.OrdinalIgnoreCase);
        private static readonly object CapacityGate = new object();
        private static int _appliedMaxEntries = int.MinValue;
        public static int GetValNameNumber(string variableName, Func<string, int> resolver)
        {
            var maxEntries = EnsureCapacity();
            if (variableName == null || maxEntries <= 0)
            {
                return resolver(variableName);
            }
            if (ValNameNumbers.TryGetValue(variableName, out var cached))
            {
                ScriptCacheMetrics.RecordHit(ScriptCacheArea.Variable);
                return cached;
            }
            ScriptCacheMetrics.RecordMiss(ScriptCacheArea.Variable);
            var resolved = resolver(variableName);
            var evicted = ValNameNumbers.Set(variableName, resolved, maxEntries);
            ScriptCacheMetrics.RecordEvictions(ScriptCacheArea.Variable, evicted);
            return resolved;
        }
        public static bool TryGetNamedVariable(string variableName, out NamedScriptVariablePlan plan)
        {
            if (EnsureCapacity() <= 0)
            {
                plan = default;
                return false;
            }
            if (NamedVariables.TryGetValue(variableName ?? string.Empty, out plan))
            {
                ScriptCacheMetrics.RecordHit(ScriptCacheArea.Variable);
                return true;
            }
            ScriptCacheMetrics.RecordMiss(ScriptCacheArea.Variable);
            return false;
        }
        public static void SetNamedVariable(string variableName, NamedScriptVariablePlan plan)
        {
            var maxEntries = EnsureCapacity();
            if (maxEntries <= 0)
            {
                return;
            }
            var evicted = NamedVariables.Set(variableName ?? string.Empty, plan, maxEntries);
            ScriptCacheMetrics.RecordEvictions(ScriptCacheArea.Variable, evicted);
        }
        internal static void ResetForTests()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(CapacityGate, 49, "GameSvr/Scripting/ScriptVariableLookupCache.cs :: CapacityGate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    ValNameNumbers.Clear();
                    NamedVariables.Clear();
                    Volatile.Write(ref _appliedMaxEntries, int.MinValue);
                }
            }
        }
        private static int EnsureCapacity()
        {
            var maxEntries = IsEnabled() ? GetConfiguredMaxEntries() : 0;
            if (Volatile.Read(ref _appliedMaxEntries) == maxEntries)
            {
                return maxEntries;
            }
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(CapacityGate, 49, "GameSvr/Scripting/ScriptVariableLookupCache.cs :: CapacityGate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (_appliedMaxEntries != maxEntries)
                    {
                        var evicted = ValNameNumbers.Trim(maxEntries) + NamedVariables.Trim(maxEntries);
                        ScriptCacheMetrics.RecordEvictions(ScriptCacheArea.Variable, evicted);
                        Volatile.Write(ref _appliedMaxEntries, maxEntries);
                    }
                }
            }
            return maxEntries;
        }
        private static bool IsEnabled()
        {
            return M2Share.g_Config?.TxtScriptsLookupCacheEnabled ?? true;
        }
        private static int GetConfiguredMaxEntries()
        {
            return Math.Max(0, M2Share.g_Config?.TxtScriptsVariableCacheMaxEntries ?? 4096);
        }
    }
}
