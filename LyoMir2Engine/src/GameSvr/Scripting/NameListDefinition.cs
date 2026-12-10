namespace GameSvr.Scripting
{
    public sealed class NameListDefinition
    {
        public string Key { get; }
        private readonly HashSet<string> _values = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public IReadOnlyCollection<string> Values => _values;

        public NameListDefinition(string key)
        {
            Key = LogicKey.NormalizeOrThrow(key);
        }

        public NameListDefinition Add(string value)
        {
            var normalized = (value ?? string.Empty).Trim();
            if (normalized.Length > 0)
            {
                _values.Add(normalized);
            }

            return this;
        }

        public bool Remove(string value)
        {
            return _values.Remove((value ?? string.Empty).Trim());
        }

        public void Clear()
        {
            _values.Clear();
        }

        public bool Contains(string value)
        {
            return _values.Contains((value ?? string.Empty).Trim());
        }
    }
}
