namespace LyoMicroServer.Shared.Formats;

public static class DelphiBinary
{
    public static string ReadShortString(ReadOnlySpan<byte> buffer, int offset, int maxLen)
    {
        if (offset < 0 || offset >= buffer.Length)
        {
            return string.Empty;
        }

        var len = buffer[offset];
        if (len == 0)
        {
            return string.Empty;
        }

        if (len > maxLen)
        {
            len = (byte)maxLen;
        }

        var start = offset + 1;
        if (start >= buffer.Length)
        {
            return string.Empty;
        }

        var available = Math.Min(len, buffer.Length - start);
        return Encoding.Latin1.GetString(buffer.Slice(start, available));
    }

    public static void WriteShortString(Span<byte> buffer, int offset, int maxLen, string value)
    {
        if (offset < 0 || offset >= buffer.Length)
        {
            return;
        }

        var bytes = Encoding.Latin1.GetBytes(value);
        var len = Math.Min(bytes.Length, maxLen);

        buffer[offset] = (byte)len;
        var start = offset + 1;
        var maxCopy = Math.Min(len, buffer.Length - start);
        bytes.AsSpan(0, maxCopy).CopyTo(buffer.Slice(start, maxCopy));
        buffer.Slice(start + maxCopy, Math.Min(maxLen - maxCopy, buffer.Length - (start + maxCopy))).Clear();
    }
}

