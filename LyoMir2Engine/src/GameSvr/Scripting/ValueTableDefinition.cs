namespace GameSvr.Scripting
{
    public sealed class ValueTableDefinition
    {
        public string Key { get; }
        public string SourceFileName { get; }

        private readonly Dictionary<string, Dictionary<string, string>> _sections = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        public ValueTableDefinition(string key, string sourceFileName = "")
        {
            Key = LogicKey.NormalizeOrThrow(key);
            SourceFileName = (sourceFileName ?? string.Empty).Trim();
        }

        public IEnumerable<KeyValuePair<string, IReadOnlyDictionary<string, string>>> GetSections()
        {
            foreach (var section in _sections)
            {
                yield return new KeyValuePair<string, IReadOnlyDictionary<string, string>>(section.Key, section.Value);
            }
        }

        public ValueTableDefinition Set(string section, string key, string value)
        {
            var normalizedSection = (section ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("key 不能为空。", nameof(key));
            }

            var normalizedKey = key.Trim();
            if (!_sections.TryGetValue(normalizedSection, out var dict))
            {
                dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                _sections.Add(normalizedSection, dict);
            }

            dict[normalizedKey] = value ?? string.Empty;
            return this;
        }

        public bool TryGet(string section, string key, out string value)
        {
            value = string.Empty;

            if (string.IsNullOrWhiteSpace(key))
            {
                return false;
            }

            var normalizedSection = (section ?? string.Empty).Trim();
            var normalizedKey = key.Trim();

            if (!_sections.TryGetValue(normalizedSection, out var dict))
            {
                return false;
            }

            return dict.TryGetValue(normalizedKey, out value);
        }
    }
}
