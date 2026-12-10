using System;
using System.Collections.Generic;
using SystemModule;

namespace GameSvr
{
    public partial class TPlayObject
    {
        internal static bool HasStandardItemBindFlag(TUserItem userItem, int bindFlag)
        {
            if (userItem == null || userItem.wIndex <= 0)
            {
                return false;
            }

            var stdItem = M2Share.UserEngine?.GetStdItem(userItem.wIndex);
            return stdItem != null && stdItem.HasBindFlag(bindFlag);
        }

        internal bool CanMoveStandardItem(TUserItem userItem, int bindFlag, string actionName, bool notifyClientFailure = false)
        {
            if (!HasStandardItemBindFlag(userItem, bindFlag))
            {
                return true;
            }

            var itemName = M2Share.UserEngine?.GetStdItemName(userItem.wIndex) ?? "该物品";
            SysMsg(itemName + "禁止" + actionName + "。", MsgColor.Red, MsgType.Hint);
            if (notifyClientFailure)
            {
                SendDefMessage(Grobal2.SM_DEALADDITEM_FAIL, 0, 0, 0, 0, "");
            }

            return false;
        }

        internal bool ApplyBindOnEquip(GoodItem stdItem, TUserItem userItem, bool persistent = true)
        {
            if (stdItem == null
                || !stdItem.HasBindFlag(GoodItem.BindBindOnEquip)
                || userItem == null
                || userItem.wIndex <= 0
                || userItem.MakeIndex <= 0
                || string.IsNullOrWhiteSpace(m_sCharName))
            {
                return false;
            }

            M2Share.g_ItemBindCharName ??= new List<TItemBind>();
            HUtil32.EnterCriticalSection(M2Share.g_ItemBindCharName);
            try
            {
                for (var i = 0; i < M2Share.g_ItemBindCharName.Count; i++)
                {
                    var itemBind = M2Share.g_ItemBindCharName[i];
                    if (itemBind.nItemIdx != userItem.wIndex || itemBind.nMakeIdex != userItem.MakeIndex)
                    {
                        continue;
                    }

                    return string.Equals(itemBind.sBindName, m_sCharName, StringComparison.OrdinalIgnoreCase);
                }

                M2Share.g_ItemBindCharName.Insert(0, new TItemBind
                {
                    nItemIdx = userItem.wIndex,
                    nMakeIdex = userItem.MakeIndex,
                    sBindName = m_sCharName
                });
            }
            finally
            {
                HUtil32.LeaveCriticalSection(M2Share.g_ItemBindCharName);
            }

            return !persistent || M2Share.SaveItemBindCharName();
        }
    }
}
