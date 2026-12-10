using SystemModule;

namespace GameSvr
{
    public class MapItem
    {
        public const int ScriptPickupModeUnset = -1;
        public const int ScriptPickupModeLocked = 0;
        public const int ScriptPickupModePublic = 1;
        public const int ScriptPickupModeOwnerGroup = 2;
        public const int ScriptPickupModeOwnerOnly = 3;

        /// <summary>
        /// 物品唯一ID
        /// </summary>
        public int Id;
        /// <summary>
        /// 物品名称
        /// </summary>
        public string Name;
        /// <summary>
        /// 物品外观
        /// </summary>
        public ushort Looks;
        public byte AniCount;
        public int Reserved;
        /// <summary>
        /// 数量
        /// </summary>
        public int Count;
        public object DropBaseObject;
        public object OfBaseObject;
        /// <summary>
        /// 可以拾取的时间
        /// </summary>
        public int CanPickUpTick;
        public int ScriptPickupMode = ScriptPickupModeUnset;
        public int ScriptPickupReleaseTick;
        public bool DisableStackMerge;
        public bool IsDeathDrop;
        public bool NoAutoRangePickItem;
        public TUserItem UserItem;
        public int ScriptItemSourceType = -1;
        public string ScriptItemSourceMapNo = string.Empty;
        public string ScriptItemSourceMonsterName = string.Empty;
        public string ScriptItemSourceKillerName = string.Empty;
        public string ScriptItemSourceDate = string.Empty;
        public string ScriptItemSourceTime = string.Empty;

        public MapItem()
        {
            Id = HUtil32.Sequence();
        }

        public bool HasScriptPickupRule => ScriptPickupMode >= ScriptPickupModeLocked;

        public bool HasScriptItemSource => ScriptItemSourceType >= 0;

        public void CopyScriptItemSourceFromUserItem()
        {
            if (UserItem == null || UserItem.ScriptItemSourceType < 0)
            {
                return;
            }

            ScriptItemSourceType = UserItem.ScriptItemSourceType;
            ScriptItemSourceMapNo = UserItem.ScriptItemSourceMapNo ?? string.Empty;
            ScriptItemSourceMonsterName = UserItem.ScriptItemSourceMonsterName ?? string.Empty;
            ScriptItemSourceKillerName = UserItem.ScriptItemSourceKillerName ?? string.Empty;
            ScriptItemSourceDate = UserItem.ScriptItemSourceDate ?? string.Empty;
            ScriptItemSourceTime = UserItem.ScriptItemSourceTime ?? string.Empty;
        }

        public bool CanBePickedUpBy(TBaseObject picker, int nowTick, int legacyPickupDelay)
        {
            if (HasScriptPickupRule)
            {
                return CanBePickedUpByScriptRule(picker, nowTick);
            }

            var owner = OfBaseObject as TBaseObject;
            if (owner != null && unchecked(nowTick - CanPickUpTick) > legacyPickupDelay)
            {
                OfBaseObject = null;
                DropBaseObject = null;
                owner = null;
            }

            return IsOwnerOrGroup(picker, owner);
        }

        private bool CanBePickedUpByScriptRule(TBaseObject picker, int nowTick)
        {
            if (ScriptPickupReleaseTick > 0 && unchecked(nowTick - ScriptPickupReleaseTick) >= 0)
            {
                return true;
            }

            var owner = OfBaseObject as TBaseObject;
            return ScriptPickupMode switch
            {
                ScriptPickupModePublic => true,
                ScriptPickupModeOwnerGroup => IsOwnerOrGroup(picker, owner),
                ScriptPickupModeOwnerOnly => IsSameOwner(picker, owner),
                _ => false
            };
        }

        private static bool IsOwnerOrGroup(TBaseObject picker, TBaseObject owner)
        {
            if (owner == null)
            {
                return true;
            }

            if (IsSameOwner(picker, owner))
            {
                return true;
            }

            var groupActor = picker?.m_Master ?? picker;
            return groupActor != null
                && (groupActor.IsGroupMember(owner) || owner.IsGroupMember(groupActor));
        }

        private static bool IsSameOwner(TBaseObject picker, TBaseObject owner)
        {
            if (picker == null || owner == null)
            {
                return false;
            }

            return picker == owner || picker.m_Master == owner;
        }
    }
}
