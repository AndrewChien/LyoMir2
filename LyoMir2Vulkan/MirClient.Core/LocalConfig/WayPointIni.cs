using System.Text;
using MirClient.Protocol.Text;

namespace MirClient.Core.LocalConfig;

public static class WayPointIni
{
    private const string KeyName = "WayPoint";
    private static readonly UTF8Encoding Utf8NoBomStrict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public static IReadOnlyList<(int X, int Y)> Load(string filePath, string mapTitle)
    {
        if (string.IsNullOrWhiteSpace(filePath) || string.IsNullOrWhiteSpace(mapTitle) || !File.Exists(filePath))
            return Array.Empty<(int X, int Y)>();

        string text = ReadConfigText(filePath);
        string value = GetIniValue(text, mapTitle.Trim(), KeyName);
        return Parse(value);
    }

    public static void Save(string filePath, string mapTitle, IReadOnlyList<(int X, int Y)>? points)
    {
        if (string.IsNullOrWhiteSpace(filePath) || string.IsNullOrWhiteSpace(mapTitle))
            return;

        string? dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        string text = File.Exists(filePath) ? ReadConfigText(filePath) : string.Empty;
        string updated = SetIniValue(text, mapTitle.Trim(), KeyName, Build(points));
        File.WriteAllText(filePath, updated, Utf8NoBomStrict);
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

    private static string GetIniValue(string text, string sectionName, string keyName)
    {
        bool inSection = false;
        foreach (string rawLine in EnumerateLines(text))
        {
            string line = rawLine.Trim();
            if (line.Length == 0 || line[0] is ';' or '#')
                continue;

            if (IsSectionLine(line, out string currentSection))
            {
                inSection = string.Equals(currentSection, sectionName, StringComparison.OrdinalIgnoreCase);
                continue;
            }

            if (!inSection)
                continue;

            int equal = line.IndexOf('=');
            if (equal < 0)
                continue;

            string key = line[..equal].Trim();
            if (string.Equals(key, keyName, StringComparison.OrdinalIgnoreCase))
                return line[(equal + 1)..].Trim();
        }

        return string.Empty;
    }

    private static string SetIniValue(string text, string sectionName, string keyName, string value)
    {
        string[] lines = SplitLines(text);
        var output = new List<string>(Math.Max(lines.Length + 3, 4));
        bool inSection = false;
        bool sectionFound = false;
        bool keyWritten = false;

        for (int i = 0; i < lines.Length; i++)
        {
            string rawLine = lines[i];
            string trimmed = rawLine.Trim();

            if (IsSectionLine(trimmed, out string currentSection))
            {
                if (inSection && !keyWritten)
                {
                    output.Add($"{keyName}={value}");
                    keyWritten = true;
                }

                inSection = string.Equals(currentSection, sectionName, StringComparison.OrdinalIgnoreCase);
                sectionFound |= inSection;
                output.Add(rawLine);
                continue;
            }

            if (inSection)
            {
                int equal = trimmed.IndexOf('=');
                if (equal >= 0)
                {
                    string key = trimmed[..equal].Trim();
                    if (string.Equals(key, keyName, StringComparison.OrdinalIgnoreCase))
                    {
                        if (!keyWritten)
                        {
                            output.Add($"{keyName}={value}");
                            keyWritten = true;
                        }

                        continue;
                    }
                }
            }

            output.Add(rawLine);
        }

        if (sectionFound)
        {
            if (!keyWritten)
                output.Add($"{keyName}={value}");
        }
        else
        {
            if (output.Count > 0 && output[^1].Length != 0)
                output.Add(string.Empty);

            output.Add($"[{sectionName}]");
            output.Add($"{keyName}={value}");
        }

        return string.Join(Environment.NewLine, output) + Environment.NewLine;
    }

    private static bool IsSectionLine(string line, out string sectionName)
    {
        if (line.Length >= 2 && line[0] == '[' && line[^1] == ']')
        {
            sectionName = line[1..^1].Trim();
            return true;
        }

        sectionName = string.Empty;
        return false;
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

    private static string[] SplitLines(string text)
    {
        if (string.IsNullOrEmpty(text))
            return Array.Empty<string>();

        string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n', StringSplitOptions.None);
        return TrimTrailingEmptyLines(lines);
    }

    private static IReadOnlyList<(int X, int Y)> Parse(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Array.Empty<(int X, int Y)>();

        var list = new List<(int X, int Y)>(32);

        string s = value;
        while (true)
        {
            s = s.TrimStart();
            if (s.Length == 0)
                break;

            int space = s.IndexOf(' ');
            string token = space >= 0 ? s[..space] : s;
            s = space >= 0 ? s[(space + 1)..] : string.Empty;

            if (token.Length == 0)
                continue;

            int comma = token.IndexOf(',');
            if (comma <= 0 || comma >= token.Length - 1)
                continue;

            if (!int.TryParse(token[..comma], out int x))
                continue;
            if (!int.TryParse(token[(comma + 1)..], out int y))
                continue;

            list.Add((x, y));
        }

        return list;
    }

    private static string Build(IReadOnlyList<(int X, int Y)>? points)
    {
        if (points is not { Count: > 0 })
            return string.Empty;

        var sb = new StringBuilder(points.Count * 12);
        for (int i = 0; i < points.Count; i++)
        {
            (int x, int y) = points[i];
            sb.Append(x);
            sb.Append(',');
            sb.Append(y);
            sb.Append(' ');
        }

        return sb.ToString();
    }

    private static string[] TrimTrailingEmptyLines(string[] lines)
    {
        int count = lines.Length;
        while (count > 0 && lines[count - 1].Length == 0)
            count--;

        if (count == lines.Length)
            return lines;

        return lines[..count];
    }
}
