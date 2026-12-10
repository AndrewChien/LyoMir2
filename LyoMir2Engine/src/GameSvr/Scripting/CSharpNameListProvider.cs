namespace GameSvr.Scripting
{
    public sealed class CSharpNameListProvider : INameListProvider
    {
        private readonly IReadOnlyDictionary<string, NameListDefinition> _definitions;
        private readonly NameListDefinition[] _all;

        public CSharpNameListProvider(IReadOnlyDictionary<string, NameListDefinition> definitions)
        {
            _definitions = definitions ?? new Dictionary<string, NameListDefinition>(StringComparer.Ordinal);

            var list = new List<NameListDefinition>();
            foreach (var kv in _definitions)
            {
                if (kv.Value != null)
                {
                    list.Add(kv.Value);
                }
            }

            _all = list.ToArray();
        }

        public IReadOnlyCollection<NameListDefinition> GetAll() => _all;

        public NameListDefinition GetByKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return null;
            }

            foreach (var candidate in EnumerateCandidateKeys(key))
            {
                if (!LogicKey.TryNormalize(candidate, out var normalizedKey))
                {
                    continue;
                }

                if (_definitions.TryGetValue(normalizedKey, out var definition))
                {
                    return definition;
                }
            }

            return null;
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

            if (RuntimeNameListCatalog.TryGetByRelativePath(value, out var runtimeNameList))
            {
                yield return runtimeNameList.LogicalKey;
            }

            while (value.StartsWith("../", StringComparison.Ordinal))
            {
                value = value.Substring(3);
                yield return value;

                if (RuntimeNameListCatalog.TryGetByRelativePath(value, out runtimeNameList))
                {
                    yield return runtimeNameList.LogicalKey;
                }
            }

            if (value.StartsWith("./", StringComparison.Ordinal))
            {
                value = value.Substring(2);
                yield return value;

                if (RuntimeNameListCatalog.TryGetByRelativePath(value, out runtimeNameList))
                {
                    yield return runtimeNameList.LogicalKey;
                }
            }

            var nameListsIndex = value.IndexOf("NameLists/", StringComparison.OrdinalIgnoreCase);
            if (nameListsIndex >= 0)
            {
                yield return value.Substring(nameListsIndex);
                yield break;
            }

            if (!value.StartsWith("NameLists/", StringComparison.OrdinalIgnoreCase))
            {
                yield return "NameLists/" + value;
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
