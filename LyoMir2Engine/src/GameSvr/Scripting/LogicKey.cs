namespace GameSvr.Scripting
{
    public static class LogicKey
    {
        public static bool TryNormalizePath(string pathOrKey, out string normalizedPath)
        {
            normalizedPath = string.Empty;

            if (pathOrKey == null)
            {
                return false;
            }

            var path = pathOrKey.Trim();
            if (path.Length == 0)
            {
                return false;
            }

            path = path.Replace('\\', '/');
            while (path.Contains("//", StringComparison.Ordinal))
            {
                path = path.Replace("//", "/", StringComparison.Ordinal);
            }

            if (path.StartsWith("./", StringComparison.Ordinal))
            {
                path = path.Substring(2);
            }

            path = path.TrimStart('/');
            if (path.Length == 0 || path.EndsWith("/", StringComparison.Ordinal))
            {
                return false;
            }

            if (path.Length >= 3 && char.IsLetter(path[0]) && path[1] == ':' && path[2] == '/')
            {
                return false;
            }

            var segments = path.Split('/');
            for (var i = 0; i < segments.Length; i++)
            {
                if (segments[i].Length == 0 || segments[i] == "..")
                {
                    return false;
                }
            }

            normalizedPath = path.ToLowerInvariant();
            return true;
        }

        public static bool TryNormalize(string keyOrPath, out string normalizedKey)
        {
            normalizedKey = string.Empty;

            if (!TryNormalizePath(keyOrPath, out var normalizedPath))
            {
                return false;
            }

            var key = normalizedPath;
            if (key.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            {
                key = key.Substring(0, key.Length - 4);
            }
            else if (key.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            {
                key = key.Substring(0, key.Length - 3);
            }

            if (key.Length == 0)
            {
                return false;
            }

            normalizedKey = key;
            return true;
        }

        public static string NormalizePathOrThrow(string pathOrKey)
        {
            if (!TryNormalizePath(pathOrKey, out var normalized))
            {
                throw new ArgumentException("无效的逻辑路径。", nameof(pathOrKey));
            }

            return normalized;
        }

        public static string NormalizeOrThrow(string keyOrPath)
        {
            if (!TryNormalize(keyOrPath, out var normalized))
            {
                throw new ArgumentException("无效的逻辑 Key 或路径。", nameof(keyOrPath));
            }

            return normalized;
        }
    }
}
