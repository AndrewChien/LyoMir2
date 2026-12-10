using SystemModule.Common;

namespace GameSvr.Scripting
{
    internal static class ValueTableSourceFileSync
    {
        public static int EnsureDefaults(IEnumerable<ValueTableDefinition> tables)
        {
            var added = 0;
            if (tables == null)
            {
                return added;
            }

            foreach (var table in tables)
            {
                added += EnsureDefaults(table);
            }

            return added;
        }

        public static int EnsureDefaults(ValueTableDefinition table)
        {
            if (table == null || !TryResolveSourcePath(table.SourceFileName, out var path))
            {
                return 0;
            }

            var conf = new ConfFile(path);
            conf.Load();
            var added = 0;
            foreach (var section in table.GetSections())
            {
                foreach (var value in section.Value)
                {
                    if (conf.ContainsKey(section.Key, value.Key))
                    {
                        continue;
                    }

                    conf.WriteString(section.Key, value.Key, value.Value);
                    added++;
                }
            }

            if (added > 0)
            {
                conf.SaveToFile();
            }

            return added;
        }

        public static bool TryWriteValue(ValueTableDefinition table, string section, string key, string value)
        {
            if (table == null || string.IsNullOrWhiteSpace(key) || !TryResolveSourcePath(table.SourceFileName, out var path))
            {
                return false;
            }

            var conf = new ConfFile(path);
            conf.Load();
            conf.WriteString(section ?? string.Empty, key.Trim(), value ?? string.Empty);
            conf.SaveToFile();
            return true;
        }

        private static bool TryResolveSourcePath(string sourceFileName, out string path)
        {
            path = string.Empty;
            if (string.IsNullOrWhiteSpace(sourceFileName))
            {
                return false;
            }

            var normalized = sourceFileName.Trim()
                .Replace('/', Path.DirectorySeparatorChar)
                .Replace('\\', Path.DirectorySeparatorChar);
            var isFullyQualified = (normalized.Length >= 2 && char.IsLetter(normalized[0]) && normalized[1] == ':')
                || normalized.StartsWith(new string(Path.DirectorySeparatorChar, 2), StringComparison.Ordinal);
            if (isFullyQualified)
            {
                path = Path.GetFullPath(normalized);
                return true;
            }

            while (normalized.StartsWith("." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                normalized = normalized.Substring(2);
            }

            while (normalized.StartsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal))
            {
                normalized = normalized.Substring(1);
            }

            var configRoot = string.IsNullOrWhiteSpace(M2Share.sConfigPath)
                ? AppContext.BaseDirectory
                : M2Share.sConfigPath;
            if (StartsWithEnvirSegment(normalized))
            {
                path = Path.GetFullPath(Path.Combine(configRoot, normalized));
            }
            else
            {
                path = Path.GetFullPath(Path.Combine(
                    configRoot,
                    string.IsNullOrWhiteSpace(M2Share.g_Config?.sEnvirDir) ? ".\\Envir\\" : M2Share.g_Config.sEnvirDir,
                    normalized));
            }

            return true;
        }

        private static bool StartsWithEnvirSegment(string value)
        {
            return string.Equals(value, "Envir", StringComparison.OrdinalIgnoreCase)
                || value.StartsWith("Envir" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                || value.StartsWith("Envir" + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }
    }
}
