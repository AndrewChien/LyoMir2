using System.Text;
using MirClient.Protocol.Text;

namespace MirClient.Core.LegacyUi;

public static class MirLegacyAnsiText
{
    public static Encoding Encoding => GbkEncoding.Instance;

    public static int ByteCount(string? text)
    {
        return string.IsNullOrEmpty(text) ? 0 : Encoding.GetByteCount(text);
    }

    public static int ClampByteIndex(string? text, int byteIndex)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        int total = ByteCount(text);
        if (byteIndex <= 0)
            return 0;
        if (byteIndex >= total)
            return total;

        int current = 0;
        foreach (Rune rune in text.EnumerateRunes())
        {
            int next = current + Encoding.GetByteCount(rune.ToString());
            if (byteIndex < next)
                return current;
            if (byteIndex == next)
                return next;

            current = next;
        }

        return total;
    }

    public static int MoveByteIndex(string? text, int byteIndex, int direction)
    {
        if (string.IsNullOrEmpty(text) || direction == 0)
            return ClampByteIndex(text, byteIndex);

        int current = ClampByteIndex(text, byteIndex);
        if (direction > 0)
        {
            foreach ((int start, int end) in EnumerateByteSpans(text))
            {
                if (start >= current)
                    return end;
            }

            return ByteCount(text);
        }

        int previous = 0;
        foreach ((int start, int end) in EnumerateByteSpans(text))
        {
            if (end >= current)
                return start;

            previous = start;
        }

        return previous;
    }

    public static string CopyByBytes(string? text, int startByteOneBased, int byteCount)
    {
        if (string.IsNullOrEmpty(text) || byteCount <= 0)
            return string.Empty;

        int start = Math.Max(0, startByteOneBased - 1);
        int end = start + byteCount;
        return SliceByBytes(text, start, end);
    }

    public static string SliceByBytes(string text, int startByteInclusive, int endByteExclusive)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        int start = ClampByteIndex(text, startByteInclusive);
        int end = ClampByteIndex(text, endByteExclusive);
        if (end <= start)
            return string.Empty;

        int current = 0;
        var builder = new StringBuilder();
        foreach (Rune rune in text.EnumerateRunes())
        {
            string value = rune.ToString();
            int next = current + Encoding.GetByteCount(value);
            if (next > start && current < end)
                builder.Append(value);

            current = next;
            if (current >= end)
                break;
        }

        return builder.ToString();
    }

    public static string RemoveRange(string text, int startByteInclusive, int endByteExclusive)
    {
        int start = ClampByteIndex(text, startByteInclusive);
        int end = ClampByteIndex(text, endByteExclusive);
        if (end <= start)
            return text;

        return SliceByBytes(text, 0, start) + SliceByBytes(text, end, ByteCount(text));
    }

    public static string InsertAt(string text, int byteIndex, string insertion)
    {
        int index = ClampByteIndex(text, byteIndex);
        return SliceByBytes(text, 0, index) + insertion + SliceByBytes(text, index, ByteCount(text));
    }

    public static string Truncate(string text, int maxBytes)
    {
        if (maxBytes <= 0 || ByteCount(text) <= maxBytes)
            return text;

        return SliceByBytes(text, 0, maxBytes);
    }

    private static IEnumerable<(int Start, int End)> EnumerateByteSpans(string text)
    {
        int current = 0;
        foreach (Rune rune in text.EnumerateRunes())
        {
            int next = current + Encoding.GetByteCount(rune.ToString());
            yield return (current, next);
            current = next;
        }
    }
}
