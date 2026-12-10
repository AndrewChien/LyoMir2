using System.Text;
using MirClient.Protocol.Text;

namespace MirClient.Core.LocalConfig;

public sealed class LegacyNameList
{
    private static readonly UTF8Encoding Utf8NoBomStrict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private readonly HashSet<string> _names;

    public LegacyNameList()
        : this(StringComparer.Ordinal)
    {
    }

    public LegacyNameList(IEqualityComparer<string> comparer)
    {
        _names = new HashSet<string>(comparer ?? StringComparer.Ordinal);
    }

    public IReadOnlySet<string> Names => _names;

    public void Clear() => _names.Clear();

    public int Replace(IEnumerable<string> names)
    {
        _names.Clear();

        foreach (string rawName in names)
        {
            string name = NormalizeEntry(rawName);
            if (name.Length == 0)
                continue;

            _names.Add(name);
        }

        return _names.Count;
    }

    public int LoadFromFile(string filePath)
    {
        return Replace(LoadEntriesFromFile(filePath));
    }

    public static IReadOnlyList<string> LoadEntriesFromFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return Array.Empty<string>();

        var entries = new List<string>();
        string text = ReadConfigText(filePath);
        foreach (string rawLine in EnumerateLines(text))
        {
            string line = NormalizeEntry(rawLine);
            if (line.Length == 0)
                continue;

            entries.Add(line);
        }

        return entries;
    }

    public static void SaveEntriesToFile(string filePath, IEnumerable<string> names)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return;

        string? dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        var entries = new List<string>();
        foreach (string rawName in names)
        {
            string name = NormalizeEntry(rawName);
            if (name.Length == 0)
                continue;

            entries.Add(name);
        }

        File.WriteAllLines(filePath, entries, Utf8NoBomStrict);
    }

    private static string ReadConfigText(string filePath)
    {
        byte[] bytes = File.ReadAllBytes(filePath);
        if (bytes.Length == 0)
            return string.Empty;

        try
        {
            return StripBom(Utf8NoBomStrict.GetString(bytes));
        }
        catch (DecoderFallbackException)
        {
            return StripBom(GbkEncoding.Instance.GetString(bytes));
        }
    }

    private static string StripBom(string text) =>
        text.Length > 0 && text[0] == '\uFEFF' ? text[1..] : text;

    private static string NormalizeEntry(string? raw)
    {
        string line = raw?.Trim() ?? string.Empty;
        return line.Length == 0 || line[0] == ';' ? string.Empty : line;
    }

    private static IEnumerable<string> EnumerateLines(string text)
    {
        if (string.IsNullOrEmpty(text))
            yield break;

        using var reader = new StringReader(text);
        string? line;
        while ((line = reader.ReadLine()) != null)
            yield return line;
    }
}
