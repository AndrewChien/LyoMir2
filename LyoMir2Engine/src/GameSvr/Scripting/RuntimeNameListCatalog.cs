namespace GameSvr.Scripting
{
    public sealed class RuntimeNameListEntry
    {
        internal RuntimeNameListEntry(string logicalKey, string rootFileName)
        {
            LogicalKey = logicalKey;
            RootFileName = rootFileName;
            NormalizedKey = LogicKey.NormalizeOrThrow(logicalKey);
            NormalizedRootFileName = rootFileName.ToLowerInvariant();
        }

        public string LogicalKey { get; }
        public string RootFileName { get; }
        public string NormalizedKey { get; }
        public string NormalizedRootFileName { get; }
    }

    public static class RuntimeNameListCatalog
    {
        private static readonly RuntimeNameListEntry[] RuntimeNameLists =
        {
            new RuntimeNameListEntry("NameLists/DisableMakeItem", "DisableMakeItem.txt"),
            new RuntimeNameListEntry("NameLists/UnMasterList", "UnMaster.txt"),
            new RuntimeNameListEntry("NameLists/UnForceMasterList", "UnForceMaster.txt"),
            new RuntimeNameListEntry("NameLists/EnableMakeItem", "EnableMakeItem.txt"),
            new RuntimeNameListEntry("NameLists/DisableMoveMap", "DisableMoveMap.txt"),
            new RuntimeNameListEntry("NameLists/DisableSellOffItem", "DisableSellOffItem.txt"),
            new RuntimeNameListEntry("NameLists/DisableSendMsgList", "DisableSendMsgList.txt"),
            new RuntimeNameListEntry("NameLists/GameLogItemNameList", "GameLogItemNameList.txt"),
            new RuntimeNameListEntry("NameLists/DenyIPAddrList", "DenyIPAddrList.txt"),
            new RuntimeNameListEntry("NameLists/DenyChrNameList", "DenyChrNameList.txt"),
            new RuntimeNameListEntry("NameLists/DenyAccountList", "DenyAccountList.txt"),
            new RuntimeNameListEntry("NameLists/ItemBindIPaddr", "ItemBindIPaddr.txt"),
            new RuntimeNameListEntry("NameLists/ItemBindAccount", "ItemBindAccount.txt"),
            new RuntimeNameListEntry("NameLists/ItemBindChrName", "ItemBindChrName.txt"),
            new RuntimeNameListEntry("NameLists/NoClearMonList", "NoClearMonList.txt"),
            new RuntimeNameListEntry("NameLists/NoHptoExpMonList", "NoHptoExpMonList.txt")
        };

        private static readonly IReadOnlyList<RuntimeNameListEntry> RuntimeNameListView = Array.AsReadOnly(RuntimeNameLists);
        private static readonly Dictionary<string, RuntimeNameListEntry> ByKey = BuildByKey();
        private static readonly Dictionary<string, RuntimeNameListEntry> ByRootFileName = BuildByRootFileName();

        public static IReadOnlyList<RuntimeNameListEntry> Entries => RuntimeNameListView;

        public static bool TryGetByLogicalKey(string logicalKey, out RuntimeNameListEntry entry)
        {
            entry = null;
            if (!LogicKey.TryNormalize(logicalKey, out var normalizedKey))
            {
                return false;
            }

            return ByKey.TryGetValue(normalizedKey, out entry);
        }

        public static bool TryGetByRelativePath(string relativePath, out RuntimeNameListEntry entry)
        {
            entry = null;
            var normalized = NormalizeRelativePath(relativePath);
            if (normalized.Length == 0)
            {
                return false;
            }

            if (normalized.StartsWith("envir/", StringComparison.Ordinal))
            {
                normalized = normalized.Substring("envir/".Length);
            }

            if (LogicKey.TryNormalize(normalized, out var key)
                && ByKey.TryGetValue(key, out entry))
            {
                return true;
            }

            if (normalized.Contains("/", StringComparison.Ordinal))
            {
                return false;
            }

            return ByRootFileName.TryGetValue(normalized, out entry);
        }

        public static bool IsRuntimeNameListUsage(string relativePathOrKey)
        {
            return TryGetByRelativePath(relativePathOrKey, out _)
                || TryGetByLogicalKey(relativePathOrKey, out _);
        }

        private static Dictionary<string, RuntimeNameListEntry> BuildByKey()
        {
            var result = new Dictionary<string, RuntimeNameListEntry>(StringComparer.Ordinal);
            for (var i = 0; i < RuntimeNameLists.Length; i++)
            {
                result[RuntimeNameLists[i].NormalizedKey] = RuntimeNameLists[i];
            }

            return result;
        }

        private static Dictionary<string, RuntimeNameListEntry> BuildByRootFileName()
        {
            var result = new Dictionary<string, RuntimeNameListEntry>(StringComparer.Ordinal);
            for (var i = 0; i < RuntimeNameLists.Length; i++)
            {
                result[RuntimeNameLists[i].NormalizedRootFileName] = RuntimeNameLists[i];
            }

            return result;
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
