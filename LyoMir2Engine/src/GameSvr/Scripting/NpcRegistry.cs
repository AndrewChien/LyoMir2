namespace GameSvr.Scripting
{
    public sealed class NpcRegistry
    {
        private readonly ScriptRegistry _registry;

        public NpcRegistry(ScriptRegistry registry)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        }

        public NpcFileRegistry For(string npcFileName)
        {
            return new NpcFileRegistry(this, npcFileName);
        }

        public void RegisterPage(string npcFileName, string pageKey, OnNpcPageHook handler)
        {
            if (string.IsNullOrWhiteSpace(npcFileName))
            {
                throw new ArgumentException("npcFileName 不能为空。", nameof(npcFileName));
            }

            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            var normalizedPageKey = NpcPageKeys.NormalizePageKey(pageKey);
            if (string.IsNullOrEmpty(normalizedPageKey))
            {
                throw new ArgumentException("pageKey 不能为空。", nameof(pageKey));
            }

            var hookKey = ScriptHookKeys.OnNpcPage(npcFileName, normalizedPageKey);
            if (_registry.Contains(hookKey))
            {
                throw new InvalidOperationException("重复的 NPC 页面处理器 Key：" + LogicKey.NormalizeOrThrow(hookKey));
            }

            _registry.Register(hookKey, handler);
        }

        public void RequestInput(string npcFileName, string inputPageKey, OnNpcInputHook callback)
        {
            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback));
            }

            var normalizedInputPageKey = NpcPageKeys.NormalizeInputPageKey(inputPageKey);
            RegisterPage(npcFileName, normalizedInputPageKey, (context, player, call, dialog) =>
            {
                return callback(context, player, call, call?.Input ?? string.Empty, dialog);
            });
        }
    }
}
