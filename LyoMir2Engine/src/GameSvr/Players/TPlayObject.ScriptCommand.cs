using System;
using GameSvr.Scripting;
using SystemModule;

namespace GameSvr
{
    public partial class TPlayObject
    {
        public PlayerScriptCommandState m_ScriptCommandState = new PlayerScriptCommandState();
        public ScriptCommandEnterContext m_ScriptCommandEnterContext = new ScriptCommandEnterContext();
        public bool m_boScriptCommandSelectionBlocked;

        public bool IsScriptCommandLabelEnabled(string label)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            return m_ScriptCommandState.IsEnabled(label);
        }

        public void SetScriptCommandLabelEnabled(string label, bool enabled)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.SetEnabled(label, enabled);
        }

        public bool IsOpenLastSkill()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            return m_ScriptCommandState.OpenLastSkill;
        }

        public void OpenLastSkill()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.OpenLastSkill = true;
            m_ScriptCommandState.Normalize();
        }

        public bool IsReadSkillNg()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            return m_ScriptCommandState.ReadSkillNg;
        }

        public void ReadSkillNg()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.ReadSkillNg = true;
            m_ScriptCommandState.Normalize();
        }

        public void SetScriptGodBlessVisible(bool fashion, bool visible)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            var bit = fashion ? 1 << 1 : 1;
            if (visible)
            {
                m_ScriptCommandState.GodBlessVisibleMask |= bit;
            }
            else
            {
                m_ScriptCommandState.GodBlessVisibleMask &= ~bit;
            }
        }

        public bool IsScriptGodBlessVisible(bool fashion)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            var bit = fashion ? 1 << 1 : 1;
            return (m_ScriptCommandState.GodBlessVisibleMask & bit) != 0;
        }

        public void SetScriptJewelryCasketOpen(bool fashion, bool open)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            var bit = fashion ? 1 << 1 : 1;
            if (open)
            {
                m_ScriptCommandState.JewelryCasketOpenMask |= bit;
            }
            else
            {
                m_ScriptCommandState.JewelryCasketOpenMask &= ~bit;
            }
        }

        public bool IsScriptJewelryCasketOpen(bool fashion)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            var bit = fashion ? 1 << 1 : 1;
            return (m_ScriptCommandState.JewelryCasketOpenMask & bit) != 0;
        }

        public void SetScriptGodBlessSlotOpen(bool fashion, int slot, bool open)
        {
            if (slot < 0 || slot >= PlayerScriptCommandState.GodBlessSlotCount)
            {
                return;
            }

            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            var bit = 1 << slot;
            if (fashion)
            {
                if (open)
                {
                    m_ScriptCommandState.FashionGodBlessOpenSlotMask |= bit;
                }
                else
                {
                    m_ScriptCommandState.FashionGodBlessOpenSlotMask &= ~bit;
                }
            }
            else if (open)
            {
                m_ScriptCommandState.GodBlessOpenSlotMask |= bit;
            }
            else
            {
                m_ScriptCommandState.GodBlessOpenSlotMask &= ~bit;
            }
        }

        public void SetAllScriptGodBlessSlotsOpen(bool fashion, bool open)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            var mask = open ? (1 << PlayerScriptCommandState.GodBlessSlotCount) - 1 : 0;
            if (fashion)
            {
                m_ScriptCommandState.FashionGodBlessOpenSlotMask = mask;
            }
            else
            {
                m_ScriptCommandState.GodBlessOpenSlotMask = mask;
            }
        }

        public bool IsScriptGodBlessSlotOpen(bool fashion, int slot)
        {
            if (slot < 0 || slot >= PlayerScriptCommandState.GodBlessSlotCount)
            {
                return false;
            }

            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            var mask = fashion ? m_ScriptCommandState.FashionGodBlessOpenSlotMask : m_ScriptCommandState.GodBlessOpenSlotMask;
            return (mask & (1 << slot)) != 0;
        }

        public TUserItem[] GetScriptGodBlessItems(bool fashion)
        {
            if (fashion)
            {
                m_FashionGodBlessItems = NormalizeScriptGodBlessItems(m_FashionGodBlessItems);
                return m_FashionGodBlessItems;
            }

            m_GodBlessItems = NormalizeScriptGodBlessItems(m_GodBlessItems);
            return m_GodBlessItems;
        }

        public TUserItem GetScriptGodBlessItem(bool fashion, int slot)
        {
            var items = GetScriptGodBlessItems(fashion);
            return slot < 0 || slot >= items.Length ? null : items[slot];
        }

        public void SetScriptGodBlessItem(bool fashion, int slot, TUserItem item)
        {
            if (slot < 0 || slot >= PlayerScriptCommandState.GodBlessSlotCount)
            {
                return;
            }

            var items = GetScriptGodBlessItems(fashion);
            items[slot] = item == null ? new TUserItem() : new TUserItem(item);
        }

        public void LoadScriptGodBlessItems(bool fashion, TUserItem[] items)
        {
            if (fashion)
            {
                m_FashionGodBlessItems = NormalizeScriptGodBlessItems(items);
            }
            else
            {
                m_GodBlessItems = NormalizeScriptGodBlessItems(items);
            }
        }

        public static TUserItem[] NormalizeScriptGodBlessItems(TUserItem[] items)
        {
            return NormalizeFixedScriptItems(items, PlayerScriptCommandState.GodBlessSlotCount);
        }

        public TUserItem[] GetScriptJewelryCasketItems(bool fashion)
        {
            if (fashion)
            {
                m_FashionJewelryCasketItems = NormalizeScriptJewelryCasketItems(m_FashionJewelryCasketItems);
                return m_FashionJewelryCasketItems;
            }

            m_JewelryCasketItems = NormalizeScriptJewelryCasketItems(m_JewelryCasketItems);
            return m_JewelryCasketItems;
        }

        public TUserItem GetScriptJewelryCasketItem(bool fashion, int slot)
        {
            var items = GetScriptJewelryCasketItems(fashion);
            return slot < 0 || slot >= items.Length ? null : items[slot];
        }

        public void SetScriptJewelryCasketItem(bool fashion, int slot, TUserItem item)
        {
            if (slot < 0 || slot >= TLimitedHeroData.JewelryCasketSlotCount)
            {
                return;
            }

            var items = GetScriptJewelryCasketItems(fashion);
            items[slot] = item == null ? new TUserItem() : new TUserItem(item);
        }

        public void LoadScriptJewelryCasketItems(bool fashion, TUserItem[] items)
        {
            if (fashion)
            {
                m_FashionJewelryCasketItems = NormalizeScriptJewelryCasketItems(items);
            }
            else
            {
                m_JewelryCasketItems = NormalizeScriptJewelryCasketItems(items);
            }
        }

        public static TUserItem[] NormalizeScriptJewelryCasketItems(TUserItem[] items)
        {
            return NormalizeFixedScriptItems(items, TLimitedHeroData.JewelryCasketSlotCount);
        }

        public const int ScriptExtendedEquipSlotDrum = 0;
        public const int ScriptExtendedEquipSlotHorse = 1;
        public const int ScriptExtendedEquipSlotJade = 2;
        public const int ScriptExtendedEquipSlotShield = 3;
        public const int ScriptExtendedEquipSlotFashionArmRingL = 4;
        public const int ScriptExtendedEquipSlotFashionArmRingR = 5;
        public const int ScriptExtendedEquipSlotFashionBelt = 6;
        public const int ScriptExtendedEquipSlotFashionBoots = 7;
        public const int ScriptExtendedEquipSlotFashionCharm = 8;
        public const int ScriptExtendedEquipSlotFashionDress = 9;
        public const int ScriptExtendedEquipSlotFashionHelmet = 10;
        public const int ScriptExtendedEquipSlotFashionNecklace = 11;
        public const int ScriptExtendedEquipSlotFashionRightHand = 12;
        public const int ScriptExtendedEquipSlotFashionRingL = 13;
        public const int ScriptExtendedEquipSlotFashionRingR = 14;
        public const int ScriptExtendedEquipSlotFashionWeapon = 15;

        public TUserItem[] GetScriptExtendedEquipItems()
        {
            m_ExtendedEquipItems = NormalizeScriptExtendedEquipItems(m_ExtendedEquipItems);
            return m_ExtendedEquipItems;
        }

        public TUserItem GetScriptExtendedEquipItem(int slot)
        {
            var items = GetScriptExtendedEquipItems();
            return slot < 0 || slot >= items.Length ? null : items[slot];
        }

        public void SetScriptExtendedEquipItem(int slot, TUserItem item)
        {
            if (slot < 0 || slot >= TLimitedHeroData.ExtendedEquipSlotCount)
            {
                return;
            }

            var items = GetScriptExtendedEquipItems();
            items[slot] = item == null ? new TUserItem() : new TUserItem(item);
        }

        public void LoadScriptExtendedEquipItems(TUserItem[] items)
        {
            m_ExtendedEquipItems = NormalizeScriptExtendedEquipItems(items);
        }

        public static TUserItem[] NormalizeScriptExtendedEquipItems(TUserItem[] items)
        {
            return NormalizeFixedScriptItems(items, TLimitedHeroData.ExtendedEquipSlotCount);
        }

        public void SetScriptEscortState(string name, string mapName, int x, int y)
        {
            ScriptEscortRuntimeService.SetCurrentEscort(this, name, mapName, x, y);
        }

        public void MoveScriptEscortState(string mapName, int x, int y)
        {
            ScriptEscortRuntimeService.MoveCurrentEscort(this, mapName, x, y);
        }

        public void ClearScriptEscortState()
        {
            ScriptEscortRuntimeService.ClearCurrentEscort(this);
        }

        public bool TryGetScriptEscortState(out ScriptEscortRuntimeState state)
        {
            return ScriptEscortRuntimeService.TryGetCurrentEscort(this, out state);
        }

        private static TUserItem[] NormalizeFixedScriptItems(TUserItem[] items, int slotCount)
        {
            var result = new TUserItem[slotCount];
            for (var i = 0; i < result.Length; i++)
            {
                result[i] = i < (items?.Length ?? 0)
                    ? new TUserItem(items[i])
                    : new TUserItem();
            }

            return result;
        }

        public int GetKickOfflineCount()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            return m_ScriptCommandState.KickOfflineCount;
        }

        public void RecordKickOffline()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            if (m_boKickFlag || m_boEmergencyClose || m_boSoftClose)
            {
                return;
            }

            if (m_ScriptCommandState.KickOfflineCount < int.MaxValue)
            {
                m_ScriptCommandState.KickOfflineCount++;
            }
        }

        public int GetScriptNationId()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            m_nScriptNationId = m_ScriptCommandState.NationId;
            return m_ScriptCommandState.NationId;
        }

        public void SetScriptNationId(int nationId)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.NationId = Math.Clamp(nationId, 0, Scripting.NationRuntimeService.MaxNationId);
            m_ScriptCommandState.Normalize();
            m_nScriptNationId = m_ScriptCommandState.NationId;
        }

        public void SyncScriptNationIdFromState()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            m_nScriptNationId = m_ScriptCommandState.NationId;
        }

        public void SetScriptForcedAttackMode(int mode, int durationSeconds, string mapName)
        {
            var wasApplied = m_boScriptForcedAttackModeActive && m_boScriptForcedAttackModeApplied;
            var restoreMode = wasApplied
                ? m_btScriptForcedAttackModeRestore
                : m_btAttatckMode;

            m_boScriptForcedAttackModeActive = true;
            m_boScriptForcedAttackModeApplied = false;
            m_btScriptForcedAttackMode = (byte)Math.Clamp(mode, M2Share.HAM_ALL, M2Share.HAM_PKATTACK);
            m_btScriptForcedAttackModeRestore = restoreMode;
            m_dwScriptForcedAttackModeExpireTick = GetScriptForcedAttackModeExpireTick(durationSeconds);
            m_sScriptForcedAttackModeMapName = string.IsNullOrWhiteSpace(mapName) ? "*" : mapName.Trim();

            if (IsScriptForcedAttackModeMapMatched())
            {
                m_boScriptForcedAttackModeApplied = true;
                ApplyScriptForcedAttackMode(m_btScriptForcedAttackMode);
            }
            else if (wasApplied)
            {
                ApplyScriptForcedAttackMode(restoreMode);
            }
        }

        public void RefreshScriptForcedAttackMode()
        {
            if (!m_boScriptForcedAttackModeActive)
            {
                return;
            }

            if (m_dwScriptForcedAttackModeExpireTick > 0
                && HUtil32.GetTickCount() > m_dwScriptForcedAttackModeExpireTick)
            {
                ClearScriptForcedAttackMode(true);
                return;
            }

            if (IsScriptForcedAttackModeMapMatched())
            {
                if (!m_boScriptForcedAttackModeApplied)
                {
                    m_btScriptForcedAttackModeRestore = m_btAttatckMode;
                    m_boScriptForcedAttackModeApplied = true;
                }

                ApplyScriptForcedAttackMode(m_btScriptForcedAttackMode);
                return;
            }

            if (m_boScriptForcedAttackModeApplied)
            {
                ApplyScriptForcedAttackMode(m_btScriptForcedAttackModeRestore);
                m_boScriptForcedAttackModeApplied = false;
            }
        }

        public bool CanChangeAttackModeByCommand()
        {
            RefreshScriptForcedAttackMode();
            return !m_boScriptNoSwitchAttackMode
                && (!m_boScriptForcedAttackModeActive || !m_boScriptForcedAttackModeApplied);
        }

        public void SetScriptNoSwitchAttackMode(bool enabled)
        {
            m_boScriptNoSwitchAttackMode = enabled;
        }

        public void TriggerAttackModeChangeFunctionNpc()
        {
            if (M2Share.g_FunctionNPC == null || m_nScriptAttackModeChangeTriggerDepth > 0)
            {
                return;
            }

            try
            {
                m_nScriptAttackModeChangeTriggerDepth++;
                M2Share.g_FunctionNPC.GotoLable(this, "@AttatckModeChange", false);
            }
            finally
            {
                m_nScriptAttackModeChangeTriggerDepth = Math.Max(0, m_nScriptAttackModeChangeTriggerDepth - 1);
            }
        }

        public void TriggerMoveFunctionNpc(string label)
        {
            if (string.IsNullOrWhiteSpace(label)
                || M2Share.g_FunctionNPC == null
                || m_nScriptMoveTriggerDepth > 0)
            {
                return;
            }

            try
            {
                m_nScriptMoveTriggerDepth++;
                M2Share.g_FunctionNPC.GotoLable(this, label, false);
            }
            finally
            {
                m_nScriptMoveTriggerDepth = Math.Max(0, m_nScriptMoveTriggerDepth - 1);
            }
        }

        public bool TriggerUsePluginFunctionNpc()
        {
            if (M2Share.g_FunctionNPC == null || m_nScriptUsePluginTriggerDepth > 0)
            {
                return false;
            }

            var label = M2Share.g_FunctionNPC.HasGotoLabel("@UsePlugin")
                ? "@UsePlugin"
                : M2Share.g_FunctionNPC.HasGotoLabel("@加速处理")
                    ? "@加速处理"
                    : string.Empty;
            if (string.IsNullOrEmpty(label))
            {
                return false;
            }

            try
            {
                m_nScriptUsePluginTriggerDepth++;
                M2Share.g_FunctionNPC.GotoLable(this, label, false);
                return true;
            }
            finally
            {
                m_nScriptUsePluginTriggerDepth = Math.Max(0, m_nScriptUsePluginTriggerDepth - 1);
            }
        }

        public bool TriggerHelpFunctionNpc()
        {
            if (M2Share.g_FunctionNPC == null
                || m_nScriptHelpTriggerDepth > 0
                || !M2Share.g_FunctionNPC.HasGotoLabel("@Help"))
            {
                return false;
            }

            try
            {
                m_nScriptHelpTriggerDepth++;
                M2Share.g_FunctionNPC.GotoLable(this, "@Help", false);
                return true;
            }
            finally
            {
                m_nScriptHelpTriggerDepth = Math.Max(0, m_nScriptHelpTriggerDepth - 1);
            }
        }

        public bool TriggerContinueMagicFinishedFunctionNpc()
        {
            const string label = "@ContinueMagicFinished";
            if (M2Share.g_FunctionNPC == null
                || m_nScriptContinueMagicFinishedTriggerDepth > 0
                || !M2Share.g_FunctionNPC.HasGotoLabel(label))
            {
                return false;
            }

            try
            {
                m_nScriptContinueMagicFinishedTriggerDepth++;
                M2Share.g_FunctionNPC.GotoLable(this, label, false);
                return true;
            }
            finally
            {
                m_nScriptContinueMagicFinishedTriggerDepth = Math.Max(0, m_nScriptContinueMagicFinishedTriggerDepth - 1);
            }
        }

        public void TriggerMapEnterFunctionNpc()
        {
            if (M2Share.g_FunctionNPC == null || m_nScriptMapEnterTriggerDepth > 0)
            {
                return;
            }

            var scriptRoot = this;
            var label = "@EnterMap";
            if (TryResolveAttachedHeroScriptRoot(out var owner))
            {
                scriptRoot = owner;
                label = "@HeroEnterMap";
            }

            try
            {
                m_nScriptMapEnterTriggerDepth++;
                M2Share.g_FunctionNPC.GotoLable(scriptRoot, label, false);
            }
            finally
            {
                m_nScriptMapEnterTriggerDepth = Math.Max(0, m_nScriptMapEnterTriggerDepth - 1);
            }
        }

        internal bool TryCancelTeleportByFunctionNpc(GameSvr.Scripting.PlayerMapTeleportRequest request)
        {
            if (request == null
                || M2Share.g_FunctionNPC == null
                || m_nScriptTeleportTriggerDepth > 0
                || !M2Share.g_FunctionNPC.HasGotoLabel("@BeginTeleport"))
            {
                return false;
            }

            var oldTeleportScriptContext = m_boTeleportScriptContext;
            var oldScriptStopTeleport = m_boScriptStopTeleport;
            var cancelTeleport = false;
            m_boTeleportScriptContext = true;
            m_boScriptStopTeleport = false;
            try
            {
                m_nScriptTeleportTriggerDepth++;
                M2Share.g_FunctionNPC.GotoLable(this, "@BeginTeleport", false);
            }
            finally
            {
                cancelTeleport = m_boScriptStopTeleport;
                m_nScriptTeleportTriggerDepth = Math.Max(0, m_nScriptTeleportTriggerDepth - 1);
                m_boTeleportScriptContext = oldTeleportScriptContext;
                m_boScriptStopTeleport = oldScriptStopTeleport;
            }

            if (cancelTeleport)
            {
                request.Decision = GameSvr.Scripting.ScriptHookResult.Cancel;
            }

            return cancelTeleport;
        }

        public void TriggerAddBagFunctionNpc(TUserItem userItem, int bagSlot)
        {
            if (userItem == null
                || M2Share.g_FunctionNPC == null
                || m_nScriptAddBagItemTriggerDepth > 0)
            {
                return;
            }

            var oldAddBagItemScriptContext = m_boAddBagItemScriptContext;
            var oldScriptAddBagItemName = m_sScriptAddBagItemName;
            var oldScriptAddBagItemMakeIndex = m_nScriptAddBagItemMakeIndex;
            var oldScriptAddBagItemSlot = m_nScriptAddBagItemSlot;

            m_boAddBagItemScriptContext = true;
            m_sScriptAddBagItemName = ResolveScriptUserItemName(userItem);
            m_nScriptAddBagItemMakeIndex = userItem.MakeIndex;
            m_nScriptAddBagItemSlot = bagSlot;
            try
            {
                m_nScriptAddBagItemTriggerDepth++;
                M2Share.g_FunctionNPC.GotoLable(this, "@AddBag", false);
            }
            finally
            {
                m_nScriptAddBagItemTriggerDepth = Math.Max(0, m_nScriptAddBagItemTriggerDepth - 1);
                m_boAddBagItemScriptContext = oldAddBagItemScriptContext;
                m_sScriptAddBagItemName = oldScriptAddBagItemName;
                m_nScriptAddBagItemMakeIndex = oldScriptAddBagItemMakeIndex;
                m_nScriptAddBagItemSlot = oldScriptAddBagItemSlot;
            }
        }

        public void SyncScriptGoldChangeSnapshot()
        {
            GoldChangeScriptService.SyncSnapshot(this);
        }

        public bool IsScriptBattleStatusActive()
        {
            var now = HUtil32.GetTickCount();
            return IsScriptBattleStatusTargetActive(now)
                || IsScriptBattleStatusLastHiterActive(now);
        }

        public void RefreshScriptCombatModeFunctionNpc()
        {
            var active = IsScriptBattleStatusActive();
            if (active == m_boScriptCombatModeActive)
            {
                return;
            }

            m_boScriptCombatModeActive = active;
            TriggerCombatModeFunctionNpc(active ? "@StartCombatMode" : "@EndCombatMode");
        }

        private bool IsScriptBattleStatusTargetActive(int now)
        {
            var target = m_TargetCret;
            if (target == null || target.m_boDeath || target.m_boGhost)
            {
                return false;
            }

            if (m_PEnvir != null && target.m_PEnvir != null && !ReferenceEquals(target.m_PEnvir, m_PEnvir))
            {
                return false;
            }

            return now - m_dwTargetFocusTick <= 30000
                && Math.Abs(target.m_nCurrX - m_nCurrX) <= 15
                && Math.Abs(target.m_nCurrY - m_nCurrY) <= 15;
        }

        private bool IsScriptBattleStatusLastHiterActive(int now)
        {
            var lastHiter = m_LastHiter;
            return lastHiter != null
                && !lastHiter.m_boDeath
                && !lastHiter.m_boGhost
                && now - m_LastHiterTick <= 30000;
        }

        private void TriggerCombatModeFunctionNpc(string label)
        {
            if (M2Share.g_FunctionNPC == null || m_nScriptCombatModeTriggerDepth > 0)
            {
                return;
            }

            try
            {
                m_nScriptCombatModeTriggerDepth++;
                M2Share.g_FunctionNPC.GotoLable(this, label, false);
            }
            finally
            {
                m_nScriptCombatModeTriggerDepth = Math.Max(0, m_nScriptCombatModeTriggerDepth - 1);
            }
        }

        private static string ResolveScriptUserItemName(TUserItem userItem)
        {
            if (userItem == null || userItem.wIndex <= 0 || M2Share.UserEngine == null)
            {
                return string.Empty;
            }

            var name = M2Share.UserEngine.GetStdItemName(userItem.wIndex);
            return name ?? string.Empty;
        }

        public void ClearScriptForcedAttackMode(bool restoreMode)
        {
            if (restoreMode && m_boScriptForcedAttackModeApplied)
            {
                ApplyScriptForcedAttackMode(m_btScriptForcedAttackModeRestore);
            }

            m_boScriptForcedAttackModeActive = false;
            m_boScriptForcedAttackModeApplied = false;
            m_btScriptForcedAttackMode = 0;
            m_btScriptForcedAttackModeRestore = 0;
            m_dwScriptForcedAttackModeExpireTick = 0;
            m_sScriptForcedAttackModeMapName = string.Empty;
        }

        private static int GetScriptForcedAttackModeExpireTick(int durationSeconds)
        {
            if (durationSeconds <= 0)
            {
                return 0;
            }

            var durationMilliseconds = durationSeconds > int.MaxValue / 1000 ? int.MaxValue : durationSeconds * 1000;
            return HUtil32.GetTickCount() + durationMilliseconds;
        }

        private bool IsScriptForcedAttackModeMapMatched()
        {
            var mapName = m_sScriptForcedAttackModeMapName;
            if (string.IsNullOrWhiteSpace(mapName) || mapName == "*")
            {
                return true;
            }

            return string.Equals(m_sMapName, mapName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(m_sMapFileName, mapName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(m_PEnvir?.sMapName, mapName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(m_PEnvir?.m_sMapFileName, mapName, StringComparison.OrdinalIgnoreCase);
        }

        public void SetScriptSpaceMotaebo(int durationSeconds)
        {
            if (durationSeconds < 0)
            {
                ClearScriptSpaceMotaebo();
                return;
            }

            m_boScriptSpaceMotaebo = true;
            m_dwScriptSpaceMotaeboExpireTick = GetScriptSpaceMotaeboExpireTick(durationSeconds);
        }

        public bool IsScriptSpaceMotaeboActive()
        {
            if (!m_boScriptSpaceMotaebo)
            {
                return false;
            }

            if (m_dwScriptSpaceMotaeboExpireTick > 0
                && unchecked(HUtil32.GetTickCount() - m_dwScriptSpaceMotaeboExpireTick) >= 0)
            {
                ClearScriptSpaceMotaebo();
                return false;
            }

            return true;
        }

        public void ClearScriptSpaceMotaebo()
        {
            m_boScriptSpaceMotaebo = false;
            m_dwScriptSpaceMotaeboExpireTick = 0;
        }

        public void SetScriptThroughHum(int mode, int durationSeconds)
        {
            m_boScriptThroughHum = true;
            m_nScriptThroughHumMode = Math.Clamp(mode, 0, 2);
            m_dwScriptThroughHumExpireTick = GetScriptThroughHumExpireTick(durationSeconds);
            SendServerConfig();
        }

        public void ClearScriptThroughHum()
        {
            var hadState = m_boScriptThroughHum
                || m_nScriptThroughHumMode != -1
                || m_dwScriptThroughHumExpireTick != 0;

            m_boScriptThroughHum = false;
            m_nScriptThroughHumMode = -1;
            m_dwScriptThroughHumExpireTick = 0;

            if (hadState)
            {
                SendServerConfig();
            }
        }

        public void RefreshScriptThroughHum()
        {
            if (!m_boScriptThroughHum)
            {
                return;
            }

            if (m_dwScriptThroughHumExpireTick != 0
                && unchecked(HUtil32.GetTickCount() - m_dwScriptThroughHumExpireTick) >= 0)
            {
                ClearScriptThroughHum();
            }
        }

        protected override void GetScriptMoveIgnore(out bool ignoreHuman, out bool ignoreMonster)
        {
            RefreshScriptThroughHum();
            ignoreHuman = m_boScriptThroughHum && (m_nScriptThroughHumMode == 0 || m_nScriptThroughHumMode == 2);
            ignoreMonster = m_boScriptThroughHum && (m_nScriptThroughHumMode == 0 || m_nScriptThroughHumMode == 1);
        }

        private static int GetScriptSpaceMotaeboExpireTick(int durationSeconds)
        {
            if (durationSeconds <= 0)
            {
                return 0;
            }

            var durationMilliseconds = durationSeconds > int.MaxValue / 1000 ? int.MaxValue : durationSeconds * 1000;
            return unchecked(HUtil32.GetTickCount() + durationMilliseconds);
        }

        private static int GetScriptThroughHumExpireTick(int durationSeconds)
        {
            var durationMilliseconds = durationSeconds > int.MaxValue / 1000 ? int.MaxValue : durationSeconds * 1000;
            var expireTick = unchecked(HUtil32.GetTickCount() + durationMilliseconds);
            return expireTick == 0 ? 1 : expireTick;
        }

        private void ApplyScriptForcedAttackMode(byte mode)
        {
            if (m_btAttatckMode == mode)
            {
                return;
            }

            m_btAttatckMode = mode;
            SendDefMessage(Grobal2.SM_ATTACKMODE, m_btAttatckMode, 0, 0, 0, string.Empty);
        }

        public void SetScriptReborn(int count, int durationSeconds)
        {
            if (count <= 0)
            {
                ClearScriptReborn(true);
                return;
            }

            m_nScriptRebornCount = count;
            m_nScriptRebornTriggerCount = 0;
            m_dwScriptRebornExpireTick = GetScriptRebornExpireTick(durationSeconds);
        }

        public int GetScriptRebornRemainingCount()
        {
            RefreshScriptReborn();
            return Math.Max(m_nScriptRebornCount, 0);
        }

        public int GetScriptRebornTriggerCount()
        {
            RefreshScriptReborn();
            return Math.Max(m_nScriptRebornTriggerCount, 0);
        }

        protected override bool HasActiveScriptReborn()
        {
            RefreshScriptReborn();
            return m_nScriptRebornCount > 0;
        }

        protected override bool TryUseScriptReborn()
        {
            RefreshScriptReborn();
            if (m_nScriptRebornCount <= 0)
            {
                return false;
            }

            m_nScriptRebornCount--;
            m_nScriptRebornTriggerCount++;
            if (m_nScriptRebornCount <= 0)
            {
                m_nScriptRebornCount = 0;
                m_dwScriptRebornExpireTick = 0;
            }

            return true;
        }

        private void RefreshScriptReborn()
        {
            if (m_nScriptRebornCount <= 0)
            {
                m_nScriptRebornCount = 0;
                return;
            }

            if (m_dwScriptRebornExpireTick != 0
                && unchecked(HUtil32.GetTickCount() - m_dwScriptRebornExpireTick) >= 0)
            {
                m_nScriptRebornCount = 0;
                m_dwScriptRebornExpireTick = 0;
            }
        }

        private void ClearScriptReborn(bool resetTriggerCount)
        {
            m_nScriptRebornCount = 0;
            m_dwScriptRebornExpireTick = 0;
            if (resetTriggerCount)
            {
                m_nScriptRebornTriggerCount = 0;
            }
        }

        private static int GetScriptRebornExpireTick(int durationSeconds)
        {
            if (durationSeconds <= 0)
            {
                return 0;
            }

            var durationMilliseconds = durationSeconds > int.MaxValue / 1000 ? int.MaxValue : durationSeconds * 1000;
            var expireTick = unchecked(HUtil32.GetTickCount() + durationMilliseconds);
            return expireTick == 0 ? 1 : expireTick;
        }

        public void SaveKillMonExpRateState(int rate, int remainingSeconds)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.KillMonExpRateSaveRemainingTime = true;
            m_ScriptCommandState.SavedKillMonExpRate = rate < 0 ? 0 : rate;
            m_ScriptCommandState.SavedKillMonExpRateTime = remainingSeconds < 0 ? 0 : remainingSeconds;
            m_ScriptCommandState.Normalize();
        }

        public void ClearSavedKillMonExpRateState()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.KillMonExpRateSaveRemainingTime = false;
            m_ScriptCommandState.SavedKillMonExpRate = 0;
            m_ScriptCommandState.SavedKillMonExpRateTime = 0;
        }

        public bool RestoreSavedKillMonExpRateState()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            if (!m_ScriptCommandState.KillMonExpRateSaveRemainingTime)
            {
                return false;
            }

            m_nKillMonExpRate = m_ScriptCommandState.SavedKillMonExpRate;
            m_dwKillMonExpRateTime = m_ScriptCommandState.SavedKillMonExpRateTime;
            return true;
        }

        public void SyncSavedKillMonExpRateState()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            if (!m_ScriptCommandState.KillMonExpRateSaveRemainingTime)
            {
                return;
            }

            m_ScriptCommandState.SavedKillMonExpRate = m_nKillMonExpRate < 0 ? 0 : m_nKillMonExpRate;
            m_ScriptCommandState.SavedKillMonExpRateTime = m_dwKillMonExpRateTime < 0 ? 0 : m_dwKillMonExpRateTime;
            m_ScriptCommandState.Normalize();
        }

        public void SetScriptHighLevelKillMonFixExp(int remainingSeconds, bool saveRemainingTime)
        {
            m_boScriptHighLevelKillMonFixExp = true;
            m_dwScriptHighLevelKillMonFixExpTime = Math.Max(0, remainingSeconds);
            if (saveRemainingTime)
            {
                SaveHighLevelKillMonFixExpState(m_dwScriptHighLevelKillMonFixExpTime);
            }
            else
            {
                ClearSavedHighLevelKillMonFixExpState();
            }
        }

        public bool IsScriptHighLevelKillMonFixExpActive()
        {
            return m_boScriptHighLevelKillMonFixExp;
        }

        public void ClearScriptHighLevelKillMonFixExp()
        {
            m_boScriptHighLevelKillMonFixExp = false;
            m_dwScriptHighLevelKillMonFixExpTime = 0;
            ClearSavedHighLevelKillMonFixExpState();
        }

        public void SaveHighLevelKillMonFixExpState(int remainingSeconds)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.HighLevelKillMonFixExpSaveRemainingTime = true;
            m_ScriptCommandState.SavedHighLevelKillMonFixExpTime = Math.Max(0, remainingSeconds);
            m_ScriptCommandState.Normalize();
        }

        public void ClearSavedHighLevelKillMonFixExpState()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.HighLevelKillMonFixExpSaveRemainingTime = false;
            m_ScriptCommandState.SavedHighLevelKillMonFixExpTime = 0;
        }

        public bool RestoreSavedHighLevelKillMonFixExpState()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            if (!m_ScriptCommandState.HighLevelKillMonFixExpSaveRemainingTime)
            {
                return false;
            }

            m_boScriptHighLevelKillMonFixExp = true;
            m_dwScriptHighLevelKillMonFixExpTime = m_ScriptCommandState.SavedHighLevelKillMonFixExpTime;
            return true;
        }

        public void SyncSavedHighLevelKillMonFixExpState()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            if (!m_ScriptCommandState.HighLevelKillMonFixExpSaveRemainingTime)
            {
                return;
            }

            if (!m_boScriptHighLevelKillMonFixExp)
            {
                ClearSavedHighLevelKillMonFixExpState();
                return;
            }

            m_ScriptCommandState.SavedHighLevelKillMonFixExpTime = m_dwScriptHighLevelKillMonFixExpTime < 0 ? 0 : m_dwScriptHighLevelKillMonFixExpTime;
            m_ScriptCommandState.Normalize();
        }

        public void SavePowerRateState(int rate, int remainingSeconds, int rateType)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            if (rateType == 0 || rateType == 1)
            {
                m_ScriptCommandState.PowerRateSaveRemainingTime = true;
                m_ScriptCommandState.SavedPowerRate = rate < 0 ? 0 : rate;
                m_ScriptCommandState.SavedPowerRateTime = remainingSeconds < 0 ? 0 : remainingSeconds;
            }

            if (rateType == 0 || rateType == 2)
            {
                m_ScriptCommandState.AttackMonPowerRateSaveRemainingTime = true;
                m_ScriptCommandState.SavedAttackMonPowerRate = rate < 0 ? 0 : rate;
                m_ScriptCommandState.SavedAttackMonPowerRateTime = remainingSeconds < 0 ? 0 : remainingSeconds;
            }

            m_ScriptCommandState.Normalize();
        }

        public void ClearSavedPowerRateState(int rateType)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            if (rateType == 0 || rateType == 1)
            {
                m_ScriptCommandState.PowerRateSaveRemainingTime = false;
                m_ScriptCommandState.SavedPowerRate = 0;
                m_ScriptCommandState.SavedPowerRateTime = 0;
            }

            if (rateType == 0 || rateType == 2)
            {
                m_ScriptCommandState.AttackMonPowerRateSaveRemainingTime = false;
                m_ScriptCommandState.SavedAttackMonPowerRate = 0;
                m_ScriptCommandState.SavedAttackMonPowerRateTime = 0;
            }
        }

        public bool RestoreSavedPowerRateState()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            var restored = false;
            if (m_ScriptCommandState.PowerRateSaveRemainingTime)
            {
                m_nPowerRate = m_ScriptCommandState.SavedPowerRate;
                m_dwPowerRateTime = m_ScriptCommandState.SavedPowerRateTime;
                restored = true;
            }

            if (m_ScriptCommandState.AttackMonPowerRateSaveRemainingTime)
            {
                m_nAttackMonPowerRate = m_ScriptCommandState.SavedAttackMonPowerRate;
                m_dwAttackMonPowerRateTime = m_ScriptCommandState.SavedAttackMonPowerRateTime;
                restored = true;
            }

            return restored;
        }

        public void SyncSavedPowerRateState()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            if (m_ScriptCommandState.PowerRateSaveRemainingTime)
            {
                m_ScriptCommandState.SavedPowerRate = m_nPowerRate < 0 ? 0 : m_nPowerRate;
                m_ScriptCommandState.SavedPowerRateTime = m_dwPowerRateTime < 0 ? 0 : m_dwPowerRateTime;
            }

            if (m_ScriptCommandState.AttackMonPowerRateSaveRemainingTime)
            {
                m_ScriptCommandState.SavedAttackMonPowerRate = m_nAttackMonPowerRate < 0 ? 0 : m_nAttackMonPowerRate;
                m_ScriptCommandState.SavedAttackMonPowerRateTime = m_dwAttackMonPowerRateTime < 0 ? 0 : m_dwAttackMonPowerRateTime;
            }

            m_ScriptCommandState.Normalize();
        }

        public int GetNoDropUseItemCount()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            return m_ScriptCommandState.NoDropUseItemCount;
        }

        public bool IsNoDropUseItemCountSavedOnLogout()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            return m_ScriptCommandState.NoDropUseItemSaveOnLogout;
        }

        public void SetNoDropUseItemCountState(int count, bool saveOnLogout)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.NoDropUseItemCount = System.Math.Max(0, count);
            m_ScriptCommandState.NoDropUseItemSaveOnLogout = saveOnLogout;
            m_ScriptCommandState.Normalize();
        }

        public bool TryConsumeNoDropUseItemCount()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            if (m_ScriptCommandState.NoDropUseItemCount <= 0)
            {
                return false;
            }

            m_ScriptCommandState.NoDropUseItemCount--;
            m_ScriptCommandState.Normalize();
            return true;
        }

        public int GetScriptSkillCooldownReductionSeconds(int magicId)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            return magicId > 0
                && m_ScriptCommandState.SkillCooldownReductions.TryGetValue(magicId, out var seconds)
                    ? seconds
                    : 0;
        }

        public void SetScriptSkillCooldownReductionSeconds(int magicId, int seconds)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            if (magicId <= 0)
            {
                return;
            }

            if (seconds <= 0)
            {
                m_ScriptCommandState.SkillCooldownReductions.Remove(magicId);
                return;
            }

            m_ScriptCommandState.SkillCooldownReductions[magicId] = seconds;
        }

        public PlayerScriptSkillPowerState GetScriptSkillPowerState(int magicId)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            return magicId > 0
                && m_ScriptCommandState.SkillPowerStates.TryGetValue(magicId, out var state)
                    ? state.Clone()
                    : new PlayerScriptSkillPowerState();
        }

        public void SetScriptSkillPowerState(int magicId, PlayerScriptSkillPowerState state)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            if (magicId <= 0)
            {
                return;
            }

            if (state == null)
            {
                m_ScriptCommandState.SkillPowerStates.Remove(magicId);
                return;
            }

            state = state.Clone();
            state.Normalize();
            if (!state.HasEffect)
            {
                m_ScriptCommandState.SkillPowerStates.Remove(magicId);
                return;
            }

            m_ScriptCommandState.SkillPowerStates[magicId] = state;
        }

        public void RefreshScriptSkillPowerStates()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            if (m_ScriptCommandState.SkillPowerStates.Count == 0)
            {
                return;
            }

            var expired = new List<int>();
            foreach (var item in m_ScriptCommandState.SkillPowerStates)
            {
                var state = item.Value;
                if (state == null || state.RemainingSeconds <= 0)
                {
                    continue;
                }

                state.RemainingSeconds--;
                if (state.RemainingSeconds <= 0)
                {
                    expired.Add(item.Key);
                }
            }

            for (var i = 0; i < expired.Count; i++)
            {
                m_ScriptCommandState.SkillPowerStates.Remove(expired[i]);
            }
        }

        public void SyncSavedSkillPowerStates()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            if (m_ScriptCommandState.SkillPowerStates.Count == 0)
            {
                return;
            }

            var removeKeys = new List<int>();
            foreach (var item in m_ScriptCommandState.SkillPowerStates)
            {
                var state = item.Value;
                if (state == null || !state.HasEffect)
                {
                    removeKeys.Add(item.Key);
                    continue;
                }

                state.Normalize();
            }

            for (var i = 0; i < removeKeys.Count; i++)
            {
                m_ScriptCommandState.SkillPowerStates.Remove(removeKeys[i]);
            }
        }

        internal int GetCurrentScriptSkillPowerMagicId()
        {
            return m_nScriptCurrentSkillPowerMagicId > 0
                ? m_nScriptCurrentSkillPowerMagicId
                : 0;
        }

        internal int ApplyScriptSkillPowerDamage(int magicId, TBaseObject target, int damage)
        {
            if (magicId <= 0 || damage <= 0)
            {
                return damage;
            }

            var state = GetScriptSkillPowerState(magicId);
            if (!state.HasEffect)
            {
                return damage;
            }

            var rate = IsScriptSkillPowerHumanTarget(target)
                ? state.HumanDamageRate
                : state.MonsterDamageRate;
            var value = IsScriptSkillPowerHumanTarget(target)
                ? state.HumanDamageValue
                : state.MonsterDamageValue;
            return ApplyScriptSkillPowerAdjustment(damage, rate, value);
        }

        internal int ApplyScriptSkillPowerDefense(int magicId, int defense)
        {
            if (magicId <= 0)
            {
                return defense;
            }

            var state = GetScriptSkillPowerState(magicId);
            if (!state.HasEffect)
            {
                return defense;
            }

            return ApplyScriptSkillPowerAdjustment(defense, state.DefenceRate, state.DefenceValue);
        }

        private static bool IsScriptSkillPowerHumanTarget(TBaseObject target)
        {
            return target != null
                && (target.m_btRaceServer == Grobal2.RC_PLAYOBJECT
                    || target.m_btRaceServer == Grobal2.RC_PLAYCLONE
                    || target.m_Master is TPlayObject);
        }

        private static int ApplyScriptSkillPowerAdjustment(int baseValue, int rate, int fixedValue)
        {
            var adjusted = (long)Math.Max(0, baseValue)
                + HUtil32.Round(baseValue * (rate / 100.0))
                + fixedValue;
            if (adjusted <= 0)
            {
                return 0;
            }

            return adjusted > int.MaxValue ? int.MaxValue : (int)adjusted;
        }

        public int GetScriptSkill58AttackCount()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            return m_ScriptCommandState.Skill58AttackCount <= 0 ? 1 : m_ScriptCommandState.Skill58AttackCount;
        }

        public void SetScriptSkill58AttackCount(int count)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Skill58AttackCount = Math.Clamp(count, 1, 5);
            m_ScriptCommandState.Normalize();
        }

        public int GetScriptSkillEffectOverride(int magicId)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            return magicId > 0
                && m_ScriptCommandState.SkillEffectOverrides.TryGetValue(magicId, out var effectMagicId)
                    ? effectMagicId
                    : 0;
        }

        public void SetScriptSkillEffectOverride(int magicId, int effectMagicId)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            if (magicId <= 0)
            {
                return;
            }

            if (effectMagicId <= 0)
            {
                m_ScriptCommandState.SkillEffectOverrides.Remove(magicId);
                return;
            }

            m_ScriptCommandState.SkillEffectOverrides[magicId] = Math.Min(effectMagicId, ushort.MaxValue);
        }

        internal TMagic GetScriptDisplayMagic(TUserMagic userMagic)
        {
            var baseMagic = userMagic?.MagicInfo;
            if (baseMagic == null)
            {
                return null;
            }

            var effectMagicId = GetScriptSkillEffectOverride(baseMagic.wMagicID);
            if (effectMagicId <= 0 || M2Share.UserEngine == null)
            {
                return baseMagic;
            }

            return M2Share.UserEngine.FindMagic(effectMagicId) ?? baseMagic;
        }

        internal TMagic BuildScriptClientMagicDefinition(TUserMagic userMagic)
        {
            var baseMagic = userMagic?.MagicInfo;
            if (baseMagic == null)
            {
                return null;
            }

            var displayMagic = GetScriptDisplayMagic(userMagic);
            if (displayMagic == null || ReferenceEquals(displayMagic, baseMagic))
            {
                return baseMagic;
            }

            return new TMagic
            {
                wMagicID = baseMagic.wMagicID,
                sMagicName = baseMagic.sMagicName,
                btEffectType = displayMagic.btEffectType,
                btEffect = displayMagic.btEffect,
                wSpell = baseMagic.wSpell,
                wPower = baseMagic.wPower,
                TrainLevel = CloneMagicTrainLevels(baseMagic.TrainLevel),
                MaxTrain = CloneMagicMaxTrain(baseMagic.MaxTrain),
                btTrainLv = baseMagic.btTrainLv,
                btJob = baseMagic.btJob,
                dwDelayTime = baseMagic.dwDelayTime,
                btDefSpell = baseMagic.btDefSpell,
                btDefPower = baseMagic.btDefPower,
                wMaxPower = baseMagic.wMaxPower,
                btDefMaxPower = baseMagic.btDefMaxPower,
                sDescr = baseMagic.sDescr
            };
        }

        private static byte[] CloneMagicTrainLevels(byte[] source)
        {
            var result = new byte[4];
            if (source != null)
            {
                Array.Copy(source, result, Math.Min(source.Length, result.Length));
            }

            return result;
        }

        private static int[] CloneMagicMaxTrain(int[] source)
        {
            var result = new int[4];
            if (source != null)
            {
                Array.Copy(source, result, Math.Min(source.Length, result.Length));
            }

            return result;
        }

        public int GetScriptAdjustedMagicDelayMilliseconds(TUserMagic userMagic)
        {
            var baseDelay = System.Math.Max(0, userMagic?.MagicInfo?.dwDelayTime ?? 0);
            var reductionSeconds = GetScriptSkillCooldownReductionSeconds(userMagic?.MagicInfo?.wMagicID ?? userMagic?.wMagIdx ?? 0);
            var reductionMilliseconds = System.Math.Min(baseDelay, (long)reductionSeconds * 1000L);
            return (int)System.Math.Max(0, baseDelay - reductionMilliseconds);
        }

        public int GetScriptAdjustedMagicAttackInterval(TUserMagic userMagic, int hitInterval = -1)
        {
            var effectiveHitInterval = hitInterval >= 0 ? hitInterval : m_dwMagicHitIntervalTime;
            if (effectiveHitInterval <= 0)
            {
                effectiveHitInterval = M2Share.g_Config?.dwMagicHitIntervalTime ?? 0;
            }

            return GetScriptAdjustedMagicDelayMilliseconds(userMagic) + System.Math.Max(0, effectiveHitInterval);
        }

        public int[] EnsurePermanentHumAbilityValues()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            if (m_ScriptCommandState.PermanentHumAbilityValues.Length >= PlayerScriptCommandState.PermanentHumAbilityCount)
            {
                return m_ScriptCommandState.PermanentHumAbilityValues;
            }

            m_ScriptCommandState.PermanentHumAbilityValues = new int[PlayerScriptCommandState.PermanentHumAbilityCount];
            return m_ScriptCommandState.PermanentHumAbilityValues;
        }

        public int GetPermanentHumAbilityValue(int abilityPosition)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            return abilityPosition >= 1
                && abilityPosition <= PlayerScriptCommandState.PermanentHumAbilityCount
                && m_ScriptCommandState.PermanentHumAbilityValues.Length >= abilityPosition
                    ? m_ScriptCommandState.PermanentHumAbilityValues[abilityPosition - 1]
                    : 0;
        }

        public void NormalizePermanentHumAbilityState()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
        }

        public string GetScriptPersistentStringVariable(int index)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            if ((uint)index >= PlayerScriptCommandState.PersistentStringVariableCount)
            {
                return string.Empty;
            }

            var values = m_ScriptCommandState.PersistentStringVariables;
            return values.Length > index ? values[index] ?? string.Empty : string.Empty;
        }

        public int GetScriptPersistentIntegerVariable(int index)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            if ((uint)index >= PlayerScriptCommandState.PersistentIntegerVariableCount)
            {
                return 0;
            }

            var values = m_ScriptCommandState.PersistentIntegerVariables;
            return values.Length > index ? values[index] : 0;
        }

        public bool SetScriptPersistentIntegerVariable(int index, int value)
        {
            if ((uint)index >= PlayerScriptCommandState.PersistentIntegerVariableCount)
            {
                return false;
            }

            var values = EnsureScriptPersistentIntegerVariables();
            values[index] = value;
            return true;
        }

        public bool ClearScriptPersistentIntegerVariables(int startIndex, int count)
        {
            if ((uint)startIndex >= PlayerScriptCommandState.PersistentIntegerVariableCount || count < 1)
            {
                return false;
            }

            var clearCount = System.Math.Min(count, PlayerScriptCommandState.PersistentIntegerVariableCount - startIndex);
            if (m_ScriptCommandState?.PersistentIntegerVariables == null || m_ScriptCommandState.PersistentIntegerVariables.Length <= startIndex)
            {
                return true;
            }

            var values = EnsureScriptPersistentIntegerVariables();
            System.Array.Clear(values, startIndex, clearCount);
            return true;
        }

        public bool SetScriptPersistentStringVariable(int index, string value)
        {
            if ((uint)index >= PlayerScriptCommandState.PersistentStringVariableCount)
            {
                return false;
            }

            var values = EnsureScriptPersistentStringVariables();
            values[index] = value ?? string.Empty;
            return true;
        }

        public bool ClearScriptPersistentStringVariables(int startIndex, int count)
        {
            if ((uint)startIndex >= PlayerScriptCommandState.PersistentStringVariableCount || count < 1)
            {
                return false;
            }

            var clearCount = System.Math.Min(count, PlayerScriptCommandState.PersistentStringVariableCount - startIndex);
            if (m_ScriptCommandState?.PersistentStringVariables == null || m_ScriptCommandState.PersistentStringVariables.Length <= startIndex)
            {
                return true;
            }

            var values = EnsureScriptPersistentStringVariables();
            for (var i = 0; i < clearCount; i++)
            {
                values[startIndex + i] = string.Empty;
            }

            return true;
        }

        public int GetScriptDailyPersistentIntegerVariable(int index)
        {
            EnsureScriptDailyPersistentVariablesForToday();
            if ((uint)index >= PlayerScriptCommandState.DailyPersistentIntegerVariableCount)
            {
                return 0;
            }

            var values = m_ScriptCommandState.DailyPersistentIntegerVariables;
            return values.Length > index ? values[index] : 0;
        }

        public bool SetScriptDailyPersistentIntegerVariable(int index, int value)
        {
            if ((uint)index >= PlayerScriptCommandState.DailyPersistentIntegerVariableCount)
            {
                return false;
            }

            var values = EnsureScriptDailyPersistentIntegerVariables();
            values[index] = value;
            return true;
        }

        public bool ClearScriptDailyPersistentIntegerVariables(int startIndex, int count)
        {
            if ((uint)startIndex >= PlayerScriptCommandState.DailyPersistentIntegerVariableCount || count < 1)
            {
                return false;
            }

            EnsureScriptDailyPersistentVariablesForToday();
            var clearCount = System.Math.Min(count, PlayerScriptCommandState.DailyPersistentIntegerVariableCount - startIndex);
            if (m_ScriptCommandState?.DailyPersistentIntegerVariables == null || m_ScriptCommandState.DailyPersistentIntegerVariables.Length <= startIndex)
            {
                return true;
            }

            var values = EnsureScriptDailyPersistentIntegerVariables();
            System.Array.Clear(values, startIndex, clearCount);
            return true;
        }

        public string GetScriptDailyPersistentStringVariable(int index)
        {
            EnsureScriptDailyPersistentVariablesForToday();
            if ((uint)index >= PlayerScriptCommandState.DailyPersistentStringVariableCount)
            {
                return string.Empty;
            }

            var values = m_ScriptCommandState.DailyPersistentStringVariables;
            return values.Length > index ? values[index] ?? string.Empty : string.Empty;
        }

        public bool SetScriptDailyPersistentStringVariable(int index, string value)
        {
            if ((uint)index >= PlayerScriptCommandState.DailyPersistentStringVariableCount)
            {
                return false;
            }

            var values = EnsureScriptDailyPersistentStringVariables();
            values[index] = value ?? string.Empty;
            return true;
        }

        public bool ClearScriptDailyPersistentStringVariables(int startIndex, int count)
        {
            if ((uint)startIndex >= PlayerScriptCommandState.DailyPersistentStringVariableCount || count < 1)
            {
                return false;
            }

            EnsureScriptDailyPersistentVariablesForToday();
            var clearCount = System.Math.Min(count, PlayerScriptCommandState.DailyPersistentStringVariableCount - startIndex);
            if (m_ScriptCommandState?.DailyPersistentStringVariables == null || m_ScriptCommandState.DailyPersistentStringVariables.Length <= startIndex)
            {
                return true;
            }

            var values = EnsureScriptDailyPersistentStringVariables();
            for (var i = 0; i < clearCount; i++)
            {
                values[startIndex + i] = string.Empty;
            }

            return true;
        }

        public void ResetScriptDailyPersistentVariables(DateTime now)
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.ResetDailyPersistentVariables(now);
        }

        private void EnsureScriptDailyPersistentVariablesForToday()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.ResetDailyPersistentVariables(DateTime.Today);
        }

        private int[] EnsureScriptPersistentIntegerVariables()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            if (m_ScriptCommandState.PersistentIntegerVariables.Length >= PlayerScriptCommandState.PersistentIntegerVariableCount)
            {
                return m_ScriptCommandState.PersistentIntegerVariables;
            }

            var values = new int[PlayerScriptCommandState.PersistentIntegerVariableCount];
            for (var i = 0; i < m_ScriptCommandState.PersistentIntegerVariables.Length; i++)
            {
                values[i] = m_ScriptCommandState.PersistentIntegerVariables[i];
            }

            m_ScriptCommandState.PersistentIntegerVariables = values;
            return values;
        }

        private string[] EnsureScriptPersistentStringVariables()
        {
            m_ScriptCommandState ??= new PlayerScriptCommandState();
            m_ScriptCommandState.Normalize();
            if (m_ScriptCommandState.PersistentStringVariables.Length >= PlayerScriptCommandState.PersistentStringVariableCount)
            {
                return m_ScriptCommandState.PersistentStringVariables;
            }

            var values = new string[PlayerScriptCommandState.PersistentStringVariableCount];
            for (var i = 0; i < m_ScriptCommandState.PersistentStringVariables.Length; i++)
            {
                values[i] = m_ScriptCommandState.PersistentStringVariables[i] ?? string.Empty;
            }

            m_ScriptCommandState.PersistentStringVariables = values;
            return values;
        }

        private int[] EnsureScriptDailyPersistentIntegerVariables()
        {
            EnsureScriptDailyPersistentVariablesForToday();
            if (m_ScriptCommandState.DailyPersistentIntegerVariables.Length >= PlayerScriptCommandState.DailyPersistentIntegerVariableCount)
            {
                return m_ScriptCommandState.DailyPersistentIntegerVariables;
            }

            var values = new int[PlayerScriptCommandState.DailyPersistentIntegerVariableCount];
            for (var i = 0; i < m_ScriptCommandState.DailyPersistentIntegerVariables.Length; i++)
            {
                values[i] = m_ScriptCommandState.DailyPersistentIntegerVariables[i];
            }

            m_ScriptCommandState.DailyPersistentIntegerVariables = values;
            return values;
        }

        private string[] EnsureScriptDailyPersistentStringVariables()
        {
            EnsureScriptDailyPersistentVariablesForToday();
            if (m_ScriptCommandState.DailyPersistentStringVariables.Length >= PlayerScriptCommandState.DailyPersistentStringVariableCount)
            {
                return m_ScriptCommandState.DailyPersistentStringVariables;
            }

            var values = new string[PlayerScriptCommandState.DailyPersistentStringVariableCount];
            for (var i = 0; i < m_ScriptCommandState.DailyPersistentStringVariables.Length; i++)
            {
                values[i] = m_ScriptCommandState.DailyPersistentStringVariables[i] ?? string.Empty;
            }

            m_ScriptCommandState.DailyPersistentStringVariables = values;
            return values;
        }

        public bool BeginScriptCommandSelection(NormNpc npc, string label, string message)
        {
            m_boScriptCommandSelectionBlocked = false;
            var enabled = IsScriptCommandLabelEnabled(label);
            m_ScriptCommandEnterContext ??= new ScriptCommandEnterContext();
            m_ScriptCommandEnterContext.Set(npc, label, message, enabled);
            if (!enabled)
            {
                m_boScriptCommandSelectionBlocked = true;
            }

            return enabled;
        }

        public bool ScriptCommandSelectionWasBlocked()
        {
            return m_boScriptCommandSelectionBlocked;
        }
    }
}
