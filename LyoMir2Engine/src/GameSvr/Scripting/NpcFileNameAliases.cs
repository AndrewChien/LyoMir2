using System.Text;

namespace GameSvr.Scripting
{
    internal static class NpcFileNameAliases
    {
        public static IEnumerable<string> Enumerate(string npcFileName)
        {
            if (string.IsNullOrWhiteSpace(npcFileName))
            {
                yield break;
            }

            var original = npcFileName.Trim().Replace('\\', '/');
            var emitted = new HashSet<string>(StringComparer.Ordinal);
            foreach (var candidate in EnumerateWithoutDeduplication(original))
            {
                if (emitted.Add(candidate))
                {
                    yield return candidate;
                }
            }

            var withoutExtension = RemoveKnownScriptExtension(original);
            if (!string.Equals(withoutExtension, original, StringComparison.Ordinal))
            {
                foreach (var candidate in EnumerateWithoutDeduplication(withoutExtension))
                {
                    if (emitted.Add(candidate))
                    {
                        yield return candidate;
                    }
                }
            }
        }

        private static IEnumerable<string> EnumerateWithoutDeduplication(string npcFileName)
        {
            yield return npcFileName;
            var lastSlash = npcFileName.LastIndexOf('/');
            var prefix = lastSlash >= 0 ? npcFileName.Substring(0, lastSlash + 1) : string.Empty;
            var lastSegment = lastSlash >= 0 ? npcFileName.Substring(lastSlash + 1) : npcFileName;

            if (lastSegment.Length == 0)
            {
                yield break;
            }

            var removed = RemoveDashBetweenCjkAndAscii(lastSegment);
            if (!string.Equals(removed, lastSegment, StringComparison.Ordinal))
            {
                yield return prefix + removed;
            }

            var inserted = InsertDashBetweenCjkAndAscii(lastSegment);
            if (!string.Equals(inserted, lastSegment, StringComparison.Ordinal))
            {
                yield return prefix + inserted;
            }
        }

        private static string RemoveKnownScriptExtension(string text)
        {
            if (text.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            {
                return text.Substring(0, text.Length - 4);
            }

            if (text.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            {
                return text.Substring(0, text.Length - 3);
            }

            return text;
        }

        private static string RemoveDashBetweenCjkAndAscii(string text)
        {
            var sb = new StringBuilder(text.Length);
            for (var i = 0; i < text.Length; i++)
            {
                var ch = text[i];
                if (ch == '-' && i > 0 && i < text.Length - 1 && IsCjk(text[i - 1]) && IsAsciiAlphaNum(text[i + 1]))
                {
                    continue;
                }

                sb.Append(ch);
            }

            return sb.ToString();
        }

        private static string InsertDashBetweenCjkAndAscii(string text)
        {
            var sb = new StringBuilder(text.Length + 2);
            for (var i = 0; i < text.Length; i++)
            {
                var ch = text[i];
                sb.Append(ch);

                if (i < text.Length - 1 && ch != '-' && IsCjk(ch) && IsAsciiAlphaNum(text[i + 1]) && text[i + 1] != '-')
                {
                    sb.Append('-');
                }
            }

            return sb.ToString();
        }

        private static bool IsAsciiAlphaNum(char ch)
        {
            return ch <= 0x7F && char.IsLetterOrDigit(ch);
        }

        private static bool IsCjk(char ch)
        {
            return (ch >= 0x4E00 && ch <= 0x9FFF) || (ch >= 0x3400 && ch <= 0x4DBF);
        }
    }
}
