using SystemModule;

namespace GameSvr
{
    public partial class TPlayObject
    {
        internal bool TryAdminDeleteBagItemByMakeIndex(int makeIndex, out TUserItem removedItem, out string failReason)
        {
            removedItem = null;
            if (makeIndex <= 0 || m_ItemList == null)
            {
                failReason = "物品实例号无效。";
                return false;
            }

            for (var i = 0; i < m_ItemList.Count; i++)
            {
                var item = m_ItemList[i];
                if (item == null || item.MakeIndex != makeIndex)
                {
                    continue;
                }

                removedItem = item;
                m_ItemList.RemoveAt(i);
                WeightChanged();
                failReason = string.Empty;
                return true;
            }

            failReason = "背包中未找到指定物品。";
            return false;
        }

        internal bool TryAdminTakeOffUseItemToBag(byte slot, int makeIndex, out TUserItem takenOffItem, out string failReason)
        {
            takenOffItem = null;
            if (m_boDealing)
            {
                failReason = "角色正在交易，暂不能卸下装备。";
                return false;
            }

            if (m_UseItems == null || m_ItemList == null || slot >= m_UseItems.Length)
            {
                failReason = "装备槽位无效。";
                return false;
            }

            var item = m_UseItems[slot];
            if (item == null || item.wIndex <= 0)
            {
                failReason = "指定槽位没有已穿戴装备。";
                return false;
            }

            if (makeIndex > 0 && item.MakeIndex != makeIndex)
            {
                failReason = "槽位中的装备与请求的实例号不一致。";
                return false;
            }

            var stdItem = M2Share.UserEngine?.GetStdItem(item.wIndex);
            if (stdItem == null)
            {
                failReason = "标准物品不存在，无法卸下。";
                return false;
            }

            if (IsAdminInventoryTakeOffLocked(stdItem, item))
            {
                SysMsg(M2Share.g_sCanotTakeOffItem, MsgColor.Red, MsgType.Hint);
                failReason = "该装备当前受绑定、耐久锁或规则限制，不能卸下。";
                return false;
            }

            if (M2Share.InDisableTakeOffList(item.wIndex))
            {
                SysMsg(M2Share.g_sCanotTakeOffItem, MsgColor.Red, MsgType.Hint);
                failReason = "该装备位于禁止卸下名单中。";
                return false;
            }

            if (TryCancelTakeOffByCSharpHook(slot, item))
            {
                failReason = "卸下装备被脚本校验拦截。";
                return false;
            }

            if (!AddItemToBag(item))
            {
                failReason = "背包已满，无法卸下装备。";
                return false;
            }

            m_UseItems[slot] = null;
            takenOffItem = item;
            SafeSendAddItemForAdmin(item);
            RecalcAbilitys();
            SendMsg(this, Grobal2.RM_ABILITY, 0, 0, 0, 0, string.Empty);
            SendMsg(this, Grobal2.RM_SUBABILITY, 0, 0, 0, 0, string.Empty);
            SendDefMessage(Grobal2.SM_TAKEOFF_OK, GetFeatureToLong(), GetFeatureEx(), 0, 0, string.Empty);
            FeatureChanged();
            failReason = string.Empty;
            return true;
        }

        internal void RefreshAdminInventoryItem(TUserItem item, bool equipped)
        {
            if (item == null)
            {
                return;
            }

            SafeSendUpdateItemForAdmin(item);
            if (!equipped)
            {
                return;
            }

            RecalcAbilitys();
            SendMsg(this, Grobal2.RM_ABILITY, 0, 0, 0, 0, string.Empty);
            SendMsg(this, Grobal2.RM_SUBABILITY, 0, 0, 0, 0, string.Empty);
            FeatureChanged();
        }

        internal void SafeSendAddItemForAdmin(TUserItem item)
        {
            if (item == null || M2Share.UserEngine == null || M2Share.GateManager == null)
            {
                return;
            }

            SendAddItem(item);
        }

        internal void SafeSendUpdateItemForAdmin(TUserItem item)
        {
            if (item == null || M2Share.UserEngine == null || M2Share.GateManager == null)
            {
                return;
            }

            SendUpdateItem(item);
        }

        internal void SafeSendDelItemForAdmin(TUserItem item)
        {
            if (item == null || M2Share.UserEngine == null || M2Share.GateManager == null)
            {
                return;
            }

            SendDelItems(item);
        }

        private bool IsAdminInventoryTakeOffLocked(GoodItem stdItem, TUserItem item)
        {
            if (stdItem == null || item == null)
            {
                return true;
            }

            return (IsAdminInventoryTakeOffLockMode(stdItem.StdMode) && !m_boUserUnLockDurg && item.btValue is { Length: > 7 } && item.btValue[7] != 0)
                || (!m_boUserUnLockDurg && (stdItem.Reserved & 2) != 0)
                || (stdItem.Reserved & 4) != 0;
        }

        private static bool IsAdminInventoryTakeOffLockMode(int stdMode)
        {
            return stdMode is 15 or 19 or 20 or 21 or 22 or 23 or 24 or 26;
        }
    }
}
