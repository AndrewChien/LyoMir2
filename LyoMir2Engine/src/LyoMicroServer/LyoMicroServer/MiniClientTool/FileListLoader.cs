namespace MiniClientTool;

internal static class FileListLoader
{
    public static List<string> Load(string sourceRoot, string? fileListPath)
    {
        if (!string.IsNullOrWhiteSpace(fileListPath))
        {
            var lines = File.ReadAllLines(fileListPath)
                .Select(l => l.Trim())
                .Where(l => l.Length > 0 && !l.StartsWith("#", StringComparison.Ordinal))
                .Select(l => l.Replace('/', '\\'))
                .ToList();
            return lines;
        }

        // Fallback: scan sourceRoot (best-effort).
        return Directory.EnumerateFiles(sourceRoot, "*.*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(sourceRoot, f).Replace('/', '\\'))
            .ToList();
    }

    public static bool IsWzlOrData(string rel)
    {
        var ext = Path.GetExtension(rel).ToUpperInvariant();
        return ext is ".WZL" or ".DATA";
    }

    public static bool IsMap(string rel) => string.Equals(Path.GetExtension(rel), ".MAP", StringComparison.OrdinalIgnoreCase);

    public static bool IsSound(string rel)
    {
        var ext = Path.GetExtension(rel).ToUpperInvariant();
        return ext is ".WAV" or ".MP3" or ".OGG";
    }

    public static bool IsOther(string rel) => !IsWzlOrData(rel) && !IsMap(rel) && !IsSound(rel);
}

