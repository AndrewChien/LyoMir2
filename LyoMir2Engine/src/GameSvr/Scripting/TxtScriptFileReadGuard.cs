using SystemModule.Common;

namespace GameSvr.Scripting
{
    public static class TxtScriptFileReadGuard
    {
        private static readonly Func<string, bool> Guard = ShouldLoadFromFile;

        private static readonly string[] ScriptDirectoryPrefixes =
        {
            "mapquest_def/",
            "market_def/",
            "npc_def/",
            "robot_def/",
            "monitems/"
        };

        public static void Install()
        {
            StringList.LoadFromFileGuard = Guard;
        }

        public static void Uninstall()
        {
            if (StringList.LoadFromFileGuard == Guard)
            {
                StringList.LoadFromFileGuard = null;
            }
        }

        private static bool ShouldLoadFromFile(string fileName)
        {
            if (!TryGetScriptLogicKey(fileName, out var logicKey))
            {
                return true;
            }

            if (ScriptModePolicy.ShouldRunTxt())
            {
                return true;
            }

            TxtUsageTracker.RecordBlockedRead(fileName, "StringList.LoadFromFile");
            M2Share.MainOutMessage("[Scripts] 当前模式为仅 C#，已阻断脚本 txt 读取: " + logicKey);
            return false;
        }

        public static bool IsScriptTxtFileForEnvirPath(string fileName, string envirRoot, out string logicKey)
        {
            logicKey = string.Empty;
            if (string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(envirRoot))
            {
                return false;
            }

            if (!TryGetRelativeEnvirPath(fileName, envirRoot, out var relativePath))
            {
                return false;
            }

            return TryGetScriptLogicKeyFromRelativePath(relativePath, out logicKey);
        }

        private static bool TryGetScriptLogicKey(string fileName, out string logicKey)
        {
            logicKey = string.Empty;
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return false;
            }

            var configRoot = string.IsNullOrWhiteSpace(M2Share.sConfigPath)
                ? AppContext.BaseDirectory
                : M2Share.sConfigPath;
            var envirRoot = Path.Combine(
                configRoot,
                M2Share.g_Config?.sEnvirDir ?? string.Empty);
            if (!TryGetRelativeEnvirPath(fileName, envirRoot, out var relativePath))
            {
                return false;
            }

            return TryGetScriptLogicKeyFromRelativePath(relativePath, out logicKey);
        }

        private static bool TryGetRelativeEnvirPath(string fileName, string envirRootPath, out string relativePath)
        {
            relativePath = string.Empty;
            try
            {
                var fullPath = Path.GetFullPath(fileName).Replace('\\', '/');
                var envirRoot = Path.GetFullPath(envirRootPath).Replace('\\', '/');
                envirRoot = envirRoot.TrimEnd('/');

                if (!fullPath.StartsWith(envirRoot + "/", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                relativePath = fullPath.Substring(envirRoot.Length + 1).Replace('\\', '/').TrimStart('/');
                return relativePath.Length > 0;
            }
            catch
            {
                return false;
            }
        }

        private static bool TryGetScriptLogicKeyFromRelativePath(string relativePath, out string logicKey)
        {
            logicKey = string.Empty;
            if (!IsScriptTxtPath(relativePath))
            {
                return false;
            }

            if (RuntimeNameListCatalog.TryGetByRelativePath(relativePath, out var runtimeNameList))
            {
                logicKey = runtimeNameList.NormalizedKey;
                return true;
            }

            if (RuntimeRootConfigCatalog.TryGetByRelativePath(relativePath, out var runtimeRootConfig))
            {
                logicKey = runtimeRootConfig.NormalizedKey;
                return true;
            }

            return LogicKey.TryNormalize(relativePath, out logicKey);
        }

        private static bool IsScriptTxtPath(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath)
                || !relativePath.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var lower = relativePath.Replace('\\', '/').TrimStart('/').ToLowerInvariant();
            if (RuntimeNameListCatalog.TryGetByRelativePath(lower, out _))
            {
                return true;
            }

            if (RuntimeRootConfigCatalog.TryGetByRelativePath(lower, out _))
            {
                return true;
            }

            if (lower == "mapquest.txt")
            {
                return true;
            }

            if (lower == "makeitem.txt")
            {
                return true;
            }

            if (lower.StartsWith("routes/", StringComparison.Ordinal))
            {
                return true;
            }

            if (lower.StartsWith("values/", StringComparison.Ordinal))
            {
                return true;
            }

            for (var i = 0; i < ScriptDirectoryPrefixes.Length; i++)
            {
                if (lower.StartsWith(ScriptDirectoryPrefixes[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return lower.StartsWith("questdiary/", StringComparison.Ordinal)
                   && IsNumberedQuestDiaryScript(lower);
        }

        private static bool IsNumberedQuestDiaryScript(string lowerRelativePath)
        {
            const string questDiaryPrefix = "questdiary/";
            if (!lowerRelativePath.StartsWith(questDiaryPrefix, StringComparison.Ordinal))
            {
                return false;
            }

            var relativeName = lowerRelativePath.Substring(questDiaryPrefix.Length);
            if (relativeName.Contains("/", StringComparison.Ordinal))
            {
                return false;
            }

            var fileName = Path.GetFileNameWithoutExtension(relativeName);
            if (fileName.Length == 0)
            {
                return false;
            }

            for (var i = 0; i < fileName.Length; i++)
            {
                if (!char.IsDigit(fileName[i]))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
