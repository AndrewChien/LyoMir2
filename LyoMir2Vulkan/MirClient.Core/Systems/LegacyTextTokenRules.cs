namespace MirClient.Core.Systems;

public static class LegacyTextTokenRules
{
    public static string GetValidStr3(string? str, ReadOnlySpan<char> dividers, out string dest)
    {
        dest = string.Empty;
        if (string.IsNullOrEmpty(str))
            return string.Empty;

        int tokenStart = -1;
        for (int i = 0; i <= str.Length; i++)
        {
            bool atEnd = i >= str.Length;
            bool divider = !atEnd && Contains(dividers, str[i]);
            if (atEnd || divider)
            {
                if (tokenStart >= 0 && i > tokenStart)
                {
                    dest = str[tokenStart..i];
                    return i + 1 < str.Length ? str[(i + 1)..] : string.Empty;
                }

                if (atEnd)
                    return string.Empty;
            }
            else if (tokenStart < 0)
            {
                tokenStart = i;
            }
        }

        return string.Empty;
    }

    private static bool Contains(ReadOnlySpan<char> values, char value)
    {
        for (int i = 0; i < values.Length; i++)
        {
            if (values[i] == value)
                return true;
        }

        return false;
    }
}
