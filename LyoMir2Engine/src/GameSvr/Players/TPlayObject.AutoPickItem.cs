using SystemModule;

namespace GameSvr
{
    public partial class TPlayObject
    {
        private const int ScriptAutoPickItemInterval = 100;
        private const int ScriptAutoPickItemMaxRange = 20;
        private const int ScriptAutoPickItemMaxPickPerRun = 128;

        internal bool RunScriptAutoPickItemForValidation()
        {
            return RunScriptAutoPickItem();
        }

        internal void OpenScriptAutoPickItem(
            int validSeconds,
            int range,
            bool pickAll,
            bool pickHumanDrop,
            bool pickHumanDeathDrop,
            int floorDelaySeconds,
            bool toMasterBag)
        {
            var now = HUtil32.GetTickCount();
            m_boScriptAutoPickItemEnabled = true;
            m_dwScriptAutoPickItemExpireTick = validSeconds > 0
                ? unchecked(now + validSeconds * 1000)
                : 0;
            m_dwScriptAutoPickItemNextTick = 0;
            m_nScriptAutoPickItemRange = Math.Clamp(range, 0, ScriptAutoPickItemMaxRange);
            m_boScriptAutoPickItemPickAll = pickAll;
            m_boScriptAutoPickItemPickHumanDrop = pickHumanDrop;
            m_boScriptAutoPickItemPickHumanDeathDrop = pickHumanDeathDrop;
            m_nScriptAutoPickItemFloorDelaySeconds = Math.Max(0, floorDelaySeconds);
            m_boScriptAutoPickItemToMasterBag = toMasterBag;
        }

        internal void CloseScriptAutoPickItem()
        {
            m_boScriptAutoPickItemEnabled = false;
            m_dwScriptAutoPickItemExpireTick = 0;
            m_dwScriptAutoPickItemNextTick = 0;
            m_nScriptAutoPickItemRange = 0;
            m_boScriptAutoPickItemPickAll = false;
            m_boScriptAutoPickItemPickHumanDrop = false;
            m_boScriptAutoPickItemPickHumanDeathDrop = false;
            m_nScriptAutoPickItemFloorDelaySeconds = 0;
            m_boScriptAutoPickItemToMasterBag = false;
        }

        internal void OpenScriptAutoUsePickItem()
        {
            m_boScriptAutoUsePickItemEnabled = true;
        }

        internal void CloseScriptAutoUsePickItem()
        {
            m_boScriptAutoUsePickItemEnabled = false;
        }

        internal bool TryAutoUsePickedItem(TUserItem userItem)
        {
            if (!m_boScriptAutoUsePickItemEnabled
                || userItem == null
                || userItem.wIndex <= 0
                || m_ItemList == null
                || m_UseItems == null
                || m_boDeath
                || m_boGhost
                || m_boDealing)
            {
                return false;
            }

            var stdItem = M2Share.UserEngine?.GetStdItem(userItem.wIndex);
            if (stdItem == null)
            {
                return false;
            }

            if (TryAutoUsePickedItemInSlot(userItem, stdItem, preferEmptySlot: true)
                || TryAutoUsePickedItemInSlot(userItem, stdItem, preferEmptySlot: false))
            {
                SyncAutoUsePickItemHeroSnapshot();
                return true;
            }

            return false;
        }

        private bool TryAutoUsePickedItemInSlot(TUserItem userItem, GoodItem stdItem, bool preferEmptySlot)
        {
            var maxSlot = Math.Min(12, m_UseItems.Length - 1);
            for (var slot = 0; slot <= maxSlot; slot++)
            {
                if (!M2Share.CheckUserItems(slot, stdItem))
                {
                    continue;
                }

                var current = m_UseItems[slot];
                var isEmpty = current == null || current.wIndex <= 0;
                if (preferEmptySlot != isEmpty)
                {
                    continue;
                }

                if (TryTakeOnBagItemByMakeIndex(userItem.MakeIndex, (byte)slot))
                {
                    return true;
                }
            }

            return false;
        }

        private void SyncAutoUsePickItemHeroSnapshot()
        {
            if (m_Master is TPlayObject owner
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(owner, this, out _))
            {
                LimitedHeroSnapshots.Upsert(owner, LimitedHeroSnapshots.Capture(owner, this, sealedState: false));
            }
        }

        private bool RunScriptAutoPickItem()
        {
            if (!m_boScriptAutoPickItemEnabled || m_PEnvir == null || m_boDeath || m_boGhost || m_boDealing)
            {
                return false;
            }

            var now = HUtil32.GetTickCount();
            if (m_dwScriptAutoPickItemExpireTick > 0
                && unchecked(now - m_dwScriptAutoPickItemExpireTick) >= 0)
            {
                CloseScriptAutoPickItem();
                return false;
            }

            if (m_dwScriptAutoPickItemNextTick != 0
                && unchecked(now - m_dwScriptAutoPickItemNextTick) < ScriptAutoPickItemInterval)
            {
                return false;
            }

            m_dwScriptAutoPickItemNextTick = now;
            var pickedAny = false;
            var pickLimit = m_boScriptAutoPickItemPickAll ? ScriptAutoPickItemMaxPickPerRun : 1;
            for (var pickedCount = 0; pickedCount < pickLimit; pickedCount++)
            {
                if (!TryFindScriptAutoPickItem(now, out var itemX, out var itemY))
                {
                    break;
                }

                var bagOwner = ResolveScriptAutoPickItemBagOwner();
                if (!ClientPickUpItemAt(itemX, itemY, bagOwner, false, true))
                {
                    break;
                }

                pickedAny = true;
            }

            return pickedAny;
        }

        private TPlayObject ResolveScriptAutoPickItemBagOwner()
        {
            return m_boScriptAutoPickItemToMasterBag && m_Master is TPlayObject master
                ? master
                : this;
        }

        private bool TryFindScriptAutoPickItem(int now, out int itemX, out int itemY)
        {
            itemX = m_nCurrX;
            itemY = m_nCurrY;
            if (CanScriptAutoPickItemAt(m_nCurrX, m_nCurrY, now))
            {
                return true;
            }

            for (var range = 1; range <= m_nScriptAutoPickItemRange; range++)
            {
                for (var dx = -range; dx <= range; dx++)
                {
                    for (var dy = -range; dy <= range; dy++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != range)
                        {
                            continue;
                        }

                        var x = m_nCurrX + dx;
                        var y = m_nCurrY + dy;
                        if (!CanScriptAutoPickItemAt(x, y, now))
                        {
                            continue;
                        }

                        itemX = x;
                        itemY = y;
                        return true;
                    }
                }
            }

            return false;
        }

        private bool CanScriptAutoPickItemAt(int x, int y, int now)
        {
            var mapItem = m_PEnvir?.GetItem(x, y);
            if (!CanScriptAutoPickMapItem(mapItem, now))
            {
                return false;
            }

            var bagOwner = ResolveScriptAutoPickItemBagOwner();
            return CanScriptAutoPickItemGain(mapItem, bagOwner);
        }

        private bool CanScriptAutoPickMapItem(MapItem mapItem, int now)
        {
            if (mapItem == null || string.IsNullOrWhiteSpace(mapItem.Name) || mapItem.NoAutoRangePickItem)
            {
                return false;
            }

            if (m_nScriptAutoPickItemFloorDelaySeconds > 0
                && unchecked(now - mapItem.CanPickUpTick) < m_nScriptAutoPickItemFloorDelaySeconds * 1000)
            {
                return false;
            }

            if (!mapItem.CanBePickedUpBy(this, now, M2Share.g_Config.dwFloorItemCanPickUpTime))
            {
                return false;
            }

            if (mapItem.DropBaseObject is TPlayObject)
            {
                return mapItem.IsDeathDrop
                    ? m_boScriptAutoPickItemPickHumanDeathDrop
                    : m_boScriptAutoPickItemPickHumanDrop;
            }

            return true;
        }

        private static bool CanScriptAutoPickItemGain(MapItem mapItem, TPlayObject bagOwner)
        {
            if (mapItem == null || bagOwner == null)
            {
                return false;
            }

            if (mapItem.Name.Equals(Grobal2.sSTRING_GOLDNAME, StringComparison.OrdinalIgnoreCase))
            {
                return bagOwner.m_nGold + mapItem.Count <= M2Share.g_Config.nHumanMaxGold;
            }

            if (mapItem.UserItem == null || mapItem.UserItem.wIndex <= 0 || M2Share.UserEngine == null)
            {
                return false;
            }

            return M2Share.UserEngine.GetStdItem(mapItem.UserItem.wIndex) != null
                && bagOwner.IsEnoughBag()
                && bagOwner.IsAddWeightAvailable(M2Share.UserEngine.GetStdItemWeight(mapItem.UserItem.wIndex));
        }
    }
}
