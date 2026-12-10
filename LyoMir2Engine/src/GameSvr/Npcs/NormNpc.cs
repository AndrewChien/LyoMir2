using SystemModule;

using GameSvr.Scripting;
using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace GameSvr
{
    /// <summary>
    /// 管理类NPC
    /// 如 月老
    /// </summary>
    public partial class NormNpc : AnimalObject
    {
        /// <summary>
        /// 用于标识此NPC是否有效，用于重新加载NPC列表(-1 为无效)
        /// </summary>
        public short m_nFlag = 0;
        public int[] FGotoLable;
        public IList<TScript> m_ScriptList = null;
        public string m_sFilePath = string.Empty;
        /// <summary>
        /// 此NPC是否是隐藏的，不显示在地图中
        /// </summary>
        public bool m_boIsHide = false;
        /// <summary>
        /// NPC类型为地图任务型的，加载脚本时的脚本文件名为 角色名-地图号.txt
        /// </summary>
        public bool m_boIsQuest = false;
        public bool m_boMapQuestRuntime = false;
        public int m_dwNpcImageExpireTick = 0;
        public bool m_boNpcImageExpireActive = false;
        protected string m_sPath = string.Empty;
        private IList<TScriptParams> BatchParamsList;
        private static readonly object ScriptCompatibilityLogLock = new();
        private static readonly HashSet<string> ScriptCompatibilityLogKeys = new(StringComparer.OrdinalIgnoreCase);
        private const int ScriptErrorContextTimeout = 60 * 1000;
        private readonly object ScriptErrorContextLock = new();
        private readonly Dictionary<string, ScriptErrorContext> ScriptErrorContexts = new(StringComparer.OrdinalIgnoreCase);
        private static readonly FieldInfo StartupScriptLabelListField =
            typeof(TPlayObject).GetField("m_CanJmpScriptLableList", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("TPlayObject script label list field was not found.");

        public virtual void ClearScript()
        {
            m_ScriptList?.Clear();
            ResetLegacyScriptLookup();
        }

        public virtual void Click(TPlayObject PlayObject)
        {
            ClearScriptErrorContext(PlayObject);
            PlayObject.m_nScriptGotoCount = 0;
            PlayObject.m_sScriptGoBackLable = "";
            PlayObject.m_sScriptCurrLable = "";
            GotoLable(PlayObject, "@main", false);
        }

        protected virtual string GetCSharpNpcFileName()
        {
            if (m_boIsQuest)
            {
                return M2Share.sNpc_def + "/" + m_sCharName + "-" + m_sMapName;
            }

            var basePath = string.IsNullOrWhiteSpace(m_sPath) ? m_sFilePath : m_sPath;
            if (string.IsNullOrWhiteSpace(basePath))
            {
                basePath = M2Share.sNpc_def;
            }

            return basePath.Trim('\\', '/') + "/" + m_sCharName;
        }

        protected bool TryGotoCSharpNpcPage(TPlayObject PlayObject, string sLabel, string sMsg)
        {
            if (!ScriptModePolicy.ShouldRunCSharp()
                || M2Share.CSharpScriptManager == null
                || !M2Share.CSharpScriptManager.Enabled)
            {
                return false;
            }

            var npcFileName = GetCSharpNpcFileName();
            if (!M2Share.CSharpScriptManager.TryHandleNpcPage(
                PlayObject,
                npcFileName,
                ObjectId,
                sLabel,
                sMsg,
                out _,
                out var dialog))
            {
                if (GameSvr.Scripting.ScriptModePolicy.ShouldRunCSharp())
                {
                    M2Share.MainOutMessage("[Scripts] 当前模式为仅 C#，NPC页面未命中 NPC:" + m_sCharName + " label:" + sLabel + " key:" + GameSvr.Scripting.ScriptHookKeys.OnNpcPage(npcFileName, sLabel));
                }
                return false;
            }

            PlayObject.m_NPC = this;
            PlayObject.m_Script = null;

            if (dialog == null)
            {
                return true;
            }

            dialog.ImportAllowedKeysFromLines();
            ApplyCSharpNpcAllowedLabels(PlayObject, dialog);

            if (!string.IsNullOrWhiteSpace(dialog.RedirectToPageKey))
            {
                PlayObject.m_nScriptGotoCount++;
                if (PlayObject.m_nScriptGotoCount > M2Share.g_Config.nScriptGotoCountLimit)
                {
                    M2Share.MainOutMessage("[CSharpScripts] NPC页面跳转超过限制 NPC:" + m_sCharName + " label:" + dialog.RedirectToPageKey);
                    return true;
                }

                GotoLable(PlayObject, dialog.RedirectToPageKey, false);
                return true;
            }

            if (dialog.Lines.Count > 0)
            {
                SendCSharpNpcDialog(PlayObject, dialog);
            }

            return true;
        }

        internal bool RunStartupScriptPage()
        {
            const string startupLabel = "@Startup";
            if (!HasLegacyScriptLabel(startupLabel) && !HasCSharpNpcPage(startupLabel))
            {
                return false;
            }

            var startupContext = CreateStartupScriptContext();
            try
            {
                GotoLable(startupContext, startupLabel, false);
                return true;
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[Scripts] QFunction @Startup 执行失败: " + ex.Message);
                return false;
            }
        }

        internal bool GotoLableIfExists(TPlayObject PlayObject, string label, bool boExtJmp)
        {
            if (PlayObject == null || string.IsNullOrWhiteSpace(label))
            {
                return false;
            }

            if (!HasGotoLabel(label))
            {
                return false;
            }

            GotoLable(PlayObject, label, boExtJmp);
            return true;
        }

        internal bool HasGotoLabel(string label)
        {
            return HasLegacyScriptLabel(label) || HasCSharpNpcPage(label);
        }

        private bool HasLegacyScriptLabel(string label)
        {
            if (string.IsNullOrWhiteSpace(label) || m_ScriptList == null)
            {
                return false;
            }

            var lookup = GetLegacyScriptLookup();
            if (lookup != null)
            {
                var found = lookup.Labels.Contains(label);
                if (found)
                {
                    ScriptCacheMetrics.RecordHit(ScriptCacheArea.Label);
                }
                else
                {
                    ScriptCacheMetrics.RecordMiss(ScriptCacheArea.Label);
                }

                return found;
            }

            for (var i = 0; i < m_ScriptList.Count; i++)
            {
                if (m_ScriptList[i]?.RecordList?.ContainsKey(label) == true)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasCSharpNpcPage(string label)
        {
            if (!ScriptModePolicy.ShouldRunCSharp()
                || M2Share.CSharpScriptManager == null
                || !M2Share.CSharpScriptManager.Enabled
                || string.IsNullOrWhiteSpace(label))
            {
                return false;
            }

            var pageKey = NpcPageKeys.NormalizePageKey(label);
            foreach (var alias in NpcFileNameAliases.Enumerate(GetCSharpNpcFileName()))
            {
                if (M2Share.CSharpScriptManager.HasRegisteredKey(ScriptHookKeys.OnNpcPage(alias, pageKey)))
                {
                    return true;
                }
            }

            return false;
        }

        private static TPlayObject CreateStartupScriptContext()
        {
            var playObject = (TPlayObject)RuntimeHelpers.GetUninitializedObject(typeof(TPlayObject));
            playObject.m_sUserID = "SYSTEM";
            playObject.m_sCharName = "SYSTEM";
            playObject.m_sMapName = "0";
            playObject.m_sHomeMap = "0";
            playObject.m_btRaceServer = Grobal2.RC_NPC;
            playObject.m_boAI = true;
            playObject.m_boOffLineFlag = true;
            playObject.m_boGhost = true;
            playObject.m_Abil = new TAbility();
            playObject.m_WAbil = new TAbility();
            playObject.m_BonusAbil = new TNakedAbility();
            playObject.m_AddAbil = new TAddAbility();
            playObject.m_wStatusTimeArr = new ushort[12];
            playObject.m_wStatusArrValue = new ushort[6];
            playObject.m_dwStatusArrTimeOutTick = new int[6];
            playObject.ResetBuffSchedulerTracking();
            playObject.m_MagicArr = new TUserMagic[100];
            playObject.m_nVal = new int[1000];
            playObject.m_nMval = new int[1000];
            playObject.m_DyVal = new int[1000];
            playObject.m_nSval = new string[100];
            playObject.m_nInteger = new int[1000];
            playObject.m_sString = new string[1000];
            playObject.m_ServerStrVal = new string[100];
            playObject.m_ServerIntVal = new int[100];
            Array.Fill(playObject.m_nSval, string.Empty);
            Array.Fill(playObject.m_sString, string.Empty);
            Array.Fill(playObject.m_ServerStrVal, string.Empty);
            playObject.m_ItemList = new List<TUserItem>();
            playObject.m_UseItems = new TUserItem[13];
            playObject.m_MsgList = new List<SendMessage>();
            playObject.m_GroupMembers = new List<TPlayObject>();
            playObject.m_SlaveList = new List<TBaseObject>();
            playObject.m_DynamicVarList = new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);
            playObject.m_ScriptListVars = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            playObject.m_ScriptDictVars = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            playObject.m_ScriptFengHaoRemainingMinutes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            playObject.m_LimitedHeroSnapshots = new List<TLimitedHeroData>();
            StartupScriptLabelListField.SetValue(playObject, new Hashtable(StringComparer.OrdinalIgnoreCase));
            playObject.m_sRandomNo = string.Empty;
            playObject.m_sScriptCurrLable = string.Empty;
            playObject.m_sScriptGoBackLable = string.Empty;
            return playObject;
        }

        protected internal void ApplyCSharpNpcAllowedLabels(TPlayObject PlayObject, GameSvr.Scripting.NpcDialog dialog)
        {
            if (PlayObject == null || dialog == null)
            {
                return;
            }

            PlayObject.GetScriptLabel(BuildCSharpNpcDialogText(dialog));
        }

        protected bool TrySkipLegacyScriptLoad(string scriptPath, string scriptName, string source)
        {
            if (string.IsNullOrWhiteSpace(scriptPath))
            {
                scriptPath = M2Share.sNpc_def;
            }

            var legacyLogicKey = LegacyScriptKey.Build(scriptPath, scriptName);
            if (ScriptModePolicy.CanRunTxtScript(legacyLogicKey))
            {
                return false;
            }

            if (CSharpTextFileSource.CanLoad(legacyLogicKey))
            {
                return false;
            }

            var scriptFilePath = LegacyScriptKey.BuildFilePath(scriptPath, scriptName);
            TxtUsageTracker.RecordBlockedRead(scriptFilePath, source);
            M2Share.MainOutMessage("[Scripts] 当前模式为仅 C#，跳过 NPC txt 脚本加载: " + legacyLogicKey + " source=" + source);
            return true;
        }

        protected bool TrySkipCoveredLegacyScriptLoad(string scriptPath, string scriptName, string source)
        {
            if (string.IsNullOrWhiteSpace(scriptPath))
            {
                scriptPath = M2Share.sNpc_def;
            }

            var legacyLogicKey = LegacyScriptKey.Build(scriptPath, scriptName);
            if (ScriptModePolicy.CanRunTxtScript(legacyLogicKey))
            {
                return false;
            }

            if (CSharpTextFileSource.CanLoad(legacyLogicKey))
            {
                return false;
            }

            if (HasAnyCSharpNpcPage(legacyLogicKey))
            {
                M2Share.MainOutMessage("[Scripts] 当前模式为仅 C#，NPC脚本已有 C# 页面，跳过旧 txt 初始化: "
                    + legacyLogicKey
                    + " source="
                    + source);
                return true;
            }

            return TrySkipLegacyScriptLoad(scriptPath, scriptName, source);
        }

        protected static bool HasAnyCSharpNpcPage(string npcFileName)
        {
            if (!ScriptModePolicy.ShouldRunCSharp())
            {
                return false;
            }

            var registry = M2Share.CSharpScriptManager?.CurrentRegistry;
            if (registry == null || registry.Handlers.Count == 0 || string.IsNullOrWhiteSpace(npcFileName))
            {
                return false;
            }

            foreach (var candidate in NpcFileNameAliases.Enumerate(npcFileName))
            {
                if (!LogicKey.TryNormalize("NPCs/" + candidate, out var normalizedPrefix))
                {
                    continue;
                }

                normalizedPrefix += "/";
                foreach (var key in registry.Handlers.Keys)
                {
                    if (key.StartsWith(normalizedPrefix, StringComparison.Ordinal)
                        && ScriptDispatchPolicy.ShouldTryCSharp(key))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        protected internal void SendCSharpNpcDialog(TPlayObject PlayObject, GameSvr.Scripting.NpcDialog dialog)
        {
            var sMsg = BuildCSharpNpcDialogText(dialog);
            ReplaceScriptVariables(PlayObject, ref sMsg);

            PlayObject.GetScriptLabel(sMsg);
            PlayObject.SendMsg(this, Grobal2.RM_MERCHANTSAY, 0, 0, 0, 0, m_sCharName + '/' + sMsg);
        }

        private static string BuildCSharpNpcDialogText(GameSvr.Scripting.NpcDialog dialog)
        {
            return string.Join("\\", dialog.Lines);
        }

        public NormNpc() : base()
        {
            this.m_boSuperMan = true;
            this.m_btRaceServer = Grobal2.RC_NPC;
            this.m_nLight = 2;
            this.m_btAntiPoison = 99;
            this.m_ScriptList = new List<TScript>();
            this.m_boStickMode = true;
            this.m_sFilePath = "";
            this.m_boIsHide = false;
            this.m_boIsQuest = true;
            this.FGotoLable = new int[100];
        }

        ~NormNpc()
        {
            ClearScript();
        }

        private void ExeAction(TPlayObject PlayObject, string sParam1, string sParam2, string sParam3, int nParam1, int nParam2, int nParam3)
        {
            int nInt1;
            int dwInt;
            // ================================================
            // 更改人物当前经验值
            // EXEACTION CHANGEEXP 0 经验数  设置为指定经验值
            // EXEACTION CHANGEEXP 1 经验数  增加指定经验
            // EXEACTION CHANGEEXP 2 经验数  减少指定经验
            // ================================================
            if (string.Compare(sParam1, "CHANGEEXP", StringComparison.OrdinalIgnoreCase) == 0)
            {
                nInt1 = HUtil32.Str_ToInt(sParam2, -1);
                switch (nInt1)
                {
                    case 0:
                        if (nParam3 >= 0)
                        {
                            PlayObject.m_Abil.Exp = nParam3;
                            PlayObject.HasLevelUp(PlayObject.m_Abil.Level - 1);
                        }
                        break;
                    case 1:
                        if (PlayObject.m_Abil.Exp >= nParam3)
                        {
                            if ((PlayObject.m_Abil.Exp - nParam3) > (int.MaxValue - PlayObject.m_Abil.Exp))
                            {
                                dwInt = int.MaxValue - PlayObject.m_Abil.Exp;
                            }
                            else
                            {
                                dwInt = nParam3;
                            }
                        }
                        else
                        {
                            if ((nParam3 - PlayObject.m_Abil.Exp) > (int.MaxValue - nParam3))
                            {
                                dwInt = int.MaxValue - nParam3;
                            }
                            else
                            {
                                dwInt = nParam3;
                            }
                        }
                        PlayObject.m_Abil.Exp += dwInt;
                        PlayObject.m_nLastGetExp = Math.Max(0, dwInt);
                        PlayObject.HasLevelUp(PlayObject.m_Abil.Level - 1);
                        PlayObject.TriggerGetExpFunctionNpc();
                        break;
                    case 2:
                        if (PlayObject.m_Abil.Exp > nParam3)
                        {
                            PlayObject.m_Abil.Exp -= nParam3;
                        }
                        else
                        {
                            PlayObject.m_Abil.Exp = 0;
                        }
                        PlayObject.HasLevelUp(PlayObject.m_Abil.Level - 1);
                        break;
                }
                PlayObject.SysMsg("您当前经验点数为: " + PlayObject.m_Abil.Exp + '/' + PlayObject.m_Abil.MaxExp, MsgColor.Green, MsgType.Hint);
                return;
            }
            // ================================================
            // 更改人物当前等级
            // EXEACTION CHANGELEVEL 0 等级数  设置为指定等级
            // EXEACTION CHANGELEVEL 1 等级数  增加指定等级
            // EXEACTION CHANGELEVEL 2 等级数  减少指定等级
            // ================================================
            if (string.Compare(sParam1, "CHANGELEVEL", StringComparison.OrdinalIgnoreCase) == 0)
            {
                nInt1 = HUtil32.Str_ToInt(sParam2, -1);
                switch (nInt1)
                {
                    case 0:
                        if (nParam3 >= 0)
                        {
                            PlayObject.m_Abil.Level = (ushort)nParam3;
                            PlayObject.HasLevelUp(PlayObject.m_Abil.Level - 1);
                        }
                        break;
                    case 1:
                        if (PlayObject.m_Abil.Level >= nParam3)
                        {
                            if ((PlayObject.m_Abil.Level - nParam3) > (short.MaxValue - PlayObject.m_Abil.Level))
                            {
                                dwInt = short.MaxValue - PlayObject.m_Abil.Level;
                            }
                            else
                            {
                                dwInt = nParam3;
                            }
                        }
                        else
                        {
                            if ((nParam3 - PlayObject.m_Abil.Level) > (int.MaxValue - nParam3))
                            {
                                dwInt = int.MaxValue - nParam3;
                            }
                            else
                            {
                                dwInt = nParam3;
                            }
                        }
                        PlayObject.m_Abil.Level += (ushort)dwInt;
                        PlayObject.HasLevelUp(PlayObject.m_Abil.Level - 1);
                        break;
                    case 2:
                        if (PlayObject.m_Abil.Level > nParam3)
                        {
                            PlayObject.m_Abil.Level -= (ushort)nParam3;
                        }
                        else
                        {
                            PlayObject.m_Abil.Level = 0;
                        }
                        PlayObject.HasLevelUp(PlayObject.m_Abil.Level - 1);
                        break;
                }
                PlayObject.SysMsg("您当前等级为: " + PlayObject.m_Abil.Level, MsgColor.Green, MsgType.Hint);
                return;
            }
            // ================================================
            // 杀死人物
            // EXEACTION KILL 0 人物死亡,不显示凶手信息
            // EXEACTION KILL 1 人物死亡不掉物品,不显示凶手信息
            // EXEACTION KILL 2 人物死亡,显示凶手信息为NPC
            // EXEACTION KILL 3 人物死亡不掉物品,显示凶手信息为NPC
            // ================================================
            if (string.Compare(sParam1, "KILL", StringComparison.OrdinalIgnoreCase) == 0)
            {
                nInt1 = HUtil32.Str_ToInt(sParam2, -1);
                switch (nInt1)
                {
                    case 1:
                        PlayObject.m_boNoItem = true;
                        PlayObject.Die();
                        break;
                    case 2:
                        PlayObject.SetLastHiter(this);
                        PlayObject.Die();
                        break;
                    case 3:
                        PlayObject.m_boNoItem = true;
                        PlayObject.SetLastHiter(this);
                        PlayObject.Die();
                        break;
                    default:
                        PlayObject.Die();
                        break;
                }
                return;
            }
            // ================================================
            // 踢人物下线
            // EXEACTION KICK
            // ================================================
            if (string.Compare(sParam1, "KICK", StringComparison.OrdinalIgnoreCase) == 0)
            {
                PlayObject.RecordKickOffline();
                PlayObject.m_boKickFlag = true;
                return;
            }
        }

        public string GetLineVariableText(TPlayObject PlayObject, string sMsg)
        {
            sMsg = ReplaceQuestFlagVariableText(PlayObject, sMsg);

            ReplaceScriptVariables(PlayObject, ref sMsg);
            sMsg = ReplaceCustomCommandParameterPlaceholders(PlayObject, sMsg);
            return sMsg;
        }

        private void ReplaceScriptVariables(TPlayObject PlayObject, ref string sMsg)
        {
            if (string.IsNullOrEmpty(sMsg))
            {
                return;
            }

            var searchIndex = 0;
            var nC = 0;
            while (nC < 101 && TryExtractNextScriptVariable(sMsg, searchIndex, out var variable, out _, out var tokenEndIndex))
            {
                var before = sMsg;
                GetVariableText(PlayObject, ref sMsg, variable);
                searchIndex = string.Equals(before, sMsg, StringComparison.Ordinal)
                    ? Math.Min(tokenEndIndex + 1, sMsg.Length)
                    : 0;
                nC++;
            }
        }

        private static bool TryExtractNextScriptVariable(string text, int searchIndex, out string variable, out int tokenStartIndex, out int tokenEndIndex)
        {
            variable = string.Empty;
            tokenStartIndex = -1;
            tokenEndIndex = -1;

            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            searchIndex = Math.Clamp(searchIndex, 0, text.Length);
            var endIndex = text.IndexOf('>', searchIndex);
            while (endIndex >= 0)
            {
                var startIndex = text.LastIndexOf('<', endIndex);
                if (startIndex >= 0 && startIndex < endIndex)
                {
                    variable = text.Substring(startIndex + 1, endIndex - startIndex - 1);
                    tokenStartIndex = startIndex;
                    tokenEndIndex = endIndex;
                    return true;
                }

                endIndex = text.IndexOf('>', endIndex + 1);
            }

            return false;
        }


        private static bool TryGetScriptUiVariableValue(TPlayObject PlayObject, string sVariable, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;
            if (!string.Equals(sVariable, "$CUSTOMBUTTONID", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            nValue = PlayObject?.m_ScriptUiRuntime?.CustomButtonId ?? 0;
            sValue = nValue.ToString();
            nDataType = 1;
            return true;
        }

        /// <summary>
        /// 获取全局变量信息
        /// </summary>
        /// <param name="PlayObject"></param>
        /// <param name="sMsg"></param>
        /// <param name="sVariable"></param>
        protected virtual void GetVariableText(TPlayObject PlayObject, ref string sMsg, string sVariable)
        {
            string sText = string.Empty;
            string s14 = string.Empty;
            TDynamicVar DynamicVar;
            bool boFoundVar;
            if (TryGetConstScriptVariableValue(sVariable, out var constValue, out _, out _))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", constValue);
                return;
            }
            if (TryGetReferenceVariableValue(PlayObject, sVariable, out var referenceValue, out _, out _))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", referenceValue);
                return;
            }
            if (TryGetCurrentItemScriptVariableValue(PlayObject, sVariable, out var currentItemPositionValue, out _, out _))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", currentItemPositionValue);
                return;
            }
            if (TryGetRegMonScriptVariableValue(PlayObject, sVariable, out var regMonValue, out _, out _))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", regMonValue);
                return;
            }
            if (TryGetExpiredItemNameVariableValue(PlayObject, sVariable, out var expiredItemNameValue, out _, out _))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", expiredItemNameValue);
                return;
            }
            if (TryGetSlaveDamageVariableValue(PlayObject, sVariable, out var slaveDamageValue, out _, out _))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", slaveDamageValue);
                return;
            }
            if (TryGetDialogItemScriptVariableValue(PlayObject, sVariable, out var boxItemNameValue, out _, out _))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", boxItemNameValue);
                return;
            }
            if (TryGetHumNewValueScriptVariableValue(PlayObject, sVariable, out var humNewValue, out _, out _))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", humNewValue);
                return;
            }
            if (TryGetUpgradeCountScriptVariableValue(PlayObject, sVariable, out var upgradeCountValue, out _, out _))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", upgradeCountValue);
                return;
            }
            if (TryGetHumanCloneCountVariableValue(PlayObject, sVariable, out var humanCloneCountValue, out _, out _))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", humanCloneCountValue);
                return;
            }
            if (string.Equals(sVariable, "$HEROAUTOTIME", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", new ScriptApi().GetHeroAutoPracticeSeconds(PlayObject).ToString());
                return;
            }
            if (TryGetHeroScriptVariableValue(PlayObject, sVariable, out var heroValue, out _, out _))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", heroValue);
                return;
            }
            if (TryGetScriptNumberUnitVariableValue(PlayObject, sVariable, out var numberUnitValue))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", numberUnitValue);
                return;
            }
            if (TryGetScriptUiVariableValue(PlayObject, sVariable, out var scriptUiValue, out _, out _))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", scriptUiValue);
                return;
            }
            if (string.Equals(sVariable, "$ITEM", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", GetFoundryItemName(PlayObject));
                return;
            }
            if (string.Equals(sVariable, "$FOUNDRYITEM", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", GetFoundryItemName(PlayObject));
                return;
            }
            if (string.Equals(sVariable, "$ARCHERFEE", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", M2Share.g_Config.nHireArcherPrice.ToString());
                return;
            }
            if (string.Equals(sVariable, "$BUILDGUILDFEE", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", M2Share.g_Config.nBuildGuildPrice.ToString());
                return;
            }
            if (string.Equals(sVariable, "$GUILDWARFEE", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", M2Share.g_Config.nGuildWarPrice.ToString());
                return;
            }
            if (string.Equals(sVariable, "$REPAIRDOORGOLD", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", M2Share.g_Config.nRepairDoorPrice.ToString());
                return;
            }
            if (string.Equals(sVariable, "$REPAIRWALLGOLD", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", M2Share.g_Config.nRepairWallPrice.ToString());
                return;
            }
            if (string.Equals(sVariable, "$REQUESTBUILDGUILDITEM", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", M2Share.g_Config.sWomaHorn);
                return;
            }
            if (string.Equals(sVariable, "$REQUESTCASTLEWARDAY", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", M2Share.g_Config.nStartCastleWarDays.ToString());
                return;
            }
            if (string.Equals(sVariable, "$PHONE", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", M2Share.g_Config.sPhone);
                return;
            }
            if (string.Equals(sVariable, "$QUERYYBDEALLOG", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", PlayObject.SelectSellDate());
                return;
            }
            if (string.Equals(sVariable, "$CASTLEDOORSTATE", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", GetCastleDoorStateText(m_Castle));
                return;
            }
            if (string.Equals(sVariable, "$CASTLEGETDAYS", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", GetCastleGetDaysText(m_Castle));
                return;
            }
            if (string.Equals(sVariable, "$CASTLEGOLD", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", GetCastleGoldText(m_Castle));
                return;
            }
            if (string.Equals(sVariable, "$TODAYINCOME", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", m_Castle != null ? m_Castle.TodayIncome.ToString() : "????");
                return;
            }
            if (string.Equals(sVariable, "$CASTLENAME", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", GetCastleNameText(m_Castle));
                return;
            }
            if (string.Equals(sVariable, "$OWNERGUILD", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", GetCastleOwnerGuildText(m_Castle));
                return;
            }
            if (string.Equals(sVariable, "$LORD", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", GetCastleLordText(m_Castle));
                return;
            }
            if (string.Equals(sVariable, "$CASTLEWARDATE", StringComparison.OrdinalIgnoreCase))
            {
                var castle = GetCastleWarDateContext();
                var warDateText = GetCastleWarDateText(castle, out var replaceVariableOnly);
                sMsg = replaceVariableOnly ? ReplaceVariableText(sMsg, "<" + sVariable + ">", warDateText) : warDateText;
                return;
            }
            if (string.Equals(sVariable, "$CASTLEWARLASTDATE", StringComparison.OrdinalIgnoreCase))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", GetCastleWarLastDateText(m_Castle));
                return;
            }
            if (string.Equals(sVariable, "$LISTOFWAR", StringComparison.OrdinalIgnoreCase))
            {
                var listOfWarText = GetCastleListOfWarText(m_Castle, out var replaceVariableOnly);
                sMsg = replaceVariableOnly ? ReplaceVariableText(sMsg, "<" + sVariable + ">", listOfWarText) : listOfWarText;
                return;
            }
            if (string.Equals(sVariable, "$USERSTATENAME", StringComparison.OrdinalIgnoreCase)
                && PlayObject?.m_boQueryUserStateScriptContext == true)
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", PlayObject.m_sScriptQueryUserStateName ?? string.Empty);
                return;
            }
            if (string.Equals(sVariable, SctiptDef.sVAR_HELMET, StringComparison.OrdinalIgnoreCase)
                || string.Equals(sVariable, SctiptDef.sVAR_HAT, StringComparison.OrdinalIgnoreCase))
            {
                sText = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_HELMET].wIndex);
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", sText);
                return;
            }
            switch (sVariable)
            {
                case "$SERVERNAME":
                    sMsg = ReplaceVariableText(sMsg, "<$SERVERNAME>", M2Share.g_Config.sServerName);
                    return;
                case "$SERVERIP":
                    sMsg = ReplaceVariableText(sMsg, "<$SERVERIP>", M2Share.g_Config.sServerIPaddr);
                    return;
                case "$WEBSITE":
                    sMsg = ReplaceVariableText(sMsg, "<$WEBSITE>", M2Share.g_Config.sWebSite);
                    return;
                case "$BBSSITE":
                    sMsg = ReplaceVariableText(sMsg, "<$BBSSITE>", M2Share.g_Config.sBbsSite);
                    return;
                case "$CLIENTDOWNLOAD":
                    sMsg = ReplaceVariableText(sMsg, "<$CLIENTDOWNLOAD>", M2Share.g_Config.sClientDownload);
                    return;
                case "$QQ":
                    sMsg = ReplaceVariableText(sMsg, "<$QQ>", M2Share.g_Config.sQQ);
                    return;
                case "$PHONE":
                    sMsg = ReplaceVariableText(sMsg, "<$PHONE>", M2Share.g_Config.sPhone);
                    return;
                case "$BANKACCOUNT0":
                    sMsg = ReplaceVariableText(sMsg, "<$BANKACCOUNT0>", M2Share.g_Config.sBankAccount0);
                    return;
                case "$BANKACCOUNT1":
                    sMsg = ReplaceVariableText(sMsg, "<$BANKACCOUNT1>", M2Share.g_Config.sBankAccount1);
                    return;
                case "$BANKACCOUNT2":
                    sMsg = ReplaceVariableText(sMsg, "<$BANKACCOUNT2>", M2Share.g_Config.sBankAccount2);
                    return;
                case "$BANKACCOUNT3":
                    sMsg = ReplaceVariableText(sMsg, "<$BANKACCOUNT3>", M2Share.g_Config.sBankAccount3);
                    return;
                case "$BANKACCOUNT4":
                    sMsg = ReplaceVariableText(sMsg, "<$BANKACCOUNT4>", M2Share.g_Config.sBankAccount4);
                    return;
                case "$BANKACCOUNT5":
                    sMsg = ReplaceVariableText(sMsg, "<$BANKACCOUNT5>", M2Share.g_Config.sBankAccount5);
                    return;
                case "$BANKACCOUNT6":
                    sMsg = ReplaceVariableText(sMsg, "<$BANKACCOUNT6>", M2Share.g_Config.sBankAccount6);
                    return;
                case "$BANKACCOUNT7":
                    sMsg = ReplaceVariableText(sMsg, "<$BANKACCOUNT7>", M2Share.g_Config.sBankAccount7);
                    return;
                case "$BANKACCOUNT8":
                    sMsg = ReplaceVariableText(sMsg, "<$BANKACCOUNT8>", M2Share.g_Config.sBankAccount8);
                    return;
                case "$BANKACCOUNT9":
                    sMsg = ReplaceVariableText(sMsg, "<$BANKACCOUNT9>", M2Share.g_Config.sBankAccount9);
                    return;
                case "$GAMEGOLDNAME":
                    sMsg = ReplaceVariableText(sMsg, "<$GAMEGOLDNAME>", M2Share.g_Config.sGameGoldName);
                    return;
                case "$GAMEPOINTNAME":
                    sMsg = ReplaceVariableText(sMsg, "<$GAMEPOINTNAME>", M2Share.g_Config.sGamePointName);
                    return;
                case "$USERCOUNT":
                    sText = M2Share.UserEngine.PlayObjectCount.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$USERCOUNT>", sText);
                    return;
                case "$MACRUNTIME":
                    sText = (HUtil32.GetTickCount() / (24 * 60 * 60 * 1000)).ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$MACRUNTIME>", sText);
                    return;
                case "$SERVERRUNTIME":
                    var nSecond = (HUtil32.GetTickCount() - M2Share.g_dwStartTick) / 1000;
                    var wHour = nSecond / 3600;
                    var wMinute = (nSecond / 60) % 60;
                    var wSecond = nSecond % 60;
                    sText = format("{0}:{1}:{2}", wHour, wMinute, wSecond);
                    sMsg = ReplaceVariableText(sMsg, "<$SERVERRUNTIME>", sText);
                    return;
                case "$DATETIME":
                    sText = FormatScriptDateTime(DateTime.Now);
                    sMsg = ReplaceVariableText(sMsg, "<$DATETIME>", sText);
                    return;
                case "$TIME":
                    sText = DateTime.Now.ToString("HH:mm:ss");
                    sMsg = ReplaceVariableText(sMsg, "<$TIME>", sText);
                    return;
                case "$HIGHLEVELINFO":
                    {
                        if (M2Share.g_HighLevelHuman != null)
                        {
                            sText = ((TPlayObject)M2Share.g_HighLevelHuman).GetMyInfo();
                        }
                        else
                        {
                            sText = "????";
                        }
                        sMsg = ReplaceVariableText(sMsg, "<$HIGHLEVELINFO>", sText);
                        return;
                    }
                case "$HIGHPKINFO":
                    {
                        if (M2Share.g_HighPKPointHuman != null)
                        {
                            sText = ((TPlayObject)M2Share.g_HighPKPointHuman).GetMyInfo();
                        }
                        else
                        {
                            sText = "????";
                        }
                        sMsg = ReplaceVariableText(sMsg, "<$HIGHPKINFO>", sText);
                        return;
                    }
                case "$HIGHDCINFO":
                    {
                        if (M2Share.g_HighDCHuman != null)
                        {
                            sText = ((TPlayObject)M2Share.g_HighDCHuman).GetMyInfo();
                        }
                        else
                        {
                            sText = "????";
                        }
                        sMsg = ReplaceVariableText(sMsg, "<$HIGHDCINFO>", sText);
                        return;
                    }
                case "$HIGHMCINFO":
                    {
                        if (M2Share.g_HighMCHuman != null)
                        {
                            sText = ((TPlayObject)M2Share.g_HighMCHuman).GetMyInfo();
                        }
                        else
                        {
                            sText = "????";
                        }
                        sMsg = ReplaceVariableText(sMsg, "<$HIGHMCINFO>", sText);
                        return;
                    }
                case "$HIGHSCINFO":
                    {
                        if (M2Share.g_HighSCHuman != null)
                        {
                            sText = ((TPlayObject)M2Share.g_HighSCHuman).GetMyInfo();
                        }
                        else
                        {
                            sText = "????";
                        }
                        sMsg = ReplaceVariableText(sMsg, "<$HIGHSCINFO>", sText);
                        return;
                    }
                case "$HIGHONLINEINFO":
                    {
                        if (M2Share.g_HighOnlineHuman != null)
                        {
                            sText = ((TPlayObject)M2Share.g_HighOnlineHuman).GetMyInfo();
                        }
                        else
                        {
                            sText = "????";
                        }
                        sMsg = ReplaceVariableText(sMsg, "<$HIGHONLINEINFO>", sText);
                        return;
                    }
                case "$RANDOMNO":
                    sMsg = ReplaceVariableText(sMsg, "<$RANDOMNO>", PlayObject.m_sRandomNo);
                    return;
                case "$ITEMEVENTKEY":
                    sMsg = ReplaceVariableText(sMsg, "<$ITEMEVENTKEY>", PlayObject.m_sItemEventKey);
                    return;
                case "$ITEMEVENTNAME":
                    sMsg = ReplaceVariableText(sMsg, "<$ITEMEVENTNAME>", PlayObject.m_sItemEventName);
                    return;
                case "$ITEMEVENTTYPE":
                    sMsg = ReplaceVariableText(sMsg, "<$ITEMEVENTTYPE>", PlayObject.m_sItemEventType);
                    return;
                case "$ITEMEVENTLABEL":
                    sMsg = ReplaceVariableText(sMsg, "<$ITEMEVENTLABEL>", PlayObject.m_sItemEventLabel);
                    return;
                case "$ITEMEVENTMAP":
                    sMsg = ReplaceVariableText(sMsg, "<$ITEMEVENTMAP>", PlayObject.m_sItemEventMapName);
                    return;
                case "$ITEMEVENTNPC":
                    sMsg = ReplaceVariableText(sMsg, "<$ITEMEVENTNPC>", PlayObject.m_sItemEventNpcName);
                    return;
                case "$ITEMEVENTSOURCE":
                    sMsg = ReplaceVariableText(sMsg, "<$ITEMEVENTSOURCE>", PlayObject.m_sItemEventSource);
                    return;
                case "$ITEMEVENTMAKEINDEX":
                    sMsg = ReplaceVariableText(sMsg, "<$ITEMEVENTMAKEINDEX>", PlayObject.m_nItemEventMakeIndex.ToString());
                    return;
                case "$RELEVEL":
                    sText = PlayObject.m_btReLevel.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$RELEVEL>", sText);
                    return;
                case "$HUMANSHOWNAME":
                    sMsg = ReplaceVariableText(sMsg, "<$HUMANSHOWNAME>", PlayObject.GetShowName());
                    return;
                case "$MONKILLER":
                    {
                        if (PlayObject.m_LastHiter != null && PlayObject.m_LastHiter.m_btRaceServer != Grobal2.RC_PLAYOBJECT)
                        {
                            sMsg = ReplaceVariableText(sMsg, "<$MONKILLER>", PlayObject.m_LastHiter.m_sCharName);
                        }
                        else
                        {
                            sMsg = ReplaceVariableText(sMsg, "<$MONKILLER>", "未知");
                        }
                        return;
                    }
                case SctiptDef.sVAR_HUMKILLER:
                    {
                        sMsg = ReplaceVariableText(sMsg, "<$HUMKILLER>", GetHumanKillerName(PlayObject, requireDeath: false));
                        return;
                    }
                case "$QUERYYBDEALLOG":// 查看元宝交易记录 
                    {
                        sMsg = ReplaceVariableText(sMsg, "<$QUERYYBDEALLOG>", PlayObject.SelectSellDate());
                        return;
                    }
                case "$KILLER":
                    {
                        if (PlayObject.m_LastHiter != null)
                        {
                            sMsg = ReplaceVariableText(sMsg, "<$KILLER>", PlayObject.m_LastHiter.m_sCharName);
                        }
                        else
                        {
                            sMsg = ReplaceVariableText(sMsg, "<$KILLER>", "未知");
                        }
                        return;
                    }
                case "$USERNAME":
                    sMsg = ReplaceVariableText(sMsg, "<$USERNAME>", PlayObject.m_sCharName);
                    return;
                case "$GUILDNAME":
                    {
                        if (PlayObject.m_MyGuild != null)
                        {
                            sMsg = ReplaceVariableText(sMsg, "<$GUILDNAME>", PlayObject.m_MyGuild.sGuildName);
                        }
                        else
                        {
                            sMsg = ReplaceVariableText(sMsg, "<$GUILDNAME>", "无");
                        }
                        return;
                    }
                case "$RANKNAME":
                    sMsg = ReplaceVariableText(sMsg, "<$RANKNAME>", PlayObject.m_sGuildRankName);
                    return;
                case "$X":
                    sMsg = ReplaceVariableText(sMsg, "<$X>", GetHeroPickupContextActor(PlayObject)?.m_nCurrX.ToString() ?? PlayObject.m_nCurrX.ToString());
                    return;
                case "$Y":
                    sMsg = ReplaceVariableText(sMsg, "<$Y>", GetHeroPickupContextActor(PlayObject)?.m_nCurrY.ToString() ?? PlayObject.m_nCurrY.ToString());
                    return;
                case "$MAP":
                    {
                        var mapActor = GetHeroPickupContextActor(PlayObject) ?? PlayObject;
                        sMsg = ReplaceVariableText(sMsg, "<$MAP>", mapActor.m_PEnvir?.sMapName ?? mapActor.m_sMapName ?? string.Empty);
                        return;
                    }
                case "$LEVEL":
                    sText = PlayObject.m_Abil.Level.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$LEVEL>", sText);
                    return;
                case "$HP":
                    sText = PlayObject.m_WAbil.HP.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$HP>", sText);
                    return;
                case "$MAXHP":
                    sText = PlayObject.m_WAbil.MaxHP.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$MAXHP>", sText);
                    return;
                case "$MP":
                    sText = PlayObject.m_WAbil.MP.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$MP>", sText);
                    return;
                case "$MAXMP":
                    sText = PlayObject.m_WAbil.MaxMP.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$MAXMP>", sText);
                    return;
                case "$AC":
                    sText = HUtil32.LoWord(PlayObject.m_WAbil.AC).ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$AC>", sText);
                    return;
                case "$MAXAC":
                    sText = HUtil32.HiWord(PlayObject.m_WAbil.AC).ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$MAXAC>", sText);
                    return;
                case "$MAC":
                    sText = HUtil32.LoWord(PlayObject.m_WAbil.MAC).ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$MAC>", sText);
                    return;
                case "$MAXMAC":
                    sText = HUtil32.HiWord(PlayObject.m_WAbil.MAC).ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$MAXMAC>", sText);
                    return;
                case "$DC":
                    sText = HUtil32.LoWord(PlayObject.m_WAbil.DC).ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$DC>", sText);
                    return;
                case "$MAXDC":
                    sText = HUtil32.HiWord(PlayObject.m_WAbil.DC).ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$MAXDC>", sText);
                    return;
                case "$MC":
                    sText = HUtil32.LoWord(PlayObject.m_WAbil.MC).ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$MC>", sText);
                    return;
                case "$MAXMC":
                    sText = HUtil32.HiWord(PlayObject.m_WAbil.MC).ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$MAXMC>", sText);
                    return;
                case "$SC":
                    sText = HUtil32.LoWord(PlayObject.m_WAbil.SC).ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$SC>", sText);
                    return;
                case "$MAXSC":
                    sText = HUtil32.HiWord(PlayObject.m_WAbil.SC).ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$MAXSC>", sText);
                    return;
                case "$EXP":
                    sText = PlayObject.m_Abil.Exp.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$EXP>", sText);
                    return;
                case "$MAXEXP":
                    sText = PlayObject.m_Abil.MaxExp.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$MAXEXP>", sText);
                    return;
                case "$PKPOINT":
                    sText = PlayObject.m_nPkPoint.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$PKPOINT>", sText);
                    return;
                case "$CREDITPOINT":
                    sText = PlayObject.m_btCreditPoint.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$CREDITPOINT>", sText);
                    return;
                case "$HW":
                    sText = PlayObject.m_WAbil.HandWeight.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$HW>", sText);
                    return;
                case "$MAXHW":
                    sText = PlayObject.m_WAbil.MaxHandWeight.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$MAXHW>", sText);
                    return;
                case "$BW":
                    sText = PlayObject.m_WAbil.Weight.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$BW>", sText);
                    return;
                case "$MAXBW":
                    sText = PlayObject.m_WAbil.MaxWeight.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$MAXBW>", sText);
                    return;
                case "$ADDMAXBW":
                case "$AddMaxBW":
                case "$addmaxbw":
                    sText = PlayObject.m_nAddMaxBagWeight.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", sText);
                    return;
                case "$WW":
                    sText = PlayObject.m_WAbil.WearWeight.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$WW>", sText);
                    return;
                case "$MAXWW":
                    sText = PlayObject.m_WAbil.MaxWearWeight.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$MAXWW>", sText);
                    return;
                case "$GOLDCOUNT":
                    sText = PlayObject.m_nGold.ToString() + '/' + PlayObject.m_nGoldMax;
                    sMsg = ReplaceVariableText(sMsg, "<$GOLDCOUNT>", sText);
                    return;
                case "$GAMEGOLD":
                    sText = PlayObject.m_nGameGold.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$GAMEGOLD>", sText);
                    return;
                case "$DEALGOLDPLAY":
                case "$161":
                    sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", GetDealGoldPlayerName(PlayObject));
                    return;
                case "$SHOWITEM":
                case "$162":
                    sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", GetFoundryShowItemText(PlayObject));
                    return;
                case "$ITEM":
                    sMsg = ReplaceVariableText(sMsg, "<$ITEM>", GetFoundryItemName(PlayObject));
                    return;
                case "$FOUNDRYITEM":
                    sMsg = ReplaceVariableText(sMsg, "<$FOUNDRYITEM>", GetFoundryItemName(PlayObject));
                    return;
                case "$GAMEPOINT":
                case "$GAMEGOLDEX":
                    sText = PlayObject.m_nGamePoint.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", sText);
                    return;
                case "$HUNGER":
                    sText = PlayObject.GetMyStatus().ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$HUNGER>", sText);
                    return;
                case "$LOGINTIME":
                    sText = FormatScriptDateTime(PlayObject.m_dLogonTime);
                    sMsg = ReplaceVariableText(sMsg, "<$LOGINTIME>", sText);
                    return;
                case "$LOGINLONG":
                    sText = GetLoginLongMinutes(PlayObject) + "分钟";
                    sMsg = ReplaceVariableText(sMsg, "<$LOGINLONG>", sText);
                    return;
                case "$DRESS":
                    sText = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_DRESS].wIndex);
                    sMsg = ReplaceVariableText(sMsg, "<$DRESS>", sText);
                    return;
                case "$WEAPON":
                    sText = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_WEAPON].wIndex);
                    sMsg = ReplaceVariableText(sMsg, "<$WEAPON>", sText);
                    return;
                case "$RIGHTHAND":
                    sText = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_RIGHTHAND].wIndex);
                    sMsg = ReplaceVariableText(sMsg, "<$RIGHTHAND>", sText);
                    return;
                case "$NECKLACE":
                    sText = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_NECKLACE].wIndex);
                    sMsg = ReplaceVariableText(sMsg, "<$NECKLACE>", sText);
                    return;
                case "$RING_R":
                    sText = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_RINGR].wIndex);
                    sMsg = ReplaceVariableText(sMsg, "<$RING_R>", sText);
                    return;
                case "$RING_L":
                    sText = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_RINGL].wIndex);
                    sMsg = ReplaceVariableText(sMsg, "<$RING_L>", sText);
                    return;
                case "$ARMRING_R":
                    sText = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_ARMRINGR].wIndex);
                    sMsg = ReplaceVariableText(sMsg, "<$ARMRING_R>", sText);
                    return;
                case "$ARMRING_L":
                    sText = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_ARMRINGL].wIndex);
                    sMsg = ReplaceVariableText(sMsg, "<$ARMRING_L>", sText);
                    return;
                case "$BUJUK":
                    sText = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_BUJUK].wIndex);
                    sMsg = ReplaceVariableText(sMsg, "<$BUJUK>", sText);
                    return;
                case "$BELT":
                    sText = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_BELT].wIndex);
                    sMsg = ReplaceVariableText(sMsg, "<$BELT>", sText);
                    return;
                case "$BOOTS":
                    sText = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_BOOTS].wIndex);
                    sMsg = ReplaceVariableText(sMsg, "<$BOOTS>", sText);
                    return;
                case "$CHARM":
                    sText = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_CHARM].wIndex);
                    sMsg = ReplaceVariableText(sMsg, "<$CHARM>", sText);
                    return;
                case "$IPADDR":
                    sText = PlayObject.m_sIPaddr;
                    sMsg = ReplaceVariableText(sMsg, "<$IPADDR>", sText);
                    return;
                case "$IPLOCAL":
                    sText = PlayObject.m_sIPLocal;
                    sMsg = ReplaceVariableText(sMsg, "<$IPLOCAL>", sText);
                    return;
                case "$GUILDBUILDPOINT":
                    {
                        if (PlayObject.m_MyGuild == null)
                        {
                            sText = "无";
                        }
                        else
                        {
                            sText = PlayObject.m_MyGuild.BuildPoint.ToString();
                        }
                        sMsg = ReplaceVariableText(sMsg, "<$GUILDBUILDPOINT>", sText);
                        return;
                    }
                case "$GUILDAURAEPOINT":
                    {
                        if (PlayObject.m_MyGuild == null)
                        {
                            sText = "无";
                        }
                        else
                        {
                            sText = PlayObject.m_MyGuild.Aurae.ToString();
                        }
                        sMsg = ReplaceVariableText(sMsg, "<$GUILDAURAEPOINT>", sText);
                        return;
                    }
                case "$GUILDSTABILITYPOINT":
                    {
                        if (PlayObject.m_MyGuild == null)
                        {
                            sText = "无";
                        }
                        else
                        {
                            sText = PlayObject.m_MyGuild.Stability.ToString();
                        }
                        sMsg = ReplaceVariableText(sMsg, "<$GUILDSTABILITYPOINT>", sText);
                        return;
                    }
                case "$GUILDFLOURISHPOINT":
                    {
                        if (PlayObject.m_MyGuild == null)
                        {
                            sText = "无";
                        }
                        else
                        {
                            sText = PlayObject.m_MyGuild.Flourishing.ToString();
                        }
                        sMsg = ReplaceVariableText(sMsg, "<$GUILDFLOURISHPOINT>", sText);
                        return;
                    }
                case "$REQUESTCASTLEWARITEM":
                    sText = M2Share.g_Config.sZumaPiece;
                    sMsg = ReplaceVariableText(sMsg, "<$REQUESTCASTLEWARITEM>", sText);
                    return;
                case "$REQUESTCASTLEWARDAY":
                    sText = M2Share.g_Config.sZumaPiece;
                    sMsg = ReplaceVariableText(sMsg, "<$REQUESTCASTLEWARDAY>", sText);
                    return;
                case "$REQUESTBUILDGUILDITEM":
                    sText = M2Share.g_Config.sWomaHorn;
                    sMsg = ReplaceVariableText(sMsg, "<$REQUESTBUILDGUILDITEM>", sText);
                    return;
                case "$OWNERGUILD":
                    {
                        sText = GetCastleOwnerGuildText(this.m_Castle);
                        sMsg = ReplaceVariableText(sMsg, "<$OWNERGUILD>", sText);
                        return;
                    }
                case "$CASTLENAME":
                    {
                        sText = GetCastleNameText(this.m_Castle);
                        sMsg = ReplaceVariableText(sMsg, "<$CASTLENAME>", sText);
                        return;
                    }
                case "$LORD":
                    {
                        sText = GetCastleLordText(this.m_Castle);
                        sMsg = ReplaceVariableText(sMsg, "<$LORD>", sText);
                        return;
                    }
                case "$GUILDWARFEE":
                    sMsg = ReplaceVariableText(sMsg, "<$GUILDWARFEE>", M2Share.g_Config.nGuildWarPrice.ToString());
                    return;
                case "$BUILDGUILDFEE":
                    sMsg = ReplaceVariableText(sMsg, "<$BUILDGUILDFEE>", M2Share.g_Config.nBuildGuildPrice.ToString());
                    return;
                case "$CASTLEWARDATE":
                    {
                        var castle = GetCastleWarDateContext();
                        sText = GetCastleWarDateText(castle, out var replaceVariableOnly);
                        sMsg = replaceVariableOnly ? ReplaceVariableText(sMsg, "<$CASTLEWARDATE>", sText) : sText;
                        return;
                    }
                case "$LISTOFWAR":
                    {
                        sText = GetCastleListOfWarText(this.m_Castle, out var replaceVariableOnly);
                        sMsg = replaceVariableOnly ? ReplaceVariableText(sMsg, "<$LISTOFWAR>", sText) : sText;
                        return;
                    }
                case "$CASTLECHANGEDATE":
                    {
                        if (this.m_Castle != null)
                        {
                            sText = this.m_Castle.ChangeDate.ToString();
                        }
                        else
                        {
                            sText = "????";
                        }
                        sMsg = ReplaceVariableText(sMsg, "<$CASTLECHANGEDATE>", sText);
                        return;
                    }
                case "$CASTLEWARLASTDATE":
                    {
                        sText = GetCastleWarLastDateText(this.m_Castle);
                        sMsg = ReplaceVariableText(sMsg, "<$CASTLEWARLASTDATE>", sText);
                        return;
                    }
                case "$CASTLEGETDAYS":
                    {
                        sText = GetCastleGetDaysText(this.m_Castle);
                        sMsg = ReplaceVariableText(sMsg, "<$CASTLEGETDAYS>", sText);
                        return;
                    }
                case "$YEAR":// 服务器年
                    {
                        sMsg = ReplaceVariableText(sMsg, "<$YEAR>", DateTime.Now.ToString("yyyy"));
                        return;
                    }
                case "$MONTH":// 服务器月
                    {
                        sMsg = ReplaceVariableText(sMsg, "<$MONTH>", DateTime.Now.ToString("MM"));
                        return;
                    }
                case "$DAY":// 服务器日
                    {
                        sMsg = ReplaceVariableText(sMsg, "<$DAY>", DateTime.Now.ToString("dd"));
                        return;
                    }
                case "$DATE":// 服务器日
                    {
                        sMsg = ReplaceVariableText(sMsg, "<$DATE>", DateTime.Now.ToString("yyyy-MM-dd"));
                        return;
                    }
                case "$HOUR":// 服务器时
                    {
                        sMsg = ReplaceVariableText(sMsg, "<$HOUR>", DateTime.Now.ToString("hh"));
                        return;
                    }
                case "$MINUTE":// 服务器分
                    {
                        sMsg = ReplaceVariableText(sMsg, "<$MINUTE>", DateTime.Now.ToString("mm"));
                        return;
                    }
                case "$SECOND":// 服务器秒
                    {
                        sMsg = ReplaceVariableText(sMsg, "<$SECOND>", DateTime.Now.ToString("ss"));
                        return;
                    }
                case "$KILLMONNAME":// 上次杀怪的名称
                    {
                        //if ((PlayObject.m_Killmonname != ""))
                        //{
                        //    sMsg = ReplaceVariableText(sMsg, "<$KILLMONNAME>", PlayObject.m_KILLMONNAME);
                        //}
                        //else
                        //{
                        //    sMsg = ReplaceVariableText(sMsg, "<$KILLMONNAME>", "");
                        //}
                        return;
                    }
                case "$KILLPLAYERNAME":// 上次杀人的名称
                    {
                        //if ((PlayObject.m_KillPlayName != ""))
                        //{
                        //    sMsg = ReplaceVariableText(sMsg, "<$KILLPLAYERNAME>", PlayObject.m_KILLPLAYNAME);
                        //}
                        //else
                        //{
                        //    sMsg = ReplaceVariableText(sMsg, "<$KILLPLAYERNAME>", "");
                        //}
                        return;
                    }
                case "$KILLPLAYERMAP":// 上次杀人的地图名称
                    {
                        //if ((PlayObject.m_KillPlayMAP != ""))
                        //{
                        //    sMsg = ReplaceVariableText(sMsg, "<$KILLPLAYERMAP>", PlayObject.m_KILLPLAYMAP);
                        //}
                        //else
                        //{
                        //    sMsg = ReplaceVariableText(sMsg, "<$KILLPLAYERMAP>", "");
                        //}
                        return;
                    }
                case "$KILLMONMAP":// 上次杀怪的地图名称
                    {
                        //if (PlayObject.m_Killmonmap != "")
                        //{
                        //    sMsg = ReplaceVariableText(sMsg, "<$KILLMONMAP>", PlayObject.m_KILLMONMAP);
                        //}
                        //else
                        //{
                        //    sMsg = ReplaceVariableText(sMsg, "<$KILLMONMAP>", "");
                        //}
                        return;
                    }
                case "$MOVEMONMAP":// 上次去过的地图名称
                    {
                        //if (PlayObject.m_MOVEMONMAP != "")
                        //{
                        //    sMsg = ReplaceVariableText(sMsg, "<$MOVEMONMAP>", PlayObject.m_MOVEMONMAP);
                        //}
                        //else
                        //{
                        //    sMsg = ReplaceVariableText(sMsg, "<$MOVEMONMAP>", "");
                        //}
                        return;
                    }
                case "$BSNAME":// 上次攻击我的名称
                    {
                        if ((PlayObject.m_LastHiter != null))
                        {
                            sMsg = ReplaceVariableText(sMsg, "<$BSNAME>", PlayObject.m_LastHiter.m_sCharName);
                        }
                        else
                        {
                            sMsg = ReplaceVariableText(sMsg, "<$BSNAME>", "");
                        }
                        return;
                    }
                case "$TARGETNAME":// 正在攻击的人物或怪物名称
                    {
                        if (PlayObject.m_TargetCret != null)
                        {
                            sText = PlayObject.m_TargetCret.m_sCharName;
                        }
                        else
                        {
                            sText = "";
                        }
                        sMsg = ReplaceVariableText(sMsg, "<$TARGETNAME>", sText);
                        return;
                    }
                case "$CMD_DATE":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_DATE>", M2Share.g_GameCommand.DATA.sCmd);
                    return;
                case "$CMD_ALLOWMSG":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_ALLOWMSG>", M2Share.g_GameCommand.ALLOWMSG.sCmd);
                    return;
                case "$CMD_LETSHOUT":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_LETSHOUT>", M2Share.g_GameCommand.LETSHOUT.sCmd);
                    return;
                case "$CMD_LETTRADE":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_LETTRADE>", M2Share.g_GameCommand.LETTRADE.sCmd);
                    return;
                case "$CMD_LETGUILD":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_LETGUILD>", M2Share.g_GameCommand.LETGUILD.sCmd);
                    return;
                case "$CMD_ENDGUILD":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_ENDGUILD>", M2Share.g_GameCommand.ENDGUILD.sCmd);
                    return;
                case "$CMD_BANGUILDCHAT":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_BANGUILDCHAT>", M2Share.g_GameCommand.BANGUILDCHAT.sCmd);
                    return;
                case "$CMD_AUTHALLY":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_AUTHALLY>", M2Share.g_GameCommand.AUTHALLY.sCmd);
                    return;
                case "$CMD_AUTH":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_AUTH>", M2Share.g_GameCommand.AUTH.sCmd);
                    return;
                case "$CMD_AUTHCANCEL":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_AUTHCANCEL>", M2Share.g_GameCommand.AUTHCANCEL.sCmd);
                    return;
                case "$CMD_USERMOVE":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_USERMOVE>", M2Share.g_GameCommand.USERMOVE.sCmd);
                    return;
                case "$CMD_SEARCHING":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_SEARCHING>", M2Share.g_GameCommand.SEARCHING.sCmd);
                    return;
                case "$CMD_ALLOWGROUPCALL":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_ALLOWGROUPCALL>", M2Share.g_GameCommand.ALLOWGROUPCALL.sCmd);
                    return;
                case "$CMD_GROUPRECALLL":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_GROUPRECALLL>", M2Share.g_GameCommand.GROUPRECALLL.sCmd);
                    return;
                case "$CMD_ATTACKMODE":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_ATTACKMODE>", M2Share.g_GameCommand.ATTACKMODE.sCmd);
                    return;
                case "$CMD_REST":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_REST>", M2Share.g_GameCommand.REST.sCmd);
                    return;
                case "$CMD_STORAGESETPASSWORD":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_STORAGESETPASSWORD>", M2Share.g_GameCommand.SETPASSWORD.sCmd);
                    return;
                case "$CMD_STORAGECHGPASSWORD":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_STORAGECHGPASSWORD>", M2Share.g_GameCommand.CHGPASSWORD.sCmd);
                    return;
                case "$CMD_STORAGELOCK":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_STORAGELOCK>", M2Share.g_GameCommand.__LOCK.sCmd);
                    return;
                case "$CMD_STORAGEUNLOCK":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_STORAGEUNLOCK>", M2Share.g_GameCommand.UNLOCKSTORAGE.sCmd);
                    return;
                case "$CMD_UNLOCK":
                    sMsg = ReplaceVariableText(sMsg, "<$CMD_UNLOCK>", M2Share.g_GameCommand.UNLOCK.sCmd);
                    return;
            }
            if (TryGetTagMapVariableText(PlayObject, sVariable, out sText))
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", sText);
                return;
            }
            if (HUtil32.CompareLStr(sVariable, "$MAPMONSTERCOUNT[", "$MAPMONSTERCOUNT[".Length)) // 地图怪物数量
            {
                MonGenInfo MonGen = null;
                TBaseObject BaseObject = null;
                int MonGenCount = 0;
                HUtil32.ArrestStringEx(sVariable, "[", "]", ref s14);
                var MapName = HUtil32.GetValidStr3(s14, ref s14, new string[] { "/" });
                var MonsterName = s14;
                if (MapName.StartsWith("$")) // $MAPMOSTERCOUNT[怪物名字/地图号]
                {
                    MapName = M2Share.g_ManageNPC.GetLineVariableText(PlayObject, "<" + MapName + ">"); // 替换变量
                }
                if (MonsterName.StartsWith("$"))
                {
                    MonsterName = M2Share.g_ManageNPC.GetLineVariableText(PlayObject, "<" + MonsterName + ">"); // 替换变量
                }
                if (string.Compare(MapName, "ALL", StringComparison.OrdinalIgnoreCase) == 0)// 如果是全部地图
                {
                    if (string.Compare(MonsterName, "ALL", StringComparison.OrdinalIgnoreCase) == 0)// 如果是全部名字的怪物
                    {
                        for (var i = 0; i < M2Share.UserEngine.m_MonGenList.Count; i++)
                        {
                            MonGen = M2Share.UserEngine.m_MonGenList[i];
                            if (MonGen == null)
                            {
                                continue;
                            }
                            for (var j = 0; j < MonGen.CertList.Count; j++)
                            {
                                BaseObject = MonGen.CertList[j];
                                if ((BaseObject.m_Master == null) && (!BaseObject.m_boDeath) && (!BaseObject.m_boGhost))
                                {
                                    MonGenCount++;
                                }
                            }
                        }
                    }
                    else
                    {
                        for (var i = 0; i < M2Share.UserEngine.m_MonGenList.Count; i++)
                        {
                            MonGen = M2Share.UserEngine.m_MonGenList[i];
                            if (MonGen == null)
                            {
                                continue;
                            }
                            for (var j = 0; j < MonGen.CertList.Count; j++)
                            {
                                BaseObject = MonGen.CertList[j];
                                if ((BaseObject.m_Master == null) && (string.Compare(BaseObject.m_sCharName, MonsterName, StringComparison.OrdinalIgnoreCase) == 0) && (!BaseObject.m_boDeath) && (!BaseObject.m_boGhost))
                                {
                                    MonGenCount++;
                                }
                            }
                        }
                    }
                }
                else
                {
                    // 如果不是全部地图
                    var Envir = M2Share.MapManager.FindMap(MapName);
                    if (Envir != null)
                    {
                        if (string.Compare(MonsterName, "ALL", StringComparison.CurrentCulture) == 0)// 如果是全部名字的怪物
                        {
                            for (var i = 0; i < M2Share.UserEngine.m_MonGenList.Count; i++)
                            {
                                MonGen = M2Share.UserEngine.m_MonGenList[i];
                                if (MonGen == null)
                                {
                                    continue;
                                }
                                for (var j = 0; j < MonGen.CertList.Count; j++)
                                {
                                    BaseObject = MonGen.CertList[j];
                                    if ((BaseObject.m_Master == null) && (BaseObject.m_PEnvir == Envir) && (!BaseObject.m_boDeath) && (!BaseObject.m_boGhost))
                                    {
                                        MonGenCount++;
                                    }
                                }
                            }
                        }
                        else
                        {
                            for (var i = 0; i < M2Share.UserEngine.m_MonGenList.Count; i++)
                            {
                                MonGen = M2Share.UserEngine.m_MonGenList[i];
                                if (MonGen == null)
                                {
                                    continue;
                                }
                                for (var j = 0; j < MonGen.CertList.Count; j++)
                                {
                                    BaseObject = MonGen.CertList[j];
                                    if ((BaseObject.m_Master == null) && (BaseObject.m_PEnvir == Envir) && (string.Compare(BaseObject.m_sCharName, MonsterName, StringComparison.OrdinalIgnoreCase) == 0) && (!BaseObject.m_boDeath) && (!BaseObject.m_boGhost))
                                    {
                                        MonGenCount++;
                                    }
                                }
                            }
                        }
                    }
                }
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", MonGenCount.ToString());
            }
            //if (sVariable == "$BUTCHITEMNAME")// 显示挖到的物品名称
            //{
            //    if (PlayObject.m_sButchItem == "")
            //    {
            //        sMsg = "????";
            //    }
            //    else
            //    {
            //        sMsg = ReplaceVariableText(sMsg, "<$BUTCHITEMNAME>", PlayObject.m_sButchItem);
            //    }
            //    return;
            //}
            // -------------------------------------------------------------------------------
            if (HUtil32.CompareLStr(sVariable, "$MONKILLER[", "$MONKILLER[".Length))// $MONKILLER(怪物名称 + 地图号) 显示杀死此怪物的杀手
            {
                HUtil32.ArrestStringEx(sVariable, "[", "]", ref s14);
                //MonDie = new FileStream(M2Share.g_Config.sEnvirDir + "MonDieDataList.txt");
                //if (MonDie == null)
                //{
                //    return;
                //}
                //if ((s14[0]).CompareTo(("$")) == 0)
                //{
                //    s14 = M2Share.g_ManageNPC.GetLineVariableText(PlayObject, "<" + s14 + ">");// 替换变量
                //}
                //sText = MonDie.ReadString("杀怪人名称", s14, "错误");
                //sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", sText);
                //MonDie.Free;
                return;
            }
            if (HUtil32.CompareLStr(sVariable, "$MONDIEHOUR[", "$MONDIEHOUR[".Length)) // $MONDIEHOUR(怪物名称 + 地图号) 显示该怪物死时的小时
            {
                HUtil32.ArrestStringEx(sVariable, "[", "]", ref s14);
                //MonDie = new FileStream(M2Share.g_Config.sEnvirDir + "MonDieDataList.txt");
                //if (MonDie == null)
                //{
                //    return;
                //}
                //if ((s14[0]).CompareTo(("$")) == 0)
                //{
                //    s14 = M2Share.g_ManageNPC.GetLineVariableText(PlayObject, "<" + s14 + ">");// 替换变量
                //}
                //sText = MonDie.ReadString("怪物死亡-时", s14, "错误");
                //sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", sText);
                //MonDie.Free;
                return;
            }
            if (HUtil32.CompareLStr(sVariable, "$MONDIEMIN[", "$MONDIEMIN[".Length))// $MONDIEMIN(怪物名称 + 地图号) 显示该怪物死时的分钟
            {
                HUtil32.ArrestStringEx(sVariable, "[", "]", ref s14);
                //MonDie = new FileStream(M2Share.g_Config.sEnvirDir + "MonDieDataList.txt");
                //if (MonDie == null)
                //{
                //    return;
                //}
                //if ((s14[0]).CompareTo(("$")) == 0)
                //{
                //    s14 = M2Share.g_ManageNPC.GetLineVariableText(PlayObject, "<" + s14 + ">"); // 替换变量
                //}
                //sText = MonDie.ReadString("怪物死亡-分", s14, "错误");
                //sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", sText);
                //MonDie.Free;
                return;
            }
            if (HUtil32.CompareLStr(sVariable, "$MONDIESEC[", "$MONDIESEC[".Length))// $MONDIESEC(怪物名称 + 地图号) 显示该怪物死时的秒数
            {
                HUtil32.ArrestStringEx(sVariable, "[", "]", ref s14);
                //MonDie = new FileStream(M2Share.g_Config.sEnvirDir + "MonDieDataList.txt");
                //if (MonDie == null)
                //{
                //    return;
                //}
                //if ((s14[0]).CompareTo(("$")) == 0)
                //{
                //    s14 = M2Share.g_ManageNPC.GetLineVariableText(PlayObject, "<" + s14 + ">"); // 替换变量
                //}
                //sText = MonDie.ReadString("怪物死亡-秒", s14, "错误");
                //sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", sText);
                //MonDie.Free;
                return;
            }
            if (HUtil32.CompareLStr(sVariable, "$MONDIEYEAR[", "$MONDIEYEAR[".Length))// $MONDIEYEAR[怪物名称 + 地图号]   显示该怪物死亡的年
            {
                HUtil32.ArrestStringEx(sVariable, "[", "]", ref s14);
                //MonDie = new FileStream(M2Share.g_Config.sEnvirDir + "MonDieDataList.txt");
                //if (MonDie == null)
                //{
                //    return;
                //}
                //if ((s14[0]).CompareTo(("$")) == 0)
                //{
                //    s14 = M2Share.g_ManageNPC.GetLineVariableText(PlayObject, "<" + s14 + ">");// 替换变量
                //}
                //sText = MonDie.ReadString("怪物死亡-年", s14, "错误");
                //sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", sText);
                //MonDie.Free;
                return;
            }
            if (HUtil32.CompareLStr(sVariable, "$MONDIEMONTH[", "$MONDIEMONTH[".Length))// $MONDIEMONTH[怪物名称 + 地图号]  显示该怪物死亡的月
            {
                HUtil32.ArrestStringEx(sVariable, "[", "]", ref s14);
                //MonDie = new FileStream(M2Share.g_Config.sEnvirDir + "MonDieDataList.txt");
                //if (MonDie == null)
                //{
                //    return;
                //}
                //if ((s14[0]).CompareTo(("$")) == 0)
                //{
                //    s14 = M2Share.g_ManageNPC.GetLineVariableText(PlayObject, "<" + s14 + ">");// 替换变量
                //}
                //sText = MonDie.ReadString("怪物死亡-月", s14, "错误");
                //sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", sText);
                //MonDie.Free;
                return;
            }
            if (HUtil32.CompareLStr(sVariable, "$MONDIEDAY[", "$MONDIEDAY[".Length))// $MONDIEDAY[怪物名称 + 地图号]    显示该怪物死亡的日
            {
                HUtil32.ArrestStringEx(sVariable, "[", "]", ref s14);
                //MonDie = new FileStream(M2Share.g_Config.sEnvirDir + "MonDieDataList.txt");
                //if (MonDie == null)
                //{
                //    return;
                //}
                //if ((s14[0]).CompareTo(("$")) == 0)
                //{
                //    s14 = M2Share.g_ManageNPC.GetLineVariableText(PlayObject, "<" + s14 + ">");// 替换变量
                //}
                //sText = MonDie.ReadString("怪物死亡-日", s14, "错误");
                //sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", sText);
                //MonDie.Free;
                return;
            }
            // 个人信息
            if (HUtil32.CompareLStr(sVariable, "$USEITEMMAKEINDEX(", "$USEITEMAKEINDEX(".Length))// 显示n位置的装备ID
            {
                HUtil32.ArrestStringEx(sVariable, "(", ")", ref s14);
                var n18 = HUtil32.Str_ToInt(s14, -1);
                if ((n18 >= 0 && n18 <= 15) && PlayObject.m_UseItems[n18] != null && (PlayObject.m_UseItems[n18].wIndex > 0))
                {
                    sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", (PlayObject.m_UseItems[n18].MakeIndex).ToString());
                }
                else
                {
                    sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", "0");
                }
                return;
            }
            if (HUtil32.CompareLStr(sVariable, "$USEITEMNAME(", "$USEITEMNAME(".Length))// 显示n位置的装备名称
            {
                HUtil32.ArrestStringEx(sVariable, "(", ")", ref s14);
                var n18 = HUtil32.Str_ToInt(s14, -1);
                if ((n18 >= 0 && n18 <= 15) && PlayObject.m_UseItems[n18] != null && (PlayObject.m_UseItems[n18].wIndex > 0))
                {
                    sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[n18].wIndex));
                }
                else
                {
                    sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", "无");
                }
                return;
            }
            if (sVariable == "$ATTACKMODE")// 显示用户当前的攻击模式
            {
                switch (PlayObject.m_btAttatckMode)
                {
                    case M2Share.HAM_ALL: // [攻击模式: 全体攻击]
                        sMsg = ReplaceVariableText(sMsg, "<$ATTACKMODE>", "0");
                        break;
                    case M2Share.HAM_PEACE: // [攻击模式: 和平攻击]
                        sMsg = ReplaceVariableText(sMsg, "<$ATTACKMODE>", "1");
                        break;
                    case M2Share.HAM_DEAR:// [攻击模式: 夫妻攻击]
                        sMsg = ReplaceVariableText(sMsg, "<$ATTACKMODE>", "2");
                        break;
                    case M2Share.HAM_MASTER:// [攻击模式: 师徒攻击]
                        sMsg = ReplaceVariableText(sMsg, "<$ATTACKMODE>", "3");
                        break;
                    case M2Share.HAM_GROUP: // [攻击模式: 编组攻击]
                        sMsg = ReplaceVariableText(sMsg, "<$ATTACKMODE>", "4");
                        break;
                    case M2Share.HAM_GUILD: // [攻击模式: 行会攻击]
                        sMsg = ReplaceVariableText(sMsg, "<$ATTACKMODE>", "5");
                        break;
                    case M2Share.HAM_PKATTACK: // [攻击模式: 红名攻击]
                        sMsg = ReplaceVariableText(sMsg, "<$ATTACKMODE>", "6");
                        break;
                }
            }
            if (sVariable == "$CLIENTVERSION")//显示当前用户客户端版本
            {
                sMsg = ReplaceVariableText(sMsg, "<$CLIENTVERSION>", (PlayObject.m_nSoftVersionDate).ToString());
                return;
            }
            if (sVariable == "$QUERYYBDEALLOG") // 查看元宝交易记录 
            {
                sMsg = ReplaceVariableText(sMsg, "<$QUERYYBDEALLOG>", PlayObject.SelectSellDate());
                return;
            }
            if (sVariable == "$GUILDNAME")
            {
                if (PlayObject.m_MyGuild != null)
                {
                    sMsg = ReplaceVariableText(sMsg, "<$GUILDNAME>", PlayObject.m_MyGuild.sGuildName);
                }
                else
                {
                    sMsg = "无";
                }
                return;
            }
            if (sVariable == "$GOLDCOUNT")// 包裹金币数
            {
                sText = (PlayObject.m_nGold).ToString();
                sMsg = ReplaceVariableText(sMsg, "<$GOLDCOUNT>", sText);
                return;
            }
            if (sVariable == "$GOLDCOUNTX")// 包裹最多可携带金币数
            {
                sText = (PlayObject.m_nGoldMax).ToString();
                sMsg = ReplaceVariableText(sMsg, "<$GOLDCOUNTX>", sText);
                return;
            }
            if (sVariable == "$LUCKY")// 幸运  增加人物暴击
            {
                sText = (PlayObject.m_nLuck).ToString();
                sMsg = ReplaceVariableText(sMsg, "<$LUCKY>", sText);
                return;
            }
            if (sVariable == "$GAMEGOLD")// 元宝
            {
                sText = (PlayObject.m_nGameGold).ToString();
                sMsg = ReplaceVariableText(sMsg, "<$GAMEGOLD>", sText);
                return;
            }
            if (sVariable == "$DEALGOLDPLAY" || sVariable == "$161")
            {
                sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", GetDealGoldPlayerName(PlayObject));
                return;
            }
            if (sVariable == "$REQUESTCASTLEWARITEM") // 祖玛头像
            {
                sText = M2Share.g_Config.sZumaPiece;
                sMsg = ReplaceVariableText(sMsg, "<$REQUESTCASTLEWARITEM>", sText);
                return;
            }
            if (sVariable == "$REQUESTCASTLEWARDAY")// 几天后开始攻城
            {
                sText = (M2Share.g_Config.nStartCastleWarDays).ToString();
                sMsg = ReplaceVariableText(sMsg, "<$REQUESTCASTLEWARDAY>", sText);
                return;
            }
            if (sVariable == "$REQUESTBUILDGUILDITEM")// 沃玛号角
            {
                sText = M2Share.g_Config.sWomaHorn;
                sMsg = ReplaceVariableText(sMsg, "<$REQUESTBUILDGUILDITEM>", sText);
                return;
            }
            if (sVariable == "$GUILDWARFEE") // 行会战金币数
            {
                sMsg = ReplaceVariableText(sMsg, "<$GUILDWARFEE>", (M2Share.g_Config.nGuildWarPrice).ToString());
                return;
            }
            if (sVariable == "$BUILDGUILDFEE")// 建立行会所需的金币数
            {
                sMsg = ReplaceVariableText(sMsg, "<$BUILDGUILDFEE>", (M2Share.g_Config.nBuildGuildPrice).ToString());
                return;
            }
            if (HUtil32.CompareLStr(sVariable, "$HUMAN(", "$HUMAN(".Length))
            {
                HUtil32.ArrestStringEx(sVariable, '(', ')', ref s14);
                boFoundVar = false;
                if (PlayObject.m_DynamicVarList.TryGetValue(s14, out DynamicVar))
                {
                    switch (DynamicVar.VarType)
                    {
                        case VarType.Integer:
                            sMsg = ReplaceVariableText(sMsg, '<' + sVariable + '>', DynamicVar.nInternet.ToString());
                            boFoundVar = true;
                            break;
                        case VarType.String:
                            sMsg = ReplaceVariableText(sMsg, '<' + sVariable + '>', DynamicVar.sString);
                            boFoundVar = true;
                            break;
                    }
                }
                if (!boFoundVar)
                {
                    sMsg = "??";
                }
                return;
            }
            if (HUtil32.CompareLStr(sVariable, "$GUILD(", "$GUILD(".Length))
            {
                if (PlayObject.m_MyGuild == null)
                {
                    return;
                }
                HUtil32.ArrestStringEx(sVariable, '(', ')', ref s14);
                boFoundVar = false;
                if (PlayObject.m_MyGuild.GetDynamicVariablesSnapshot().TryGetValue(s14, out GuildDynamicVariableSnapshot guildVariable))
                {
                    if (String.Compare(guildVariable.Name, s14, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        switch (guildVariable.VariableType)
                        {
                            case VarType.Integer:
                                sMsg = ReplaceVariableText(sMsg, '<' + sVariable + '>', guildVariable.IntegerValue.ToString());
                                boFoundVar = true;
                                break;
                            case VarType.String:
                                sMsg = ReplaceVariableText(sMsg, '<' + sVariable + '>', guildVariable.StringValue);
                                boFoundVar = true;
                                break;
                        }
                    }
                }
                if (!boFoundVar)
                {
                    sMsg = "??";
                }
                return;
            }
            if (HUtil32.CompareLStr(sVariable, "$GLOBAL(", "$GLOBAL(".Length))
            {
                HUtil32.ArrestStringEx(sVariable, '(', ')', ref s14);
                boFoundVar = false;
                if (M2Share.g_DynamicVarList.TryGetValue(s14, out DynamicVar))
                {
                    switch (DynamicVar.VarType)
                    {
                        case VarType.Integer:
                            sMsg = ReplaceVariableText(sMsg, '<' + sVariable + '>', DynamicVar.nInternet.ToString());
                            boFoundVar = true;
                            break;
                        case VarType.String:
                            sMsg = ReplaceVariableText(sMsg, '<' + sVariable + '>', DynamicVar.sString);
                            boFoundVar = true;
                            break;
                    }
                }
                if (!boFoundVar)
                {
                    sMsg = "??";
                }
                return;
            }
            if (HUtil32.CompareLStr(sVariable, "$STR(", "$STR(".Length))
            {
                HUtil32.ArrestStringEx(sVariable, '(', ')', ref s14);
                if (TryGetNamedScriptVariableValue(PlayObject, s14, out var namedValue, out var namedNumber, out var namedDataType))
                {
                    sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", namedDataType == 1 ? namedNumber.ToString() : namedValue);
                }
                else
                {
                    var nVarValue = M2Share.GetValNameNo(s14);
                    if (M2Share.IsPlayerPValNo(nVarValue))
                    {
                        sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", (PlayObject.m_nVal[M2Share.GetPlayerPValIndex(nVarValue)]).ToString());
                    }
                    else if (HUtil32.RangeInDefined(nVarValue, 100, 199))
                    {
                        sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", (M2Share.g_Config.GlobalVal[nVarValue - 100]).ToString());
                    }
                    else if (M2Share.IsPlayerDValNo(nVarValue))
                    {
                        sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", (PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(nVarValue)]).ToString());
                    }
                    else if (M2Share.IsPlayerMValNo(nVarValue))
                    {
                        sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", (PlayObject.m_nMval[M2Share.GetPlayerMValIndex(nVarValue)]).ToString());
                    }
                    else if (M2Share.IsGlobalIValNo(nVarValue))
                    {
                        sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", (M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(nVarValue)]).ToString());
                    }
                    else if (M2Share.IsPlayerNValNo(nVarValue))
                    {
                        sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", (PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(nVarValue)]).ToString());
                    }
                    else if (M2Share.IsPlayerSValNo(nVarValue))
                    {
                        sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", PlayObject.m_sString[M2Share.GetPlayerSValIndex(nVarValue)]);
                    }
                    else if (M2Share.IsPlayerTValNo(nVarValue))
                    {
                        sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", PlayObject.GetScriptPersistentStringVariable(M2Share.GetPlayerTValIndex(nVarValue)));
                    }
                    else if (M2Share.IsPlayerUValNo(nVarValue))
                    {
                        sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", PlayObject.GetScriptPersistentIntegerVariable(M2Share.GetPlayerUValIndex(nVarValue)).ToString());
                    }
                    else if (M2Share.IsPlayerJValNo(nVarValue))
                    {
                        sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", PlayObject.GetScriptDailyPersistentIntegerVariable(M2Share.GetPlayerJValIndex(nVarValue)).ToString());
                    }
                    else if (M2Share.IsPlayerZValNo(nVarValue))
                    {
                        sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", PlayObject.GetScriptDailyPersistentStringVariable(M2Share.GetPlayerZValIndex(nVarValue)));
                    }
                    else if (HUtil32.RangeInDefined(nVarValue, 700, 799))
                    {
                        sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", M2Share.g_Config.GlobalAVal[nVarValue - 700]);
                    }
                    else if (M2Share.IsHighGlobalGValNo(nVarValue))
                    {
                        sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", (M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(nVarValue)]).ToString());
                    }
                    else if (M2Share.IsHighGlobalAValNo(nVarValue))
                    {
                        sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(nVarValue)]);
                    }
                    else if (HUtil32.RangeInDefined(nVarValue, 1600, 1699)) //个人服务器字符串变量E
                    {
                        sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", PlayObject.m_ServerStrVal[nVarValue - 1600]);
                    }
                    else if (HUtil32.RangeInDefined(nVarValue, 1700, 1799)) //个人服务器字符串变量W
                    {
                        sMsg = ReplaceVariableText(sMsg, "<" + sVariable + ">", (PlayObject.m_ServerIntVal[nVarValue - 1700]).ToString());
                    }
                }
            }
        }

        private bool TryGetScriptNumberUnitVariableValue(TPlayObject PlayObject, string sVariable, out string sValue)
        {
            sValue = string.Empty;
            if (string.IsNullOrWhiteSpace(sVariable)
                || !sVariable.StartsWith("$STRU(", StringComparison.OrdinalIgnoreCase)
                || !sVariable.EndsWith(")", StringComparison.Ordinal))
            {
                return false;
            }

            var variableName = sVariable[6..^1].Trim();
            if (!TryResolveScriptNumberUnitValue(PlayObject, variableName, out var value))
            {
                return false;
            }

            sValue = FormatScriptNumberWithChineseUnits(value);
            return true;
        }

        private bool TryResolveScriptNumberUnitValue(TPlayObject PlayObject, string variableName, out long value)
        {
            value = 0;
            var normalized = NormalizeScriptVariableTargetName(variableName);
            if (string.IsNullOrWhiteSpace(normalized))
            {
                return false;
            }

            if (long.TryParse(normalized, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out value))
            {
                return true;
            }

            if (PlayObject == null)
            {
                return false;
            }

            var sValue = string.Empty;
            var nValue = 0;
            var nDataType = -1;
            if (!GetMovDataValNameValue(PlayObject, normalized, ref sValue, ref nValue, ref nDataType))
            {
                return false;
            }

            if (nDataType == 1)
            {
                value = nValue;
                return true;
            }

            if (!long.TryParse(sValue?.Trim() ?? string.Empty, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out value))
            {
                value = 0;
            }

            return true;
        }

        private static string FormatScriptNumberWithChineseUnits(long value)
        {
            if (value == 0)
            {
                return "0";
            }

            var negative = value < 0;
            var remaining = value == long.MinValue
                ? (ulong)long.MaxValue + 1UL
                : (ulong)Math.Abs(value);
            var units = new[] { string.Empty, "万", "亿", "兆", "京" };
            var parts = new Stack<string>();
            var unitIndex = 0;
            while (remaining > 0 && unitIndex < units.Length)
            {
                var segment = remaining % 10000UL;
                if (segment > 0)
                {
                    parts.Push(segment.ToString(System.Globalization.CultureInfo.InvariantCulture) + units[unitIndex]);
                }
                remaining /= 10000UL;
                unitIndex++;
            }

            if (remaining > 0)
            {
                parts.Push(remaining.ToString(System.Globalization.CultureInfo.InvariantCulture) + units[^1]);
            }

            return (negative ? "-" : string.Empty) + string.Concat(parts);
        }

        public bool LoadNPCScript()
        {
            var isolateCurrentTick = ScriptMainTickIsolation.ShouldIsolateCurrentTick;
            if (m_boIsQuest)
            {
                m_sPath = M2Share.sNpc_def;
                var s08 = this.m_sCharName + '-' + this.m_sMapName;
                if (TrySkipCoveredLegacyScriptLoad(m_sPath, s08, "NormNpc.LoadNPCScript"))
                {
                    if (isolateCurrentTick)
                    {
                        ClearScript();
                    }

                    return true;
                }

                return M2Share.ScriptSystem.LoadNpcScript(this, m_sFilePath, s08) > 0;
            }

            m_sPath = m_sFilePath;
            if (TrySkipCoveredLegacyScriptLoad(m_sPath, this.m_sCharName, "NormNpc.LoadNPCScript"))
            {
                if (isolateCurrentTick)
                {
                    ClearScript();
                }

                return true;
            }

            return M2Share.ScriptSystem.LoadNpcScript(this, m_sFilePath, this.m_sCharName) > 0;
        }

        public override bool Operate(TProcessMessage ProcessMsg)
        {
            return base.Operate(ProcessMsg);
        }

        public override void Run()
        {
            ProcessNpcImageExpire(HUtil32.GetTickCount());
            if (m_boGhost)
            {
                return;
            }

            if (m_Master != null)// 不允许召唤为宝宝
            {
                this.m_Master = null;
            }
            base.Run();
        }

        private void ScriptActionError(TPlayObject PlayObject, string sErrMsg, TQuestActionInfo QuestActionInfo, string sCmd)
        {
            const string sOutMessage = "[脚本错误] {0} 脚本命令:{1} NPC名称:{2} 地图:{3}({4}:{5}) 参数1:{6} 参数2:{7} 参数3:{8} 参数4:{9} 参数5:{10} 参数6:{11}";
            string sMsg = format(sOutMessage, sErrMsg, sCmd, this.m_sCharName, this.m_sMapName, this.m_nCurrX, this.m_nCurrY, QuestActionInfo.sParam1, QuestActionInfo.sParam2, QuestActionInfo.sParam3, QuestActionInfo.sParam4, QuestActionInfo.sParam5, QuestActionInfo.sParam6);
            M2Share.MainOutMessage(sMsg);
            RememberScriptErrorContext(
                PlayObject,
                "ACT",
                sCmd,
                sErrMsg,
                QuestActionInfo.sParam1,
                QuestActionInfo.sParam2,
                QuestActionInfo.sParam3,
                QuestActionInfo.sParam4,
                QuestActionInfo.sParam5,
                QuestActionInfo.sParam6,
                QuestActionInfo.sParam7,
                QuestActionInfo.sParam8,
                QuestActionInfo.sParam9);
        }

        private void ScriptConditionError(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, string sCmd)
        {
            string sMsg = "Cmd:" + sCmd + " NPC名称:" + this.m_sCharName + " 地图:" + this.m_sMapName + " 座标:" + this.m_nCurrX + ':' + this.m_nCurrY + " 参数1:" + QuestConditionInfo.sParam1 + " 参数2:" + QuestConditionInfo.sParam2 + " 参数3:" + QuestConditionInfo.sParam3 + " 参数4:" + QuestConditionInfo.sParam4 + " 参数5:" + QuestConditionInfo.sParam5 + " 参数6:" + QuestConditionInfo.sParam6 + " 参数7:" + QuestConditionInfo.sParam7 + " 参数8:" + QuestConditionInfo.sParam8;
            M2Share.MainOutMessage("[脚本参数不正确] " + sMsg);
            RememberScriptErrorContext(
                PlayObject,
                "IF",
                sCmd,
                string.Empty,
                QuestConditionInfo.sParam1,
                QuestConditionInfo.sParam2,
                QuestConditionInfo.sParam3,
                QuestConditionInfo.sParam4,
                QuestConditionInfo.sParam5,
                QuestConditionInfo.sParam6,
                QuestConditionInfo.sParam7,
                QuestConditionInfo.sParam8);
        }

        private void ScriptReferenceNoBusinessAction(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo, string sCmd)
        {
            var commandName = string.IsNullOrWhiteSpace(QuestActionInfo.CommandName) ? sCmd : QuestActionInfo.CommandName;
            if (!RememberScriptCompatibilityLog("ACT-NOBUSINESS", commandName))
            {
                return;
            }

            string sMsg = "Cmd:" + commandName + " NPC名称:" + this.m_sCharName + " 地图:" + this.m_sMapName + " 座标:" + this.m_nCurrX + ':' + this.m_nCurrY;
            M2Share.MainOutMessage("[脚本参考无业务语义] 参考 no-op，当前保持空动作且不计入迁移缺口 " + sMsg);
        }

        private bool RememberScriptCompatibilityLog(string kind, string commandName)
        {
            var key = kind + '|' + (commandName ?? string.Empty) + '|' + this.m_sCharName + '|' + this.m_sMapName + '|' + this.m_nCurrX + '|' + this.m_nCurrY;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(ScriptCompatibilityLogLock, 25, "GameSvr/Npcs/NormNpc.cs :: ScriptCompatibilityLogLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return ScriptCompatibilityLogKeys.Add(key);
                }
            }
        }

        private void RememberScriptErrorContext(TPlayObject PlayObject, string kind, string commandName, string message, params string[] parameters)
        {
            var key = BuildScriptErrorContextKey(PlayObject);
            if (string.IsNullOrWhiteSpace(key))
            {
                return;
            }

            var context = new ScriptErrorContext
            {
                Kind = (kind ?? string.Empty).Trim(),
                CommandName = (commandName ?? string.Empty).Trim(),
                Message = (message ?? string.Empty).Trim(),
                NpcName = m_sCharName ?? string.Empty,
                MapName = m_sMapName ?? string.Empty,
                X = m_nCurrX,
                Y = m_nCurrY,
                Tick = HUtil32.GetTickCount(),
                Parameters = parameters?.Where(static value => !string.IsNullOrWhiteSpace(value)).Select(static value => value.Trim()).ToArray()
                    ?? Array.Empty<string>()
            };

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(ScriptErrorContextLock, 26, "GameSvr/Npcs/NormNpc.cs :: ScriptErrorContextLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    ScriptErrorContexts[key] = context;
                }
            }
        }

        private bool TryGetScriptErrorContext(TPlayObject PlayObject, string selector, out ScriptErrorContext context)
        {
            context = null;
            var key = BuildScriptErrorContextKey(PlayObject);
            if (string.IsNullOrWhiteSpace(key))
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(ScriptErrorContextLock, 26, "GameSvr/Npcs/NormNpc.cs :: ScriptErrorContextLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!ScriptErrorContexts.TryGetValue(key, out context))
                    {
                        return false;
                    }

                    if (IsScriptErrorContextExpired(context))
                    {
                        ScriptErrorContexts.Remove(key);
                        context = null;
                        return false;
                    }

                    if (!ScriptErrorContextMatches(context, selector))
                    {
                        return false;
                    }

                    return true;
                }
            }
        }

        private void ClearScriptErrorContext(TPlayObject PlayObject)
        {
            var key = BuildScriptErrorContextKey(PlayObject);
            if (string.IsNullOrWhiteSpace(key))
            {
                return;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(ScriptErrorContextLock, 26, "GameSvr/Npcs/NormNpc.cs :: ScriptErrorContextLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    ScriptErrorContexts.Remove(key);
                }
            }
        }

        private static bool ScriptErrorContextMatches(ScriptErrorContext context, string selector)
        {
            selector = (selector ?? string.Empty).Trim();
            return string.IsNullOrWhiteSpace(selector)
                || selector == "*"
                || selector.Equals("ALL", StringComparison.OrdinalIgnoreCase)
                || selector.Equals("ERROR", StringComparison.OrdinalIgnoreCase)
                || selector.Equals(context.Kind, StringComparison.OrdinalIgnoreCase)
                || selector.Equals(context.CommandName, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsScriptErrorContextExpired(ScriptErrorContext context)
        {
            if (context == null)
            {
                return true;
            }

            return unchecked(HUtil32.GetTickCount() - context.Tick) > ScriptErrorContextTimeout;
        }

        private static string BuildScriptErrorContextKey(TPlayObject PlayObject)
        {
            return PlayObject?.m_sCharName?.Trim() ?? string.Empty;
        }

        private sealed class ScriptErrorContext
        {
            public string Kind { get; set; } = string.Empty;
            public string CommandName { get; set; } = string.Empty;
            public string Message { get; set; } = string.Empty;
            public string NpcName { get; set; } = string.Empty;
            public string MapName { get; set; } = string.Empty;
            public int X { get; set; }
            public int Y { get; set; }
            public int Tick { get; set; }
            public string[] Parameters { get; set; } = Array.Empty<string>();

            public string ToScriptText()
            {
                var text = string.IsNullOrWhiteSpace(Message)
                    ? Kind + ":" + CommandName
                    : Kind + ":" + CommandName + ":" + Message;
                if (Parameters != null && Parameters.Length > 0)
                {
                    text += " [" + string.Join(",", Parameters) + "]";
                }

                return text;
            }
        }

        protected void SendMsgToUser(TPlayObject PlayObject, string sMsg)
        {
            PlayObject.SendMsg(this, Grobal2.RM_MERCHANTSAY, 0, 0, 0, 0, this.m_sCharName + '/' + sMsg);
        }

        public void SendSayMsg(string sText)
        {
            ProcessSayMsg(sText);
        }

        protected string ReplaceVariableText(string sMsg, string sStr, string sText)
        {
            return NpcTextReplaceHelper.ReplaceFirstIgnoreCase(sMsg, sStr, sText);
        }

        protected static string GetCastleDoorStateText(TUserCastle castle)
        {
            if (castle == null)
            {
                return "????";
            }

            return castle.GetMainDoorRuntimeState() switch
            {
                CastleDoorRuntimeState.Destroyed => "destroyed",
                CastleDoorRuntimeState.Opened => "opened",
                CastleDoorRuntimeState.Closed => "closed",
                _ => "????"
            };
        }

        protected static string GetCastleGetDaysText(TUserCastle castle)
        {
            return castle != null ? HUtil32.GetDayCount(DateTime.Now, castle.ChangeDate).ToString() : "????";
        }

        protected static string GetCastleGoldText(TUserCastle castle)
        {
            return castle != null ? castle.TotalGold.ToString() : "????";
        }

        protected static string GetCastleNameText(TUserCastle castle)
        {
            return castle != null ? castle.m_sName : "????";
        }

        protected static string GetCastleOwnerGuildText(TUserCastle castle)
        {
            if (castle == null)
            {
                return "????";
            }

            return string.IsNullOrEmpty(castle.OwnerGuildName) ? "游戏管理" : castle.OwnerGuildName;
        }

        protected static string GetCastleLordText(TUserCastle castle)
        {
            if (castle == null)
            {
                return "????";
            }

            Association ownerGuild = castle.MasterGuild;
            return ownerGuild != null ? ownerGuild.GetChiefName() : "管理员";
        }

        protected TUserCastle GetCastleWarDateContext()
        {
            if (m_Castle == null)
            {
                m_Castle = M2Share.CastleManager?.GetCastle(0);
            }

            return m_Castle;
        }

        protected static string GetCastleWarDateText(TUserCastle castle, out bool replaceVariableOnly)
        {
            replaceVariableOnly = true;
            if (castle == null)
            {
                return "????";
            }

            if (castle.IsUnderWar)
            {
                replaceVariableOnly = false;
                return "正在攻城当中.\\ \\<返回/@main>";
            }

            var warDateText = castle.GetWarDate();
            if (!string.IsNullOrEmpty(warDateText))
            {
                return warDateText;
            }

            replaceVariableOnly = false;
            return "暂时没有行会攻城 .\\ \\<返回/@main>";
        }

        protected static string GetCastleWarDateText(TUserCastle castle)
        {
            return GetCastleWarDateText(castle, out _);
        }

        protected static string GetCastleWarLastDateText(TUserCastle castle)
        {
            return castle != null ? castle.WarDate.ToString("yyyy-MM-dd HH:mm:ss") : "????";
        }

        protected static string GetCastleListOfWarText(TUserCastle castle, out bool replaceVariableOnly)
        {
            replaceVariableOnly = true;
            if (castle == null)
            {
                return "????";
            }

            var listOfWarText = castle.GetAttackWarList();
            if (!string.IsNullOrEmpty(listOfWarText))
            {
                return listOfWarText;
            }

            replaceVariableOnly = false;
            return "暂时没有行会攻城 .\\ \\<返回/@main>";
        }

        protected static string GetCastleListOfWarText(TUserCastle castle)
        {
            return GetCastleListOfWarText(castle, out _);
        }

        private static bool TryGetConstScriptVariableValue(string sVariable, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;

            var variableName = (sVariable ?? string.Empty).Trim();
            if (variableName.Length > 2 && variableName[0] == '<' && variableName[^1] == '>')
            {
                variableName = variableName[1..^1].Trim();
            }

            const string prefix = "$CONST(";
            if (!variableName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || !variableName.EndsWith(")", StringComparison.Ordinal))
            {
                return false;
            }

            sValue = variableName[prefix.Length..^1].Trim();
            if (int.TryParse(sValue, out nValue))
            {
                nDataType = 1;
            }
            else
            {
                nDataType = 0;
            }

            return true;
        }

        private bool TryGetReferenceVariableValue(TPlayObject PlayObject, string sVariable, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;

            var normalizedVariableName = NormalizeReferenceVariableName(sVariable);
            if (TryGetScriptParameterReferenceVariableValue(PlayObject, normalizedVariableName, out sValue, out nValue, out nDataType))
            {
                return true;
            }

            if (TryGetCustomCommandParameterReferenceVariableValue(PlayObject, normalizedVariableName, out sValue, out nValue, out nDataType))
            {
                return true;
            }

            if (TryGetNationReferenceVariableValue(PlayObject, normalizedVariableName, out sValue, out nValue, out nDataType))
            {
                return true;
            }

            if (TryGetQuestFlagReferenceVariableValue(PlayObject, normalizedVariableName, out sValue, out nValue, out nDataType))
            {
                return true;
            }

            if (TryGetScopedDynamicReferenceVariableValue(PlayObject, normalizedVariableName, out sValue, out nValue, out nDataType))
            {
                return true;
            }

            if (TryGetCurrentObjectReferenceVariableValue(PlayObject, normalizedVariableName, out sValue, out nValue, out nDataType))
            {
                return true;
            }

            if (TryGetStoneUpgradeScriptVariableValue(PlayObject, normalizedVariableName, out sValue, out nValue, out nDataType))
            {
                return true;
            }

            if (TryGetGodBlessItemReferenceVariableValue(PlayObject, normalizedVariableName, out sValue, out nValue, out nDataType))
            {
                return true;
            }

            switch (normalizedVariableName)
            {
                case "$GUILDMEMBERMAXLIMIT":
                case "$160":
                    nValue = M2Share.g_Config.nGuildMemberMaxLimit;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$DEALGOLDPLAY":
                case "$161":
                    sValue = GetDealGoldPlayerName(PlayObject);
                    nDataType = 0;
                    return true;
                case "$SHOWITEM":
                case "$162":
                    sValue = GetFoundryShowItemText(PlayObject);
                    nDataType = 0;
                    return true;
                case "$GAMEDIAMOND":
                case "$132":
                    nValue = PlayObject?.m_nGameGold ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$GAMEGIRD":
                case "$GAMEGOLDEX":
                case "$133":
                    nValue = PlayObject?.m_nGamePoint ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$GAMEGLORY":
                case "$163":
                    nValue = PlayObject?.m_nPayMentPoint ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$COMBATPOWER":
                    nValue = GetScriptCombatPower(PlayObject?.m_WAbil ?? PlayObject?.m_Abil, PlayObject?.m_btReLevel ?? 0);
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_MPC:
                    nValue = PlayObject?.m_WAbil?.MP ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_MAXMPC:
                    nValue = PlayObject?.m_WAbil?.MaxMP ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_SUCKDAMAGE:
                case "$176":
                    nValue = Math.Max(0, PlayObject?.m_nScriptSuckDamage ?? 0);
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$CURRRTARGETNAME":
                case "$164":
                    sValue = GetCurrentTargetName(PlayObject);
                    nDataType = 0;
                    return true;
                case "$CURRRTARGETFULLNAME":
                    sValue = GetCurrentTargetFullName(PlayObject);
                    nDataType = 0;
                    return true;
                case "$ATTACKMONSTER_NAME":
                    sValue = GetCurrentTargetName(PlayObject);
                    nDataType = 0;
                    return true;
                case "$ATTACKMONSTER_NAMEEX":
                    sValue = GetCurrentTargetFullName(PlayObject);
                    nDataType = 0;
                    return true;
                case "$ATTACKMONSTER_MAXHP":
                    nValue = GetCurrentTargetObject(PlayObject)?.m_WAbil?.MaxHP ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$ATTACKMONSTER_X":
                    nValue = GetCurrentTargetObject(PlayObject)?.m_nCurrX ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$ATTACKMONSTER_Y":
                    nValue = GetCurrentTargetObject(PlayObject)?.m_nCurrY ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$CURITEMNAME" when PlayObject?.m_boDropItemScriptContext == true:
                    sValue = PlayObject.m_sScriptDropItemName ?? string.Empty;
                    nDataType = 0;
                    return true;
                case "$CURUSERNAME" when PlayObject?.m_boExitGuildScriptContext == true:
                    sValue = PlayObject.m_sScriptExitGuildMemberName ?? string.Empty;
                    nDataType = 0;
                    return true;
                case "$JOINGUILDHUMAN" when PlayObject?.m_boJoinGuildScriptContext == true:
                    sValue = PlayObject.m_sScriptJoinGuildMemberName ?? string.Empty;
                    nDataType = 0;
                    return true;
                case "$OLDMONEY" when PlayObject?.m_boGoldChangeScriptContext == true:
                    nValue = PlayObject.m_nScriptOldMoney;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$NEWMONEY" when PlayObject?.m_boGoldChangeScriptContext == true:
                    nValue = PlayObject.m_nScriptNewMoney;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$CURUSERNAME" when PlayObject?.m_boQueryUserStateScriptContext == true
                    && !string.IsNullOrEmpty(PlayObject.m_sScriptQueryUserStateViewerName):
                    sValue = PlayObject.m_sScriptQueryUserStateViewerName;
                    nDataType = 0;
                    return true;
                case SctiptDef.sVAR_CURUSERNAME when PlayObject?.m_boUserShopItemScriptContext == true:
                    sValue = PlayObject.m_sScriptUserShopCurUserName ?? string.Empty;
                    nDataType = 0;
                    return true;
                case SctiptDef.sVAR_USERSHOPNAME when PlayObject?.m_boUserShopItemScriptContext == true:
                    sValue = PlayObject.m_sScriptUserShopName ?? string.Empty;
                    nDataType = 0;
                    return true;
                case SctiptDef.sVAR_USERSHOPNAME when PlayObject?.m_boMyShopScriptContext == true:
                    sValue = PlayObject.m_sScriptMyShopName ?? string.Empty;
                    nDataType = 0;
                    return true;
                case "$USERSTATENAME" when PlayObject?.m_boQueryUserStateScriptContext == true:
                    sValue = PlayObject.m_sScriptQueryUserStateName ?? string.Empty;
                    nDataType = 0;
                    return true;
                case SctiptDef.sVAR_PICKDROPITEM:
                case SctiptDef.sVAR_PICKDROPITEMNAME:
                    return TryGetPickDropItemVariableValue(PlayObject, out sValue, out nValue, out nDataType);
                case SctiptDef.sVAR_CURTARGETMASTERNAME:
                    sValue = GetCurrentTargetMasterName(PlayObject);
                    nDataType = 0;
                    return true;
                case SctiptDef.sVAR_USERALLNAME:
                    sValue = PlayObject?.GetShowName() ?? string.Empty;
                    nDataType = 0;
                    return true;
                case SctiptDef.sVAR_USERID:
                    sValue = PlayObject?.m_sUserID ?? string.Empty;
                    nDataType = 0;
                    return true;
                case SctiptDef.sVAR_ACCOUNTUSERNAME:
                case "$177":
                case SctiptDef.sVAR_ANSWER1:
                case "$178":
                case SctiptDef.sVAR_ANSWER2:
                case "$179":
                case SctiptDef.sVAR_BIRTHDAY:
                case "$180":
                case SctiptDef.sVAR_EMAIL:
                case "$181":
                case SctiptDef.sVAR_IDCARD:
                case "$182":
                case SctiptDef.sVAR_MOBILEPHONE:
                case "$183":
                case SctiptDef.sVAR_PASSWORD:
                case "$184":
                case SctiptDef.sVAR_QUIZ1:
                case "$185":
                case SctiptDef.sVAR_QUIZ2:
                case "$186":
                    return TryGetAccountProfileVariableValue(PlayObject, normalizedVariableName, out sValue, out nValue, out nDataType);
                case "$GETEXP":
                case "$165":
                    nValue = PlayObject?.m_nLastGetExp ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$REVIVALTIME":
                case "$166":
                    nValue = HUtil32._MAX(M2Share.g_Config.dwRevivalTime, 0) / 1000;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$RECALLREMAININGTIME":
                    nValue = GetTimeRecallRemainingSeconds(PlayObject);
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$SLAVECOUNT":
                    nValue = PlayObject?.m_SlaveList?.Count ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_DEARNAME:
                    sValue = PlayObject?.m_sDearName ?? string.Empty;
                    nDataType = 0;
                    return true;
                case SctiptDef.sVAR_ATTACKSPEED:
                    nValue = PlayObject?.GetCurrentAttackSpeedValue() ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_LUCK:
                    nValue = PlayObject?.m_nLuck ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_HEALTHRECOVER:
                    nValue = PlayObject?.m_nHealthRecover ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_SPELLRECOVER:
                    nValue = PlayObject?.m_nSpellRecover ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_POISONRECOVER:
                    nValue = PlayObject?.m_nPoisonRecover ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_ANTIMAGIC:
                    nValue = PlayObject?.m_nAntiMagic ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_ANTIPOISON:
                    nValue = PlayObject?.m_btAntiPoison ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_ARC:
                case SctiptDef.sVAR_MAXARC:
                    nValue = PlayObject?.m_btHitPoint ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_ASC:
                case SctiptDef.sVAR_MAXASC:
                    nValue = PlayObject?.m_btSpeedPoint ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_HORSE:
                    nValue = PlayObject?.m_btHorseType ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_SHIELD:
                    nValue = IsScriptMagicShieldOpen(PlayObject) ? 1 : 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_KILLMONBURSTRATE:
                    nValue = PlayObject?.m_nKillMonBurstRate ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_KILLMONBURSTRATETIME:
                    nValue = PlayObject?.m_dwKillMonBurstRateTime ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_POWERRATE:
                    nValue = PlayObject?.m_nPowerRate ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_POWERRATETIME:
                    nValue = PlayObject?.m_dwPowerRateTime ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_ATTACKMONPOWERRATE:
                    nValue = PlayObject?.m_nAttackMonPowerRate ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_ATTACKMONPOWERRATETIME:
                    nValue = PlayObject?.m_dwAttackMonPowerRateTime ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$CLIENTHEIGHT":
                    nValue = PlayObject?.m_nClientHeight ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$CLIENTWIDTH":
                    nValue = PlayObject?.m_nClientWidth ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$MOUSEX":
                    nValue = PlayObject?.GetScriptMouseMapX() ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$MOUSEY":
                    nValue = PlayObject?.GetScriptMouseMapY() ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$CLIENTBUILDVER":
                    nValue = PlayObject?.m_nSoftVersionDateEx ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$GAMEPROMOTIONFLAG":
                    nValue = PlayObject?.m_nClientFlagMode ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$G_DRESS":
                    sValue = GetUseItemDisplayName(PlayObject, Grobal2.U_DRESS);
                    nDataType = 0;
                    return true;
                case "$G_WEAPON":
                    sValue = GetUseItemDisplayName(PlayObject, Grobal2.U_WEAPON);
                    nDataType = 0;
                    return true;
                case "$G_RIGHTHAND":
                    sValue = GetUseItemDisplayName(PlayObject, Grobal2.U_RIGHTHAND);
                    nDataType = 0;
                    return true;
                case "$G_HAT":
                case "$G_HELMET":
                    sValue = GetUseItemDisplayName(PlayObject, Grobal2.U_HELMET);
                    nDataType = 0;
                    return true;
                case "$G_NECKLACE":
                    sValue = GetUseItemDisplayName(PlayObject, Grobal2.U_NECKLACE);
                    nDataType = 0;
                    return true;
                case "$G_RING_R":
                    sValue = GetUseItemDisplayName(PlayObject, Grobal2.U_RINGR);
                    nDataType = 0;
                    return true;
                case "$G_RING_L":
                    sValue = GetUseItemDisplayName(PlayObject, Grobal2.U_RINGL);
                    nDataType = 0;
                    return true;
                case "$G_ARMRING_R":
                    sValue = GetUseItemDisplayName(PlayObject, Grobal2.U_ARMRINGR);
                    nDataType = 0;
                    return true;
                case "$G_ARMRING_L":
                    sValue = GetUseItemDisplayName(PlayObject, Grobal2.U_ARMRINGL);
                    nDataType = 0;
                    return true;
                case "$G_BUJUK":
                    sValue = GetUseItemDisplayName(PlayObject, Grobal2.U_BUJUK);
                    nDataType = 0;
                    return true;
                case "$G_BELT":
                    sValue = GetUseItemDisplayName(PlayObject, Grobal2.U_BELT);
                    nDataType = 0;
                    return true;
                case "$G_BOOTS":
                    sValue = GetUseItemDisplayName(PlayObject, Grobal2.U_BOOTS);
                    nDataType = 0;
                    return true;
                case "$G_CHARM":
                    sValue = GetUseItemDisplayName(PlayObject, Grobal2.U_CHARM);
                    nDataType = 0;
                    return true;
                case "$G_DRUM":
                    sValue = GetExtendedEquipItemDisplayName(PlayObject, TPlayObject.ScriptExtendedEquipSlotDrum);
                    nDataType = 0;
                    return true;
                case "$G_HORSE":
                    sValue = GetExtendedEquipItemDisplayName(PlayObject, TPlayObject.ScriptExtendedEquipSlotHorse);
                    nDataType = 0;
                    return true;
                case "$G_JADE":
                    sValue = GetExtendedEquipItemDisplayName(PlayObject, TPlayObject.ScriptExtendedEquipSlotJade);
                    nDataType = 0;
                    return true;
                case "$G_SHIELD":
                    sValue = GetExtendedEquipItemDisplayName(PlayObject, TPlayObject.ScriptExtendedEquipSlotShield);
                    nDataType = 0;
                    return true;
                case "$G_FASHIONARMRINGL":
                    sValue = GetExtendedEquipItemDisplayName(PlayObject, TPlayObject.ScriptExtendedEquipSlotFashionArmRingL);
                    nDataType = 0;
                    return true;
                case "$G_FASHIONARMRINGR":
                    sValue = GetExtendedEquipItemDisplayName(PlayObject, TPlayObject.ScriptExtendedEquipSlotFashionArmRingR);
                    nDataType = 0;
                    return true;
                case "$G_FASHIONBELT":
                    sValue = GetExtendedEquipItemDisplayName(PlayObject, TPlayObject.ScriptExtendedEquipSlotFashionBelt);
                    nDataType = 0;
                    return true;
                case "$G_FASHIONBOOTS":
                    sValue = GetExtendedEquipItemDisplayName(PlayObject, TPlayObject.ScriptExtendedEquipSlotFashionBoots);
                    nDataType = 0;
                    return true;
                case "$G_FASHIONCHARM":
                    sValue = GetExtendedEquipItemDisplayName(PlayObject, TPlayObject.ScriptExtendedEquipSlotFashionCharm);
                    nDataType = 0;
                    return true;
                case "$G_FASHIONDRESS":
                    sValue = GetExtendedEquipItemDisplayName(PlayObject, TPlayObject.ScriptExtendedEquipSlotFashionDress);
                    nDataType = 0;
                    return true;
                case "$G_FASHIONHELMET":
                    sValue = GetExtendedEquipItemDisplayName(PlayObject, TPlayObject.ScriptExtendedEquipSlotFashionHelmet);
                    nDataType = 0;
                    return true;
                case "$G_FASHIONNECKLACE":
                    sValue = GetExtendedEquipItemDisplayName(PlayObject, TPlayObject.ScriptExtendedEquipSlotFashionNecklace);
                    nDataType = 0;
                    return true;
                case "$G_FASHIONRIGHTHAND":
                    sValue = GetExtendedEquipItemDisplayName(PlayObject, TPlayObject.ScriptExtendedEquipSlotFashionRightHand);
                    nDataType = 0;
                    return true;
                case "$G_FASHIONRINGL":
                    sValue = GetExtendedEquipItemDisplayName(PlayObject, TPlayObject.ScriptExtendedEquipSlotFashionRingL);
                    nDataType = 0;
                    return true;
                case "$G_FASHIONRINGR":
                    sValue = GetExtendedEquipItemDisplayName(PlayObject, TPlayObject.ScriptExtendedEquipSlotFashionRingR);
                    nDataType = 0;
                    return true;
                case "$G_FASHIONWEAPON":
                    sValue = GetExtendedEquipItemDisplayName(PlayObject, TPlayObject.ScriptExtendedEquipSlotFashionWeapon);
                    nDataType = 0;
                    return true;
                case "$ESCORTMAPNAME":
                    sValue = GetEscortMapName(PlayObject);
                    nDataType = 0;
                    return true;
                case "$ESCORTNAME":
                    sValue = GetEscortName(PlayObject);
                    nDataType = 0;
                    return true;
                case "$ESCORTX":
                    if (ScriptEscortRuntimeService.TryGetCurrentEscort(PlayObject, out var escortXState))
                    {
                        nValue = escortXState.X;
                        sValue = nValue.ToString();
                        nDataType = 1;
                    }
                    else
                    {
                        sValue = string.Empty;
                        nDataType = 0;
                    }
                    return true;
                case "$ESCORTY":
                    if (ScriptEscortRuntimeService.TryGetCurrentEscort(PlayObject, out var escortYState))
                    {
                        nValue = escortYState.Y;
                        sValue = nValue.ToString();
                        nDataType = 1;
                    }
                    else
                    {
                        sValue = string.Empty;
                        nDataType = 0;
                    }
                    return true;
                case "$NPCREBORNCOUNT":
                    nValue = PlayObject?.GetScriptRebornRemainingCount() ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$TRIGGERNPCREBORNCOUNT":
                    nValue = PlayObject?.GetScriptRebornTriggerCount() ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$CURRRUSEMAGICID":
                case SctiptDef.sVAR_MAGICID:
                case "$167":
                case "$175":
                    nValue = PlayObject?.m_nCurrUseMagicId ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$DATETIME":
                case "$21":
                    sValue = FormatScriptDateTime(DateTime.Now);
                    nDataType = 0;
                    return true;
                case "$TIME":
                    sValue = DateTime.Now.ToString("HH:mm:ss");
                    nDataType = 0;
                    return true;
                case SctiptDef.sVAR_MAPTITLE:
                case "$174":
                    sValue = GetMapTitleText(PlayObject);
                    nDataType = 0;
                    return true;
                case SctiptDef.sVAR_STATSERVERTIME:
                    sValue = FormatScriptDateTime(M2Share.g_ServerStartTime);
                    nDataType = 0;
                    return true;
                case SctiptDef.sVAR_RUNDATETIME:
                    nValue = GetServerRunHours();
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$LOGINTIME":
                case "$48":
                    sValue = FormatScriptDateTime(PlayObject?.m_dLogonTime ?? default);
                    nDataType = 0;
                    return true;
                case "$LOGINLONG":
                case "$49":
                    nValue = GetLoginLongMinutes(PlayObject);
                    sValue = nValue + "分钟";
                    nDataType = 1;
                    return true;
                case "$KILLMONNAME":
                case "$KILLMONNAMEEX":
                    sValue = PlayObject?.LastKillMonName ?? string.Empty;
                    nDataType = 0;
                    return true;
                case "$KILLMONX":
                    nValue = PlayObject?.LastKillMonX ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$KILLMONY":
                    nValue = PlayObject?.LastKillMonY ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$DIESLAVENAME":
                    sValue = PlayObject?.LastKillSlaveName ?? string.Empty;
                    nDataType = 0;
                    return true;
                case "$SCATTERITEMNAME":
                case "$168":
                    sValue = PlayObject?.m_sScatterItemName ?? string.Empty;
                    nDataType = 0;
                    return true;
                case "$SCATTERITEMOWNERNAME":
                case "$169":
                    sValue = PlayObject?.m_sScatterItemOwnerName ?? string.Empty;
                    nDataType = 0;
                    return true;
                case "$SCATTERITEMMAPNAME":
                case "$170":
                    sValue = PlayObject?.m_sScatterItemMapName ?? string.Empty;
                    nDataType = 0;
                    return true;
                case "$SCATTERITEMMAPDESC":
                case "$171":
                    sValue = PlayObject?.m_sScatterItemMapDesc ?? string.Empty;
                    nDataType = 0;
                    return true;
                case "$SCATTERITEMX":
                case "$172":
                    nValue = PlayObject?.m_nScatterItemX ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$SCATTERITEMY":
                case "$173":
                    nValue = PlayObject?.m_nScatterItemY ?? 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
            }

            return false;
        }

        private bool TryGetNationReferenceVariableValue(TPlayObject PlayObject, string normalizedVariableName, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;

            var nationId = PlayObject?.GetScriptNationId() ?? 0;
            switch (normalizedVariableName)
            {
                case "$NATION":
                    nValue = nationId;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$NATIONNAME":
                    sValue = nationId > 0 ? M2Share.RuntimeServices.Nations.GetNationName(nationId) : string.Empty;
                    nDataType = 0;
                    return true;
                case "$NATIONPEOPLE":
                    nValue = nationId > 0 ? M2Share.RuntimeServices.Nations.GetNationPeopleCount(nationId) : 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case "$NATIONGOLD":
                    return TryGetNationValueReference(nationId, 0, out sValue, out nValue, out nDataType);
                case "$NATIONBUILDING":
                    return TryGetNationValueReference(nationId, 1, out sValue, out nValue, out nDataType);
                case "$NATIONARM":
                    return TryGetNationValueReference(nationId, 2, out sValue, out nValue, out nDataType);
                case "$NATIONECONOMY":
                    return TryGetNationValueReference(nationId, 3, out sValue, out nValue, out nDataType);
                case "$NATIONPOLITICS":
                    return TryGetNationValueReference(nationId, 4, out sValue, out nValue, out nDataType);
                case "$NATIONCONTRIBUTION":
                    return TryGetNationValueReference(nationId, 5, out sValue, out nValue, out nDataType);
                case "$NATIONMAPS":
                    return TryGetNationValueReference(nationId, 6, out sValue, out nValue, out nDataType);
                default:
                    return false;
            }
        }

        private bool TryGetQuestFlagReferenceVariableValue(TPlayObject PlayObject, string normalizedVariableName, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;

            const string prefix = "$FLAG(";
            if (string.IsNullOrWhiteSpace(normalizedVariableName)
                || !normalizedVariableName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                || !normalizedVariableName.EndsWith(")", StringComparison.Ordinal))
            {
                return false;
            }

            var flagExpression = normalizedVariableName[prefix.Length..^1].Trim();
            if (!TryResolveQuestFlagIndex(PlayObject, flagExpression, out var flagIndex))
            {
                return false;
            }

            nValue = PlayObject?.GetQuestFalgStatus(flagIndex) ?? 0;
            sValue = nValue.ToString();
            nDataType = 1;
            return true;
        }

        private string ReplaceQuestFlagVariableText(TPlayObject PlayObject, string sMsg)
        {
            if (string.IsNullOrEmpty(sMsg))
            {
                return sMsg;
            }

            const string prefix = "<$FLAG(";
            var searchIndex = 0;
            while (searchIndex < sMsg.Length)
            {
                var startIndex = sMsg.IndexOf(prefix, searchIndex, StringComparison.OrdinalIgnoreCase);
                if (startIndex < 0)
                {
                    break;
                }

                var argumentStart = startIndex + prefix.Length;
                if (!TryFindQuestFlagVariableEnd(sMsg, argumentStart, out var closeParenIndex))
                {
                    searchIndex = argumentStart;
                    continue;
                }

                var flagExpression = sMsg[argumentStart..closeParenIndex].Trim();
                if (!TryResolveQuestFlagIndex(PlayObject, flagExpression, out var flagIndex))
                {
                    searchIndex = closeParenIndex + 2;
                    continue;
                }

                var replacement = (PlayObject?.GetQuestFalgStatus(flagIndex) ?? 0).ToString();
                var tokenLength = closeParenIndex + 2 - startIndex;
                sMsg = sMsg[..startIndex] + replacement + sMsg[(startIndex + tokenLength)..];
                searchIndex = startIndex + replacement.Length;
            }

            return sMsg;
        }

        private static bool TryFindQuestFlagVariableEnd(string text, int argumentStart, out int closeParenIndex)
        {
            closeParenIndex = -1;
            var angleDepth = 0;
            for (var index = argumentStart; index < text.Length; index++)
            {
                var ch = text[index];
                if (ch == '<')
                {
                    angleDepth++;
                    continue;
                }

                if (ch == '>' && angleDepth > 0)
                {
                    angleDepth--;
                    continue;
                }

                if (ch == ')' && angleDepth == 0 && index + 1 < text.Length && text[index + 1] == '>')
                {
                    closeParenIndex = index;
                    return true;
                }
            }

            return false;
        }

        private static bool TryExtractQuestFlagVariableName(string text, out string variableName)
        {
            variableName = string.Empty;
            var trimmed = text?.Trim() ?? string.Empty;
            const string prefix = "<$FLAG(";
            if (!trimmed.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                || !TryFindQuestFlagVariableEnd(trimmed, prefix.Length, out var closeParenIndex)
                || closeParenIndex + 2 != trimmed.Length)
            {
                return false;
            }

            variableName = trimmed[1..^1];
            return true;
        }

        private bool TryResolveQuestFlagIndex(TPlayObject PlayObject, string flagExpression, out int flagIndex)
        {
            flagIndex = 0;
            var resolvedExpression = GetLineVariableText(PlayObject, flagExpression ?? string.Empty).Trim();
            if (!HUtil32.IsStringNumber(resolvedExpression))
            {
                return false;
            }

            flagIndex = HUtil32.Str_ToInt(resolvedExpression, 0);
            return true;
        }

        private bool TryGetNationValueReference(int nationId, int valueIndex, out string sValue, out int nValue, out int nDataType)
        {
            nValue = nationId > 0 ? M2Share.RuntimeServices.Nations.GetNationValue(nationId, valueIndex) : 0;
            sValue = nValue.ToString();
            nDataType = 1;
            return true;
        }

        private bool TryGetStoneUpgradeScriptVariableValue(TPlayObject PlayObject, string normalizedVariableName, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = 0;

            if (!TryGetStoneUpgradeScriptFieldName(normalizedVariableName, out var fieldName))
            {
                return false;
            }

            TryGetStoneUpgradeItemByPosition(PlayObject, 0, out var userItem);
            return TryGetScriptItemFieldValue(userItem, fieldName, out sValue, out nValue, out nDataType);
        }

        private static bool TryGetStoneUpgradeScriptFieldName(string normalizedVariableName, out string fieldName)
        {
            fieldName = string.Empty;
            switch (normalizedVariableName)
            {
                case SctiptDef.sVAR_STONEUPGRADE_DURA:
                    fieldName = "DURA";
                    return true;
                case SctiptDef.sVAR_STONEUPGRADE_DURAMAX:
                    fieldName = "DURAMAX";
                    return true;
                case SctiptDef.sVAR_STONEUPGRADE_NAME:
                    fieldName = "NAME";
                    return true;
                case SctiptDef.sVAR_STONEUPGRADE_STDMODE:
                    fieldName = "STDMODE";
                    return true;
                case SctiptDef.sVAR_STONEUPGRADE_UPGCOUNT:
                    fieldName = "UPGRADECOUNT";
                    return true;
                default:
                    return false;
            }
        }

        private string NormalizeReferenceVariableName(string sVariable)
        {
            if (string.IsNullOrWhiteSpace(sVariable))
            {
                return string.Empty;
            }

            var variableName = sVariable.Trim();
            if (variableName.Length > 2 && variableName[0] == '<' && variableName[variableName.Length - 1] == '>')
            {
                variableName = variableName.Substring(1, variableName.Length - 2).Trim();
            }

            return variableName.ToUpperInvariant();
        }

        private static string FormatScriptDateTime(DateTime dateTime)
        {
            return dateTime.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static int GetServerRunHours()
        {
            return Math.Max(0, HUtil32.GetTickCount() - M2Share.g_dwStartTick) / 3600000;
        }

        private static int GetTimeRecallRemainingSeconds(TPlayObject PlayObject)
        {
            if (PlayObject?.m_boTimeRecall != true)
            {
                return 0;
            }

            var remainingMilliseconds = Math.Max(0, unchecked(PlayObject.m_dwTimeRecallTick - HUtil32.GetTickCount()));
            return (remainingMilliseconds + 999) / 1000;
        }

        private static bool IsScriptMagicShieldOpen(TPlayObject PlayObject)
        {
            if (PlayObject == null)
            {
                return false;
            }

            if (PlayObject.m_boAbilMagBubbleDefence)
            {
                return true;
            }

            var statusTimes = PlayObject.m_wStatusTimeArr;
            return statusTimes != null
                && Grobal2.STATE_BUBBLEDEFENCEUP >= statusTimes.GetLowerBound(0)
                && Grobal2.STATE_BUBBLEDEFENCEUP <= statusTimes.GetUpperBound(0)
                && statusTimes[Grobal2.STATE_BUBBLEDEFENCEUP] > 0;
        }

        private static int GetLoginLongMinutes(TPlayObject PlayObject)
        {
            return PlayObject == null ? 0 : (HUtil32.GetTickCount() - PlayObject.m_dwLogonTick) / 60000;
        }

        private static string GetMapTitleText(TPlayObject PlayObject)
        {
            if (PlayObject == null)
            {
                return string.Empty;
            }

            var mapActor = GetHeroPickupContextActor(PlayObject) ?? PlayObject;
            var mapDesc = mapActor.m_PEnvir?.sMapDesc;
            if (!string.IsNullOrEmpty(mapDesc))
            {
                return mapDesc;
            }

            return mapActor.m_PEnvir?.sMapName ?? mapActor.m_sMapName ?? string.Empty;
        }

        private static TPlayObject GetHeroPickupContextActor(TPlayObject PlayObject)
        {
            return PlayObject?.m_boHeroPickupItemScriptContext == true
                ? PlayObject.m_ScriptHeroPickupActor
                : null;
        }

        private static string GetCurrentTargetName(TPlayObject PlayObject)
        {
            return M2Share.FilterShowName(GetCurrentTargetFullName(PlayObject));
        }

        private static string GetCurrentTargetFullName(TPlayObject PlayObject)
        {
            return GetCurrentTargetObject(PlayObject)?.m_sCharName ?? "未知";
        }

        private static string GetCurrentTargetMasterName(TPlayObject PlayObject)
        {
            return GetCurrentTargetObject(PlayObject)?.m_Master?.m_sCharName ?? string.Empty;
        }

        private static string GetHumanKillerName(TPlayObject PlayObject, bool requireDeath)
        {
            if (PlayObject == null || (requireDeath && !PlayObject.m_boDeath))
            {
                return "未知";
            }

            var current = PlayObject.m_LastHiter;
            for (var depth = 0; current != null && depth < 8; depth++)
            {
                if (current.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                {
                    return string.IsNullOrEmpty(current.m_sCharName) ? "未知" : current.m_sCharName;
                }

                current = current.m_Master;
            }

            return "未知";
        }

        private static TBaseObject GetCurrentTargetObject(TPlayObject PlayObject)
        {
            return PlayObject?.m_LastHiter ?? PlayObject?.m_TargetCret;
        }

        private static TBaseObject GetCurrentAttackMonsterObject(TPlayObject PlayObject)
        {
            var lastHiter = PlayObject?.m_LastHiter;
            if (IsScriptAttackMonsterTarget(lastHiter))
            {
                return lastHiter;
            }

            var target = PlayObject?.m_TargetCret;
            return IsScriptAttackMonsterTarget(target) ? target : null;
        }

        private static bool IsScriptAttackMonsterTarget(TBaseObject target)
        {
            return target != null
                && !target.m_boDeath
                && !target.m_boGhost
                && target.m_Master == null
                && target.m_btRaceServer >= Grobal2.RC_ANIMAL
                && target.m_btRaceServer != Grobal2.RC_NPC
                && target.m_btRaceServer != Grobal2.RC_PEACENPC
                && target.m_btRaceServer != Grobal2.RC_ARCHERGUARD;
        }

        private static bool TryGetScopedDynamicReferenceVariableValue(
            TPlayObject PlayObject,
            string variableName,
            out string sValue,
            out int nValue,
            out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;

            if (TryExtractScopedDynamicVariableName(variableName, "$HUMAN(", out var humanVarName)
                || TryExtractScopedDynamicVariableName(variableName, "$ACCOUNT(", out humanVarName))
            {
                return TryGetExistingDynamicVarText(
                    PlayObject?.m_DynamicVarList,
                    humanVarName,
                    out sValue,
                    out nValue,
                    out nDataType);
            }

            if (TryExtractScopedDynamicVariableName(variableName, "$GUILD(", out var guildVarName))
            {
                return TryGetExistingGuildDynamicVarText(
                    PlayObject?.m_MyGuild,
                    guildVarName,
                    out sValue,
                    out nValue,
                    out nDataType);
            }

            if (TryExtractScopedDynamicVariableName(variableName, "$GLOBAL(", out var globalVarName))
            {
                return TryGetExistingDynamicVarText(
                    M2Share.g_DynamicVarList,
                    globalVarName,
                    out sValue,
                    out nValue,
                    out nDataType);
            }

            return false;
        }

        private static bool TryExtractScopedDynamicVariableName(string variableName, string prefix, out string scopedVarName)
        {
            scopedVarName = string.Empty;
            if (string.IsNullOrWhiteSpace(variableName)
                || !variableName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                || !variableName.EndsWith(")", StringComparison.Ordinal))
            {
                return false;
            }

            scopedVarName = variableName[prefix.Length..^1].Trim();
            return scopedVarName.Length > 0;
        }

        private static bool TryGetCurrentObjectReferenceVariableValue(
            TPlayObject PlayObject,
            string variableName,
            out string sValue,
            out int nValue,
            out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;
            const string prefix = "$C.";
            if (string.IsNullOrWhiteSpace(variableName) || !variableName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var target = GetCurrentTargetObject(PlayObject);
            var memberName = variableName[prefix.Length..].Trim();
            if (TryGetCurrentObjectDynamicVariableValue(target, memberName, out sValue, out nValue, out nDataType))
            {
                return true;
            }

            switch (memberName)
            {
                case "USERNAME":
                    sValue = target?.m_sCharName ?? string.Empty;
                    nDataType = 0;
                    return true;
                case "LEVEL":
                    nValue = target?.m_Abil?.Level ?? target?.m_WAbil?.Level ?? 0;
                    break;
                case "HP":
                    nValue = target?.m_WAbil?.HP ?? target?.m_Abil?.HP ?? 0;
                    break;
                case "GOLDCOUNT":
                    nValue = target?.m_nGold ?? 0;
                    break;
                case "GAMEGOLD":
                    nValue = target is TPlayObject playObject ? playObject.m_nGameGold : 0;
                    break;
                case "PKPOINT":
                    nValue = target?.m_nPkPoint ?? 0;
                    break;
                case "DC":
                    nValue = HUtil32.LoWord(target?.m_WAbil?.DC ?? target?.m_Abil?.DC ?? 0);
                    break;
                case "MAXDC":
                    nValue = HUtil32.HiWord(target?.m_WAbil?.DC ?? target?.m_Abil?.DC ?? 0);
                    break;
                default:
                    return false;
            }

            sValue = nValue.ToString();
            nDataType = 1;
            return true;
        }

        private static bool TryGetCurrentObjectDynamicVariableValue(
            TBaseObject target,
            string memberName,
            out string sValue,
            out int nValue,
            out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;
            if (string.IsNullOrWhiteSpace(memberName))
            {
                return false;
            }

            if (memberName.StartsWith("STR(", StringComparison.OrdinalIgnoreCase) && memberName.EndsWith(")", StringComparison.Ordinal))
            {
                var innerName = memberName[4..^1].Trim();
                var dynamicVars = target is TPlayObject targetPlayObject ? targetPlayObject.m_DynamicVarList : null;
                if (ShouldPreferCurrentObjectDynamicVariable(innerName)
                    && TryGetExistingDynamicVarText(dynamicVars, innerName, out sValue, out nValue, out nDataType))
                {
                    return true;
                }

                if (TryGetCurrentObjectFixedVariableValue(target as TPlayObject, target != null, innerName, out sValue, out nValue, out nDataType))
                {
                    return true;
                }

                return TryGetDynamicVarText(dynamicVars, innerName, out sValue, out nValue, out nDataType);
            }

            if (memberName.StartsWith("HUMAN(", StringComparison.OrdinalIgnoreCase) && memberName.EndsWith(")", StringComparison.Ordinal))
            {
                var humanVarName = memberName[6..^1].Trim();
                return TryGetDynamicVarText(target is TPlayObject playObject ? playObject.m_DynamicVarList : null, humanVarName, out sValue, out nValue, out nDataType);
            }

            if (memberName.StartsWith("GUILD(", StringComparison.OrdinalIgnoreCase) && memberName.EndsWith(")", StringComparison.Ordinal))
            {
                var guildVarName = memberName[6..^1].Trim();
                return TryGetGuildDynamicVarText((target as TPlayObject)?.m_MyGuild, guildVarName, out sValue, out nValue, out nDataType);
            }

            return false;
        }

        private static bool ShouldPreferCurrentObjectDynamicVariable(string varName)
        {
            var varNo = M2Share.GetValNameNo(varName);
            return M2Share.IsPlayerUValNo(varNo)
                || M2Share.IsPlayerJValNo(varNo)
                || M2Share.IsPlayerZValNo(varNo);
        }

        private static bool TryGetCurrentObjectFixedVariableValue(
            TPlayObject playObject,
            bool hasCurrentObject,
            string varName,
            out string sValue,
            out int nValue,
            out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;
            if (string.IsNullOrWhiteSpace(varName))
            {
                return false;
            }

            var varNo = M2Share.GetValNameNo(varName);
            if (varNo < 0)
            {
                return false;
            }

            if (!hasCurrentObject
                && (M2Share.IsPlayerUValNo(varNo)
                    || M2Share.IsPlayerJValNo(varNo)
                    || M2Share.IsPlayerZValNo(varNo)))
            {
                return false;
            }

            if (!hasCurrentObject)
            {
                if (M2Share.IsPlayerNValNo(varNo))
                {
                    sValue = "0";
                    nDataType = 1;
                    return true;
                }

                if (M2Share.IsPlayerSValNo(varNo)
                    || M2Share.IsPlayerTValNo(varNo)
                    || M2Share.IsPlayerZValNo(varNo)
                    || HUtil32.RangeInDefined(varNo, 700, 799)
                    || M2Share.IsHighGlobalAValNo(varNo))
                {
                    nDataType = 0;
                    return true;
                }
            }

            if (M2Share.IsPlayerNValNo(varNo))
            {
                var index = M2Share.GetPlayerNValIndex(varNo);
                nValue = playObject?.m_nInteger != null && index >= 0 && index < playObject.m_nInteger.Length
                    ? playObject.m_nInteger[index]
                    : 0;
                sValue = nValue.ToString();
                nDataType = 1;
                return true;
            }

            if (M2Share.IsPlayerSValNo(varNo))
            {
                var index = M2Share.GetPlayerSValIndex(varNo);
                sValue = playObject?.m_sString != null && index >= 0 && index < playObject.m_sString.Length
                    ? playObject.m_sString[index] ?? string.Empty
                    : string.Empty;
                nValue = HUtil32.Str_ToInt(sValue, 0);
                nDataType = 0;
                return true;
            }

            if (M2Share.IsPlayerTValNo(varNo))
            {
                sValue = playObject?.GetScriptPersistentStringVariable(M2Share.GetPlayerTValIndex(varNo)) ?? string.Empty;
                nValue = HUtil32.Str_ToInt(sValue, 0);
                nDataType = 0;
                return true;
            }

            if (M2Share.IsPlayerUValNo(varNo))
            {
                nValue = playObject?.GetScriptPersistentIntegerVariable(M2Share.GetPlayerUValIndex(varNo)) ?? 0;
                sValue = nValue.ToString();
                nDataType = 1;
                return true;
            }

            if (M2Share.IsPlayerJValNo(varNo))
            {
                nValue = playObject?.GetScriptDailyPersistentIntegerVariable(M2Share.GetPlayerJValIndex(varNo)) ?? 0;
                sValue = nValue.ToString();
                nDataType = 1;
                return true;
            }

            if (M2Share.IsPlayerZValNo(varNo))
            {
                sValue = playObject?.GetScriptDailyPersistentStringVariable(M2Share.GetPlayerZValIndex(varNo)) ?? string.Empty;
                nValue = HUtil32.Str_ToInt(sValue, 0);
                nDataType = 0;
                return true;
            }

            if (HUtil32.RangeInDefined(varNo, 700, 799) || M2Share.IsHighGlobalAValNo(varNo))
            {
                var index = HUtil32.RangeInDefined(varNo, 700, 799)
                    ? varNo - 700
                    : M2Share.GetHighGlobalAValIndex(varNo);
                sValue = index >= 0 && M2Share.g_Config?.GlobalAVal != null && index < M2Share.g_Config.GlobalAVal.Length
                    ? M2Share.g_Config.GlobalAVal[index] ?? string.Empty
                    : string.Empty;
                nValue = HUtil32.Str_ToInt(sValue, 0);
                nDataType = 0;
                return true;
            }

            return false;
        }

        private static bool TryGetDynamicVarText(
            Dictionary<string, TDynamicVar> dynamicVars,
            string varName,
            out string sValue,
            out int nValue,
            out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;
            if (string.IsNullOrWhiteSpace(varName))
            {
                return false;
            }

            if (dynamicVars == null || !dynamicVars.TryGetValue(varName, out var dynamicVar) || dynamicVar == null)
            {
                nDataType = 0;
                return true;
            }

            if (dynamicVar.VarType == VarType.Integer)
            {
                nValue = dynamicVar.nInternet;
                sValue = nValue.ToString();
                nDataType = 1;
                return true;
            }

            sValue = dynamicVar.sString ?? string.Empty;
            nValue = HUtil32.Str_ToInt(sValue, 0);
            nDataType = 0;
            return true;
        }

        private static bool TryGetGuildDynamicVarText(
            Association guild,
            string varName,
            out string sValue,
            out int nValue,
            out int nDataType)
        {
            if (TryReadGuildDynamicVarText(guild, varName, out sValue, out nValue, out nDataType))
            {
                return true;
            }

            sValue = string.Empty;
            nValue = 0;
            nDataType = string.IsNullOrWhiteSpace(varName) ? -1 : 0;
            return !string.IsNullOrWhiteSpace(varName);
        }

        private static bool TryGetExistingGuildDynamicVarText(
            Association guild,
            string varName,
            out string sValue,
            out int nValue,
            out int nDataType)
        {
            return TryReadGuildDynamicVarText(guild, varName, out sValue, out nValue, out nDataType);
        }

        private static bool TryReadGuildDynamicVarText(
            Association guild,
            string varName,
            out string sValue,
            out int nValue,
            out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;
            if (string.IsNullOrWhiteSpace(varName)
                || guild == null
                || !guild.GetDynamicVariablesSnapshot().TryGetValue(varName, out GuildDynamicVariableSnapshot variable))
            {
                return false;
            }

            if (variable.VariableType == VarType.Integer)
            {
                nValue = variable.IntegerValue;
                sValue = nValue.ToString();
                nDataType = 1;
                return true;
            }

            if (variable.VariableType == VarType.String)
            {
                sValue = variable.StringValue;
                nValue = HUtil32.Str_ToInt(sValue, 0);
                nDataType = 0;
                return true;
            }

            return false;
        }

        private static bool TryGetExistingDynamicVarText(
            Dictionary<string, TDynamicVar> dynamicVars,
            string varName,
            out string sValue,
            out int nValue,
            out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;
            if (string.IsNullOrWhiteSpace(varName)
                || dynamicVars == null
                || !dynamicVars.TryGetValue(varName, out var dynamicVar)
                || dynamicVar == null)
            {
                return false;
            }

            if (dynamicVar.VarType == VarType.Integer)
            {
                nValue = dynamicVar.nInternet;
                sValue = nValue.ToString();
                nDataType = 1;
                return true;
            }

            if (dynamicVar.VarType == VarType.String)
            {
                sValue = dynamicVar.sString ?? string.Empty;
                nValue = HUtil32.Str_ToInt(sValue, 0);
                nDataType = 0;
                return true;
            }

            return false;
        }

        private static bool TryGetGodBlessItemReferenceVariableValue(TPlayObject PlayObject, string variableName, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;

            if (!TryParseGodBlessItemVariable(variableName, "$GODBLESSITEM", "$FASHION_GODBLESSITEM", out var fashion, out var slot))
            {
                return false;
            }

            sValue = GetUseItemDisplayName(PlayObject?.GetScriptGodBlessItems(fashion), slot);
            nDataType = 0;
            return true;
        }

        private static bool TryParseGodBlessItemVariable(string variableName, string normalPrefix, string fashionPrefix, out bool fashion, out int slot)
        {
            fashion = false;
            slot = -1;
            var normalized = variableName ?? string.Empty;
            string numberText;
            if (normalized.StartsWith(fashionPrefix, StringComparison.OrdinalIgnoreCase))
            {
                fashion = true;
                numberText = normalized[fashionPrefix.Length..];
            }
            else if (normalized.StartsWith(normalPrefix, StringComparison.OrdinalIgnoreCase))
            {
                numberText = normalized[normalPrefix.Length..];
            }
            else
            {
                return false;
            }

            if (!int.TryParse(numberText, out var oneBasedSlot)
                || oneBasedSlot < 1
                || oneBasedSlot > PlayerScriptCommandState.GodBlessSlotCount)
            {
                return false;
            }

            slot = oneBasedSlot - 1;
            return true;
        }

        private static string GetUseItemDisplayName(TPlayObject PlayObject, int slot)
        {
            return GetUseItemDisplayName(PlayObject?.m_UseItems, slot);
        }

        private static string GetExtendedEquipItemDisplayName(TPlayObject PlayObject, int slot)
        {
            return GetUseItemDisplayName(PlayObject?.GetScriptExtendedEquipItems(), slot);
        }

        private static string GetEscortName(TPlayObject PlayObject)
        {
            return ScriptEscortRuntimeService.TryGetCurrentEscort(PlayObject, out var escort)
                ? escort.Name
                : string.Empty;
        }

        private static string GetEscortMapName(TPlayObject PlayObject)
        {
            return ScriptEscortRuntimeService.TryGetCurrentEscort(PlayObject, out var escort)
                ? escort.MapName
                : string.Empty;
        }

        private static string GetUseItemDisplayName(TUserItem[] useItems, int slot)
        {
            if (useItems == null || slot < 0 || slot >= useItems.Length)
            {
                return string.Empty;
            }

            var userItem = useItems[slot];
            if (userItem == null || userItem.wIndex <= 0 || M2Share.UserEngine == null)
            {
                return string.Empty;
            }

            if (userItem.btValue == null || userItem.btValue.Length <= 13)
            {
                return M2Share.UserEngine.GetStdItemName(userItem.wIndex);
            }

            if (M2Share.ItemUnit == null && userItem.btValue[13] == 1)
            {
                return M2Share.UserEngine.GetStdItemName(userItem.wIndex);
            }

            return ItmUnit.GetItemName(userItem);
        }

        public virtual void UserSelect(TPlayObject PlayObject, string sData)
        {
            string sLabel = string.Empty;
            string sMsg = string.Empty;
            PlayObject.m_nScriptGotoCount = 0;
            if ((!string.IsNullOrEmpty(sData)) && (sData[0] == '@'))// 处理脚本命令 @back 返回上级标签内容
            {
                sMsg = HUtil32.GetValidStr3(sData, ref sLabel, new[] { '\r' });
                var isLegacyInputRequest = TryParseLegacyInputRequestLabel(
                    sLabel,
                    out _,
                    out _,
                    out _,
                    out _,
                    out var legacyInputRequestLabel);
                var scriptParameterText = isLegacyInputRequest
                    ? string.Empty
                    : ExtractScriptLabelParameters(ref sLabel, sMsg);
                if (TryHandleDealGoldSelection(this, PlayObject, sLabel, sMsg))
                {
                    return;
                }

                var scriptCommandLabel = isLegacyInputRequest ? legacyInputRequestLabel : sLabel;
                if (!PlayObject.BeginScriptCommandSelection(this, scriptCommandLabel, sMsg))
                {
                    GotoLable(PlayObject, "@ENTER_FAIL", false, sMsg);
                    return;
                }

                if (TryBeginLegacyInputRequest(PlayObject, sLabel))
                {
                    return;
                }

                if (PlayObject.m_sScriptCurrLable != sLabel)
                {
                    if (sLabel != M2Share.sBACK)
                    {
                        PlayObject.m_sScriptGoBackLable = PlayObject.m_sScriptCurrLable;
                        PlayObject.m_sScriptCurrLable = sLabel;
                    }
                    else
                    {
                        if (PlayObject.m_sScriptCurrLable != "")
                        {
                            PlayObject.m_sScriptCurrLable = "";
                        }
                        else
                        {
                            PlayObject.m_sScriptGoBackLable = "";
                        }
                    }
                }

                if (GetType() == typeof(NormNpc))
                {
                    if (string.Compare(sLabel, M2Share.sEXIT, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        PlayObject.ClearScriptDialogVariables();
                        PlayObject.SendMsg(this, Grobal2.RM_MERCHANTDLGCLOSE, 0, ObjectId, 0, 0, "");
                    }
                    else if (string.Compare(sLabel, M2Share.sBACK, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        if (PlayObject.m_sScriptGoBackLable == "")
                        {
                            PlayObject.m_sScriptGoBackLable = M2Share.sMAIN;
                        }

                        GotoLable(PlayObject, PlayObject.m_sScriptGoBackLable, false, sMsg);
                    }
                    else
                    {
                        var boCanJmp = PlayObject.LableIsCanJmp(sLabel);
                        GotoLable(PlayObject, sLabel, !boCanJmp, sMsg, scriptParameterText);
                    }
                }
            }
        }

        private bool TryBeginLegacyInputRequest(TPlayObject PlayObject, string sLabel)
        {
            if (!TryParseLegacyInputRequestLabel(sLabel, out var valueType, out var valueLabel, out var targetLabel, out var hint, out _))
            {
                return false;
            }

            PlayObject.m_btQueryValueLabel = (byte)valueLabel;
            PlayObject.m_btQueryValueType = (byte)valueType;
            PlayObject.m_sGotoNpcLabel = targetLabel;
            PlayObject.m_btQueryValueNpcType = 0;
            PlayObject.m_boQueryValueFilterWords = true;
            PlayObject.SendDefMessage(Grobal2.SM_QUERYVALUE, 0, HUtil32.MakeWord(valueType, 100), 0, 0, hint);
            return true;
        }

        private static bool TryParseLegacyInputRequestLabel(string sLabel, out int valueType, out int valueLabel, out string targetLabel, out string hint, out string requestLabel)
        {
            valueType = 0;
            valueLabel = 0;
            targetLabel = string.Empty;
            hint = "请输入：";
            requestLabel = string.Empty;

            var label = (sLabel ?? string.Empty).Trim();
            if (!label.StartsWith("@@", StringComparison.Ordinal))
            {
                return false;
            }

            var labelBody = label[2..].Trim();
            var openHint = labelBody.IndexOf('(');
            if (openHint > 0 && labelBody.EndsWith(")", StringComparison.Ordinal))
            {
                hint = labelBody[(openHint + 1)..^1].Trim();
                if (string.IsNullOrEmpty(hint))
                {
                    hint = "请输入：";
                }
                labelBody = labelBody[..openHint].Trim();
            }

            int prefixLength;
            if (labelBody.StartsWith("InputString", StringComparison.OrdinalIgnoreCase))
            {
                valueType = 0;
                prefixLength = "InputString".Length;
            }
            else if (labelBody.StartsWith("InputInteger", StringComparison.OrdinalIgnoreCase))
            {
                valueType = 1;
                prefixLength = "InputInteger".Length;
            }
            else
            {
                return false;
            }

            var suffix = labelBody[prefixLength..];
            for (var i = 0; i < suffix.Length; i++)
            {
                if (!char.IsDigit(suffix[i]))
                {
                    return false;
                }
            }

            valueLabel = string.IsNullOrEmpty(suffix)
                ? 0
                : Math.Clamp(HUtil32.Str_ToInt(suffix, 0), 0, 99);
            targetLabel = "@" + labelBody;
            requestLabel = "@@" + labelBody;
            return true;
        }

        protected virtual void SendCustemMsg(TPlayObject PlayObject, string sMsg)
        {
            if (!M2Share.g_Config.boSendCustemMsg)
            {
                PlayObject.SysMsg(M2Share.g_sSendCustMsgCanNotUseNowMsg, MsgColor.Red, MsgType.Hint);
                return;
            }
            if (PlayObject.m_boSendMsgFlag)
            {
                PlayObject.m_boSendMsgFlag = false;
                M2Share.UserEngine.SendBroadCastMsg(PlayObject.m_sCharName + ": " + sMsg, MsgType.Cust);
            }
        }

        public override void Initialize()
        {
            base.Initialize();
            this.m_Castle = M2Share.CastleManager.InCastleWarArea(this);
        }

        internal void ProcessNpcImageExpire(int currentTick)
        {
            if (!m_boNpcImageExpireActive
                || m_boGhost
                || m_boIsHide
                || m_wAppr != 273)
            {
                return;
            }

            if (!IsExpiredTick(m_dwNpcImageExpireTick, currentTick))
            {
                return;
            }

            m_dwNpcImageExpireTick = 0;
            m_boNpcImageExpireActive = false;
            m_boCanReAlive = false;
            if (m_PEnvir != null)
            {
                MakeGhost();
            }
            else
            {
                m_boGhost = true;
                m_dwGhostTick = currentTick;
            }
        }

        private Dictionary<string, TDynamicVar> GetDynamicVarList(TPlayObject PlayObject, string sType, ref string sName)
        {
            Dictionary<string, TDynamicVar> result = null;
            if (HUtil32.CompareLStr(sType, "HUMAN", 5))
            {
                result = PlayObject.m_DynamicVarList;
                sName = PlayObject.m_sCharName;
            }
            else if (HUtil32.CompareLStr(sType, "GUILD", 5))
            {
                return null;
            }
            else if (HUtil32.CompareLStr(sType, "GLOBAL", 6))
            {
                result = M2Share.g_DynamicVarList;
                sName = "GLOBAL";
            }
            else if (HUtil32.CompareLStr(sType, "Account", 7))
            {
                result = PlayObject.m_DynamicVarList;
                sName = PlayObject.m_sUserID;
            }
            return result;
        }

        private static bool IsGuildDynamicVarType(string type)
        {
            return HUtil32.CompareLStr(type, "GUILD", 5);
        }

        private bool GetValValue(TPlayObject PlayObject, string sMsg, ref int nValue)
        {
            bool result = false;
            if (sMsg == "")
            {
                return result;
            }
            if (TryGetConstScriptVariableValue(sMsg, out _, out nValue, out var constDataType))
            {
                return constDataType == 1;
            }
            if (TryGetTagMapVariableInt(PlayObject, sMsg, ref nValue))
            {
                return true;
            }
            if (TryGetReferenceVariableValue(PlayObject, sMsg, out _, out nValue, out var nDataType) && nDataType == 1)
            {
                return true;
            }
            if (TryGetRegMonScriptVariableValue(PlayObject, sMsg, out _, out nValue, out nDataType))
            {
                return nDataType == 1;
            }
            if (TryGetNamedScriptVariableValue(PlayObject, sMsg, out _, out nValue, out nDataType))
            {
                return nDataType == 1;
            }
            int n01 = M2Share.GetValNameNo(sMsg);
            if (n01 >= 0)
            {
                if (M2Share.IsPlayerPValNo(n01))
                {
                    nValue = PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n01)];
                    result = true;
                }
                else if (HUtil32.RangeInDefined(n01, 100, 199))
                {
                    nValue = M2Share.g_Config.GlobalVal[n01 - 100];
                    result = true;
                }
                else if (M2Share.IsPlayerDValNo(n01))
                {
                    nValue = PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n01)];
                    result = true;
                }
                else if (M2Share.IsPlayerMValNo(n01))
                {
                    nValue = PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n01)];
                    result = true;
                }
                else if (M2Share.IsGlobalIValNo(n01))
                {
                    nValue = M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n01)];
                    result = true;
                }
                else if (M2Share.IsPlayerNValNo(n01))
                {
                    nValue = PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n01)];
                    result = true;
                }
                else if (M2Share.IsPlayerSValNo(n01))
                {
                    nValue = HUtil32.Str_ToInt(PlayObject.m_sString[M2Share.GetPlayerSValIndex(n01)], 0);
                    result = true;
                }
                else if (M2Share.IsPlayerTValNo(n01))
                {
                    nValue = HUtil32.Str_ToInt(PlayObject.GetScriptPersistentStringVariable(M2Share.GetPlayerTValIndex(n01)), 0);
                    result = true;
                }
                else if (M2Share.IsPlayerUValNo(n01))
                {
                    nValue = PlayObject.GetScriptPersistentIntegerVariable(M2Share.GetPlayerUValIndex(n01));
                    result = true;
                }
                else if (M2Share.IsPlayerJValNo(n01))
                {
                    nValue = PlayObject.GetScriptDailyPersistentIntegerVariable(M2Share.GetPlayerJValIndex(n01));
                    result = true;
                }
                else if (M2Share.IsPlayerZValNo(n01))
                {
                    nValue = HUtil32.Str_ToInt(PlayObject.GetScriptDailyPersistentStringVariable(M2Share.GetPlayerZValIndex(n01)), 0);
                    result = true;
                }
                else if (HUtil32.RangeInDefined(n01, 700, 799))
                {
                    nValue = HUtil32.Str_ToInt(M2Share.g_Config.GlobalAVal[n01 - 700], 0);
                    result = true;
                }
                else if (M2Share.IsHighGlobalGValNo(n01))
                {
                    nValue = M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n01)];
                    result = true;
                }
                else if (M2Share.IsHighGlobalAValNo(n01))
                {
                    nValue = HUtil32.Str_ToInt(M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n01)], 0);
                    result = true;
                }
                else if (HUtil32.RangeInDefined(n01, 1600, 1699))
                {
                    nValue = HUtil32.Str_ToInt(PlayObject.m_ServerStrVal[n01 - 1600], 0);
                    result = true;
                }
                else if (HUtil32.RangeInDefined(n01, 1700, 1799))
                {
                    nValue = PlayObject.m_ServerIntVal[n01 - 1700];
                    result = true;
                }
            }
            return result;
        }

        private bool GetValValue(TPlayObject PlayObject, string sMsg, ref string sValue)
        {
            bool result = false;
            int n01;
            try
            {
                if (sMsg == "")
                {
                    return result;
                }
                if (TryGetConstScriptVariableValue(sMsg, out sValue, out _, out _))
                {
                    return true;
                }
                if (TryGetTagMapVariableText(PlayObject, sMsg, out sValue))
                {
                    return true;
                }
                if (TryGetReferenceVariableValue(PlayObject, sMsg, out sValue, out var referenceValue, out var nDataType))
                {
                    if (nDataType == 1)
                    {
                        sValue = referenceValue.ToString();
                    }
                    return true;
                }
                if (TryGetRegMonScriptVariableValue(PlayObject, sMsg, out sValue, out var regMonValue, out nDataType))
                {
                    if (nDataType == 1)
                    {
                        sValue = regMonValue.ToString();
                    }
                    return true;
                }
                if (TryGetNamedScriptVariableValue(PlayObject, sMsg, out sValue, out var namedValue, out nDataType))
                {
                    if (nDataType == 1)
                    {
                        sValue = namedValue.ToString();
                    }
                    return true;
                }
                n01 = M2Share.GetValNameNo(sMsg);
                if (n01 >= 0)
                {
                    if (M2Share.IsPlayerSValNo(n01))
                    {
                        sValue = PlayObject.m_sString[M2Share.GetPlayerSValIndex(n01)];
                        result = true;
                    }
                    else if (M2Share.IsPlayerTValNo(n01))
                    {
                        sValue = PlayObject.GetScriptPersistentStringVariable(M2Share.GetPlayerTValIndex(n01));
                        result = true;
                    }
                    else if (M2Share.IsPlayerZValNo(n01))
                    {
                        sValue = PlayObject.GetScriptDailyPersistentStringVariable(M2Share.GetPlayerZValIndex(n01));
                        result = true;
                    }
                    else if (HUtil32.RangeInDefined(n01, 700, 799))
                    {
                        sValue = M2Share.g_Config.GlobalAVal[n01 - 700];
                        result = true;
                    }
                    else if (M2Share.IsHighGlobalAValNo(n01))
                    {
                        sValue = M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n01)];// A变量(100-999)
                        result = true;
                    }
                    else if (HUtil32.RangeInDefined(n01, 1600, 1699))
                    {
                        sValue = PlayObject.m_ServerStrVal[n01 - 1600];
                        result = true;
                    }
                }
            }
            catch
            {
                M2Share.MainOutMessage("{异常} TNormNpc.GetValValue2");
            }
            return result;
        }

        private bool SetValValue(TPlayObject PlayObject, string sMsg, int nValue)
        {
            bool result = false;
            int n01;
            try
            {
                if (sMsg == "")
                {
                    return result;
                }
                if (SetNamedScriptVariableValue(PlayObject, sMsg, nValue.ToString(), nValue, 1))
                {
                    return true;
                }
                n01 = M2Share.GetValNameNo(sMsg);
                if (n01 >= 0)
                {
                    if (M2Share.IsPlayerPValNo(n01))
                    {
                        PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n01)] = nValue;
                        result = true;
                    }
                    else if (HUtil32.RangeInDefined(n01, 100, 199))
                    {
                        M2Share.g_Config.GlobalVal[n01 - 100] = nValue;
                        M2Share.SaveGlobalConfig();
                        result = true;
                    }
                    else if (M2Share.IsPlayerDValNo(n01))
                    {
                        PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n01)] = nValue;
                        result = true;
                    }
                    else if (M2Share.IsPlayerMValNo(n01))
                    {
                        PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n01)] = nValue;
                        result = true;
                    }
                    else if (M2Share.IsGlobalIValNo(n01))
                    {
                        M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n01)] = nValue;
                        result = true;
                    }
                    else if (M2Share.IsPlayerNValNo(n01))
                    {
                        PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n01)] = nValue;
                        result = true;
                    }
                    else if (M2Share.IsPlayerTValNo(n01))
                    {
                        result = PlayObject.SetScriptPersistentStringVariable(M2Share.GetPlayerTValIndex(n01), nValue.ToString());
                    }
                    else if (M2Share.IsPlayerUValNo(n01))
                    {
                        result = PlayObject.SetScriptPersistentIntegerVariable(M2Share.GetPlayerUValIndex(n01), nValue);
                    }
                    else if (M2Share.IsPlayerJValNo(n01))
                    {
                        result = PlayObject.SetScriptDailyPersistentIntegerVariable(M2Share.GetPlayerJValIndex(n01), nValue);
                    }
                    else if (M2Share.IsPlayerZValNo(n01))
                    {
                        result = PlayObject.SetScriptDailyPersistentStringVariable(M2Share.GetPlayerZValIndex(n01), nValue.ToString());
                    }
                    else if (M2Share.IsHighGlobalGValNo(n01))
                    {
                        M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n01)] = nValue;//G变量
                        M2Share.SaveGlobalConfig();
                        result = true;
                    }
                    else if (HUtil32.RangeInDefined(n01, 1700, 1799))
                    {
                        PlayObject.m_ServerIntVal[n01 - 1700] = nValue;
                        result = true;
                    }
                }
            }
            catch
            {
                M2Share.MainOutMessage("{异常} TNormNpc.SetValValue1");
            }
            return result;
        }

        private bool SetValValue(TPlayObject PlayObject, string sMsg, string sValue)
        {
            bool result = false;
            int n01;
            try
            {
                if (sMsg == "")
                {
                    return result;
                }
                if (SetNamedScriptVariableValue(PlayObject, sMsg, sValue, HUtil32.Str_ToInt(sValue, 0), 0))
                {
                    return true;
                }
                n01 = M2Share.GetValNameNo(sMsg);
                if (n01 >= 0)
                {
                    if (M2Share.IsPlayerSValNo(n01))
                    {
                        PlayObject.m_sString[M2Share.GetPlayerSValIndex(n01)] = sValue;
                        result = true;
                    }
                    else if (M2Share.IsPlayerTValNo(n01))
                    {
                        result = PlayObject.SetScriptPersistentStringVariable(M2Share.GetPlayerTValIndex(n01), sValue);
                    }
                    else if (M2Share.IsPlayerZValNo(n01))
                    {
                        result = PlayObject.SetScriptDailyPersistentStringVariable(M2Share.GetPlayerZValIndex(n01), sValue);
                    }
                    else if (HUtil32.RangeInDefined(n01, 700, 799))
                    {
                        M2Share.g_Config.GlobalAVal[n01 - 700] = sValue;
                        M2Share.SaveGlobalConfig();
                        result = true;
                    }
                    else if (M2Share.IsHighGlobalAValNo(n01))
                    {
                        M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n01)] = sValue;// A变量(100-999)
                        M2Share.SaveGlobalConfig();
                        result = true;
                    }
                }
            }
            catch
            {
                M2Share.MainOutMessage("{异常} TNormNpc.SetValValue2");
            }
            return result;
        }
    }
}
