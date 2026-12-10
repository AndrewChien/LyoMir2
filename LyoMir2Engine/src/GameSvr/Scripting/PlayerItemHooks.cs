using SystemModule;

namespace GameSvr.Scripting
{
    public sealed class PlayerItemPickupCheckRequest
    {
        public PlayerItemPickupCheckRequest(MapItem mapItem, bool legacyHasPickupPermission, bool legacyCanGain)
        {
            MapItem = mapItem ?? throw new ArgumentNullException(nameof(mapItem));
            LegacyHasPickupPermission = legacyHasPickupPermission;
            LegacyCanGain = legacyCanGain;
        }

        public MapItem MapItem { get; }
        public bool LegacyHasPickupPermission { get; }
        public bool LegacyCanGain { get; }
        public bool IgnoreOwnership { get; set; }
        public string FailMessage { get; set; } = string.Empty;
        public ScriptHookResult Decision { get; set; } = ScriptHookResult.Continue;
    }

    public sealed class PlayerItemUseCheckRequest
    {
        public PlayerItemUseCheckRequest(string action, TUserItem item, int index, bool dead, int slot = -1)
        {
            Action = action ?? string.Empty;
            Item = item ?? throw new ArgumentNullException(nameof(item));
            Index = index;
            Dead = dead;
            Slot = slot;
        }

        public string Action { get; }
        public TUserItem Item { get; }
        public int Index { get; }
        public bool Dead { get; }
        public int Slot { get; }
        public string FailMessage { get; set; } = string.Empty;
        public ScriptHookResult Decision { get; set; } = ScriptHookResult.Continue;
    }
}
