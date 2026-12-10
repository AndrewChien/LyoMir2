namespace LyoMicroServer.Shared.Hashing;

public static class HashUtils
{
    public static string Md5HexOfString(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        return ToLowerHex(MD5.HashData(bytes));
    }

    public static string Md5HexOfFile(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        return ToLowerHex(MD5.HashData(stream));
    }

    public static string ToLowerHex(ReadOnlySpan<byte> bytes)
    {
        Span<char> chars = stackalloc char[bytes.Length * 2];
        for (var i = 0; i < bytes.Length; i++)
        {
            var b = bytes[i];
            chars[i * 2] = GetHexNibble(b >> 4);
            chars[i * 2 + 1] = GetHexNibble(b & 0xF);
        }

        return new string(chars);
    }

    private static char GetHexNibble(int value) => (char)(value < 10 ? ('0' + value) : ('a' + (value - 10)));
}

