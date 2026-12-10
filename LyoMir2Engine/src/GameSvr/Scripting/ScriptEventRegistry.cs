namespace GameSvr.Scripting
{
    public sealed class ScriptEventRegistry
    {
        private readonly Dictionary<string, ScriptEventDefinition> _definitions = new Dictionary<string, ScriptEventDefinition>(StringComparer.Ordinal);

        public int Count => _definitions.Count;
        public IReadOnlyDictionary<string, ScriptEventDefinition> Definitions => _definitions;

        public void Register(ScriptEventDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (_definitions.ContainsKey(definition.Key))
            {
                throw new InvalidOperationException($"重复的事件定义 Key：{definition.Key}");
            }

            _definitions.Add(definition.Key, definition);
        }

        public bool TryGet(string key, out ScriptEventDefinition definition)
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
