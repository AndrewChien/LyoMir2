using System.Collections.Frozen;

namespace GameSvr.Scripting
{
    public sealed class RuntimeRootConfigEntry
    {
        private readonly IReadOnlyList<string> _relativePathAliases;

        internal RuntimeRootConfigEntry(string logicalKey, params string[] relativePathAliases)
        {
            LogicalKey = logicalKey;
            NormalizedKey = LogicKey.NormalizeOrThrow(logicalKey);
            _relativePathAliases = Array.AsReadOnly((relativePathAliases ?? Array.Empty<string>()).ToArray());
        }

        public string LogicalKey { get; }
        public string NormalizedKey { get; }
        public IReadOnlyList<string> RelativePathAliases => _relativePathAliases;
    }

    public static class RuntimeRootConfigCatalog
    {
        private static readonly RuntimeRootConfigEntry[] RuntimeRootConfigs =
        {
            new RuntimeRootConfigEntry(
                "RootConfigs/DisabledChars",
                "DisabledChars.txt",
                "Envir/DisabledChars.txt"),
            new RuntimeRootConfigEntry(
                "RootConfigs/LineMessage",
                "LineMessage.txt",
                "LineNotice.txt",
                "Notice/LineNotice.txt",
                "Envir/LineMessage.txt",
                "Envir/LineNotice.txt"),
            new RuntimeRootConfigEntry(
                "RootConfigs/Notice",
                "Notice.txt",
                "Notice/Notice.txt",
                "Envir/Notice.txt"),
            new RuntimeRootConfigEntry(
                "RootConfigs/SetBuffs",
                "SetBuffs.txt",
                "Envir/SetBuffs.txt")
        };

        private static readonly IReadOnlyList<RuntimeRootConfigEntry> RuntimeRootConfigView =
            Array.AsReadOnly(RuntimeRootConfigs);
        private static readonly FrozenDictionary<string, RuntimeRootConfigEntry> ByKey = BuildByKey();
        private static readonly FrozenDictionary<string, RuntimeRootConfigEntry> ByRelativePath = BuildByRelativePath();

        public static IReadOnlyList<RuntimeRootConfigEntry> Entries => RuntimeRootConfigView;

        public static bool TryGetByLogicalKey(string logicalKey, out RuntimeRootConfigEntry entry)
        {
            entry = null;
            if (!LogicKey.TryNormalize(logicalKey, out var normalizedKey))
            {
                return false;
            }

            return ByKey.TryGetValue(normalizedKey, out entry);
        }

        public static bool TryGetByRelativePath(string relativePath, out RuntimeRootConfigEntry entry)
        {
            entry = null;
            var normalized = NormalizeRelativePath(relativePath);
            if (normalized.Length == 0)
            {
                return false;
            }

            if (LogicKey.TryNormalize(normalized, out var key)
                && ByKey.TryGetValue(key, out entry))
            {
                return true;
            }

            return ByRelativePath.TryGetValue(normalized, out entry);
        }

        public static bool IsRuntimeRootConfigUsage(string relativePathOrKey)
        {
            return TryGetByRelativePath(relativePathOrKey, out _)
                || TryGetByLogicalKey(relativePathOrKey, out _);
        }

        private static FrozenDictionary<string, RuntimeRootConfigEntry> BuildByKey()
        {
            var result = new Dictionary<string, RuntimeRootConfigEntry>(StringComparer.Ordinal);
            for (var i = 0; i < RuntimeRootConfigs.Length; i++)
            {
                result[RuntimeRootConfigs[i].NormalizedKey] = RuntimeRootConfigs[i];
            }

            return result.ToFrozenDictionary(StringComparer.Ordinal);
        }

        private static FrozenDictionary<string, RuntimeRootConfigEntry> BuildByRelativePath()
        {
            var result = new Dictionary<string, RuntimeRootConfigEntry>(StringComparer.Ordinal);
            for (var i = 0; i < RuntimeRootConfigs.Length; i++)
            {
                var entry = RuntimeRootConfigs[i];
                foreach (var alias in entry.RelativePathAliases)
                {
                    AddAlias(result, entry, alias);
                }
            }

            return result.ToFrozenDictionary(StringComparer.Ordinal);
        }

        private static void AddAlias(
            Dictionary<string, RuntimeRootConfigEntry> aliases,
            RuntimeRootConfigEntry entry,
            string alias)
        {
            var normalized = NormalizeRelativePath(alias);
            if (normalized.Length == 0)
            {
                return;
            }

            aliases[normalized] = entry;
            if (normalized.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            {
                aliases[normalized.Substring(0, normalized.Length - 4)] = entry;
            }
        }

        private static string NormalizeRelativePath(string path)
        {
            if (!LogicKey.TryNormalizePath(path, out var normalizedPath))
            {
                return string.Empty;
            }

            return normalizedPath;
        }
    }
}
