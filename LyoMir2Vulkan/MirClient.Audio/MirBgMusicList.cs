namespace MirClient.Audio;

public sealed class MirBgMusicList
{
    private static readonly char[] Separators = [':', ' ', '\t'];
    private readonly List<MirBgMusicEntry> _entries;

    private MirBgMusicList(List<MirBgMusicEntry> entries)
    {
        _entries = entries;
        Entries = _entries.AsReadOnly();
    }

    public IReadOnlyList<MirBgMusicEntry> Entries { get; }

    public MirBgMusicList Append(MirBgMusicList additional)
    {
        if (additional._entries.Count == 0)
            return this;

        var entries = new List<MirBgMusicEntry>(_entries.Count + additional._entries.Count);
        entries.AddRange(_entries);
        entries.AddRange(additional._entries);
        return new MirBgMusicList(entries);
    }

    public static bool TryLoad(string filePath, out MirBgMusicList list)
    {
        list = null!;
        if (string.IsNullOrWhiteSpace(filePath))
            return false;

        filePath = Path.GetFullPath(filePath);
        if (!File.Exists(filePath))
            return false;

        var entries = new List<MirBgMusicEntry>();
        foreach (string rawLine in LegacyListTextReader.ReadLines(filePath))
        {
            if (TryParseLine(rawLine, out MirBgMusicEntry entry))
                entries.Add(entry);
        }

        list = new MirBgMusicList(entries);
        return true;
    }

    public static bool TryParseLine(string rawLine, out MirBgMusicEntry entry)
    {
        entry = default;

        string line = rawLine.Trim();
        if (line.Length == 0 || line[0] == ';')
            return false;

        int split = line.IndexOfAny(Separators);
        if (split <= 0)
            return false;

        string mapName = line[..split].Trim();
        string fileName = line[(split + 1)..].TrimStart(Separators).Trim();
        int fileNameEnd = fileName.IndexOfAny(Separators);
        if (fileNameEnd >= 0)
            fileName = fileName[..fileNameEnd].Trim();
        if (mapName.Length == 0 || fileName.Length == 0)
            return false;

        entry = new MirBgMusicEntry(mapName, fileName.Replace('/', '\\'));
        return true;
    }

    public bool TryGetFileName(string mapName, out string fileName)
    {
        if (!string.IsNullOrWhiteSpace(mapName))
        {
            foreach (MirBgMusicEntry entry in _entries)
            {
                if (string.Equals(entry.MapName, mapName.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    fileName = entry.FileName;
                    return true;
                }
            }
        }

        fileName = string.Empty;
        return false;
    }
}

public readonly record struct MirBgMusicEntry(string MapName, string FileName);
