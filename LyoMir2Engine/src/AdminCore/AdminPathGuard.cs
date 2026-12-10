namespace AdminCore;

public static class AdminPathGuard
{
    public static string RequirePathUnderRoot(string rootPath, string targetPath)
    {
        if (string.IsNullOrWhiteSpace(rootPath))
        {
            throw new ArgumentException("根路径不能为空。", nameof(rootPath));
        }

        if (string.IsNullOrWhiteSpace(targetPath))
        {
            throw new ArgumentException("目标路径不能为空。", nameof(targetPath));
        }

        var fullRoot = Path.GetFullPath(rootPath);
        var fullTarget = Path.GetFullPath(targetPath);
        var normalizedRoot = fullRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        if (!fullTarget.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(fullTarget, fullRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("检测到越界路径访问。");
        }

        return fullTarget;
    }

    public static string RequirePathUnderAnyRoot(IEnumerable<string> rootPaths, string targetPath)
    {
        if (rootPaths == null)
        {
            throw new ArgumentNullException(nameof(rootPaths));
        }

        var roots = rootPaths.Where(path => !string.IsNullOrWhiteSpace(path)).ToArray();
        if (roots.Length == 0)
        {
            throw new ArgumentException("根路径集合不能为空。", nameof(rootPaths));
        }

        foreach (var root in roots)
        {
            try
            {
                return RequirePathUnderRoot(root, targetPath);
            }
            catch (InvalidOperationException)
            {
            }
        }

        throw new InvalidOperationException("检测到越界路径访问。");
    }
}
