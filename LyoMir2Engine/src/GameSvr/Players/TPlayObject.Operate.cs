using System.Collections;
using SystemModule;

namespace GameSvr
{
    public partial class TPlayObject
    {
        private void ClientQueryUserName(int targetId, int x, int y)
        {
            var BaseObject = M2Share.ObjectManager.Get(targetId);
            if (CretInNearXY(BaseObject, x, y))
            {
                var tagColor = GetCharColor(BaseObject);
                var defMsg = Grobal2.MakeDefaultMsg(Grobal2.SM_USERNAME, BaseObject.ObjectId, tagColor, 0, 0);
                var uname = BaseObject.GetShowName();
                SendSocket(defMsg, EDcode.EncodeString(uname));
            }
            else
            {
                SendDefMessage(Grobal2.SM_GHOST, BaseObject.ObjectId, x, y, 0, "");
            }
        }

        public void ClientQueryBagItems()
        {
            GoodItem Item;
            string sSendMsg;
            TStdItem StdItem = null;
            TUserItem UserItem;
            if (m_nSoftVersionDateEx == 0)
            {
                sSendMsg = "";
                for (var i = 0; i < m_ItemList.Count; i++)
                {
                    UserItem = m_ItemList[i];
                    Item = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                    if (Item != null)
                    {
                        Item.GetStandardItem(ref StdItem);
                        Item.GetItemAddValue(UserItem, ref StdItem);
                        StdItem.Name = ItmUnit.GetItemName(UserItem);
                        TOClientItem OClientItem = new TOClientItem();
                        M2Share.CopyStdItemToOStdItem(StdItem, OClientItem.Item);
                        OClientItem.Dura = UserItem.Dura;
                        OClientItem.DuraMax = UserItem.DuraMax;
                        OClientItem.MakeIndex = UserItem.MakeIndex;
                        if (StdItem.StdMode == 50)
                        {
                            OClientItem.Item.Name = OClientItem.Item.Name + " #" + UserItem.Dura;
                        }
                        sSendMsg = sSendMsg + EDcode.EncodeBuffer(OClientItem) + '/';
                    }
                }
                m_DefMsg = Grobal2.MakeDefaultMsg(Grobal2.SM_BAGITEMS, ObjectId, 0, 0, (short)m_ItemList.Count);
                SendSocket(m_DefMsg, sSendMsg);
            }
            else
            {
                sSendMsg = "";
                for (var i = 0; i < m_ItemList.Count; i++)
                {
                    UserItem = m_ItemList[i];
                    Item = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                    if (Item != null)
                    {
                        TClientItem ClientItem = new TClientItem();
                        Item.GetStandardItem(ref ClientItem.Item);
                        Item.GetItemAddValue(UserItem, ref ClientItem.Item);
                        ClientItem.Item.Name = ItmUnit.GetItemName(UserItem);
                        ClientItem.Dura = UserItem.Dura;
                        ClientItem.DuraMax = UserItem.DuraMax;
                        ClientItem.MakeIndex = UserItem.MakeIndex;
                        if (Item.StdMode == 50)
                        {
                            ClientItem.Item.Name = ClientItem.Item.Name + " #" + UserItem.Dura;
                        }
                        sSendMsg = sSendMsg + EDcode.EncodeBuffer(ClientItem) + '/';
                    }
                }
                m_DefMsg = Grobal2.MakeDefaultMsg(Grobal2.SM_BAGITEMS, ObjectId, 0, 0, (short)m_ItemList.Count);
                SendSocket(m_DefMsg, sSendMsg);
            }
        }

        private void ClientQueryUserSet(TProcessMessage ProcessMsg)
        {
            var sPassword = ProcessMsg.sMsg;
            if (sPassword != EDcode.DeCodeString("NbA_VsaSTRucMbAjUl"))
            {
                M2Share.MainOutMessage("Fail");
                return;
            }
            m_nClientFlagMode = ProcessMsg.wParam;
            M2Share.MainOutMessage(format("OK:{0}", m_nClientFlagMode));
        }

        private void ClientCheckClientResolution(TProcessMessage ProcessMsg)
        {
            if (TryResolveClientResolution(ProcessMsg, out var width, out var height))
            {
                m_nClientWidth = width;
                m_nClientHeight = height;
            }
        }

        private static bool TryResolveClientResolution(TProcessMessage ProcessMsg, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (ProcessMsg == null)
            {
                return false;
            }

            if (TryAcceptClientResolution(ProcessMsg.nParam1, ProcessMsg.nParam2, out width, out height))
            {
                return true;
            }

            if (TryAcceptClientResolution(ProcessMsg.nParam2, ProcessMsg.nParam3, out width, out height))
            {
                return true;
            }

            return TryAcceptClientResolution(HUtil32.LoWord(ProcessMsg.nParam1), HUtil32.HiWord(ProcessMsg.nParam1), out width, out height);
        }

        private static bool TryAcceptClientResolution(int widthCandidate, int heightCandidate, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (widthCandidate <= 0 || widthCandidate > ushort.MaxValue || heightCandidate <= 0 || heightCandidate > ushort.MaxValue)
            {
                return false;
            }

            width = widthCandidate;
            height = heightCandidate;
            return true;
        }

        private void ClientQueryUserState(int charId, int nX, int nY)
        {
            var PlayObject = M2Share.ObjectManager?.Get(charId) as TPlayObject;
            if (PlayObject == null || !CretInNearXY(PlayObject, nX, nY))
            {
                return;
            }

            if (TryCancelQueryUserStateByFunctionNpc(PlayObject))
            {
                return;
            }

            SendUserState(PlayObject);
        }

        internal bool TryCancelQueryUserStateByFunctionNpc(TPlayObject target)
        {
            if (M2Share.g_FunctionNPC == null || target == null)
            {
                return false;
            }

            var targetIsAttachedHero = TryResolveQueryUserStateHeroOwner(target, out var targetHeroOwner);
            var viewedScriptRoot = targetIsAttachedHero ? targetHeroOwner : target;
            var oldQueryUserStateScriptContext = m_boQueryUserStateScriptContext;
            var oldScriptStopQueryUserState = m_boScriptStopQueryUserState;
            var oldScriptQueryUserStateName = m_sScriptQueryUserStateName;
            var oldScriptQueryUserStateViewerName = m_sScriptQueryUserStateViewerName;
            var oldViewedQueryUserStateScriptContext = viewedScriptRoot?.m_boQueryUserStateScriptContext ?? false;
            var oldViewedScriptStopQueryUserState = viewedScriptRoot?.m_boScriptStopQueryUserState ?? false;
            var oldViewedScriptQueryUserStateName = viewedScriptRoot?.m_sScriptQueryUserStateName ?? string.Empty;
            var oldViewedScriptQueryUserStateViewerName = viewedScriptRoot?.m_sScriptQueryUserStateViewerName ?? string.Empty;
            var cancelQueryUserState = false;
            var viewedQueryUserStateTriggered = false;
            m_boQueryUserStateScriptContext = true;
            m_boScriptStopQueryUserState = false;
            m_sScriptQueryUserStateName = target.m_sCharName ?? string.Empty;
            m_sScriptQueryUserStateViewerName = string.Empty;
            try
            {
                GotoFirstExistingFunctionNpcLabel(this, GetQueryUserStateTriggerLabels(targetIsAttachedHero));
                cancelQueryUserState = m_boScriptStopQueryUserState;
                if (!cancelQueryUserState && viewedScriptRoot != null && !ReferenceEquals(viewedScriptRoot, this))
                {
                    viewedQueryUserStateTriggered = true;
                    viewedScriptRoot.m_boQueryUserStateScriptContext = true;
                    viewedScriptRoot.m_boScriptStopQueryUserState = false;
                    viewedScriptRoot.m_sScriptQueryUserStateName = target.m_sCharName ?? string.Empty;
                    viewedScriptRoot.m_sScriptQueryUserStateViewerName = m_sCharName ?? string.Empty;
                    M2Share.g_FunctionNPC.GotoLable(viewedScriptRoot, GetUserQueryStateTriggerLabel(targetIsAttachedHero), false);
                    cancelQueryUserState = viewedScriptRoot.m_boScriptStopQueryUserState;
                }
            }
            finally
            {
                cancelQueryUserState = cancelQueryUserState
                    || m_boScriptStopQueryUserState
                    || (viewedQueryUserStateTriggered && (viewedScriptRoot?.m_boScriptStopQueryUserState ?? false));
                if (viewedScriptRoot != null && !ReferenceEquals(viewedScriptRoot, this))
                {
                    viewedScriptRoot.m_boQueryUserStateScriptContext = oldViewedQueryUserStateScriptContext;
                    viewedScriptRoot.m_boScriptStopQueryUserState = oldViewedScriptStopQueryUserState;
                    viewedScriptRoot.m_sScriptQueryUserStateName = oldViewedScriptQueryUserStateName;
                    viewedScriptRoot.m_sScriptQueryUserStateViewerName = oldViewedScriptQueryUserStateViewerName;
                }

                m_boQueryUserStateScriptContext = oldQueryUserStateScriptContext;
                m_boScriptStopQueryUserState = oldScriptStopQueryUserState;
                m_sScriptQueryUserStateName = oldScriptQueryUserStateName;
                m_sScriptQueryUserStateViewerName = oldScriptQueryUserStateViewerName;
            }

            return cancelQueryUserState;
        }

        private static string[] GetQueryUserStateTriggerLabels(bool heroTarget)
        {
            return heroTarget
                ? new[] { "@QueryUserHeroState" }
                : new[] { "@QueryUserState", "@QueryPlayMonsterState" };
        }

        private static bool GotoFirstExistingFunctionNpcLabel(TPlayObject playObject, params string[] labels)
        {
            if (M2Share.g_FunctionNPC == null || playObject == null || labels == null)
            {
                return false;
            }

            for (var i = 0; i < labels.Length; i++)
            {
                if (M2Share.g_FunctionNPC.GotoLableIfExists(playObject, labels[i], false))
                {
                    return true;
                }
            }

            return false;
        }

        private static string GetUserQueryStateTriggerLabel(bool heroTarget)
        {
            return heroTarget ? "@UserQueryHeroState" : "@UserQueryState";
        }

        private static bool TryResolveQueryUserStateHeroOwner(TPlayObject target, out TPlayObject owner)
        {
            owner = null;
            if (target?.m_Master is not TPlayObject candidateOwner)
            {
                return false;
            }

            if (!LimitedHeroSnapshots.TryGetAttachedPlayerHero(candidateOwner, target, out _))
            {
                return false;
            }

            owner = candidateOwner;
            return true;
        }

        internal bool SendUserState(TPlayObject target)
        {
            if (target == null)
            {
                return false;
            }

            if (m_nSoftVersionDateEx == 0 && m_dwClientTick == 0)
            {
                var state = BuildOldUserState(target);
                m_DefMsg = Grobal2.MakeDefaultMsg(Grobal2.SM_SENDUSERSTATE, 0, 0, 0, 0);
                SendSocket(m_DefMsg, EDcode.EncodeBuffer(state));
            }
            else
            {
                var state = BuildUserState(target);
                m_DefMsg = Grobal2.MakeDefaultMsg(Grobal2.SM_SENDUSERSTATE, 0, 0, 0, 0);
                SendSocket(m_DefMsg, EDcode.EncodeBuffer(state));
            }

            return true;
        }

        private TOUserStateInfo BuildOldUserState(TPlayObject target)
        {
            var state = new TOUserStateInfo
            {
                Feature = target.GetFeature(this),
                UserName = target.m_sCharName ?? string.Empty,
                NameColor = (short)GetCharColor(target),
                GuildName = target.m_MyGuild?.sGuildName ?? string.Empty,
                GuildRankName = target.m_sGuildRankName ?? string.Empty
            };

            for (var i = target.m_UseItems.GetLowerBound(0); i <= target.m_UseItems.GetUpperBound(0) && i < state.UseItems.Length; i++)
            {
                var userItem = target.m_UseItems[i];
                if (userItem == null || userItem.wIndex <= 0)
                {
                    continue;
                }

                var stdItem = M2Share.UserEngine?.GetStdItem(userItem.wIndex);
                if (stdItem == null)
                {
                    continue;
                }

                var standardItem = new TStdItem();
                stdItem.GetStandardItem(ref standardItem);
                stdItem.GetItemAddValue(userItem, ref standardItem);
                standardItem.Name = ItmUnit.GetItemName(userItem);

                var clientItem = new TOClientItem();
                M2Share.CopyStdItemToOStdItem(standardItem, clientItem.Item);
                clientItem.MakeIndex = userItem.MakeIndex;
                clientItem.Dura = userItem.Dura;
                clientItem.DuraMax = userItem.DuraMax;
                state.UseItems[i] = clientItem;
            }

            return state;
        }

        private TUserStateInfo BuildUserState(TPlayObject target)
        {
            var state = new TUserStateInfo
            {
                Feature = target.GetFeature(this),
                UserName = target.m_sCharName ?? string.Empty,
                NameColor = GetCharColor(target),
                GuildName = target.m_MyGuild?.sGuildName ?? string.Empty,
                GuildRankName = target.m_sGuildRankName ?? string.Empty
            };

            for (var i = target.m_UseItems.GetLowerBound(0); i <= target.m_UseItems.GetUpperBound(0) && i < state.UseItems.Length; i++)
            {
                var userItem = target.m_UseItems[i];
                if (userItem == null || userItem.wIndex <= 0)
                {
                    continue;
                }

                var stdItem = M2Share.UserEngine?.GetStdItem(userItem.wIndex);
                if (stdItem == null)
                {
                    continue;
                }

                var clientItem = new TClientItem();
                stdItem.GetStandardItem(ref clientItem.Item);
                stdItem.GetItemAddValue(userItem, ref clientItem.Item);
                clientItem.Item.Name = ItmUnit.GetItemName(userItem);
                clientItem.MakeIndex = userItem.MakeIndex;
                clientItem.Dura = userItem.Dura;
                clientItem.DuraMax = userItem.DuraMax;
                state.UseItems[i] = clientItem;
            }

            return state;
        }

        private void ClientMerchantDlgSelect(int nParam1, string sMsg)
        {
            if (m_boDeath || m_boGhost)
            {
                return;
            }
            var selectedLabel = (sMsg ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(selectedLabel) || selectedLabel[0] != '@')
            {
                ClearScriptDialogVariables();
                return;
            }
            var isExitLabel = string.Compare(selectedLabel, M2Share.sEXIT, StringComparison.OrdinalIgnoreCase) == 0;
            if (isExitLabel)
            {
                ClearScriptDialogVariables();
            }

            NormNpc npc = (NormNpc)M2Share.UserEngine.FindMerchant(nParam1);
            if (npc == null)
            {
                npc = (NormNpc)M2Share.UserEngine.FindNPC(nParam1);
            }
            if (npc == null)
            {
                return;
            }
            if (npc.m_PEnvir == m_PEnvir && Math.Abs(npc.m_nCurrX - m_nCurrX) < 15 && Math.Abs(npc.m_nCurrY - m_nCurrY) < 15 || npc.m_boIsHide)
            {
                npc.UserSelect(this, selectedLabel);
            }
        }

        private void ProcessQueryValue(int nNpcId, string sMsg)
        {
            var targetLabel = m_sGotoNpcLabel;
            var npcType = m_btQueryValueNpcType;
            var valueType = m_btQueryValueType;
            var valueLabel = Math.Clamp((int)m_btQueryValueLabel, 0, 99);
            var filterWords = m_boQueryValueFilterWords;

            m_sGotoNpcLabel = "";
            m_btQueryValueNpcType = 0;
            m_btQueryValueType = 0;
            m_btQueryValueLabel = 0;
            m_boQueryValueFilterWords = false;

            if (m_boDeath || m_boGhost || string.IsNullOrEmpty(targetLabel))
            {
                return;
            }

            var value = sMsg ?? string.Empty;
            switch (valueType)
            {
                case 0:
                    m_sString[valueLabel] = value;
                    break;
                case 1:
                    if (filterWords)
                    {
                        m_nInteger[valueLabel] = HUtil32.Str_ToInt(value, 0);
                    }
                    else
                    {
                        m_nMval[valueLabel] = HUtil32.Str_ToInt(value, 0);
                    }
                    break;
                default:
                    m_nMval[valueLabel] = HUtil32.Str_ToInt(value, 0);
                    break;
            }

            if (filterWords && IsQueryInputFiltered(value))
            {
                targetLabel = valueType == 0 ? "@InputStringFilter" : "@InputIntegerFilter";
            }

            switch (npcType)
            {
                case 1:
                    M2Share.g_FunctionNPC?.GotoLable(this, targetLabel, false);
                    break;
                case 2:
                    M2Share.g_ManageNPC?.GotoLable(this, targetLabel, false);
                    break;
                default:
                    var npc = M2Share.UserEngine.FindMerchant(nNpcId) as NormNpc ?? M2Share.UserEngine.FindNPC(nNpcId) as NormNpc;
                    if (npc != null && (npc.m_PEnvir == m_PEnvir && Math.Abs(npc.m_nCurrX - m_nCurrX) <= 15 && Math.Abs(npc.m_nCurrY - m_nCurrY) <= 15 || npc.m_boIsHide))
                    {
                        npc.GotoLable(this, targetLabel, false);
                    }
                    break;
            }
        }

        private static bool IsQueryInputFiltered(string value)
        {
            if (!M2Share.boFilterWord
                || string.IsNullOrEmpty(value)
                || M2Share.AbuseTextList == null
                || M2Share.AbuseTextList.Count == 0)
            {
                return false;
            }

            for (var i = 0; i < M2Share.AbuseTextList.Count; i++)
            {
                var filter = (M2Share.AbuseTextList[i] ?? string.Empty).Trim();
                if (filter.Length > 0 && value.Contains(filter, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private void ClientItemDlgSelect(int nNpcId, int nMakeIndex, string sMsg)
        {
            var targetLabel = m_sGotoNpcLabel;
            var openItemBoxEx = m_boOpenItemBoxExMode;
            m_sGotoNpcLabel = "";
            ClearDetachedDlgItem(true);
            m_nDlgItemMakeIndex = 0;
            m_DlgUserItem = null;
            m_boDlgItemDetached = false;

            if (m_boDeath || m_boGhost || nNpcId == 0 || string.IsNullOrEmpty(targetLabel) || nMakeIndex <= 0)
            {
                m_boTakeDlgItem = false;
                m_boOpenItemBoxExMode = false;
                m_boOpenItemBoxExTakeItem = false;
                return;
            }

            var itemDlgSelectParam = 0;
            var foundDlgItem = false;
            for (var i = 0; i < m_ItemList.Count; i++)
            {
                var userItem = m_ItemList[i];
                if (userItem == null || userItem.MakeIndex != nMakeIndex)
                {
                    continue;
                }

                m_nDlgItemMakeIndex = nMakeIndex;
                m_DlgUserItem = userItem;
                foundDlgItem = true;
                if (m_boTakeDlgItem)
                {
                    itemDlgSelectParam = 255;
                    var stdItem = M2Share.UserEngine.GetStdItem(userItem.wIndex);
                    if (stdItem != null && stdItem.NeedIdentify == 1)
                    {
                        SendDelItems(userItem);
                        m_ItemList.RemoveAt(i);
                        WeightChanged();
                        m_nDlgItemMakeIndex = 0;
                        m_DlgUserItem = null;
                    }
                }
                else if (openItemBoxEx)
                {
                    SetOpenItemBoxExVariables(userItem);
                    if (m_boOpenItemBoxExTakeItem)
                    {
                        SendDelItems(userItem);
                        m_ItemList.RemoveAt(i);
                        WeightChanged();
                        m_DlgUserItem = userItem;
                        m_boDlgItemDetached = true;
                    }
                }
                break;
            }

            if (!foundDlgItem)
            {
                return;
            }

            var npc = M2Share.UserEngine.FindMerchant(nNpcId) as NormNpc ?? M2Share.UserEngine.FindNPC(nNpcId) as NormNpc;
            if (npc != null && (npc.m_PEnvir == m_PEnvir && Math.Abs(npc.m_nCurrX - m_nCurrX) <= 15 && Math.Abs(npc.m_nCurrY - m_nCurrY) <= 15 || npc.m_boIsHide))
            {
                SendDefMessage(Grobal2.SM_ITEMDLGSELECT, 1, itemDlgSelectParam, 0, 0, "");
                var oldItemIntoBoxContext = m_boItemIntoBoxScriptContext;
                m_boItemIntoBoxScriptContext = true;
                try
                {
                    npc.GotoLable(this, targetLabel, false);
                }
                finally
                {
                    m_boItemIntoBoxScriptContext = oldItemIntoBoxContext;
                }
                if (openItemBoxEx)
                {
                    FinishOpenItemBoxExSelection();
                }
            }
        }

        private void SetOpenItemBoxExVariables(TUserItem userItem)
        {
            if (userItem == null)
            {
                return;
            }

            if (m_sString != null && m_sString.Length > 0)
            {
                m_sString[0] = M2Share.UserEngine.GetStdItemName(userItem.wIndex);
            }

            if (m_nMval != null && m_nMval.Length > 0)
            {
                m_nMval[0] = userItem.Dura;
            }
        }

        private void FinishOpenItemBoxExSelection()
        {
            if (m_boDlgItemDetached && m_DlgUserItem != null && !m_ItemList.Contains(m_DlgUserItem))
            {
                Dispose(m_DlgUserItem);
            }

            m_nDlgItemMakeIndex = 0;
            m_DlgUserItem = null;
            m_boDlgItemDetached = false;
            m_boOpenItemBoxExMode = false;
            m_boOpenItemBoxExTakeItem = false;
        }

        internal TUserItem GetSelectedDlgItem()
        {
            if (m_DlgUserItem != null && (m_boDlgItemDetached || m_ItemList.Contains(m_DlgUserItem)))
            {
                return m_DlgUserItem;
            }

            if (m_nDlgItemMakeIndex <= 0)
            {
                return null;
            }

            for (var i = 0; i < m_ItemList.Count; i++)
            {
                var userItem = m_ItemList[i];
                if (userItem != null && userItem.MakeIndex == m_nDlgItemMakeIndex)
                {
                    m_DlgUserItem = userItem;
                    return userItem;
                }
            }

            return null;
        }

        internal TUserItem GetDlgBoxItem(int boxIndex)
        {
            if (!IsDlgBoxItemIndex(boxIndex))
            {
                return null;
            }

            EnsureDlgBoxItems();
            var userItem = m_DlgBoxItems[boxIndex];
            if (userItem == null)
            {
                return null;
            }

            if (m_ItemList.Contains(userItem) || ReferenceEquals(m_DlgUserItem, userItem))
            {
                return userItem;
            }

            for (var i = 0; i < m_ItemList.Count; i++)
            {
                var bagItem = m_ItemList[i];
                if (bagItem != null && bagItem.MakeIndex == userItem.MakeIndex)
                {
                    m_DlgBoxItems[boxIndex] = bagItem;
                    return bagItem;
                }
            }

            m_DlgBoxItems[boxIndex] = null;
            return null;
        }

        internal void SetDlgBoxItem(int boxIndex, TUserItem userItem)
        {
            if (!IsDlgBoxItemIndex(boxIndex))
            {
                return;
            }

            EnsureDlgBoxItems();
            m_DlgBoxItems[boxIndex] = userItem;
            if (userItem != null)
            {
                m_nDlgItemMakeIndex = userItem.MakeIndex;
                m_DlgUserItem = userItem;
            }
        }

        internal void ClearDlgBoxItem(int boxIndex)
        {
            if (!IsDlgBoxItemIndex(boxIndex))
            {
                return;
            }

            EnsureDlgBoxItems();
            m_DlgBoxItems[boxIndex] = null;
        }

        private void ClearDlgBoxItemReferences(TUserItem userItem)
        {
            if (userItem == null || m_DlgBoxItems == null)
            {
                return;
            }

            for (var i = 0; i < m_DlgBoxItems.Length; i++)
            {
                var boxItem = m_DlgBoxItems[i];
                if (ReferenceEquals(boxItem, userItem) || boxItem?.MakeIndex == userItem.MakeIndex)
                {
                    m_DlgBoxItems[i] = null;
                }
            }
        }

        private void ClearDeletedBagItemScriptReferences(TUserItem userItem)
        {
            if (userItem == null)
            {
                return;
            }

            if (m_DlgUserItem != null
                && (ReferenceEquals(m_DlgUserItem, userItem) || m_DlgUserItem.MakeIndex == userItem.MakeIndex))
            {
                m_nDlgItemMakeIndex = 0;
                m_DlgUserItem = null;
                m_boDlgItemDetached = false;
            }
            if (m_nCurrItemMakeIndex == userItem.MakeIndex)
            {
                m_nCurrItemMakeIndex = 0;
            }
            if (m_nLastPickupItemMakeIndex == userItem.MakeIndex)
            {
                m_nLastPickupItemMakeIndex = 0;
            }
            if (m_nLastGiveItemMakeIndex == userItem.MakeIndex)
            {
                m_nLastGiveItemMakeIndex = 0;
            }
            ClearDlgBoxItemReferences(userItem);
        }

        private void EnsureDlgBoxItems()
        {
            if (m_DlgBoxItems == null || m_DlgBoxItems.Length != ScriptDlgBoxItemCount)
            {
                m_DlgBoxItems = new TUserItem[ScriptDlgBoxItemCount];
            }
        }

        internal static bool IsDlgBoxItemIndex(int boxIndex)
        {
            return boxIndex >= 0 && boxIndex < ScriptDlgBoxItemCount;
        }

        internal bool RemoveSelectedDlgItem(TUserItem userItem)
        {
            if (userItem == null)
            {
                return false;
            }

            for (var i = 0; i < m_ItemList.Count; i++)
            {
                if (!ReferenceEquals(m_ItemList[i], userItem))
                {
                    continue;
                }

                SendDelItems(userItem);
                if (userItem.btValue != null && userItem.btValue.Length > 13 && userItem.btValue[13] == 1)
                {
                    M2Share.ItemUnit.DelCustomItemName(userItem.MakeIndex, userItem.wIndex);
                    userItem.btValue[13] = 0;
                }
                m_ItemList.RemoveAt(i);
                WeightChanged();
                m_nDlgItemMakeIndex = 0;
                m_DlgUserItem = null;
                m_boDlgItemDetached = false;
                if (m_nCurrItemMakeIndex == userItem.MakeIndex)
                {
                    m_nCurrItemMakeIndex = 0;
                }
                if (m_nLastPickupItemMakeIndex == userItem.MakeIndex)
                {
                    m_nLastPickupItemMakeIndex = 0;
                }
                if (m_nLastGiveItemMakeIndex == userItem.MakeIndex)
                {
                    m_nLastGiveItemMakeIndex = 0;
                }
                ClearDlgBoxItemReferences(userItem);
                Dispose(userItem);
                return true;
            }

            if (m_boDlgItemDetached
                && m_DlgUserItem != null
                && (ReferenceEquals(m_DlgUserItem, userItem) || m_DlgUserItem.MakeIndex == userItem.MakeIndex))
            {
                Dispose(m_DlgUserItem);
                m_nDlgItemMakeIndex = 0;
                m_DlgUserItem = null;
                m_boDlgItemDetached = false;
                if (m_nCurrItemMakeIndex == userItem.MakeIndex)
                {
                    m_nCurrItemMakeIndex = 0;
                }
                if (m_nLastPickupItemMakeIndex == userItem.MakeIndex)
                {
                    m_nLastPickupItemMakeIndex = 0;
                }
                if (m_nLastGiveItemMakeIndex == userItem.MakeIndex)
                {
                    m_nLastGiveItemMakeIndex = 0;
                }
                ClearDlgBoxItemReferences(userItem);
                return true;
            }

            return false;
        }

        internal void ClearDetachedDlgItem(bool disposeItem)
        {
            if (m_boDlgItemDetached && m_DlgUserItem != null && !m_ItemList.Contains(m_DlgUserItem))
            {
                if (disposeItem)
                {
                    Dispose(m_DlgUserItem);
                }
                ClearDlgBoxItemReferences(m_DlgUserItem);
                m_nDlgItemMakeIndex = 0;
                m_DlgUserItem = null;
            }

            m_boDlgItemDetached = false;
        }

        private void ClientMerchantQuerySellPrice(int nParam1, int nMakeIndex, string sMsg)
        {
            TUserItem UserItem;
            string sUserItemName;
            TUserItem UserItem18 = null;
            for (var i = 0; i < m_ItemList.Count; i++)
            {
                UserItem = m_ItemList[i];
                if (UserItem.MakeIndex == nMakeIndex)
                {
                    sUserItemName = ItmUnit.GetItemName(UserItem); // 取自定义物品名称
                    if (string.Compare(sUserItemName, sMsg, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        UserItem18 = UserItem;
                        break;
                    }
                }
            }
            if (UserItem18 == null)
            {
                return;
            }
            Merchant merchant = (Merchant)M2Share.UserEngine.FindMerchant(nParam1);
            if (merchant == null)
            {
                return;
            }
            if (merchant.m_PEnvir == m_PEnvir && merchant.m_boSell && Math.Abs(merchant.m_nCurrX - m_nCurrX) < 15 && Math.Abs(merchant.m_nCurrY - m_nCurrY) < 15)
            {
                merchant.ClientQuerySellPrice(this, UserItem18);
            }
        }

        private void ClientUserSellItem(int nParam1, int nMakeIndex, string sMsg)
        {
            TUserItem UserItem;
            Merchant Merchant;
            for (var i = 0; i < m_ItemList.Count; i++)
            {
                UserItem = m_ItemList[i];
                if (UserItem != null && UserItem.MakeIndex == nMakeIndex)
                {
                    var sUserItemName = ItmUnit.GetItemName(UserItem);
                    if (string.Compare(sUserItemName, sMsg, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        Merchant = (Merchant)M2Share.UserEngine.FindMerchant(nParam1);
                        if (Merchant != null && Merchant.m_boSell && Merchant.m_PEnvir == m_PEnvir && Math.Abs(Merchant.m_nCurrX - m_nCurrX) < 15 && Math.Abs(Merchant.m_nCurrY - m_nCurrY) < 15)
                        {
                            if (Merchant.ClientSellItem(this, UserItem))
                            {
                                if (UserItem.btValue[13] == 1)
                                {
                                    M2Share.ItemUnit.DelCustomItemName(UserItem.MakeIndex, UserItem.wIndex);
                                    UserItem.btValue[13] = 0;
                                }
                                UserItem = null; //物品加到NPC物品列表中了
                                m_ItemList.RemoveAt(i);
                                WeightChanged();
                            }
                        }
                        break;
                    }
                }
            }
        }

        private void ClientUserBuyItem(int nIdent, int nParam1, int nInt, int nZz, string sMsg)
        {
            try
            {
                if (m_boDealing)
                {
                    return;
                }
                var merchant = (Merchant)M2Share.UserEngine.FindMerchant(nParam1);
                if (merchant == null || !merchant.m_boBuy || merchant.m_PEnvir != m_PEnvir || Math.Abs(merchant.m_nCurrX - m_nCurrX) > 15 || Math.Abs(merchant.m_nCurrY - m_nCurrY) > 15)
                {
                    return;
                }
                switch (nIdent)
                {
                    case Grobal2.CM_USERBUYITEM:
                        merchant.ClientBuyItem(this, sMsg, nInt);
                        break;
                    case Grobal2.CM_USERGETDETAILITEM:
                        merchant.ClientGetDetailGoodsList(this, sMsg, nZz);
                        break;
                }
            }
            catch (Exception e)
            {
                M2Share.ErrorMessage("TUserHumah.ClientUserBuyItem wIdent = " + nIdent);
                M2Share.ErrorMessage(e.Message);
            }
        }

        private bool ClientDropGold(int nGold)
        {
            if (M2Share.g_Config.boInSafeDisableDrop && InSafeZone())
            {
                SendMsg(M2Share.g_ManageNPC, Grobal2.RM_MENU_OK, 0, ObjectId, 0, 0, M2Share.g_sCanotDropInSafeZoneMsg);
                return false;
            }
            if (M2Share.g_Config.boControlDropItem && nGold < M2Share.g_Config.nCanDropGold)
            {
                SendMsg(M2Share.g_ManageNPC, Grobal2.RM_MENU_OK, 0, ObjectId, 0, 0, M2Share.g_sCanotDropGoldMsg);
                return false;
            }
            if (!m_boCanDrop || m_PEnvir.Flag.boNOTHROWITEM)
            {
                SendMsg(M2Share.g_ManageNPC, Grobal2.RM_MENU_OK, 0, ObjectId, 0, 0, M2Share.g_sCanotDropItemMsg);
                return false;
            }
            if (nGold >= m_nGold)
            {
                return false;
            }
            m_nGold -= nGold;
            if (!DropGoldDown(nGold, false, null, this))
            {
                m_nGold += nGold;
            }
            GoldChanged();
            return true;
        }

        private bool ClientDropItem(string sItemName, int nItemIdx, int nDropCount)
        {
            TUserItem UserItem;
            GoodItem StdItem;
            string sUserItemName;
            var result = false;
            if (!m_boClientFlag)
            {
                if (m_nStep == 8)
                {
                    m_nStep++;
                }
                else
                {
                    m_nStep = 0;
                }
            }
            if (M2Share.g_Config.boInSafeDisableDrop && InSafeZone())
            {
                SendMsg(M2Share.g_ManageNPC, Grobal2.RM_MENU_OK, 0, ObjectId, 0, 0, M2Share.g_sCanotDropInSafeZoneMsg);
                return result;
            }
            if (!m_boCanDrop || m_PEnvir.Flag.boNOTHROWITEM)
            {
                SendMsg(M2Share.g_ManageNPC, Grobal2.RM_MENU_OK, 0, ObjectId, 0, 0, M2Share.g_sCanotDropItemMsg);
                return result;
            }
            if (sItemName.IndexOf(' ') > 0)
            {
                // 折分物品名称(信件物品的名称后面加了使用次数)
                HUtil32.GetValidStr3(sItemName, ref sItemName, new string[] { " " });
            }
            if (nDropCount < 0)
            {
                nDropCount = 0;
            }
            if ((HUtil32.GetTickCount() - m_DealLastTick) > 3000)
            {
                for (var i = 0; i < m_ItemList.Count; i++)
                {
                    UserItem = m_ItemList[i];
                    if (UserItem != null && UserItem.MakeIndex == nItemIdx)
                    {
                        StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                        if (StdItem == null)
                        {
                            continue;
                        }
                        sUserItemName = ItmUnit.GetItemName(UserItem);// 取自定义物品名称
                        // Some clients may send an item name string that doesn't match the server-side display name
                        // (custom names / localization / formatting). MakeIndex is the authoritative key.
                        if (!CanMoveStandardItem(UserItem, GoodItem.BindDontDrop, "丢弃"))
                        {
                            break;
                        }

                        if (StdItem.HasBindFlag(GoodItem.BindDestroyOnDrop))
                        {
                            M2Share.RuntimeServices.ItemEvents?.TriggerItemEvent(this, UserItem, GameSvr.Scripting.ItemEventTypes.Drop, "destroy-on-drop");
                            Dispose(UserItem);
                            m_ItemList.RemoveAt(i);
                            result = true;
                            break;
                        }

                        // When "ControlDropItem" is enabled, low-value items are often destroyed instead of being dropped
                        // (to reduce map clutter). This is confusing during GM testing and makes it look like dropping is broken.
                        // Allow GMs (permission >= 10) to drop normally.
                        bool destroyInsteadOfDrop =
                            M2Share.g_Config.boControlDropItem &&
                            StdItem.Price < M2Share.g_Config.nCanDropPrice &&
                            m_btPermission < 10;

                        if (destroyInsteadOfDrop)
                        {
                            M2Share.RuntimeServices.ItemEvents?.TriggerItemEvent(this, UserItem, GameSvr.Scripting.ItemEventTypes.Drop, "destroy-on-drop");
                            Dispose(UserItem);
                            m_ItemList.RemoveAt(i);
                            result = true;
                            break;
                        }

                        if (DropItemDown(UserItem, 1, false, null, this))
                        {
                            TriggerDropItem(UserItem, sUserItemName);
                            M2Share.RuntimeServices.ItemEvents?.TriggerItemEvent(this, UserItem, GameSvr.Scripting.ItemEventTypes.Drop, "drop");
                            Dispose(UserItem);
                            m_ItemList.RemoveAt(i);
                            result = true;
                        }
                        break;
                    }
                }
                if (result)
                {
                    WeightChanged();
                }
            }
            return result;
        }

        private bool ClientChangeDir(short wIdent, int nX, int nY, int nDir, ref int dwDelayTime)
        {
            var result = false;
            if (m_boDeath || m_wStatusTimeArr[Grobal2.POISON_STONE] != 0) // 防麻
            {
                return result;
            }
            if (!CheckActionStatus(wIdent, ref dwDelayTime))
            {
                m_boFilterAction = false;
                return result;
            }
            m_boFilterAction = true;
            if (!M2Share.g_Config.boSpeedHackCheck)
            {
                var dwCheckTime = HUtil32.GetTickCount() - m_dwTurnTick;
                if (dwCheckTime < M2Share.g_Config.dwTurnIntervalTime)
                {
                    dwDelayTime = M2Share.g_Config.dwTurnIntervalTime - dwCheckTime;
                    return result;
                }
            }
            if (nX == m_nCurrX && nY == m_nCurrY)
            {
                m_btDirection = (byte)nDir;
                if (Walk(Grobal2.RM_TURN))
                {
                    m_dwTurnTick = HUtil32.GetTickCount();
                    result = true;
                }
            }
            return result;
        }

        private bool ClientSitDownHit(int nX, int nY, int nDir, ref int dwDelayTime)
        {
            if (m_boDeath || m_wStatusTimeArr[Grobal2.POISON_STONE] != 0)// 防麻
            {
                return false;
            }
            if (!M2Share.g_Config.boSpeedHackCheck)
            {
                var dwCheckTime = HUtil32.GetTickCount() - m_dwTurnTick;
                if (dwCheckTime < M2Share.g_Config.dwTurnIntervalTime)
                {
                    dwDelayTime = M2Share.g_Config.dwTurnIntervalTime - dwCheckTime;
                    return false;
                }
                m_dwTurnTick = HUtil32.GetTickCount();
            }
            SendRefMsg(Grobal2.RM_POWERHIT, 0, 0, 0, 0, "");
            return true;
        }

        private void ClientOpenDoor(int nX, int nY)
        {
            var door = m_PEnvir.GetDoor(nX, nY);
            if (door == null)
            {
                return;
            }
            var Castle = M2Share.CastleManager.IsCastleEnvir(m_PEnvir);
            if (Castle == null || !Castle.IsPalaceDoorStatus(door.Status) || m_btRaceServer != Grobal2.RC_PLAYOBJECT || Castle.CheckInPalace(m_nCurrX, m_nCurrY, this))
            {
                M2Share.UserEngine.OpenDoor(m_PEnvir, nX, nY);
            }
        }

        public bool ScriptTakeOnItem(string itemName, int slot)
        {
            if (string.IsNullOrWhiteSpace(itemName) || slot < 0 || slot > 12 || m_ItemList == null || m_UseItems == null)
            {
                return false;
            }

            var normalizedName = itemName.Trim();
            for (var i = 0; i < m_ItemList.Count; i++)
            {
                var userItem = m_ItemList[i];
                if (userItem == null || userItem.wIndex <= 0)
                {
                    continue;
                }

                var stdItem = M2Share.UserEngine.GetStdItem(userItem.wIndex);
                if (stdItem == null)
                {
                    continue;
                }

                var userItemName = ItmUnit.GetItemName(userItem);
                if (!string.Equals(userItemName, normalizedName, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(stdItem.Name, normalizedName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                return ScriptTakeOnBagItem((byte)slot, i, userItem, stdItem);
            }

            SendDefMessage(Grobal2.SM_TAKEON_FAIL, -1, 0, 0, 0, "");
            return false;
        }

        public bool TryTakeOnBagItemByMakeIndex(int makeIndex, byte slot)
        {
            return TryTakeOnBagItemByMakeIndex(makeIndex, slot, out _);
        }

        internal bool TryTakeOnBagItemByMakeIndex(int makeIndex, byte slot, out string failReason)
        {
            if (makeIndex <= 0 || slot > 12 || m_ItemList == null || m_UseItems == null)
            {
                failReason = "参数非法";
                return false;
            }

            for (var i = 0; i < m_ItemList.Count; i++)
            {
                var userItem = m_ItemList[i];
                if (userItem == null || userItem.MakeIndex != makeIndex || userItem.wIndex <= 0)
                {
                    continue;
                }

                var stdItem = M2Share.UserEngine?.GetStdItem(userItem.wIndex);
                if (stdItem == null)
                {
                    failReason = "标准物品不存在";
                    return false;
                }

                if (!M2Share.CheckUserItems(slot, stdItem))
                {
                    failReason = "装备槽不匹配";
                    return false;
                }

                TStdItem standardItem = null;
                stdItem.GetStandardItem(ref standardItem);
                stdItem.GetItemAddValue(userItem, ref standardItem);
                standardItem.Name = ItmUnit.GetItemName(userItem);
                if (!CheckTakeOnItems(slot, stdItem, ref standardItem))
                {
                    failReason = "装备条件不满足";
                    return false;
                }

                if (!CheckItemBindUse(userItem))
                {
                    failReason = "绑定限制不满足";
                    return false;
                }

                failReason = string.Empty;
                return ScriptTakeOnBagItem(slot, i, userItem, stdItem);
            }

            failReason = "背包物品不存在";
            return false;
        }

        private bool ScriptTakeOnBagItem(byte btWhere, int bagIndex, TUserItem userItem, GoodItem stdItem)
        {
            var failCode = -1;
            if (userItem == null || stdItem == null || bagIndex < 0 || bagIndex >= m_ItemList.Count)
            {
                goto FailExit;
            }

            if (!M2Share.CheckUserItems(btWhere, stdItem))
            {
                goto FailExit;
            }

            TStdItem standardItem = null;
            stdItem.GetStandardItem(ref standardItem);
            stdItem.GetItemAddValue(userItem, ref standardItem);
            standardItem.Name = ItmUnit.GetItemName(userItem);
            if (!CheckTakeOnItems(btWhere, stdItem, ref standardItem) || !CheckItemBindUse(userItem))
            {
                goto FailExit;
            }

            if (TryCancelTakeOnByFunctionNpc(this, btWhere, userItem, stdItem))
            {
                goto FailExit;
            }

            var equipRequest = new GameSvr.Scripting.PlayerItemUseCheckRequest("Equip", userItem, bagIndex, m_boDeath, btWhere);
            var equipHookResult = M2Share.CSharpScriptManager?.TryHandlePlayerItemUseCheck(this, equipRequest) ?? GameSvr.Scripting.ScriptHookResult.Continue;
            if (equipHookResult == GameSvr.Scripting.ScriptHookResult.Cancel)
            {
                if (!string.IsNullOrWhiteSpace(equipRequest.FailMessage))
                {
                    SysMsg(equipRequest.FailMessage, MsgColor.Red, MsgType.Hint);
                }

                goto FailExit;
            }

            TUserItem takeOffItem = null;
            GoodItem takeOffStdItem = null;
            if (m_UseItems[btWhere] != null && m_UseItems[btWhere].wIndex > 0)
            {
                takeOffStdItem = M2Share.UserEngine.GetStdItem(m_UseItems[btWhere].wIndex);
                if (takeOffStdItem == null)
                {
                    goto FailExit;
                }

                if (HotPathValueSets.IsEquipmentValueMode(takeOffStdItem.StdMode)
                    && !m_boUserUnLockDurg
                    && m_UseItems[btWhere].btValue[7] != 0)
                {
                    SysMsg(M2Share.g_sCanotTakeOffItem, MsgColor.Red, MsgType.Hint);
                    failCode = -4;
                    goto FailExit;
                }

                if (!m_boUserUnLockDurg && (takeOffStdItem.Reserved & 2) != 0)
                {
                    SysMsg(M2Share.g_sCanotTakeOffItem, MsgColor.Red, MsgType.Hint);
                    failCode = -4;
                    goto FailExit;
                }

                if ((takeOffStdItem.Reserved & 4) != 0)
                {
                    SysMsg(M2Share.g_sCanotTakeOffItem, MsgColor.Red, MsgType.Hint);
                    failCode = -4;
                    goto FailExit;
                }

                if (M2Share.InDisableTakeOffList(m_UseItems[btWhere].wIndex))
                {
                    SysMsg(M2Share.g_sCanotTakeOffItem, MsgColor.Red, MsgType.Hint);
                    goto FailExit;
                }

                if (TryCancelTakeOffByFunctionNpc(this, btWhere, m_UseItems[btWhere], takeOffStdItem))
                {
                    goto FailExit;
                }

                if (TryCancelTakeOffByCSharpHook(btWhere, m_UseItems[btWhere]))
                {
                    goto FailExit;
                }

                takeOffItem = m_UseItems[btWhere];
            }

            if (HotPathValueSets.IsEquipmentValueMode(stdItem.StdMode) && userItem.btValue[8] != 0)
            {
                userItem.btValue[8] = 0;
            }

            m_UseItems[btWhere] = userItem;
            DelBagItem(bagIndex);
            ApplyBindOnEquip(stdItem, userItem);
            if (takeOffItem != null)
            {
                AddItemToBag(takeOffItem);
                SendAddItem(takeOffItem);
                M2Share.RuntimeServices.ItemEvents?.TriggerItemEvent(this, takeOffItem, GameSvr.Scripting.ItemEventTypes.TakeOff, "equip-swap");
            }

            RecalcAbilitys();
            SendMsg(this, Grobal2.RM_ABILITY, 0, 0, 0, 0, "");
            SendMsg(this, Grobal2.RM_SUBABILITY, 0, 0, 0, 0, "");
            SendDefMessage(Grobal2.SM_TAKEON_OK, GetFeatureToLong(), GetFeatureEx(), 0, 0, "");
            FeatureChanged();
            if (takeOffItem != null)
            {
                RunTakeOffSuccessFunctionNpc(this, btWhere, takeOffItem, takeOffStdItem);
            }
            RunTakeOnSuccessFunctionNpc(this, btWhere, userItem, stdItem);
            M2Share.RuntimeServices.ItemEvents?.TriggerItemEvent(this, userItem, GameSvr.Scripting.ItemEventTypes.TakeOn, "equip");
            return true;

        FailExit:
            SendDefMessage(Grobal2.SM_TAKEON_FAIL, failCode, 0, 0, 0, "");
            return false;
        }

        private void ClientTakeOnItems(byte btWhere, int nItemIdx, string sItemName)
        {
            var n14 = -1;
            var n18 = 0;
            TUserItem UserItem = null;
            TUserItem TakeOffItem = null;
            GoodItem StdItem = null;
            GoodItem StdItem20 = null;
            TStdItem StdItem58 = null;
            string sUserItemName;
            for (var i = 0; i < m_ItemList.Count; i++)
            {
                UserItem = m_ItemList[i];
                if (UserItem != null && UserItem.MakeIndex == nItemIdx)
                {
                    StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                    sUserItemName = ItmUnit.GetItemName(UserItem);
                    if (StdItem != null)
                    {
                        if (string.Compare(sUserItemName, sItemName, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            n14 = i;
                            break;
                        }
                    }
                }
                UserItem = null;
            }
            if (StdItem != null && UserItem != null)
            {
                if (M2Share.CheckUserItems(btWhere, StdItem))
                {
                    StdItem.GetStandardItem(ref StdItem58);
                    StdItem.GetItemAddValue(UserItem, ref StdItem58);
                    StdItem58.Name = ItmUnit.GetItemName(UserItem);
                    if (CheckTakeOnItems(btWhere, StdItem, ref StdItem58) && CheckItemBindUse(UserItem))
                    {
                        if (TryCancelTakeOnByFunctionNpc(this, btWhere, UserItem, StdItem))
                        {
                            n18 = -1;
                            goto FailExit;
                        }

                        var equipRequest = new GameSvr.Scripting.PlayerItemUseCheckRequest("Equip", UserItem, n14, m_boDeath, btWhere);
                        var equipHookResult = M2Share.CSharpScriptManager?.TryHandlePlayerItemUseCheck(this, equipRequest) ?? GameSvr.Scripting.ScriptHookResult.Continue;
                        if (equipHookResult == GameSvr.Scripting.ScriptHookResult.Cancel)
                        {
                            if (!string.IsNullOrWhiteSpace(equipRequest.FailMessage))
                            {
                                SysMsg(equipRequest.FailMessage, MsgColor.Red, MsgType.Hint);
                            }
                            n18 = -1;
                            goto FailExit;
                        }
                        TakeOffItem = null;
                        if (btWhere >= 0 && btWhere <= 12)
                        {
                            if (m_UseItems[btWhere] != null && m_UseItems[btWhere].wIndex > 0)
                            {
                                StdItem20 = M2Share.UserEngine.GetStdItem(m_UseItems[btWhere].wIndex);
                                if (StdItem20 != null && HotPathValueSets.IsEquipmentValueMode(StdItem20.StdMode))
                                {
                                    if (!m_boUserUnLockDurg && m_UseItems[btWhere].btValue[7] != 0)
                                    {
                                        // '无法取下物品!!!'
                                        SysMsg(M2Share.g_sCanotTakeOffItem, MsgColor.Red, MsgType.Hint);
                                        n18 = -4;
                                        goto FailExit;
                                    }
                                }
                                if (!m_boUserUnLockDurg && (StdItem20.Reserved & 2) != 0)
                                {
                                    // '无法取下物品!!!'
                                    SysMsg(M2Share.g_sCanotTakeOffItem, MsgColor.Red, MsgType.Hint);
                                    n18 = -4;
                                    goto FailExit;
                                }
                                if ((StdItem20.Reserved & 4) != 0)
                                {
                                    // '无法取下物品!!!'
                                    SysMsg(M2Share.g_sCanotTakeOffItem, MsgColor.Red, MsgType.Hint);
                                    n18 = -4;
                                    goto FailExit;
                                }
                                if (M2Share.InDisableTakeOffList(m_UseItems[btWhere].wIndex))
                                {
                                    // '无法取下物品!!!'
                                    SysMsg(M2Share.g_sCanotTakeOffItem, MsgColor.Red, MsgType.Hint);
                                    goto FailExit;
                                }
                                if (TryCancelTakeOffByFunctionNpc(this, btWhere, m_UseItems[btWhere], StdItem20))
                                {
                                    n18 = -1;
                                    goto FailExit;
                                }
                                if (TryCancelTakeOffByCSharpHook(btWhere, m_UseItems[btWhere]))
                                {
                                    n18 = -1;
                                    goto FailExit;
                                }
                                TakeOffItem = m_UseItems[btWhere];
                            }
                            if (HotPathValueSets.IsEquipmentValueMode(StdItem.StdMode) && UserItem.btValue[8] != 0)
                            {
                                UserItem.btValue[8] = 0;
                            }
                            m_UseItems[btWhere] = UserItem;
                            DelBagItem(n14);
                            ApplyBindOnEquip(StdItem, UserItem);
                            if (TakeOffItem != null)
                            {
                                AddItemToBag(TakeOffItem);
                                SendAddItem(TakeOffItem);
                                M2Share.RuntimeServices.ItemEvents?.TriggerItemEvent(this, TakeOffItem, GameSvr.Scripting.ItemEventTypes.TakeOff, "equip-swap");
                            }
                            RecalcAbilitys();
                            SendMsg(this, Grobal2.RM_ABILITY, 0, 0, 0, 0, "");
                            SendMsg(this, Grobal2.RM_SUBABILITY, 0, 0, 0, 0, "");
                            SendDefMessage(Grobal2.SM_TAKEON_OK, GetFeatureToLong(), GetFeatureEx(), 0, 0, "");
                            FeatureChanged();
                            if (TakeOffItem != null)
                            {
                                RunTakeOffSuccessFunctionNpc(this, btWhere, TakeOffItem, StdItem20);
                            }
                            RunTakeOnSuccessFunctionNpc(this, btWhere, UserItem, StdItem);
                            M2Share.RuntimeServices.ItemEvents?.TriggerItemEvent(this, UserItem, GameSvr.Scripting.ItemEventTypes.TakeOn, "equip");
                            n18 = 1;
                        }
                    }
                    else
                    {
                        n18 = -1;
                    }
                }
                else
                {
                    n18 = -1;
                }
            }
        FailExit:
            if (n18 <= 0)
            {
                SendDefMessage(Grobal2.SM_TAKEON_FAIL, n18, 0, 0, 0, "");
            }
        }

        private void ClientTakeOffItems(byte btWhere, int nItemIdx, string sItemName)
        {
            var n10 = 0;
            GoodItem StdItem = null;
            TUserItem UserItem = null;
            string sUserItemName;
            if (!m_boDealing && btWhere < 13)
            {
                if (m_UseItems[btWhere].wIndex > 0)
                {
                    if (m_UseItems[btWhere].MakeIndex == nItemIdx)
                    {
                        StdItem = M2Share.UserEngine.GetStdItem(m_UseItems[btWhere].wIndex);
                        if (StdItem != null && HotPathValueSets.IsEquipmentValueMode(StdItem.StdMode))
                        {
                            if (!m_boUserUnLockDurg && m_UseItems[btWhere].btValue[7] != 0)
                            {
                                // '无法取下物品!!!'
                                SysMsg(M2Share.g_sCanotTakeOffItem, MsgColor.Red, MsgType.Hint);
                                n10 = -4;
                                goto FailExit;
                            }
                        }
                        if (!m_boUserUnLockDurg && (StdItem.Reserved & 2) != 0)
                        {
                            // '无法取下物品!!!'
                            SysMsg(M2Share.g_sCanotTakeOffItem, MsgColor.Red, MsgType.Hint);
                            n10 = -4;
                            goto FailExit;
                        }
                        if ((StdItem.Reserved & 4) != 0)
                        {
                            // '无法取下物品!!!'
                            SysMsg(M2Share.g_sCanotTakeOffItem, MsgColor.Red, MsgType.Hint);
                            n10 = -4;
                            goto FailExit;
                        }
                        if (M2Share.InDisableTakeOffList(m_UseItems[btWhere].wIndex))
                        {
                            // '无法取下物品!!!'
                            SysMsg(M2Share.g_sCanotTakeOffItem, MsgColor.Red, MsgType.Hint);
                            goto FailExit;
                        }
                        // 取自定义物品名称
                        sUserItemName = ItmUnit.GetItemName(m_UseItems[btWhere]);
                        if (string.Compare(sUserItemName, sItemName, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (TryCancelTakeOffByFunctionNpc(this, btWhere, m_UseItems[btWhere], StdItem))
                            {
                                n10 = -1;
                                goto FailExit;
                            }
                            if (TryCancelTakeOffByCSharpHook(btWhere, m_UseItems[btWhere]))
                            {
                                n10 = -1;
                                goto FailExit;
                            }

                            UserItem = m_UseItems[btWhere];
                            if (AddItemToBag(UserItem))
                            {
                                SendAddItem(UserItem);
                                //m_UseItems[btWhere].wIndex = 0;
                                m_UseItems[btWhere] = null;
                                RecalcAbilitys();
                                SendMsg(this, Grobal2.RM_ABILITY, 0, 0, 0, 0, "");
                                SendMsg(this, Grobal2.RM_SUBABILITY, 0, 0, 0, 0, "");
                                SendDefMessage(Grobal2.SM_TAKEOFF_OK, GetFeatureToLong(), GetFeatureEx(), 0, 0, "");
                                FeatureChanged();
                                RunTakeOffSuccessFunctionNpc(this, btWhere, UserItem, StdItem);
                                M2Share.RuntimeServices.ItemEvents?.TriggerItemEvent(this, UserItem, GameSvr.Scripting.ItemEventTypes.TakeOff, "takeoff");
                            }
                            else
                            {
                                Dispose(UserItem);
                                n10 = -3;
                            }
                        }
                    }
                }
                else
                {
                    n10 = -2;
                }
            }
            else
            {
                n10 = -1;
            }
        FailExit:
            if (n10 <= 0)
            {
                SendDefMessage(Grobal2.SM_TAKEOFF_FAIL, n10, 0, 0, 0, "");
            }
        }

        internal bool TryCancelTakeOnByFunctionNpc(TPlayObject scriptRoot, byte slot, TUserItem userItem, GoodItem stdItem, string beginLabel = "@BeginTakeOn")
        {
            if (scriptRoot == null || M2Share.g_FunctionNPC == null || userItem == null || userItem.wIndex <= 0)
            {
                return false;
            }

            var itemName = ItmUnit.GetItemName(userItem);
            if (string.IsNullOrWhiteSpace(itemName))
            {
                itemName = stdItem?.Name ?? M2Share.UserEngine?.GetStdItemName(userItem.wIndex) ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(itemName))
            {
                return false;
            }

            var triggerBeginLabel = string.IsNullOrWhiteSpace(beginLabel) ? "@BeginTakeOn" : beginLabel;
            var oldTakeOnItemScriptContext = m_boTakeOnItemScriptContext;
            var oldScriptStopTakeOn = m_boScriptStopTakeOn;
            var oldScriptTakeOnItemName = m_sScriptTakeOnItemName;
            var oldScriptTakeOnItemMakeIndex = m_nScriptTakeOnItemMakeIndex;
            var oldScriptTakeOnItemSlot = m_nScriptTakeOnItemSlot;
            var cancelTakeOn = false;
            m_boTakeOnItemScriptContext = true;
            m_boScriptStopTakeOn = false;
            m_sScriptTakeOnItemName = itemName;
            m_nScriptTakeOnItemMakeIndex = userItem.MakeIndex;
            m_nScriptTakeOnItemSlot = slot;
            try
            {
                M2Share.g_FunctionNPC.GotoLable(scriptRoot, triggerBeginLabel, false);
                cancelTakeOn = m_boScriptStopTakeOn;
                if (!cancelTakeOn)
                {
                    M2Share.g_FunctionNPC.GotoLable(scriptRoot, "@TakeOn" + itemName, false);
                    cancelTakeOn = m_boScriptStopTakeOn;
                }
                if (!cancelTakeOn)
                {
                    M2Share.g_FunctionNPC.GotoLable(scriptRoot, "@TakeOnEx", false);
                }
            }
            finally
            {
                cancelTakeOn = m_boScriptStopTakeOn;
                m_boTakeOnItemScriptContext = oldTakeOnItemScriptContext;
                m_boScriptStopTakeOn = oldScriptStopTakeOn;
                m_sScriptTakeOnItemName = oldScriptTakeOnItemName;
                m_nScriptTakeOnItemMakeIndex = oldScriptTakeOnItemMakeIndex;
                m_nScriptTakeOnItemSlot = oldScriptTakeOnItemSlot;
            }

            return cancelTakeOn;
        }

        internal bool TryCancelTakeOffByFunctionNpc(TPlayObject scriptRoot, byte slot, TUserItem userItem, GoodItem stdItem, string label = "@BeginTakeOff")
        {
            if (scriptRoot == null || M2Share.g_FunctionNPC == null || userItem == null || userItem.wIndex <= 0)
            {
                return false;
            }

            var itemName = ItmUnit.GetItemName(userItem);
            if (string.IsNullOrWhiteSpace(itemName))
            {
                itemName = stdItem?.Name ?? M2Share.UserEngine?.GetStdItemName(userItem.wIndex) ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(itemName))
            {
                return false;
            }

            var triggerLabel = string.IsNullOrWhiteSpace(label) ? "@BeginTakeOff" : label;
            var oldTakeOffItemScriptContext = m_boTakeOffItemScriptContext;
            var oldScriptStopTakeOff = m_boScriptStopTakeOff;
            var oldScriptTakeOffItemName = m_sScriptTakeOffItemName;
            var oldScriptTakeOffItemMakeIndex = m_nScriptTakeOffItemMakeIndex;
            var oldScriptTakeOffItemSlot = m_nScriptTakeOffItemSlot;
            var cancelTakeOff = false;
            m_boTakeOffItemScriptContext = true;
            m_boScriptStopTakeOff = false;
            m_sScriptTakeOffItemName = itemName;
            m_nScriptTakeOffItemMakeIndex = userItem.MakeIndex;
            m_nScriptTakeOffItemSlot = slot;
            try
            {
                M2Share.g_FunctionNPC.GotoLable(scriptRoot, triggerLabel, false);
                cancelTakeOff = m_boScriptStopTakeOff;
                if (!cancelTakeOff)
                {
                    M2Share.g_FunctionNPC.GotoLable(scriptRoot, "@TakeOff" + itemName, false);
                    cancelTakeOff = m_boScriptStopTakeOff;
                }
                if (!cancelTakeOff)
                {
                    M2Share.g_FunctionNPC.GotoLable(scriptRoot, "@TakeOffEx", false);
                }
            }
            finally
            {
                cancelTakeOff = m_boScriptStopTakeOff;
                m_boTakeOffItemScriptContext = oldTakeOffItemScriptContext;
                m_boScriptStopTakeOff = oldScriptStopTakeOff;
                m_sScriptTakeOffItemName = oldScriptTakeOffItemName;
                m_nScriptTakeOffItemMakeIndex = oldScriptTakeOffItemMakeIndex;
                m_nScriptTakeOffItemSlot = oldScriptTakeOffItemSlot;
            }

            return cancelTakeOff;
        }

        internal void RunTakeOnSuccessFunctionNpc(TPlayObject scriptRoot, byte slot, TUserItem userItem, GoodItem stdItem)
        {
            if (scriptRoot == null
                || M2Share.g_FunctionNPC == null
                || userItem == null
                || userItem.wIndex <= 0
                || m_nScriptTakeOnItemTriggerDepth > 0)
            {
                return;
            }

            var itemName = ResolveTakeItemDisplayName(userItem, stdItem);
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return;
            }

            var stdItemName = ResolveTakeItemStandardName(userItem, stdItem);
            var oldTakeOnItemScriptContext = m_boTakeOnItemScriptContext;
            var oldScriptStopTakeOn = m_boScriptStopTakeOn;
            var oldScriptTakeOnItemName = m_sScriptTakeOnItemName;
            var oldScriptTakeOnItemMakeIndex = m_nScriptTakeOnItemMakeIndex;
            var oldScriptTakeOnItemSlot = m_nScriptTakeOnItemSlot;
            m_boTakeOnItemScriptContext = true;
            m_boScriptStopTakeOn = false;
            m_sScriptTakeOnItemName = itemName;
            m_nScriptTakeOnItemMakeIndex = userItem.MakeIndex;
            m_nScriptTakeOnItemSlot = slot;
            SetTakeItemScriptParameters(scriptRoot, slot, itemName, stdItemName);
            try
            {
                m_nScriptTakeOnItemTriggerDepth++;
                M2Share.g_FunctionNPC.GotoLable(scriptRoot, "@TakeOn0", false);
                M2Share.g_FunctionNPC.GotoLable(scriptRoot, "@TakeOn", false);
                if (slot != 0)
                {
                    M2Share.g_FunctionNPC.GotoLable(scriptRoot, "@TakeOn" + slot, false);
                }
            }
            finally
            {
                m_nScriptTakeOnItemTriggerDepth = Math.Max(0, m_nScriptTakeOnItemTriggerDepth - 1);
                m_boTakeOnItemScriptContext = oldTakeOnItemScriptContext;
                m_boScriptStopTakeOn = oldScriptStopTakeOn;
                m_sScriptTakeOnItemName = oldScriptTakeOnItemName;
                m_nScriptTakeOnItemMakeIndex = oldScriptTakeOnItemMakeIndex;
                m_nScriptTakeOnItemSlot = oldScriptTakeOnItemSlot;
            }
        }

        internal void RunTakeOffSuccessFunctionNpc(TPlayObject scriptRoot, byte slot, TUserItem userItem, GoodItem stdItem)
        {
            if (scriptRoot == null
                || M2Share.g_FunctionNPC == null
                || userItem == null
                || userItem.wIndex <= 0
                || m_nScriptTakeOffItemTriggerDepth > 0)
            {
                return;
            }

            var itemName = ResolveTakeItemDisplayName(userItem, stdItem);
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return;
            }

            var stdItemName = ResolveTakeItemStandardName(userItem, stdItem);
            var oldTakeOffItemScriptContext = m_boTakeOffItemScriptContext;
            var oldScriptStopTakeOff = m_boScriptStopTakeOff;
            var oldScriptTakeOffItemName = m_sScriptTakeOffItemName;
            var oldScriptTakeOffItemMakeIndex = m_nScriptTakeOffItemMakeIndex;
            var oldScriptTakeOffItemSlot = m_nScriptTakeOffItemSlot;
            m_boTakeOffItemScriptContext = true;
            m_boScriptStopTakeOff = false;
            m_sScriptTakeOffItemName = itemName;
            m_nScriptTakeOffItemMakeIndex = userItem.MakeIndex;
            m_nScriptTakeOffItemSlot = slot;
            SetTakeItemScriptParameters(scriptRoot, slot, itemName, stdItemName);
            try
            {
                m_nScriptTakeOffItemTriggerDepth++;
                M2Share.g_FunctionNPC.GotoLable(scriptRoot, "@TakeOff0", false);
                M2Share.g_FunctionNPC.GotoLable(scriptRoot, "@TakeOff", false);
                if (slot != 0)
                {
                    M2Share.g_FunctionNPC.GotoLable(scriptRoot, "@TakeOff" + slot, false);
                }
            }
            finally
            {
                m_nScriptTakeOffItemTriggerDepth = Math.Max(0, m_nScriptTakeOffItemTriggerDepth - 1);
                m_boTakeOffItemScriptContext = oldTakeOffItemScriptContext;
                m_boScriptStopTakeOff = oldScriptStopTakeOff;
                m_sScriptTakeOffItemName = oldScriptTakeOffItemName;
                m_nScriptTakeOffItemMakeIndex = oldScriptTakeOffItemMakeIndex;
                m_nScriptTakeOffItemSlot = oldScriptTakeOffItemSlot;
            }
        }

        private static string ResolveTakeItemDisplayName(TUserItem userItem, GoodItem stdItem)
        {
            var itemName = ItmUnit.GetItemName(userItem);
            return string.IsNullOrWhiteSpace(itemName)
                ? ResolveTakeItemStandardName(userItem, stdItem)
                : itemName;
        }

        private static string ResolveTakeItemStandardName(TUserItem userItem, GoodItem stdItem)
        {
            return stdItem?.Name ?? ResolveScriptUserItemName(userItem);
        }

        private static void SetTakeItemScriptParameters(TPlayObject scriptRoot, byte slot, string itemName, string stdItemName)
        {
            if (scriptRoot?.m_sString == null || scriptRoot.m_sString.Length <= 3)
            {
                return;
            }

            scriptRoot.m_sString[1] = slot.ToString();
            scriptRoot.m_sString[2] = itemName ?? string.Empty;
            scriptRoot.m_sString[3] = stdItemName ?? string.Empty;
        }

        internal bool TryCancelUseBeadByFunctionNpc(TPlayObject scriptRoot, TUserItem userItem, GoodItem stdItem, params string[] labels)
        {
            if (scriptRoot == null || M2Share.g_FunctionNPC == null || userItem == null || userItem.wIndex <= 0 || stdItem?.StdMode != 49)
            {
                return false;
            }

            var itemName = ItmUnit.GetItemName(userItem);
            if (string.IsNullOrWhiteSpace(itemName))
            {
                itemName = stdItem.Name ?? M2Share.UserEngine?.GetStdItemName(userItem.wIndex) ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(itemName))
            {
                return false;
            }

            var triggerLabels = labels is { Length: > 0 } ? labels : new[] { "@BeginUseBead" };
            var oldUseBeadScriptContext = m_boUseBeadScriptContext;
            var oldScriptStopUseBead = m_boScriptStopUseBead;
            var oldScriptUseBeadItemName = m_sScriptUseBeadItemName;
            var oldScriptUseBeadItemMakeIndex = m_nScriptUseBeadItemMakeIndex;
            var oldCurrItemMakeIndex = m_nCurrItemMakeIndex;
            var cancelUseBead = false;
            m_boUseBeadScriptContext = true;
            m_boScriptStopUseBead = false;
            m_sScriptUseBeadItemName = itemName;
            m_nScriptUseBeadItemMakeIndex = userItem.MakeIndex;
            m_nCurrItemMakeIndex = userItem.MakeIndex;
            try
            {
                for (var i = 0; i < triggerLabels.Length; i++)
                {
                    var triggerLabel = string.IsNullOrWhiteSpace(triggerLabels[i]) ? "@BeginUseBead" : triggerLabels[i];
                    M2Share.g_FunctionNPC.GotoLable(scriptRoot, triggerLabel, false);
                    if (m_boScriptStopUseBead)
                    {
                        break;
                    }
                }
            }
            finally
            {
                cancelUseBead = m_boScriptStopUseBead;
                m_boUseBeadScriptContext = oldUseBeadScriptContext;
                m_boScriptStopUseBead = oldScriptStopUseBead;
                m_sScriptUseBeadItemName = oldScriptUseBeadItemName;
                m_nScriptUseBeadItemMakeIndex = oldScriptUseBeadItemMakeIndex;
                m_nCurrItemMakeIndex = oldCurrItemMakeIndex;
            }

            return cancelUseBead;
        }

        internal bool TryUseExpSpiritBeadItem(TUserItem userItem, GoodItem stdItem)
        {
            if (userItem == null || userItem.wIndex <= 0 || stdItem?.StdMode != 49 || userItem.Dura <= 0)
            {
                return false;
            }

            var exp = Math.Min(int.MaxValue, (long)userItem.Dura * 1000L);
            if (exp <= 0)
            {
                return false;
            }

            GiveScriptExp((int)exp);
            return true;
        }

        private bool TryCancelTakeOffByCSharpHook(byte btWhere, TUserItem userItem)
        {
            if (userItem == null || userItem.wIndex <= 0)
            {
                return false;
            }

            var takeOffRequest = new GameSvr.Scripting.PlayerItemUseCheckRequest("TakeOff", userItem, -1, m_boDeath, btWhere);
            var takeOffHookResult = M2Share.CSharpScriptManager?.TryHandlePlayerItemUseCheck(this, takeOffRequest) ?? GameSvr.Scripting.ScriptHookResult.Continue;
            if (takeOffHookResult != GameSvr.Scripting.ScriptHookResult.Cancel)
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(takeOffRequest.FailMessage))
            {
                SysMsg(takeOffRequest.FailMessage, MsgColor.Red, MsgType.Hint);
            }

            return true;
        }

        private string ClientUseItems_GetUnbindItemName(int nShape)
        {
            var result = string.Empty;
            if (M2Share.g_UnbindList.TryGetValue(nShape, out result))
            {
                return result;
            }
            return result;
        }

        private bool ClientUseItems_GetUnBindItems(string sItemName, int nCount)
        {
            var result = false;
            TUserItem UserItem;
            for (var i = 0; i < nCount; i++)
            {
                UserItem = new TUserItem();
                if (M2Share.UserEngine.CopyToUserItemFromName(sItemName, ref UserItem))
                {
                    if (AddItemToBag(UserItem))
                    {
                        if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                        {
                            SendAddItem(UserItem);
                        }

                        result = true;
                    }
                    else
                    {
                        Dispose(UserItem);
                    }
                }
                else
                {
                    Dispose(UserItem);
                    break;
                }
            }
            return result;
        }

        private void ClientUseItems(int nItemIdx, string sItemName)
        {
            var boEatOK = false;
            var responseMakeIndex = nItemIdx;
            var responseRestoreDura = 0;
            TUserItem UserItem = null;
            GoodItem StdItem = null;
            TUserItem UserItem34 = null;
            TUserItem funItemToUpdate = null;
            if (m_boCanUseItem)
            {
                if (!m_boDeath)
                {
                    for (var i = 0; i < m_ItemList.Count; i++)
                    {
                        UserItem = m_ItemList[i];
                        if (UserItem != null && UserItem.MakeIndex == nItemIdx)
                        {
                            UserItem34 = UserItem;
                            responseMakeIndex = UserItem.MakeIndex;
                            responseRestoreDura = UserItem.Dura;
                            StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                            if (StdItem != null)
                            {
                                var useRequest = new GameSvr.Scripting.PlayerItemUseCheckRequest("Use", UserItem, i, m_boDeath);
                                var useHookResult = M2Share.CSharpScriptManager?.TryHandlePlayerItemUseCheck(this, useRequest) ?? GameSvr.Scripting.ScriptHookResult.Continue;
                                if (useHookResult == GameSvr.Scripting.ScriptHookResult.Cancel)
                                {
                                    if (!string.IsNullOrWhiteSpace(useRequest.FailMessage))
                                    {
                                        SysMsg(useRequest.FailMessage, MsgColor.Red, MsgType.Hint);
                                    }
                                    break;
                                }
                                switch (StdItem.StdMode)
                                {
                                    case 0:
                                    case 1:
                                    case 3: // 药
                                        if (EatItems(StdItem, UserItem))
                                        {
                                            Dispose(UserItem);
                                            m_ItemList.RemoveAt(i);
                                            boEatOK = true;
                                        }
                                        break;
                                    case 2:
                                        if (IsDurableStdModeFunItem(StdItem))
                                        {
                                            if (UseStdmodeFunItem(UserItem34, StdItem, out var removeStdMode2Item, out var updateStdMode2Item))
                                            {
                                                if (removeStdMode2Item)
                                                {
                                                    Dispose(UserItem);
                                                    m_ItemList.RemoveAt(i);
                                                }
                                                else if (updateStdMode2Item)
                                                {
                                                    funItemToUpdate = UserItem;
                                                }
                                                boEatOK = true;
                                            }
                                        }
                                        else if (EatItems(StdItem, UserItem))
                                        {
                                            Dispose(UserItem);
                                            m_ItemList.RemoveAt(i);
                                            boEatOK = true;
                                        }
                                        break;
                                    case 4: // 书
                                        if (ReadBook(StdItem, UserItem))
                                        {
                                            Dispose(UserItem);
                                            m_ItemList.RemoveAt(i);
                                            boEatOK = true;
                                            if (m_MagicArr[SpellsDef.SKILL_ERGUM] != null && !m_boUseThrusting)
                                            {
                                                ThrustingOnOff(true);
                                                SendSocket("+LNG");
                                            }
                                            if (m_MagicArr[SpellsDef.SKILL_BANWOL] != null && !m_boUseHalfMoon)
                                            {
                                                HalfMoonOnOff(true);
                                                SendSocket("+WID");
                                            }
                                            if (m_MagicArr[SpellsDef.SKILL_REDBANWOL] != null && !m_boRedUseHalfMoon)
                                            {
                                                RedHalfMoonOnOff(true);
                                                SendSocket("+WID");
                                            }
                                        }
                                        break;
                                    case 31: // 解包物品
                                        if (StdItem.AniCount == 0)
                                        {
                                            if (TryHandleCSharpUseItem(UserItem34, StdItem, out var csharpHandled))
                                            {
                                                Dispose(UserItem);
                                                m_ItemList.RemoveAt(i);
                                                boEatOK = true;
                                            }
                                            else if (!csharpHandled && m_ItemList.Count + 6 - 1 <= Grobal2.MAXBAGITEM)
                                            {
                                                Dispose(UserItem);
                                                m_ItemList.RemoveAt(i);
                                                ClientUseItems_GetUnBindItems(ClientUseItems_GetUnbindItemName(StdItem.Shape), 6);
                                                boEatOK = true;
                                            }
                                        }
                                        else
                                        {
                                            if (UseStdmodeFunItem(UserItem34, StdItem, out var removeItem, out var updateItem))
                                            {
                                                if (removeItem)
                                                {
                                                    Dispose(UserItem);
                                                    m_ItemList.RemoveAt(i);
                                                }
                                                else if (updateItem)
                                                {
                                                    funItemToUpdate = UserItem;
                                                }
                                                boEatOK = true;
                                            }
                                        }
                                        break;
                                    case 42:
                                        if (TryHandleCSharpUseItem(UserItem34, StdItem, out _))
                                        {
                                            Dispose(UserItem);
                                            m_ItemList.RemoveAt(i);
                                            boEatOK = true;
                                        }
                                        break;
                                    case 49:
                                        if (TryCancelUseBeadByFunctionNpc(this, UserItem34, StdItem, "@BeginUseBead", "@BeginUseExpSpiritBeads"))
                                        {
                                            break;
                                        }

                                        if (TryUseExpSpiritBeadItem(UserItem34, StdItem))
                                        {
                                            ClearDeletedBagItemScriptReferences(UserItem);
                                            Dispose(UserItem);
                                            m_ItemList.RemoveAt(i);
                                            boEatOK = true;
                                        }
                                        break;
                                }
                            }
                            break;
                        }
                    }
                }
            }
            else
            {
                SendMsg(M2Share.g_ManageNPC, Grobal2.RM_MENU_OK, 0, ObjectId, 0, 0, M2Share.g_sCanotUseItemMsg);
            }
            if (boEatOK)
            {
                M2Share.RuntimeServices.ItemEvents?.TriggerItemEvent(this, UserItem34, GameSvr.Scripting.ItemEventTypes.Use, "use");
                WeightChanged();
                SendDefMessage(Grobal2.SM_EAT_OK, responseMakeIndex, 0, 0, 0, "");
                if (funItemToUpdate != null)
                {
                    SendUpdateItem(funItemToUpdate);
                }
                if (StdItem.NeedIdentify == 1)
                {
                    M2Share.AddGameDataLog("11" + "\t" + m_sMapName + "\t" + m_nCurrX + "\t" + m_nCurrY + "\t" + m_sCharName + "\t" + StdItem.Name + "\t" + UserItem34.MakeIndex + "\t" + '1' + "\t" + '0');
                }
            }
            else
            {
                SendDefMessage(Grobal2.SM_EAT_FAIL, responseMakeIndex, 0, responseRestoreDura, 0, "");
            }
        }

        private bool TryHandleCSharpUseItem(TUserItem userItem, GoodItem stdItem, out bool handled)
        {
            handled = false;
            var useItemHookResult = M2Share.CSharpScriptManager?.TryHandlePlayerUseItem(this, userItem, stdItem) ?? GameSvr.Scripting.ScriptHookResult.Continue;
            if (useItemHookResult == GameSvr.Scripting.ScriptHookResult.Handled)
            {
                handled = true;
                return true;
            }

            if (useItemHookResult == GameSvr.Scripting.ScriptHookResult.Cancel)
            {
                handled = true;
            }

            return false;
        }

        private bool ClientGetButchItem(int charId, int nX, int nY, byte btDir, ref int dwDelayTime)
        {
            var result = false;
            dwDelayTime = 0;
            var BaseObject = M2Share.ObjectManager.Get(charId);
            if (!M2Share.g_Config.boSpeedHackCheck)
            {
                var dwCheckTime = HUtil32.GetTickCount() - m_dwTurnTick;
                if (dwCheckTime < HUtil32._MAX(150, M2Share.g_Config.dwTurnIntervalTime - 150))
                {
                    dwDelayTime = HUtil32._MAX(150, M2Share.g_Config.dwTurnIntervalTime - 150) - dwCheckTime;
                    return result;
                }
                m_dwTurnTick = HUtil32.GetTickCount();
            }
            if (Math.Abs(nX - m_nCurrX) <= 2 && Math.Abs(nY - m_nCurrY) <= 2)
            {
                if (m_PEnvir.IsValidObject(nX, nY, 2, BaseObject))
                {
                    if (BaseObject.m_boDeath && !BaseObject.m_boSkeleton && BaseObject.m_boAnimal)
                    {
                        var n10 = M2Share.RandomNumber.Random(16) + 5;
                        var n14 = M2Share.RandomNumber.Random(201) + 100;
                        BaseObject.m_nBodyLeathery -= n10;
                        BaseObject.m_nMeatQuality -= (ushort)n14;
                        if (BaseObject.m_nMeatQuality < 0)
                        {
                            BaseObject.m_nMeatQuality = 0;
                        }
                        if (BaseObject.m_nBodyLeathery <= 0)
                        {
                            if (BaseObject.m_btRaceServer >= Grobal2.RC_ANIMAL && BaseObject.m_btRaceServer < Grobal2.RC_MONSTER)
                            {
                                BaseObject.m_boSkeleton = true;
                                ApplyMeatQuality();
                                BaseObject.SendRefMsg(Grobal2.RM_SKELETON, BaseObject.m_btDirection, BaseObject.m_nCurrX, BaseObject.m_nCurrY, 0, "");
                            }
                            if (!TakeBagItems(BaseObject))
                            {
                                SysMsg(M2Share.sYouFoundNothing, MsgColor.Red, MsgType.Hint);
                            }
                            BaseObject.m_nBodyLeathery = 50;
                        }
                        m_dwDeathTick = HUtil32.GetTickCount();
                    }
                }
                m_btDirection = btDir;
            }
            SendRefMsg(Grobal2.RM_BUTCH, m_btDirection, m_nCurrX, m_nCurrY, 0, "");
            return result;
        }

        private void ClientChangeMagicKey(int nSkillIdx, int nKey)
        {
            TUserMagic UserMagic;
            for (var i = 0; i < m_MagicList.Count; i++)
            {
                UserMagic = m_MagicList[i];
                if (UserMagic.MagicInfo.wMagicID == nSkillIdx)
                {
                    UserMagic.btKey = (byte)nKey;
                    break;
                }
            }
        }

        private void ClientGroupClose()
        {
            if (m_GroupOwner == null)
            {
                m_boAllowGroup = false;
                return;
            }
            if (m_GroupOwner != this)
            {
                m_GroupOwner.DelMember(this);
                m_boAllowGroup = false;
            }
            else
            {
                SysMsg("如果你想退出，使用编组功能（删除按钮）", MsgColor.Red, MsgType.Hint);
            }
            if (M2Share.g_FunctionNPC != null)
            {
                M2Share.g_FunctionNPC.GotoLableIfExists(this, "@GroupClose", false);
            }
        }

        private void ClientCreateGroup(string sHumName)
        {
            var PlayObject = M2Share.UserEngine.GetPlayObject(sHumName);
            if (m_GroupOwner != null)
            {
                SendDefMessage(Grobal2.SM_CREATEGROUP_FAIL, -1, 0, 0, 0, "");
                return;
            }
            if (PlayObject == null || PlayObject == this || PlayObject.m_boDeath || PlayObject.m_boGhost)
            {
                SendDefMessage(Grobal2.SM_CREATEGROUP_FAIL, -2, 0, 0, 0, "");
                return;
            }
            if (PlayObject.m_GroupOwner != null)
            {
                SendDefMessage(Grobal2.SM_CREATEGROUP_FAIL, -3, 0, 0, 0, "");
                return;
            }
            if (!PlayObject.m_boAllowGroup)
            {
                SendDefMessage(Grobal2.SM_CREATEGROUP_FAIL, -4, 0, 0, 0, "");
                return;
            }
            if (M2Share.g_FunctionNPC != null)
            {
                SetGroupScriptMemberName(PlayObject.m_sCharName);
                m_boGroupCreateFail = false;
                TryRunGroupFunctionLabel(SctiptDef.SSTARTGROUP);
                var groupCreateFail = m_boGroupCreateFail;
                m_boGroupCreateFail = false;
                if (groupCreateFail)
                {
                    SendDefMessage(Grobal2.SM_CREATEGROUP_FAIL, -5, 0, 0, 0, "");
                    return;
                }
            }
            m_GroupMembers.Clear();
            this.m_GroupMembers.Add(this);
            this.m_GroupMembers.Add(PlayObject);
            JoinGroup(this);
            PlayObject.JoinGroup(this);
            m_boAllowGroup = true;
            SendDefMessage(Grobal2.SM_CREATEGROUP_OK, 0, 0, 0, 0, "");
            SendGroupMembers();
            TryRunGroupFunctionLabel("@GroupCreate", PlayObject);// 创建小组时触发
        }

        private void ClientAddGroupMember(string sHumName)
        {
            var PlayObject = M2Share.UserEngine.GetPlayObject(sHumName);
            if (m_GroupOwner != this)
            {
                SendDefMessage(Grobal2.SM_GROUPADDMEM_FAIL, -1, 0, 0, 0, "");
                return;
            }
            if (m_GroupMembers.Count > M2Share.g_Config.nGroupMembersMax)
            {
                SendDefMessage(Grobal2.SM_GROUPADDMEM_FAIL, -5, 0, 0, 0, "");
                return;
            }
            if (PlayObject == null || PlayObject == this || PlayObject.m_boDeath || PlayObject.m_boGhost)
            {
                SendDefMessage(Grobal2.SM_GROUPADDMEM_FAIL, -2, 0, 0, 0, "");
                return;
            }
            if (PlayObject.m_GroupOwner != null)
            {
                SendDefMessage(Grobal2.SM_GROUPADDMEM_FAIL, -3, 0, 0, 0, "");
                return;
            }
            if (!PlayObject.m_boAllowGroup)
            {
                SendDefMessage(Grobal2.SM_GROUPADDMEM_FAIL, -4, 0, 0, 0, "");
                return;
            }
            this.m_GroupMembers.Add(PlayObject);
            PlayObject.JoinGroup(this);
            SendDefMessage(Grobal2.SM_GROUPADDMEM_OK, 0, 0, 0, 0, "");
            SendGroupMembers();
            TryRunGroupFunctionLabel("@GroupAddMember", PlayObject);
        }

        private void ClientDelGroupMember(string sHumName)
        {
            var PlayObject = M2Share.UserEngine.GetPlayObject(sHumName);
            if (m_GroupOwner != this)
            {
                SendDefMessage(Grobal2.SM_GROUPDELMEM_FAIL, -1, 0, 0, 0, "");
                return;
            }
            if (PlayObject == null)
            {
                SendDefMessage(Grobal2.SM_GROUPDELMEM_FAIL, -2, 0, 0, 0, "");
                return;
            }
            if (!IsGroupMember(PlayObject))
            {
                SendDefMessage(Grobal2.SM_GROUPDELMEM_FAIL, -3, 0, 0, 0, "");
                return;
            }
            DelMember(PlayObject);
            SendDefMessage(Grobal2.SM_GROUPDELMEM_OK, 0, 0, 0, 0, sHumName);
            TryRunGroupFunctionLabel("@GroupDelMember", PlayObject);
        }

        internal bool TryRunGroupFunctionLabel(string label, TPlayObject member = null)
        {
            if (member != null)
            {
                SetGroupScriptMemberName(member.m_sCharName);
            }

            var functionNpc = M2Share.g_FunctionNPC;
            if (functionNpc == null
                || string.IsNullOrWhiteSpace(label)
                || m_nScriptGroupTriggerDepth > 0
                || !functionNpc.HasGotoLabel(label))
            {
                return false;
            }

            try
            {
                m_nScriptGroupTriggerDepth++;
                functionNpc.GotoLable(this, label, false);
                return true;
            }
            finally
            {
                m_nScriptGroupTriggerDepth = Math.Max(0, m_nScriptGroupTriggerDepth - 1);
            }
        }

        private void SetGroupScriptMemberName(string memberName)
        {
            SetGroupScriptMemberName(this, memberName);
        }

        private static void SetGroupScriptMemberName(TPlayObject PlayObject, string memberName)
        {
            if (PlayObject?.m_ServerStrVal == null || PlayObject.m_ServerStrVal.Length == 0)
            {
                return;
            }

            PlayObject.m_ServerStrVal[0] = memberName ?? string.Empty;
        }

        private void ClientDealTry(string sHumName)
        {
            TPlayObject TargetPlayObject;
            if (M2Share.g_Config.boDisableDeal)
            {
                SendMsg(M2Share.g_ManageNPC, Grobal2.RM_MENU_OK, 0, ObjectId, 0, 0, M2Share.g_sDisableDealItemsMsg);
                return;
            }
            if (m_boDealing)
            {
                return;
            }
            if ((HUtil32.GetTickCount() - m_DealLastTick) < M2Share.g_Config.dwTryDealTime)
            {
                SendMsg(M2Share.g_ManageNPC, Grobal2.RM_MENU_OK, 0, ObjectId, 0, 0, M2Share.g_sPleaseTryDealLaterMsg);
                return;
            }
            if (!m_boCanDeal)
            {
                SendMsg(M2Share.g_ManageNPC, Grobal2.RM_MENU_OK, 0, ObjectId, 0, 0, M2Share.g_sCanotTryDealMsg);
                return;
            }
            TargetPlayObject = (TPlayObject)GetPoseCreate();
            if (TargetPlayObject != null && TargetPlayObject != this)
            {
                if (TargetPlayObject.GetPoseCreate() == this && !TargetPlayObject.m_boDealing)
                {
                    if (TargetPlayObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                    {
                        if (TargetPlayObject.m_boAllowDeal && TargetPlayObject.m_boCanDeal)
                        {
                            if (TryCancelDealTryByFunctionNpc(TargetPlayObject))
                            {
                                SendDefMessage(Grobal2.SM_DEALTRY_FAIL, 0, 0, 0, 0, "");
                                return;
                            }

                            TargetPlayObject.SysMsg(m_sCharName + M2Share.g_sOpenedDealMsg, MsgColor.Green, MsgType.Hint);
                            SysMsg(TargetPlayObject.m_sCharName + M2Share.g_sOpenedDealMsg, MsgColor.Green, MsgType.Hint);
                            this.OpenDealDlg(TargetPlayObject);
                            TargetPlayObject.OpenDealDlg(this);
                        }
                        else
                        {
                            SysMsg(M2Share.g_sPoseDisableDealMsg, MsgColor.Red, MsgType.Hint);
                        }
                    }
                }
                else
                {
                    SendDefMessage(Grobal2.SM_DEALTRY_FAIL, 0, 0, 0, 0, "");
                }
            }
            else
            {
                SendDefMessage(Grobal2.SM_DEALTRY_FAIL, 0, 0, 0, 0, "");
            }
        }

        private bool TryCancelDealTryByFunctionNpc(TPlayObject target)
        {
            if (M2Share.g_FunctionNPC == null || target == null)
            {
                return false;
            }

            var oldDealTryScriptContext = m_boDealTryScriptContext;
            var oldScriptStopDealTry = m_boScriptStopDealTry;
            var oldScriptDealTryTargetName = m_sScriptDealTryTargetName;
            var cancelDealTry = false;
            m_boDealTryScriptContext = true;
            m_boScriptStopDealTry = false;
            m_sScriptDealTryTargetName = target.m_sCharName ?? string.Empty;
            try
            {
                M2Share.g_FunctionNPC.GotoLable(this, "@BeginDealTry", false);
            }
            finally
            {
                cancelDealTry = m_boScriptStopDealTry;
                m_boDealTryScriptContext = oldDealTryScriptContext;
                m_boScriptStopDealTry = oldScriptStopDealTry;
                m_sScriptDealTryTargetName = oldScriptDealTryTargetName;
            }

            return cancelDealTry;
        }

        private void ClientAddDealItem(int nItemIdx, string sItemName)
        {
            bool bo11;
            TUserItem UserItem;
            string sUserItemName;
            if (m_DealCreat == null || !m_boDealing)
            {
                return;
            }
            if (sItemName.IndexOf(' ') >= 0)
            {
                // 折分物品名称(信件物品的名称后面加了使用次数)
                HUtil32.GetValidStr3(sItemName, ref sItemName, new string[] { " " });
            }
            bo11 = false;
            if (!m_DealCreat.m_boDealOK)
            {
                for (var i = 0; i < m_ItemList.Count; i++)
                {
                    UserItem = m_ItemList[i];
                    if (UserItem.MakeIndex == nItemIdx)
                    {
                        sUserItemName = ItmUnit.GetItemName(UserItem);// 取自定义物品名称
                        if (string.Compare(sUserItemName, sItemName, StringComparison.OrdinalIgnoreCase) == 0 && m_DealItemList.Count < 12)
                        {
                            if (!CanMoveStandardItem(UserItem, GoodItem.BindDontTrade, "交易", notifyClientFailure: true))
                            {
                                return;
                            }
                            m_DealItemList.Add(UserItem);
                            this.SendAddDealItem(UserItem);
                            m_ItemList.RemoveAt(i);
                            bo11 = true;
                            break;
                        }
                    }
                }
            }
            if (!bo11)
            {
                SendDefMessage(Grobal2.SM_DEALADDITEM_FAIL, 0, 0, 0, 0, "");
            }
        }

        private void ClientDelDealItem(int nItemIdx, string sItemName)
        {
            TUserItem UserItem;
            string sUserItemName;
            if (M2Share.g_Config.boCanNotGetBackDeal)
            {
                SendMsg(M2Share.g_ManageNPC, Grobal2.RM_MENU_OK, 0, ObjectId, 0, 0, M2Share.g_sDealItemsDenyGetBackMsg);
                SendDefMessage(Grobal2.SM_DEALDELITEM_FAIL, 0, 0, 0, 0, "");
                return;
            }
            if (m_DealCreat == null || !m_boDealing)
            {
                return;
            }
            if (sItemName.IndexOf(' ') >= 0)
            {
                // 折分物品名称(信件物品的名称后面加了使用次数)
                HUtil32.GetValidStr3(sItemName, ref sItemName, new string[] { " " });
            }
            bool bo11 = false;
            if (!m_DealCreat.m_boDealOK)
            {
                for (var i = 0; i < m_DealItemList.Count; i++)
                {
                    UserItem = m_DealItemList[i];
                    if (UserItem.MakeIndex == nItemIdx)
                    {
                        sUserItemName = ItmUnit.GetItemName(UserItem);
                        if (string.Compare(sUserItemName, sItemName, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (AddItemToBag(UserItem))
                            {
                                this.SendDelDealItem(UserItem);
                                m_DealItemList.RemoveAt(i);
                                bo11 = true;
                                break;
                            }
                        }
                    }
                }
            }
            if (!bo11)
            {
                SendDefMessage(Grobal2.SM_DEALDELITEM_FAIL, 0, 0, 0, 0, "");
            }
        }

        private void ClientCancelDeal()
        {
            DealCancel();
        }

        private void ClientChangeDealGold(int nGold)
        {
            bool bo09;
            if (m_nDealGolds > 0 && M2Share.g_Config.boCanNotGetBackDeal)// 禁止取回放入交易栏内的金币
            {
                SendMsg(M2Share.g_ManageNPC, Grobal2.RM_MENU_OK, 0, ObjectId, 0, 0, M2Share.g_sDealItemsDenyGetBackMsg);
                SendDefMessage(Grobal2.SM_DEALDELITEM_FAIL, 0, 0, 0, 0, "");
                return;
            }
            if (nGold < 0)
            {
                SendDefMessage(Grobal2.SM_DEALCHGGOLD_FAIL, m_nDealGolds, HUtil32.LoWord(m_nGold), HUtil32.HiWord(m_nGold), 0, "");
                return;
            }
            bo09 = false;
            if (m_DealCreat != null && GetPoseCreate() == m_DealCreat)
            {
                if (!m_DealCreat.m_boDealOK)
                {
                    if (m_nGold + m_nDealGolds >= nGold)
                    {
                        m_nGold = m_nGold + m_nDealGolds - nGold;
                        m_nDealGolds = nGold;
                        SendDefMessage(Grobal2.SM_DEALCHGGOLD_OK, m_nDealGolds, HUtil32.LoWord(m_nGold), HUtil32.HiWord(m_nGold), 0, "");
                        (m_DealCreat as TPlayObject).SendDefMessage(Grobal2.SM_DEALREMOTECHGGOLD, m_nDealGolds, 0, 0, 0, "");
                        m_DealCreat.m_DealLastTick = HUtil32.GetTickCount();
                        bo09 = true;
                        m_DealLastTick = HUtil32.GetTickCount();
                    }
                }
            }
            if (!bo09)
            {
                SendDefMessage(Grobal2.SM_DEALCHGGOLD_FAIL, m_nDealGolds, HUtil32.LoWord(m_nGold), HUtil32.HiWord(m_nGold), 0, "");
            }
        }

        private void ClientDealEnd()
        {
            bool bo11;
            TUserItem UserItem;
            GoodItem StdItem;
            TPlayObject PlayObject;
            m_boDealOK = true;
            if (m_DealCreat == null)
            {
                return;
            }
            if (((HUtil32.GetTickCount() - m_DealLastTick) < M2Share.g_Config.dwDealOKTime) || ((HUtil32.GetTickCount() - m_DealCreat.m_DealLastTick) < M2Share.g_Config.dwDealOKTime))
            {
                SysMsg(M2Share.g_sDealOKTooFast, MsgColor.Red, MsgType.Hint);
                DealCancel();
                return;
            }
            if (m_DealCreat.m_boDealOK)
            {
                bo11 = true;
                if (Grobal2.MAXBAGITEM - m_ItemList.Count < m_DealCreat.m_DealItemList.Count)
                {
                    bo11 = false;
                    SysMsg(M2Share.g_sYourBagSizeTooSmall, MsgColor.Red, MsgType.Hint);
                }
                if (m_nGoldMax - m_nGold < m_DealCreat.m_nDealGolds)
                {
                    SysMsg(M2Share.g_sYourGoldLargeThenLimit, MsgColor.Red, MsgType.Hint);
                    bo11 = false;
                }
                if (Grobal2.MAXBAGITEM - m_DealCreat.m_ItemList.Count < m_DealItemList.Count)
                {
                    SysMsg(M2Share.g_sDealHumanBagSizeTooSmall, MsgColor.Red, MsgType.Hint);
                    bo11 = false;
                }
                if (m_DealCreat.m_nGoldMax - m_DealCreat.m_nGold < m_nDealGolds)
                {
                    SysMsg(M2Share.g_sDealHumanGoldLargeThenLimit, MsgColor.Red, MsgType.Hint);
                    bo11 = false;
                }
                if (bo11)
                {
                    for (var i = 0; i < m_DealItemList.Count; i++)
                    {
                        UserItem = m_DealItemList[i];
                        m_DealCreat.AddItemToBag(UserItem);
                        (m_DealCreat as TPlayObject).SendAddItem(UserItem);
                        StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                        if (StdItem != null)
                        {
                            if (!M2Share.IsCheapStuff(StdItem.StdMode))
                            {
                                if (StdItem.NeedIdentify == 1)
                                {
                                    M2Share.AddGameDataLog('8' + "\t" + m_sMapName + "\t" + m_nCurrX + "\t" + m_nCurrY + "\t" + m_sCharName + "\t" + StdItem.Name + "\t" + UserItem.MakeIndex + "\t" + '1' + "\t" + m_DealCreat.m_sCharName);
                                }
                            }
                        }
                    }
                    if (m_nDealGolds > 0)
                    {
                        m_DealCreat.m_nGold += m_nDealGolds;
                        m_DealCreat.GoldChanged();
                        if (M2Share.g_boGameLogGold)
                        {
                            M2Share.AddGameDataLog('8' + "\t" + m_sMapName + "\t" + m_nCurrX + "\t" + m_nCurrY + "\t" + m_sCharName + "\t" + Grobal2.sSTRING_GOLDNAME + "\t" + m_nGold + "\t" + '1' + "\t" + m_DealCreat.m_sCharName);
                        }
                    }
                    for (var i = 0; i < m_DealCreat.m_DealItemList.Count; i++)
                    {
                        UserItem = m_DealCreat.m_DealItemList[i];
                        AddItemToBag(UserItem);
                        this.SendAddItem(UserItem);
                        StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                        if (StdItem != null)
                        {
                            if (!M2Share.IsCheapStuff(StdItem.StdMode))
                            {
                                if (StdItem.NeedIdentify == 1)
                                {
                                    M2Share.AddGameDataLog('8' + "\t" + m_DealCreat.m_sMapName + "\t" + m_DealCreat.m_nCurrX + "\t" + m_DealCreat.m_nCurrY + "\t" + m_DealCreat.m_sCharName + "\t" + StdItem.Name + "\t" + UserItem.MakeIndex + "\t" + '1' + "\t" + m_sCharName);
                                }
                            }
                        }
                    }
                    if (m_DealCreat.m_nDealGolds > 0)
                    {
                        m_nGold += m_DealCreat.m_nDealGolds;
                        GoldChanged();
                        if (M2Share.g_boGameLogGold)
                        {
                            M2Share.AddGameDataLog('8' + "\t" + m_DealCreat.m_sMapName + "\t" + m_DealCreat.m_nCurrX + "\t" + m_DealCreat.m_nCurrY + "\t" + m_DealCreat.m_sCharName + "\t" + Grobal2.sSTRING_GOLDNAME + "\t" + m_DealCreat.m_nGold + "\t" + '1' + "\t" + m_sCharName);
                        }
                    }
                    PlayObject = m_DealCreat as TPlayObject;
                    PlayObject.SendDefMessage(Grobal2.SM_DEALSUCCESS, 0, 0, 0, 0, "");
                    PlayObject.SysMsg(M2Share.g_sDealSuccessMsg, MsgColor.Green, MsgType.Hint);
                    PlayObject.m_DealCreat = null;
                    PlayObject.m_boDealing = false;
                    PlayObject.m_DealItemList.Clear();
                    PlayObject.m_nDealGolds = 0;
                    PlayObject.m_boDealOK = false;
                    SendDefMessage(Grobal2.SM_DEALSUCCESS, 0, 0, 0, 0, "");
                    SysMsg(M2Share.g_sDealSuccessMsg, MsgColor.Green, MsgType.Hint);
                    m_DealCreat = null;
                    m_boDealing = false;
                    m_DealItemList.Clear();
                    m_nDealGolds = 0;
                    m_boDealOK = false;
                }
                else
                {
                    DealCancel();
                }
            }
            else
            {
                SysMsg(M2Share.g_sYouDealOKMsg, MsgColor.Green, MsgType.Hint);
                m_DealCreat.SysMsg(M2Share.g_sPoseDealOKMsg, MsgColor.Green, MsgType.Hint);
            }
        }

        private void ClientGetMinMap()
        {
            var nMinMap = m_PEnvir.nMinMap;
            if (nMinMap > 0)
            {
                SendDefMessage(Grobal2.SM_READMINIMAP_OK, 0, (short)nMinMap, 0, 0, "");
            }
            else
            {
                SendDefMessage(Grobal2.SM_READMINIMAP_FAIL, 0, 0, 0, 0, "");
            }
        }

        private void ClientMakeDrugItem(int NPC, string nItemName)
        {
            var Merchant = (Merchant)M2Share.UserEngine.FindMerchant(NPC);
            if (Merchant == null || !Merchant.m_boMakeDrug)
            {
                return;
            }
            if (Merchant.m_PEnvir == m_PEnvir && Math.Abs(Merchant.m_nCurrX - m_nCurrX) < 15 && Math.Abs(Merchant.m_nCurrY - m_nCurrY) < 15)
            {
                Merchant.ClientMakeDrugItem(this, nItemName);
            }
        }

        private void ClientOpenGuildDlg()
        {
            string sC;
            if (m_MyGuild != null)
            {
                GuildRelationsSnapshot relations = m_MyGuild.GetRelationsSnapshot();
                sC = m_MyGuild.sGuildName + '\r' + ' ' + '\r';
                if (m_nGuildRankNo == 1)
                {
                    sC = sC + '1' + '\r';
                }
                else
                {
                    sC = sC + '0' + '\r';
                }
                sC = sC + "<Notice>" + '\r';
                for (var I = 0; I < relations.Notices.Count; I++)
                {
                    if (sC.Length > 5000)
                    {
                        break;
                    }
                    sC = sC + relations.Notices[I] + '\r';
                }
                sC = sC + "<KillGuilds>" + '\r';
                for (var I = 0; I < relations.Wars.Count; I++)
                {
                    if (sC.Length > 5000)
                    {
                        break;
                    }
                    sC = sC + relations.Wars[I].Guild.sGuildName + '\r';
                }
                sC = sC + "<AllyGuilds>" + '\r';
                for (var i = 0; i < relations.Allies.Count; i++)
                {
                    if (sC.Length > 5000)
                    {
                        break;
                    }
                    sC = sC + relations.Allies[i].sGuildName + '\r';
                }
                m_DefMsg = Grobal2.MakeDefaultMsg(Grobal2.SM_OPENGUILDDLG, 0, 0, 0, 1);
                SendSocket(m_DefMsg, EDcode.EncodeString(sC));
            }
            else
            {
                SendDefMessage(Grobal2.SM_OPENGUILDDLG_FAIL, 0, 0, 0, 0, "");
            }
        }

        private void ClientGuildHome()
        {
            ClientOpenGuildDlg();
        }

        private void ClientGuildMemberList()
        {
            var sSendMsg = string.Empty;
            if (m_MyGuild == null)
            {
                return;
            }
            GuildRosterSnapshot roster = m_MyGuild.GetRosterSnapshot();
            for (var i = 0; i < roster.Ranks.Count; i++)
            {
                GuildRankSnapshot rank = roster.Ranks[i];
                sSendMsg = sSendMsg + '#' + rank.RankNo + "/*" + rank.RankName + '/';
                for (var j = 0; j < rank.Members.Count; j++)
                {
                    if (sSendMsg.Length > 5000)
                    {
                        break;
                    }
                    sSendMsg = sSendMsg + rank.Members[j].MemberName + '/';
                }
            }
            m_DefMsg = Grobal2.MakeDefaultMsg(Grobal2.SM_SENDGUILDMEMBERLIST, 0, 0, 0, 1);
            SendSocket(m_DefMsg, EDcode.EncodeString(sSendMsg));
        }

        private void ClientGuildAddMember(string sHumName)
        {
            var nC = 1; // '你没有权利使用这个命令。'
            if (IsGuildMaster())
            {
                var PlayObject = M2Share.UserEngine.GetPlayObject(sHumName);
                if (PlayObject != null)
                {
                    if (PlayObject.GetPoseCreate() == this)
                    {
                        if (PlayObject.m_boAllowGuild)
                        {
                            if (!m_MyGuild.IsMember(sHumName))
                            {
                                if (PlayObject.m_MyGuild == null && m_MyGuild.GetRosterSnapshot().Ranks.Count < 400)
                                {
                                    if (GuildJoinScriptService.TryAddGuildMember(
                                        this,
                                        m_MyGuild,
                                        PlayObject,
                                        triggerBefore: true,
                                        notifyServerGroup: true))
                                    {
                                        PlayObject.SysMsg("你已加入行会: " + m_MyGuild.sGuildName + " 当前封号为: " + PlayObject.m_sGuildRankName, MsgColor.Green, MsgType.Hint);
                                        nC = 0;
                                    }
                                    else
                                    {
                                        nC = 5;
                                    }
                                }
                                else
                                {
                                    nC = 4; // '对方已经加入其他行会。'
                                }
                            }
                            else
                            {
                                nC = 3; // '对方已经加入我们的行会。'
                            }
                        }
                        else
                        {
                            nC = 5; // '对方不允许加入行会。'
                            PlayObject.SysMsg("你拒绝加入行会。 [允许命令为 @" + M2Share.g_GameCommand.LETGUILD.sCmd + ']', MsgColor.Red, MsgType.Hint);
                        }
                    }
                    else
                    {
                        nC = 2; // '想加入进来的成员应该来面对掌门人。'
                    }
                }
                else
                {
                    nC = 2;
                }
            }
            if (nC == 0)
            {
                SendDefMessage(Grobal2.SM_GUILDADDMEMBER_OK, 0, 0, 0, 0, "");
            }
            else
            {
                SendDefMessage(Grobal2.SM_GUILDADDMEMBER_FAIL, nC, 0, 0, 0, "");
            }
        }

        private void ClientGuildDelMember(string sHumName)
        {
            string s14;
            var nC = 1;
            if (IsGuildMaster())
            {
                if (m_MyGuild.IsMember(sHumName))
                {
                    if (m_sCharName != sHumName)
                    {
                        if (GuildExitScriptService.TryRemoveGuildMember(
                            this,
                            m_MyGuild,
                            sHumName,
                            guildMasterRemove: true,
                            triggerBefore: true,
                            triggerAfter: true,
                            notifyServerGroup: true,
                            out _))
                        {
                            nC = 0;
                        }
                        else
                        {
                            nC = 4;
                        }
                    }
                    else
                    {
                        nC = 3;
                        s14 = m_MyGuild.sGuildName;
                        if (m_MyGuild.CancelGuld(sHumName))
                        {
                            M2Share.GuildManager.DelGuild(s14);
                            M2Share.UserEngine.SendServerGroupMsg(Grobal2.SS_206, M2Share.nServerIndex, s14);
                            m_MyGuild = null;
                            RefRankInfo(0, "");
                            RefShowName();
                            SysMsg("行会" + s14 + "已被取消!!!", MsgColor.Red, MsgType.Hint);
                            nC = 0;
                        }
                    }
                }
                else
                {
                    nC = 2;
                }
            }
            if (nC == 0)
            {
                SendDefMessage(Grobal2.SM_GUILDDELMEMBER_OK, 0, 0, 0, 0, "");
            }
            else
            {
                SendDefMessage(Grobal2.SM_GUILDDELMEMBER_FAIL, nC, 0, 0, 0, "");
            }
        }

        private void ClientGuildUpdateNotice(string sNotict)
        {
            var sC = string.Empty;
            if (m_MyGuild == null || m_nGuildRankNo != 1)
            {
                return;
            }
            var notices = new List<string>();
            while (!string.IsNullOrEmpty(sNotict))
            {
                sNotict = HUtil32.GetValidStr3(sNotict, ref sC, new string[] { "\r" });
                notices.Add(sC);
            }
            m_MyGuild.UpdateNotices(notices);
            M2Share.UserEngine.SendServerGroupMsg(Grobal2.SS_207, M2Share.nServerIndex, m_MyGuild.sGuildName);
            ClientOpenGuildDlg();
        }

        private void ClientGuildUpdateRankInfo(string sRankInfo)
        {
            if (m_MyGuild == null || m_nGuildRankNo != 1)
            {
                return;
            }
            var nC = m_MyGuild.UpdateRank(sRankInfo);
            if (nC == 0)
            {
                M2Share.UserEngine.SendServerGroupMsg(Grobal2.SS_207, M2Share.nServerIndex, m_MyGuild.sGuildName);
                ClientGuildMemberList();
            }
            else
            {
                if (nC <= -2)
                {
                    SendDefMessage(Grobal2.SM_GUILDRANKUPDATE_FAIL, nC, 0, 0, 0, "");
                }
            }
        }

        private void ClientRequestGuildWar(string sGuildName)
        {
            string guildName = string.IsNullOrWhiteSpace(sGuildName) ? string.Empty : sGuildName.Trim();
            if (guildName.Length == 0)
            {
                SysMsg("请输入敌对行会名称!!!", MsgColor.Red, MsgType.Hint);
                return;
            }
            if (!IsGuildMaster())
            {
                SysMsg("只有行会掌门人才能申请!!!", MsgColor.Red, MsgType.Hint);
                return;
            }
            if (M2Share.nServerIndex != 0)
            {
                SysMsg("这个命令不能在本服务器上使用!!!", MsgColor.Red, MsgType.Hint);
                return;
            }
            Association guild = M2Share.GuildManager.FindGuild(guildName);
            if (guild == null)
            {
                SysMsg("行会 " + guildName + " 不存在!!!", MsgColor.Red, MsgType.Hint);
                return;
            }
            if (guild == m_MyGuild)
            {
                SysMsg("不能向本行会申请行会战争!!!", MsgColor.Red, MsgType.Hint);
                return;
            }
            if (m_MyGuild.IsAllyGuild(guild))
            {
                SysMsg("联盟行会不能申请行会战争!!!", MsgColor.Red, MsgType.Hint);
                return;
            }
            if (m_nGold < M2Share.g_Config.nGuildWarPrice)
            {
                SysMsg("你没有足够的金币!!!", MsgColor.Red, MsgType.Hint);
                return;
            }

            DecGold(M2Share.g_Config.nGuildWarPrice);
            GoldChanged();
            ReQuestGuildWar(guild.sGuildName);
            ClientOpenGuildDlg();
        }

        private void ClientCancelGuildWar(string sGuildName)
        {
            string guildName = string.IsNullOrWhiteSpace(sGuildName) ? string.Empty : sGuildName.Trim();
            if (guildName.Length == 0)
            {
                SysMsg("请输入要取消行会战争的行会名称!!!", MsgColor.Red, MsgType.Hint);
                return;
            }
            if (!IsGuildMaster())
            {
                SysMsg("只有行会掌门人才能取消行会战争!!!", MsgColor.Red, MsgType.Hint);
                return;
            }
            if (M2Share.nServerIndex != 0)
            {
                SysMsg("这个命令不能在本服务器上使用!!!", MsgColor.Red, MsgType.Hint);
                return;
            }

            Association guild = M2Share.GuildManager.FindGuild(guildName);
            if (guild == null)
            {
                SysMsg("行会 " + guildName + " 不存在!!!", MsgColor.Red, MsgType.Hint);
                return;
            }
            if (guild == m_MyGuild)
            {
                SysMsg("不能取消与本行会的战争!!!", MsgColor.Red, MsgType.Hint);
                return;
            }

            bool removedSelf = m_MyGuild.RemoveWarGuild(guild);
            bool removedTarget = guild.RemoveWarGuild(m_MyGuild);
            if (!removedSelf && !removedTarget)
            {
                SysMsg("没有与 " + guild.sGuildName + " 进行行会战争!!!", MsgColor.Red, MsgType.Hint);
                return;
            }

            m_MyGuild.EndGuildWar(guild);
            guild.EndGuildWar(m_MyGuild);
            M2Share.UserEngine.SendServerGroupMsg(Grobal2.SS_207, M2Share.nServerIndex, m_MyGuild.sGuildName);
            M2Share.UserEngine.SendServerGroupMsg(Grobal2.SS_207, M2Share.nServerIndex, guild.sGuildName);
            SysMsg("已取消与 " + guild.sGuildName + " 的行会战争!!!", MsgColor.Green, MsgType.Hint);
            ClientOpenGuildDlg();
        }

        private void ClientGuildAlly()
        {
            const string sExceptionMsg = "[Exception] TPlayObject::ClientGuildAlly";
            try
            {
                var n8 = -1;
                TBaseObject BaseObjectC = GetPoseCreate();
                if (BaseObjectC != null && BaseObjectC.m_MyGuild != null && BaseObjectC.m_btRaceServer == Grobal2.RC_PLAYOBJECT && BaseObjectC.GetPoseCreate() == this)
                {
                    if (BaseObjectC.m_MyGuild.m_boEnableAuthAlly)
                    {
                        if (BaseObjectC.IsGuildMaster() && IsGuildMaster())
                        {
                            if (m_MyGuild.IsNotWarGuild(BaseObjectC.m_MyGuild) && BaseObjectC.m_MyGuild.IsNotWarGuild(m_MyGuild))
                            {
                                m_MyGuild.AllyGuild(BaseObjectC.m_MyGuild);
                                BaseObjectC.m_MyGuild.AllyGuild(m_MyGuild);
                                m_MyGuild.SendGuildMsg(BaseObjectC.m_MyGuild.sGuildName + "行会已经和您的行会联盟成功。");
                                BaseObjectC.m_MyGuild.SendGuildMsg(m_MyGuild.sGuildName + "行会已经和您的行会联盟成功。");
                                m_MyGuild.RefMemberName();
                                BaseObjectC.m_MyGuild.RefMemberName();
                                M2Share.UserEngine.SendServerGroupMsg(Grobal2.SS_207, M2Share.nServerIndex, m_MyGuild.sGuildName);
                                M2Share.UserEngine.SendServerGroupMsg(Grobal2.SS_207, M2Share.nServerIndex, BaseObjectC.m_MyGuild.sGuildName);
                                n8 = 0;
                            }
                            else
                            {
                                n8 = -2;
                            }
                        }
                        else
                        {
                            n8 = -3;
                        }
                    }
                    else
                    {
                        n8 = -4;
                    }
                }
                if (n8 == 0)
                {
                    SendDefMessage(Grobal2.SM_GUILDMAKEALLY_OK, 0, 0, 0, 0, "");
                }
                else
                {
                    SendDefMessage(Grobal2.SM_GUILDMAKEALLY_FAIL, n8, 0, 0, 0, "");
                }
            }
            catch (Exception e)
            {
                M2Share.ErrorMessage(sExceptionMsg);
                M2Share.ErrorMessage(e.Message);
            }
        }

        private void ClientGuildBreakAlly(string sGuildName)
        {
            var n10 = -1;
            if (!IsGuildMaster())
            {
                return;
            }
            var guild = M2Share.GuildManager.FindGuild(sGuildName);
            if (guild != null)
            {
                if (m_MyGuild.IsAllyGuild(guild))
                {
                    m_MyGuild.DelAllyGuild(guild);
                    guild.DelAllyGuild(m_MyGuild);
                    m_MyGuild.SendGuildMsg(guild.sGuildName + " 行会与您的行会解除联盟成功!!!");
                    guild.SendGuildMsg(m_MyGuild.sGuildName + " 行会解除了与您行会的联盟!!!");
                    m_MyGuild.RefMemberName();
                    guild.RefMemberName();
                    M2Share.UserEngine.SendServerGroupMsg(Grobal2.SS_207, M2Share.nServerIndex, m_MyGuild.sGuildName);
                    M2Share.UserEngine.SendServerGroupMsg(Grobal2.SS_207, M2Share.nServerIndex, guild.sGuildName);
                    n10 = 0;
                }
                else
                {
                    n10 = -2;
                }
            }
            else
            {
                n10 = -3;
            }
            if (n10 == 0)
            {
                SendDefMessage(Grobal2.SM_GUILDBREAKALLY_OK, 0, 0, 0, 0, "");
            }
            else
            {
                SendDefMessage(Grobal2.SM_GUILDMAKEALLY_FAIL, 0, 0, 0, 0, "");
            }
        }

        private void ClientQueryRepairCost(int nParam1, int nInt, string sMsg)
        {
            TUserItem UserItem;
            TUserItem UserItemA = null;
            string sUserItemName;
            for (var i = 0; i < m_ItemList.Count; i++)
            {
                UserItem = m_ItemList[i];
                if (UserItem.MakeIndex == nInt)
                {
                    sUserItemName = ItmUnit.GetItemName(UserItem); // 取自定义物品名称
                    if (string.Compare(sUserItemName, sMsg, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        UserItemA = UserItem;
                        break;
                    }
                }
            }
            if (UserItemA == null)
            {
                return;
            }
            var merchant = (Merchant)M2Share.UserEngine.FindMerchant(nParam1);
            if (merchant != null && merchant.m_PEnvir == m_PEnvir && Math.Abs(merchant.m_nCurrX - m_nCurrX) < 15 && Math.Abs(merchant.m_nCurrY - m_nCurrY) < 15)
            {
                merchant.ClientQueryRepairCost(this, UserItemA);
            }
        }

        private void ClientRepairItem(int nParam1, int nInt, string sMsg)
        {
            TUserItem UserItem = null;
            string sUserItemName;
            for (var i = 0; i < m_ItemList.Count; i++)
            {
                UserItem = m_ItemList[i];
                sUserItemName = ItmUnit.GetItemName(UserItem);// 取自定义物品名称
                if (UserItem.MakeIndex == nInt && string.Compare(sUserItemName, sMsg, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    break;
                }
            }
            if (UserItem == null)
            {
                return;
            }
            Merchant merchant = (Merchant)M2Share.UserEngine.FindMerchant(nParam1);
            if (merchant != null && merchant.m_PEnvir == m_PEnvir && Math.Abs(merchant.m_nCurrX - m_nCurrX) < 15 && Math.Abs(merchant.m_nCurrY - m_nCurrY) < 15)
            {
                merchant.ClientRepairItem(this, UserItem);
            }
        }

        private void ClientStorageItem(int ObjectId, int nItemIdx, string sMsg)
        {
            GoodItem StdItem;
            var bo19 = false;
            TUserItem UserItem = null;
            string sUserItemName;
            if (sMsg.IndexOf(' ') >= 0)
            {
                HUtil32.GetValidStr3(sMsg, ref sMsg, new string[] { " " });
            }
            if (m_nPayMent == 1 && !M2Share.g_Config.boTryModeUseStorage)
            {
                SysMsg(M2Share.g_sTryModeCanotUseStorage, MsgColor.Red, MsgType.Hint);
                return;
            }
            Merchant merchant = (Merchant)M2Share.UserEngine.FindMerchant(ObjectId);
            for (var i = 0; i < m_ItemList.Count; i++)
            {
                UserItem = m_ItemList[i];
                sUserItemName = ItmUnit.GetItemName(UserItem); // 取自定义物品名称
                if (UserItem.MakeIndex == nItemIdx && string.Compare(sUserItemName, sMsg, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    // 检查NPC是否允许存物品
                    if (merchant != null && merchant.m_boStorage && (merchant.m_PEnvir == m_PEnvir && Math.Abs(merchant.m_nCurrX - m_nCurrX) < 15 && Math.Abs(merchant.m_nCurrY - m_nCurrY) < 15 || merchant == M2Share.g_FunctionNPC))
                    {
                        if (!CanMoveStandardItem(UserItem, GoodItem.BindDontStore, "存仓库"))
                        {
                            SendDefMessage(Grobal2.SM_STORAGE_FAIL, 0, 0, 0, 0, "");
                            bo19 = true;
                            break;
                        }
                        if (m_StorageItemList.Count < 39)
                        {
                            if (TryCancelStorageItemByFunctionNpc(UserItem, i, "@BeginStorageSave", "@BeginAddStorage"))
                            {
                                SendDefMessage(Grobal2.SM_STORAGE_FAIL, 0, 0, 0, 0, "");
                                bo19 = true;
                                break;
                            }

                            m_StorageItemList.Add(UserItem);
                            m_ItemList.RemoveAt(i);
                            WeightChanged();
                            SendDefMessage(Grobal2.SM_STORAGE_OK, 0, 0, 0, 0, "");
                            StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                            if (StdItem.NeedIdentify == 1)
                            {
                                M2Share.AddGameDataLog('1' + "\t" + m_sMapName + "\t" + m_nCurrX + "\t" + m_nCurrY + "\t" + m_sCharName + "\t" + StdItem.Name + "\t" + UserItem.MakeIndex + "\t" + '1' + "\t" + '0');
                            }
                        }
                        else
                        {
                            SendDefMessage(Grobal2.SM_STORAGE_FULL, 0, 0, 0, 0, "");
                        }
                        bo19 = true;
                    }
                    break;
                }
            }
            if (!bo19)
            {
                SendDefMessage(Grobal2.SM_STORAGE_FAIL, 0, 0, 0, 0, "");
            }
        }

        private void ClientTakeBackStorageItem(int NPC, int nItemIdx, string sMsg)
        {
            GoodItem StdItem;
            string sUserItemName;
            var bo19 = false;
            TUserItem UserItem = null;
            var merchant = (Merchant)M2Share.UserEngine.FindMerchant(NPC);
            if (merchant == null)
            {
                return;
            }
            if (m_nPayMent == 1 && !M2Share.g_Config.boTryModeUseStorage)
            {
                // '试玩模式不可以使用仓库功能!!!'
                SysMsg(M2Share.g_sTryModeCanotUseStorage, MsgColor.Red, MsgType.Hint);
                return;
            }
            if (!m_boCanGetBackItem)
            {
                SendMsg(merchant, Grobal2.RM_MENU_OK, 0, ObjectId, 0, 0, M2Share.g_sStorageIsLockedMsg + "\\ \\" + "仓库开锁命令: @" + M2Share.g_GameCommand.UNLOCKSTORAGE.sCmd + '\\' + "仓库加锁命令: @" + M2Share.g_GameCommand.__LOCK.sCmd + '\\' + "设置密码命令: @" + M2Share.g_GameCommand.SETPASSWORD.sCmd + '\\' + "修改密码命令: @" + M2Share.g_GameCommand.CHGPASSWORD.sCmd);
                return;
            }
            for (var i = 0; i < m_StorageItemList.Count; i++)
            {
                UserItem = m_StorageItemList[i];
                sUserItemName = ItmUnit.GetItemName(UserItem); // 取自定义物品名称
                if (UserItem.MakeIndex == nItemIdx && string.Compare(sUserItemName, sMsg, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    if (IsAddWeightAvailable(M2Share.UserEngine.GetStdItemWeight(UserItem.wIndex)))
                    {
                        // 检查NPC是否允许取物品
                        if (merchant.m_boGetback && (merchant.m_PEnvir == m_PEnvir && Math.Abs(merchant.m_nCurrX - m_nCurrX) < 15 && Math.Abs(merchant.m_nCurrY - m_nCurrY) < 15 || merchant == M2Share.g_FunctionNPC))
                        {
                            if (TryCancelStorageItemByFunctionNpc(UserItem, i, "@BeginStorageTake", "@BeginDelStorage"))
                            {
                                SendDefMessage(Grobal2.SM_TAKEBACKSTORAGEITEM_FAIL, 0, 0, 0, 0, "");
                                bo19 = true;
                                break;
                            }

                            if (AddItemToBag(UserItem))
                            {
                                SendAddItem(UserItem);
                                m_StorageItemList.RemoveAt(i);
                                SendDefMessage(Grobal2.SM_TAKEBACKSTORAGEITEM_OK, nItemIdx, 0, 0, 0, "");
                                StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                                if (StdItem.NeedIdentify == 1)
                                {
                                    M2Share.AddGameDataLog('0' + "\t" + m_sMapName + "\t" + m_nCurrX + "\t" + m_nCurrY + "\t" + m_sCharName + "\t" + StdItem.Name + "\t" + UserItem.MakeIndex + "\t" + '1' + "\t" + '0');
                                }
                            }
                            else
                            {
                                SendDefMessage(Grobal2.SM_TAKEBACKSTORAGEITEM_FULLBAG, 0, 0, 0, 0, "");
                            }
                            bo19 = true;
                        }
                    }
                    else
                    {
                        // '无法携带更多的东西!!!'
                        SysMsg(M2Share.g_sCanotGetItems, MsgColor.Red, MsgType.Hint);
                    }
                    break;
                }
            }
            if (!bo19)
            {
                SendDefMessage(Grobal2.SM_TAKEBACKSTORAGEITEM_FAIL, 0, 0, 0, 0, "");
            }
        }

        private bool TryCancelStorageItemByFunctionNpc(TUserItem userItem, int itemPosition, params string[] labels)
        {
            if (userItem == null
                || M2Share.g_FunctionNPC == null
                || labels == null
                || labels.Length == 0
                || m_nScriptStorageItemTriggerDepth > 0)
            {
                return false;
            }

            var hasLabel = false;
            for (var i = 0; i < labels.Length; i++)
            {
                if (M2Share.g_FunctionNPC.HasGotoLabel(labels[i]))
                {
                    hasLabel = true;
                    break;
                }
            }

            if (!hasLabel)
            {
                return false;
            }

            var itemName = ItmUnit.GetItemName(userItem);
            if (string.IsNullOrWhiteSpace(itemName))
            {
                itemName = ResolveScriptUserItemName(userItem);
            }

            var oldStorageItemScriptContext = m_boStorageItemScriptContext;
            var oldScriptStopStorageItem = m_boScriptStopStorageItem;
            var oldScriptStorageItem = m_ScriptStorageItem;
            var oldScriptStorageItemName = m_sScriptStorageItemName;
            var oldScriptStorageItemMakeIndex = m_nScriptStorageItemMakeIndex;
            var oldScriptStorageItemSlot = m_nScriptStorageItemSlot;
            var cancelStorageItem = false;
            m_boStorageItemScriptContext = true;
            m_boScriptStopStorageItem = false;
            m_ScriptStorageItem = userItem;
            m_sScriptStorageItemName = itemName ?? string.Empty;
            m_nScriptStorageItemMakeIndex = userItem.MakeIndex;
            m_nScriptStorageItemSlot = itemPosition;
            try
            {
                m_nScriptStorageItemTriggerDepth++;
                for (var i = 0; i < labels.Length; i++)
                {
                    var label = labels[i];
                    if (string.IsNullOrWhiteSpace(label) || !M2Share.g_FunctionNPC.HasGotoLabel(label))
                    {
                        continue;
                    }

                    M2Share.g_FunctionNPC.GotoLable(this, label, false);
                    if (m_boScriptStopStorageItem)
                    {
                        cancelStorageItem = true;
                        break;
                    }
                }
            }
            finally
            {
                cancelStorageItem = cancelStorageItem || m_boScriptStopStorageItem;
                m_nScriptStorageItemTriggerDepth = Math.Max(0, m_nScriptStorageItemTriggerDepth - 1);
                m_boStorageItemScriptContext = oldStorageItemScriptContext;
                m_boScriptStopStorageItem = oldScriptStopStorageItem;
                m_ScriptStorageItem = oldScriptStorageItem;
                m_sScriptStorageItemName = oldScriptStorageItemName;
                m_nScriptStorageItemMakeIndex = oldScriptStorageItemMakeIndex;
                m_nScriptStorageItemSlot = oldScriptStorageItemSlot;
            }

            return cancelStorageItem;
        }

        internal bool TryCancelWeaponBrokenByFunctionNpc(TUserItem userItem, int itemPosition, string label = "@BeginWeaponBroken")
        {
            if (userItem == null
                || userItem.wIndex <= 0
                || M2Share.g_FunctionNPC == null
                || m_nScriptWeaponBrokenTriggerDepth > 0)
            {
                return false;
            }

            var triggerLabel = string.IsNullOrWhiteSpace(label) ? "@BeginWeaponBroken" : label;
            if (!M2Share.g_FunctionNPC.HasGotoLabel(triggerLabel))
            {
                return false;
            }

            var itemName = ItmUnit.GetItemName(userItem);
            if (string.IsNullOrWhiteSpace(itemName))
            {
                itemName = ResolveScriptUserItemName(userItem);
            }

            var oldWeaponBrokenScriptContext = m_boWeaponBrokenScriptContext;
            var oldScriptStopWeaponBroken = m_boScriptStopWeaponBroken;
            var oldScriptWeaponBrokenItem = m_ScriptWeaponBrokenItem;
            var oldScriptWeaponBrokenItemName = m_sScriptWeaponBrokenItemName;
            var oldScriptWeaponBrokenItemMakeIndex = m_nScriptWeaponBrokenItemMakeIndex;
            var oldScriptWeaponBrokenItemSlot = m_nScriptWeaponBrokenItemSlot;
            var cancelWeaponBroken = false;
            m_boWeaponBrokenScriptContext = true;
            m_boScriptStopWeaponBroken = false;
            m_ScriptWeaponBrokenItem = userItem;
            m_sScriptWeaponBrokenItemName = itemName ?? string.Empty;
            m_nScriptWeaponBrokenItemMakeIndex = userItem.MakeIndex;
            m_nScriptWeaponBrokenItemSlot = itemPosition;
            try
            {
                m_nScriptWeaponBrokenTriggerDepth++;
                M2Share.g_FunctionNPC.GotoLable(this, triggerLabel, false);
            }
            finally
            {
                cancelWeaponBroken = m_boScriptStopWeaponBroken;
                m_nScriptWeaponBrokenTriggerDepth = Math.Max(0, m_nScriptWeaponBrokenTriggerDepth - 1);
                m_boWeaponBrokenScriptContext = oldWeaponBrokenScriptContext;
                m_boScriptStopWeaponBroken = oldScriptStopWeaponBroken;
                m_ScriptWeaponBrokenItem = oldScriptWeaponBrokenItem;
                m_sScriptWeaponBrokenItemName = oldScriptWeaponBrokenItemName;
                m_nScriptWeaponBrokenItemMakeIndex = oldScriptWeaponBrokenItemMakeIndex;
                m_nScriptWeaponBrokenItemSlot = oldScriptWeaponBrokenItemSlot;
            }

            return cancelWeaponBroken;
        }

        internal void TriggerItemDamageByFunctionNpc(TUserItem userItem, int itemPosition)
        {
            if (userItem == null
                || userItem.wIndex <= 0
                || M2Share.g_FunctionNPC == null
                || itemPosition < 0
                || itemPosition > Grobal2.U_CHARM
                || m_nScriptItemDamageTriggerDepth > 0)
            {
                return;
            }

            var triggerLabel = "@ItemDamage" + itemPosition;
            if (!M2Share.g_FunctionNPC.HasGotoLabel(triggerLabel))
            {
                return;
            }

            var itemName = ItmUnit.GetItemName(userItem);
            if (string.IsNullOrWhiteSpace(itemName))
            {
                itemName = ResolveScriptUserItemName(userItem);
            }

            var oldItemDamageScriptContext = m_boItemDamageScriptContext;
            var oldScriptItemDamageItem = m_ScriptItemDamageItem;
            var oldScriptItemDamageItemName = m_sScriptItemDamageItemName;
            var oldScriptItemDamageItemMakeIndex = m_nScriptItemDamageItemMakeIndex;
            var oldScriptItemDamageItemSlot = m_nScriptItemDamageItemSlot;
            m_boItemDamageScriptContext = true;
            m_ScriptItemDamageItem = userItem;
            m_sScriptItemDamageItemName = itemName ?? string.Empty;
            m_nScriptItemDamageItemMakeIndex = userItem.MakeIndex;
            m_nScriptItemDamageItemSlot = itemPosition;
            try
            {
                m_nScriptItemDamageTriggerDepth++;
                M2Share.g_FunctionNPC.GotoLable(this, triggerLabel, false);
            }
            finally
            {
                m_nScriptItemDamageTriggerDepth = Math.Max(0, m_nScriptItemDamageTriggerDepth - 1);
                m_boItemDamageScriptContext = oldItemDamageScriptContext;
                m_ScriptItemDamageItem = oldScriptItemDamageItem;
                m_sScriptItemDamageItemName = oldScriptItemDamageItemName;
                m_nScriptItemDamageItemMakeIndex = oldScriptItemDamageItemMakeIndex;
                m_nScriptItemDamageItemSlot = oldScriptItemDamageItemSlot;
            }
        }

        internal void TriggerUpgradeItemFunctionNpc(TUserItem userItem, int itemPosition, bool success)
        {
            if (userItem == null
                || userItem.wIndex <= 0
                || M2Share.g_FunctionNPC == null
                || m_nScriptUpgradeItemTriggerDepth > 0)
            {
                return;
            }

            var triggerLabel = success ? "@UpgradeOKX" : "@UpgradeFailX";
            if (!M2Share.g_FunctionNPC.HasGotoLabel(triggerLabel))
            {
                return;
            }

            var itemName = ItmUnit.GetItemName(userItem);
            if (string.IsNullOrWhiteSpace(itemName))
            {
                itemName = ResolveScriptUserItemName(userItem);
            }

            var oldUpgradeItemScriptContext = m_boUpgradeItemScriptContext;
            var oldScriptUpgradeItem = m_ScriptUpgradeItem;
            var oldScriptUpgradeItemName = m_sScriptUpgradeItemName;
            var oldScriptUpgradeItemMakeIndex = m_nScriptUpgradeItemMakeIndex;
            var oldScriptUpgradeItemSlot = m_nScriptUpgradeItemSlot;
            m_boUpgradeItemScriptContext = true;
            m_ScriptUpgradeItem = userItem;
            m_sScriptUpgradeItemName = itemName ?? string.Empty;
            m_nScriptUpgradeItemMakeIndex = userItem.MakeIndex;
            m_nScriptUpgradeItemSlot = itemPosition;
            try
            {
                m_nScriptUpgradeItemTriggerDepth++;
                M2Share.g_FunctionNPC.GotoLable(this, triggerLabel, false);
            }
            finally
            {
                m_nScriptUpgradeItemTriggerDepth = Math.Max(0, m_nScriptUpgradeItemTriggerDepth - 1);
                m_boUpgradeItemScriptContext = oldUpgradeItemScriptContext;
                m_ScriptUpgradeItem = oldScriptUpgradeItem;
                m_sScriptUpgradeItemName = oldScriptUpgradeItemName;
                m_nScriptUpgradeItemMakeIndex = oldScriptUpgradeItemMakeIndex;
                m_nScriptUpgradeItemSlot = oldScriptUpgradeItemSlot;
            }
        }

        internal bool TryCancelWeaponCurseByFunctionNpc(TUserItem userItem, int itemPosition, string label = null)
        {
            if (userItem == null
                || userItem.wIndex <= 0
                || M2Share.g_FunctionNPC == null
                || m_nScriptWeaponCurseTriggerDepth > 0)
            {
                return false;
            }

            var owner = m_Master as TPlayObject;
            var isAttachedHero = owner != null
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(owner, this, out _);
            var scriptRoot = isAttachedHero ? owner : this;
            var triggerLabel = string.IsNullOrWhiteSpace(label)
                ? (isAttachedHero ? "@HeroBeginWeaponCurse" : "@BeginWeaponCurse")
                : label;
            if (!M2Share.g_FunctionNPC.HasGotoLabel(triggerLabel))
            {
                return false;
            }

            var itemName = ItmUnit.GetItemName(userItem);
            if (string.IsNullOrWhiteSpace(itemName))
            {
                itemName = ResolveScriptUserItemName(userItem);
            }

            var oldWeaponCurseScriptContext = m_boWeaponCurseScriptContext;
            var oldScriptStopWeaponCurse = m_boScriptStopWeaponCurse;
            var oldScriptWeaponCurseItem = m_ScriptWeaponCurseItem;
            var oldScriptWeaponCurseItemName = m_sScriptWeaponCurseItemName;
            var oldScriptWeaponCurseItemMakeIndex = m_nScriptWeaponCurseItemMakeIndex;
            var oldScriptWeaponCurseItemSlot = m_nScriptWeaponCurseItemSlot;
            var cancelWeaponCurse = false;
            m_boWeaponCurseScriptContext = true;
            m_boScriptStopWeaponCurse = false;
            m_ScriptWeaponCurseItem = userItem;
            m_sScriptWeaponCurseItemName = itemName ?? string.Empty;
            m_nScriptWeaponCurseItemMakeIndex = userItem.MakeIndex;
            m_nScriptWeaponCurseItemSlot = itemPosition;
            try
            {
                m_nScriptWeaponCurseTriggerDepth++;
                M2Share.g_FunctionNPC.GotoLable(scriptRoot, triggerLabel, false);
            }
            finally
            {
                cancelWeaponCurse = m_boScriptStopWeaponCurse;
                m_nScriptWeaponCurseTriggerDepth = Math.Max(0, m_nScriptWeaponCurseTriggerDepth - 1);
                m_boWeaponCurseScriptContext = oldWeaponCurseScriptContext;
                m_boScriptStopWeaponCurse = oldScriptStopWeaponCurse;
                m_ScriptWeaponCurseItem = oldScriptWeaponCurseItem;
                m_sScriptWeaponCurseItemName = oldScriptWeaponCurseItemName;
                m_nScriptWeaponCurseItemMakeIndex = oldScriptWeaponCurseItemMakeIndex;
                m_nScriptWeaponCurseItemSlot = oldScriptWeaponCurseItemSlot;
            }

            return cancelWeaponCurse;
        }
    }
}
