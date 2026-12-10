namespace GameSvr.Scripting
{
    public sealed class MapQuestRegistry
    {
        private readonly Dictionary<string, MapQuestDefinition> _definitions =
            new Dictionary<string, MapQuestDefinition>(StringComparer.Ordinal);

        public int Count => _definitions.Count;
        public IReadOnlyDictionary<string, MapQuestDefinition> Definitions => _definitions;

        public void Register(MapQuestDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (_definitions.ContainsKey(definition.Key))
            {
                throw new InvalidOperationException($"重复的 MapQuest Key：{definition.Key}");
            }

            _definitions.Add(definition.Key, definition);
        }

        public bool TryGet(string key, out MapQuestDefinition definition)
        {
            definition = null;

            if (!LogicKey.TryNormalize(key, out var normalizedKey))
            {
                return false;
            }

            return _definitions.TryGetValue(normalizedKey, out definition);
        }
    }
}
