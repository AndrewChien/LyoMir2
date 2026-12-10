namespace GameSvr.Scripting
{
    public static class ScriptDispatchPolicy
    {
        private static readonly object Gate = new object();

        private static string _preferKeyPrefixesSource = string.Empty;
        private static IReadOnlyList<string> _preferKeyPrefixes = Array.Empty<string>();

        private static string _disabledKeysSource = string.Empty;
        private static HashSet<string> _disabledKeys = new HashSet<string>(StringComparer.Ordinal);

        public static bool ShouldTryCSharp(string logicKey)
        {
            if (!ScriptModePolicy.ShouldRunCSharp())
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(logicKey))
            {
                return true;
            }

            EnsureCache();

            if (!LogicKey.TryNormalize(logicKey, out var normalizedKey))
            {
                return true;
            }

            if (_disabledKeys.Contains(normalizedKey))
            {
                return false;
            }

            var prefixes = _preferKeyPrefixes;
            if (prefixes.Count == 0)
            {
                return true;
            }

            for (var i = 0; i < prefixes.Count; i++)
            {
                if (IsPrefixMatch(prefixes[i], normalizedKey))
                {
                    return true;
                }
            }

            return false;
        }

        private static void EnsureCache()
        {
            var preferSource = M2Share.g_Config?.CSharpScriptsPreferKeyPrefixes ?? string.Empty;
            var disabledSource = M2Share.g_Config?.CSharpScriptsDisabledKeys ?? string.Empty;

            if (string.Equals(preferSource, _preferKeyPrefixesSource, StringComparison.Ordinal)
                && string.Equals(disabledSource, _disabledKeysSource, StringComparison.Ordinal))
            {
                return;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(Gate, 43, "GameSvr/Scripting/ScriptDispatchPolicy.cs :: Gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    preferSource = M2Share.g_Config?.CSharpScriptsPreferKeyPrefixes ?? string.Empty;
                    disabledSource = M2Share.g_Config?.CSharpScriptsDisabledKeys ?? string.Empty;

                    if (string.Equals(preferSource, _preferKeyPrefixesSource, StringComparison.Ordinal)
                        && string.Equals(disabledSource, _disabledKeysSource, StringComparison.Ordinal))
                    {
                        return;
                    }

                    _preferKeyPrefixesSource = preferSource;
                    _disabledKeysSource = disabledSource;
                    _preferKeyPrefixes = ParsePrefixes(preferSource);
                    _disabledKeys = ParseDisabledKeys(disabledSource);
                }
            }
        }

        private static IReadOnlyList<string> ParsePrefixes(string source)
        {
            var tokens = SplitTokens(source);
            if (tokens.Count == 0)
            {
                return Array.Empty<string>();
            }

            var list = new List<string>(tokens.Count);
            for (var i = 0; i < tokens.Count; i++)
            {
                var prefix = NormalizePrefix(tokens[i]);
                if (prefix.Length > 0)
                {
                    list.Add(prefix);
                }
            }

            return list;
        }

        private static HashSet<string> ParseDisabledKeys(string source)
        {
            var tokens = SplitTokens(source);
            if (tokens.Count == 0)
            {
                return new HashSet<string>(StringComparer.Ordinal);
            }

            var set = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < tokens.Count; i++)
            {
                if (LogicKey.TryNormalize(tokens[i], out var normalizedKey))
                {
                    set.Add(normalizedKey);
                }
            }

            return set;
        }

        private static List<string> SplitTokens(string source)
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                return new List<string>(0);
            }

            var parts = source.Split(new[] { ';', ',', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            var list = new List<string>(parts.Length);
            for (var i = 0; i < parts.Length; i++)
            {
                var token = parts[i].Trim();
                if (token.Length > 0)
                {
                    list.Add(token);
                }
            }

            return list;
        }

        private static string NormalizePrefix(string raw)
        {
            if (!LogicKey.TryNormalizePath(raw, out var normalizedPath))
            {
                return string.Empty;
            }

            if (normalizedPath.EndsWith("/**", StringComparison.Ordinal))
            {
                normalizedPath = normalizedPath.Substring(0, normalizedPath.Length - 3);
            }
            else if (normalizedPath.EndsWith("/*", StringComparison.Ordinal))
            {
                normalizedPath = normalizedPath.Substring(0, normalizedPath.Length - 2);
            }
            else if (normalizedPath.EndsWith("**", StringComparison.Ordinal))
            {
                normalizedPath = normalizedPath.Substring(0, normalizedPath.Length - 2);
            }
            else if (normalizedPath.EndsWith("*", StringComparison.Ordinal))
            {
                normalizedPath = normalizedPath.Substring(0, normalizedPath.Length - 1);
            }

            normalizedPath = normalizedPath.TrimEnd('/');
            if (normalizedPath.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            {
                normalizedPath = normalizedPath.Substring(0, normalizedPath.Length - 4);
            }
            else if (normalizedPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            {
                normalizedPath = normalizedPath.Substring(0, normalizedPath.Length - 3);
            }

            return normalizedPath.Length == 0 ? string.Empty : normalizedPath;
        }

        private static bool IsPrefixMatch(string normalizedPrefix, string normalizedKey)
        {
            if (normalizedPrefix.Length == 0)
            {
                return true;
            }

            if (string.Equals(normalizedKey, normalizedPrefix, StringComparison.Ordinal))
            {
                return true;
            }

            return normalizedKey.Length > normalizedPrefix.Length
                   && normalizedKey.StartsWith(normalizedPrefix, StringComparison.Ordinal)
                   && normalizedKey[normalizedPrefix.Length] == '/';
        }
    }
}
