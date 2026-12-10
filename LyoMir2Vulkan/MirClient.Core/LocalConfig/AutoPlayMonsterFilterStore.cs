using System.Text;
using MirClient.Protocol.Text;

namespace MirClient.Core.LocalConfig;

public sealed class AutoPlayMonsterFilterStore
{
    private static readonly UTF8Encoding Utf8NoBomStrict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private readonly HashSet<string> _names = new(StringComparer.Ordinal);

    public IReadOnlySet<string> Names => _names;

    public void Clear() => _names.Clear();

    public LoadResult LoadFromFile(string filePath, bool createIfMissing)
    {
        _names.Clear();

        if (string.IsNullOrWhiteSpace(filePath))
            return new LoadResult(Loaded: false, Created: false, Count: 0, FilePath: string.Empty);

        if (!File.Exists(filePath))
        {
            bool created = false;
            if (createIfMissing)
            {
                string? dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrWhiteSpace(dir))
                    Directory.CreateDirectory(dir);

                File.WriteAllText(filePath, string.Empty, Utf8NoBomStrict);
                created = true;
            }

            return new LoadResult(Loaded: false, Created: created, Count: 0, FilePath: filePath);
        }

        string text = ReadConfigText(filePath);
        foreach (string rawLine in EnumerateLines(text))
        {
            if (!TryParseRuleLine(rawLine, out string name))
                continue;

            _names.Add(name);
        }

        return new LoadResult(Loaded: true, Created: false, Count: _names.Count, FilePath: filePath);
    }

    public static bool TryParseRuleLine(string rawLine, out string name)
    {
        name = rawLine.Trim();
        return name.Length > 0 && name[0] != ';';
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

    private static IEnumerable<string> EnumerateLines(string text)
    {
        if (string.IsNullOrEmpty(text))
            yield break;

        using var reader = new StringReader(text);
        string? line;
        while ((line = reader.ReadLine()) != null)
            yield return line;
    }

    public readonly record struct LoadResult(bool Loaded, bool Created, int Count, string FilePath);
}
