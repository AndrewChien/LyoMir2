using System.Globalization;

namespace MirClient.Audio;

public sealed class MirSoundList
{
    private static readonly char[] Separators = [':', ' ', '\t'];
    private readonly Dictionary<int, string> _relativePaths;

    private MirSoundList(Dictionary<int, string> relativePaths)
    {
        _relativePaths = relativePaths;
    }

    public int Count => _relativePaths.Count;

    public MirSoundList Merge(MirSoundList additional)
    {
        if (additional._relativePaths.Count == 0)
            return this;

        var paths = new Dictionary<int, string>(_relativePaths);
        foreach (KeyValuePair<int, string> pair in additional._relativePaths)
        {
            if (!paths.ContainsKey(pair.Key))
                paths[pair.Key] = pair.Value;
        }

        return new MirSoundList(paths);
    }

    public static bool TryLoad(string soundListPath, out MirSoundList list)
    {
        list = null!;
        if (string.IsNullOrWhiteSpace(soundListPath))
            return false;

        soundListPath = Path.GetFullPath(soundListPath);
        if (!File.Exists(soundListPath))
            return false;

        var map = new Dictionary<int, string>();
        int legacyMaxIndex = 0;

        foreach (string rawLine in LegacyListTextReader.ReadLines(soundListPath))
        {
            if (!TryParseLine(rawLine, out int id, out string relativePath))
                continue;

            if (id <= legacyMaxIndex)
                continue;

            map[id] = relativePath;
            legacyMaxIndex = id;
        }

        list = new MirSoundList(map);
        return true;
    }

    public static bool TryParseLine(string rawLine, out int id, out string relativePath)
    {
        id = -1;
        relativePath = string.Empty;

        string line = rawLine.Trim();
        if (line.Length == 0 || line[0] == ';')
            return false;

        int split = line.IndexOfAny(Separators);
        if (split <= 0)
            return false;

        ReadOnlySpan<char> left = line.AsSpan(0, split).Trim();
        if (!int.TryParse(left, NumberStyles.Integer, CultureInfo.InvariantCulture, out id) || id < 0)
            return false;

        string rel = line[(split + 1)..].TrimStart(Separators).Trim().Replace('/', '\\');
        if (rel.Length == 0)
            return false;

        relativePath = rel;
        return true;
    }

    public bool TryGetRelativePath(int id, out string relativePath)
    {
        if (_relativePaths.TryGetValue(id, out string? path))
        {
            relativePath = path;
            return true;
        }

        relativePath = string.Empty;
        return false;
    }
}
