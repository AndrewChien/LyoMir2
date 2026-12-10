using System.Text;

namespace GameSvr
{
    public static class ItemNameNormalizer
    {
        public static string NormalizeForLookup(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(name.Length);
            foreach (var ch in name)
            {
                if (char.IsWhiteSpace(ch))
                {
                    continue;
                }

                if (ch is '《' or '》' or '【' or '】' or '[' or ']' or '<' or '>' or '“' or '”' or '"')
                {
                    continue;
                }

                sb.Append(ch);
            }

            var value = sb.ToString().Trim();
            if (value.Length == 0)
            {
                return string.Empty;
            }

            var open = value.LastIndexOf('(');
            var closeChar = ')';
            if (open < 0)
            {
                open = value.LastIndexOf('（');
                closeChar = '）';
            }

            if (open > 0 && value.Length > open + 2 && value[value.Length - 1] == closeChar)
            {
                var inner = value.Substring(open + 1, value.Length - open - 2);
                if (!string.IsNullOrWhiteSpace(inner) &&
                    (inner.Contains('书') || inner.Contains("技能") || inner.Contains("秘籍")))
                {
                    value = value.Substring(0, open).Trim();
                }
            }

            if (value.EndsWith("技能书", StringComparison.Ordinal))
            {
                value = value.Substring(0, value.Length - 3);
            }
            else if (value.EndsWith("秘籍", StringComparison.Ordinal))
            {
                value = value.Substring(0, value.Length - 2);
            }
            else if (value.EndsWith("书", StringComparison.Ordinal))
            {
                value = value.Substring(0, value.Length - 1);
            }

            if (value.StartsWith("技能书", StringComparison.Ordinal))
            {
                value = value.Substring(3).TrimStart('：', ':', '-', '_', ' ', '\t', '　');
            }
            else if (value.StartsWith("秘籍", StringComparison.Ordinal))
            {
                value = value.Substring(2).TrimStart('：', ':', '-', '_', ' ', '\t', '　');
            }
            else if (value.StartsWith("书", StringComparison.Ordinal))
            {
                value = value.Substring(1).TrimStart('：', ':', '-', '_', ' ', '\t', '　');
            }

            return value.Trim();
        }
    }
}
