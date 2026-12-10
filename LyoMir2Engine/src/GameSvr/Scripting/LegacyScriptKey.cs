namespace GameSvr.Scripting
{
    public static class LegacyScriptKey
    {
        public static string Build(string scriptPath, string scriptName)
        {
            var normalizedPath = NormalizePart(scriptPath, allowExtensionRemoval: false);
            var normalizedName = NormalizePart(scriptName, allowExtensionRemoval: false);
            var rawKey = string.IsNullOrEmpty(normalizedPath)
                ? normalizedName
                : normalizedPath + "/" + normalizedName;

            return LogicKey.TryNormalize(rawKey, out var logicKey)
                ? logicKey
                : rawKey.ToLowerInvariant();
        }

        public static string BuildFilePath(string scriptPath, string scriptName)
        {
            var fileName = NormalizePart(scriptName, allowExtensionRemoval: true) + ".txt";
            var normalizedPath = NormalizePart(scriptPath, allowExtensionRemoval: false);

            return Path.Combine(
                M2Share.sConfigPath,
                M2Share.g_Config.sEnvirDir,
                ToPlatformPath(normalizedPath),
                ToPlatformPath(fileName));
        }

        private static string NormalizePart(string value, bool allowExtensionRemoval)
        {
            if (!LogicKey.TryNormalizePath(value, out var normalized))
            {
                return string.Empty;
            }

            if (allowExtensionRemoval && normalized.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized.Substring(0, normalized.Length - 4);
            }

            return normalized;
        }

        private static string ToPlatformPath(string value)
        {
            return (value ?? string.Empty)
                .Replace('/', Path.DirectorySeparatorChar)
                .Replace('\\', Path.DirectorySeparatorChar);
        }
    }
}
