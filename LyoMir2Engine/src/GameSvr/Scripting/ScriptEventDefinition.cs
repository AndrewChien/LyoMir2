using SystemModule;

namespace GameSvr.Scripting
{
    public enum ScriptEventDispatchMode
    {
        CriticalSynchronous = 0,
        Deferred = 1
    }

    public delegate ScriptHookResult ScriptEventHandler(ScriptContext context, TPlayObject player, string eventKey, string label);

    public sealed class ScriptEventDefinition
    {
        private readonly Dictionary<string, ScriptEventHandler> _handlers = new Dictionary<string, ScriptEventHandler>(StringComparer.OrdinalIgnoreCase);

        public ScriptEventDefinition(string key)
        {
            Key = LogicKey.NormalizeOrThrow(key);
        }

        public string Key { get; }
        public ScriptEventDispatchMode DispatchMode { get; private set; } = ScriptEventDispatchMode.CriticalSynchronous;
        public int HandlerCount => _handlers.Count;
        public IReadOnlyDictionary<string, ScriptEventHandler> Handlers => _handlers;

        public ScriptEventDefinition AsCriticalSynchronous()
        {
            DispatchMode = ScriptEventDispatchMode.CriticalSynchronous;
            return this;
        }

        public ScriptEventDefinition AsDeferred()
        {
            DispatchMode = ScriptEventDispatchMode.Deferred;
            return this;
        }

        public ScriptEventDefinition On(string label, ScriptEventHandler handler)
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            var normalizedLabel = NormalizeLabel(label);
            if (_handlers.ContainsKey(normalizedLabel))
            {
                throw new InvalidOperationException($"重复的事件标签：{Key}/{normalizedLabel}");
            }

            _handlers.Add(normalizedLabel, handler);
            return this;
        }

        public bool TryGetHandler(string label, out ScriptEventHandler handler)
        {
            handler = null;
            if (_handlers.Count == 0)
            {
                return false;
            }

            var normalizedLabel = NormalizeLabel(label);
            if (_handlers.TryGetValue(normalizedLabel, out handler))
            {
                return true;
            }

            if (!string.Equals(normalizedLabel, "@main", StringComparison.OrdinalIgnoreCase)
                && _handlers.TryGetValue("@main", out handler))
            {
                return true;
            }

            if (_handlers.Count == 1)
            {
                handler = _handlers.Values.First();
                return true;
            }

            return false;
        }

        private static string NormalizeLabel(string label)
        {
            var value = string.IsNullOrWhiteSpace(label) ? "@main" : label.Trim();
            return value.StartsWith("@", StringComparison.Ordinal) ? value : "@" + value;
        }
    }
}
