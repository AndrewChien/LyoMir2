namespace GameSvr.Scripting
{
    public static class NpcPageKeys
    {
        public static string NormalizePageKey(string pageKey)
        {
            if (string.IsNullOrWhiteSpace(pageKey))
            {
                return string.Empty;
            }

            var key = pageKey.Trim();
            if (key.StartsWith("[@", StringComparison.Ordinal) && key.EndsWith("]", StringComparison.Ordinal))
            {
                return key;
            }

            return "[" + NormalizeLabel(key) + "]";
        }

        public static string NormalizeLabel(string labelOrPageKey)
        {
            if (string.IsNullOrWhiteSpace(labelOrPageKey))
            {
                return string.Empty;
            }

            var label = labelOrPageKey.Trim();
            if (label.StartsWith("[@", StringComparison.Ordinal) && label.EndsWith("]", StringComparison.Ordinal) && label.Length >= 3)
            {
                return label.Substring(1, label.Length - 2);
            }

            if (label.StartsWith("@", StringComparison.Ordinal))
            {
                return label;
            }

            return "@" + label;
        }

        public static string NormalizeInputPageKey(string inputPageKey)
        {
            if (string.IsNullOrWhiteSpace(inputPageKey))
            {
                return string.Empty;
            }

            var key = inputPageKey.Trim();
            if (key.StartsWith("[@@", StringComparison.OrdinalIgnoreCase) && key.EndsWith("]", StringComparison.Ordinal))
            {
                return key;
            }

            if (key.StartsWith("[@", StringComparison.OrdinalIgnoreCase) && key.EndsWith("]", StringComparison.Ordinal))
            {
                return "[@@" + key.Substring(2);
            }

            if (key.StartsWith("@@", StringComparison.OrdinalIgnoreCase))
            {
                return "[" + key + "]";
            }

            if (key.StartsWith("@", StringComparison.Ordinal))
            {
                return "[@@" + key.Substring(1) + "]";
            }

            return "[@@" + key + "]";
        }

        internal static NpcPageKeyParts Parse(string pageKey)
        {
            var normalized = NormalizePageKey(pageKey);
            var definition = normalized;
            IReadOnlyList<string> args = Array.Empty<string>();

            if (normalized.Length > 3)
            {
                var label = normalized.Substring(1, normalized.Length - 2);
                var open = label.IndexOf('(');
                if (open > 0 && label.EndsWith(")", StringComparison.Ordinal))
                {
                    var argsText = label.Substring(open + 1, label.Length - open - 2);
                    args = SplitArgs(argsText);
                    definition = "[" + label.Substring(0, open) + "()]";
                }
            }

            return new NpcPageKeyParts(normalized, definition, args);
        }

        private static IReadOnlyList<string> SplitArgs(string argsText)
        {
            if (string.IsNullOrWhiteSpace(argsText))
            {
                return Array.Empty<string>();
            }

            return argsText.Split(',')
                .Select(arg => arg.Trim())
                .ToArray();
        }
    }

    internal sealed class NpcPageKeyParts
    {
        public NpcPageKeyParts(string pageKey, string definitionKey, IReadOnlyList<string> args)
        {
            PageKey = pageKey ?? string.Empty;
            DefinitionKey = definitionKey ?? string.Empty;
            Args = args ?? Array.Empty<string>();
        }

        public string PageKey { get; }
        public string DefinitionKey { get; }
        public IReadOnlyList<string> Args { get; }
    }
}
