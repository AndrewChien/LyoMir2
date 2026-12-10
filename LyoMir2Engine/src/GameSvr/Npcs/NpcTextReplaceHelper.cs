using System;

namespace GameSvr
{
    internal static class NpcTextReplaceHelper
    {
        public static string ReplaceFirstIgnoreCase(string source, string token, string replacement)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(token))
            {
                return source;
            }

            var index = source.IndexOf(token, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                return source;
            }

            var prefix = source.Substring(0, index);
            var suffix = source.Substring(index + token.Length);
            return prefix + (replacement ?? string.Empty) + suffix;
        }
    }
}
