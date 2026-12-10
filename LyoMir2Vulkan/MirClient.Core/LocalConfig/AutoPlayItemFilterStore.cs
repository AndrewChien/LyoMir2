using System.Text;
using MirClient.Protocol.Text;

namespace MirClient.Core.LocalConfig;

public sealed class AutoPlayItemFilterStore
{
    private static readonly UTF8Encoding Utf8NoBomStrict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private static readonly char[] Separators = [',', ' ', '\t'];

    private readonly Dictionary<string, ItemFilterRule> _rules = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, ItemFilterRule> Rules => _rules;

    public void Clear() => _rules.Clear();

    public LoadResult LoadFromFile(string filePath, bool createIfMissing)
    {
        _rules.Clear();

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
            if (!TryParseRuleLine(rawLine, out string name, out bool rare))
                continue;

            _rules[name] = new ItemFilterRule(name, rare);
        }

        return new LoadResult(Loaded: true, Created: false, Count: _rules.Count, FilePath: filePath);
    }

    public static bool TryParseRuleLine(string rawLine, out string name, out bool rare)
    {
        name = string.Empty;
        rare = false;

        string line = rawLine.Trim();
        if (line.Length == 0 || line[0] == ';')
            return false;

        int split = line.IndexOfAny(Separators);
        if (split < 0)
        {
            name = line;
            return name.Length > 0;
        }

        name = line[..split].Trim();
        if (name.Length == 0)
            return false;

        rare = line[(split + 1)..].Trim().Length > 0;
        return true;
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

    public readonly record struct ItemFilterRule(string Name, bool Rare);

    public readonly record struct LoadResult(bool Loaded, bool Created, int Count, string FilePath);
}
