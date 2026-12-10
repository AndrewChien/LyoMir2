namespace GameSvr.Scripting
{
    public sealed class CSharpValueProvider : IValueProvider
    {
        private readonly IReadOnlyDictionary<string, ValueTableDefinition> _tables;
        private readonly ValueTableDefinition[] _all;

        public CSharpValueProvider(IReadOnlyDictionary<string, ValueTableDefinition> tables)
        {
            _tables = tables ?? new Dictionary<string, ValueTableDefinition>(StringComparer.Ordinal);

            var list = new List<ValueTableDefinition>();
            foreach (var kv in _tables)
            {
                if (kv.Value != null)
                {
                    list.Add(kv.Value);
                }
            }

            _all = list.ToArray();
        }

        public IReadOnlyCollection<ValueTableDefinition> GetAll() => _all;

        public bool TryGetTable(string tableKey, out ValueTableDefinition table)
        {
            table = null;

            if (string.IsNullOrWhiteSpace(tableKey))
            {
                return false;
            }

            foreach (var candidate in EnumerateCandidateKeys(tableKey))
            {
                if (!LogicKey.TryNormalize(candidate, out var normalizedKey))
                {
                    continue;
                }

                if (_tables.TryGetValue(normalizedKey, out table) && table != null)
                {
                    return true;
                }
            }

            return false;
        }

        public bool TryGet(string tableKey, string section, string key, out string value)
        {
            value = string.Empty;

            return TryGetTable(tableKey, out var table)
                && table.TryGet(section, key, out value);
        }

        private static IEnumerable<string> EnumerateCandidateKeys(string key)
        {
            var value = (key ?? string.Empty).Trim().Replace('\\', '/');
            if (value.Length == 0)
            {
                yield break;
            }

            foreach (var candidate in EnumerateCandidateKeysCore(value))
            {
                yield return candidate;

                var withoutExtension = RemoveKnownScriptExtension(candidate);
                if (!string.Equals(withoutExtension, candidate, StringComparison.Ordinal))
                {
                    yield return withoutExtension;
                }
            }
        }

        private static IEnumerable<string> EnumerateCandidateKeysCore(string value)
        {
            yield return value;

            while (value.StartsWith("../", StringComparison.Ordinal))
            {
                value = value.Substring(3);
                yield return value;
            }

            if (value.StartsWith("./", StringComparison.Ordinal))
            {
                value = value.Substring(2);
                yield return value;
            }

            var valuesIndex = value.IndexOf("Values/", StringComparison.OrdinalIgnoreCase);
            if (valuesIndex >= 0)
            {
                yield return value.Substring(valuesIndex);
                yield break;
            }

            if (!value.StartsWith("Values/", StringComparison.OrdinalIgnoreCase))
            {
                yield return "Values/" + value;
            }
        }

        private static string RemoveKnownScriptExtension(string value)
        {
            return value.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) ||
                value.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
                    ? value.Substring(0, value.Length - Path.GetExtension(value).Length)
                    : value;
        }
    }
}
