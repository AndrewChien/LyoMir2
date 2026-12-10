namespace GameSvr.Scripting
{
    public static class CSharpScriptPathResolver
    {
        public static string Resolve(string configuredPath)
        {
            var path = string.IsNullOrWhiteSpace(configuredPath)
                ? ".\\Envir\\CSharpScripts"
                : configuredPath.Trim();
            path = path
                .Replace('/', Path.DirectorySeparatorChar)
                .Replace('\\', Path.DirectorySeparatorChar);

            var isFullyQualified = (path.Length >= 2 && char.IsLetter(path[0]) && path[1] == ':')
                || path.StartsWith(new string(Path.DirectorySeparatorChar, 2), StringComparison.Ordinal);
            if (isFullyQualified)
            {
                return Path.GetFullPath(path);
            }

            while (path.StartsWith("." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                path = path.Substring(2);
            }

            while (path.StartsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal))
            {
                path = path.Substring(1);
            }

            var configRoot = string.IsNullOrWhiteSpace(M2Share.sConfigPath)
                ? AppContext.BaseDirectory
                : M2Share.sConfigPath;
            return Path.GetFullPath(Path.Combine(configRoot, path));
        }
    }
}
