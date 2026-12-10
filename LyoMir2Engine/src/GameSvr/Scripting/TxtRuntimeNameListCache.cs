using System.Collections.Generic;

namespace GameSvr.Scripting
{
    public static class TxtRuntimeNameListCache
    {
        private static readonly object Gate = new object();
        private static readonly Dictionary<string, HashSet<string>> Lists =
            new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

        public static bool Add(string listName, string value)
        {
            var key = NormalizeListName(listName);
            var entry = NormalizeEntry(value);
            if (key.Length == 0 || entry.Length == 0)
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(Gate, 53, "GameSvr/Scripting/TxtRuntimeNameListCache.cs :: Gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!Lists.TryGetValue(key, out var list))
                    {
                        list = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        Lists[key] = list;
                    }

                    list.Add(entry);
                    return true;
                }
            }
        }

        public static bool Contains(string listName, string value)
        {
            var key = NormalizeListName(listName);
            var entry = NormalizeEntry(value);
            if (key.Length == 0 || entry.Length == 0)
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(Gate, 53, "GameSvr/Scripting/TxtRuntimeNameListCache.cs :: Gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return Lists.TryGetValue(key, out var list) && list.Contains(entry);
                }
            }
        }

        public static bool Remove(string listName, string value)
        {
            var key = NormalizeListName(listName);
            var entry = NormalizeEntry(value);
            if (key.Length == 0 || entry.Length == 0)
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(Gate, 53, "GameSvr/Scripting/TxtRuntimeNameListCache.cs :: Gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (Lists.TryGetValue(key, out var list))
                    {
                        list.Remove(entry);
                    }

                    return true;
                }
            }
        }

        public static bool Clear(string listName)
        {
            var key = NormalizeListName(listName);
            if (key.Length == 0)
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(Gate, 53, "GameSvr/Scripting/TxtRuntimeNameListCache.cs :: Gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    Lists.Remove(key);
                    return true;
                }
            }
        }

        private static string NormalizeListName(string value)
        {
            var normalized = (value ?? string.Empty).Trim().Replace('\\', '/').TrimStart('/');
            while (normalized.Contains("//", StringComparison.Ordinal))
            {
                normalized = normalized.Replace("//", "/", StringComparison.Ordinal);
            }

            while (normalized.StartsWith("../", StringComparison.Ordinal))
            {
                normalized = normalized.Substring(3);
            }

            return normalized;
        }

        private static string NormalizeEntry(string value)
        {
            return (value ?? string.Empty).Trim();
        }
    }
}
