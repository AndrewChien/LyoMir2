using GameSvr.Scripting;
using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    public partial class NormNpc
    {
        private const string RandomNoDigits = "0123456789";
        private const string RandomNoDigitsAndLower = RandomNoDigits + "abcdefghijklmnopqrstuvwxyz";
        private const string RandomNoDigitsAndUpper = RandomNoDigits + "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private const string RandomNoDigitsAndLetters = RandomNoDigitsAndLower + "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

        private void GotoLable(TPlayObject PlayObject, string sLabel, bool boExtJmp, string sMsg)
        {
            var scriptParameterText = ExtractScriptLabelParameters(ref sLabel, sMsg);
            GotoLable(PlayObject, sLabel, boExtJmp, sMsg, scriptParameterText);
        }

        protected void GotoLable(TPlayObject PlayObject, string sLabel, bool boExtJmp, string sMsg, string scriptParameterText)
        {
            var previousParameterText = GetScriptParameterText(PlayObject);
            SetScriptParameterText(PlayObject, scriptParameterText);
            try
            {
                GotoLableCore(PlayObject, sLabel, boExtJmp, sMsg);
            }
            finally
            {
                SetScriptParameterText(PlayObject, previousParameterText);
            }
        }

        protected static string ExtractScriptLabelParameters(ref string sLabel, string sMsg = "")
        {
            sLabel = (sLabel ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(sMsg) || string.IsNullOrEmpty(sLabel) || sLabel[0] != '@')
            {
                return string.Empty;
            }

            for (var i = 1; i < sLabel.Length; i++)
            {
                if (!char.IsWhiteSpace(sLabel[i]))
                {
                    continue;
                }

                var scriptParameterText = sLabel[(i + 1)..].Trim();
                sLabel = sLabel[..i].Trim();
                return scriptParameterText;
            }

            return string.Empty;
        }

        private void GotoLableCore(TPlayObject PlayObject, string sLabel, bool boExtJmp, string sMsg)
        {
            if (!ScriptExecutionBudget.TryEnterInvocation("txt-npc-page:" + (m_sCharName ?? string.Empty) + "/" + (sLabel ?? string.Empty), out var executionBudgetScope))
            {
                return;
            }

            using var scriptExecutionBudget = executionBudgetScope;
            bool bo11;
            string sSendMsg;
            TScript Script = null;
            TScript Script3C = null;
            TSayingRecord SayingRecord;
            TSayingProcedure SayingProcedure;
            TUserItem UserItem = null;
            string sC = string.Empty;
            var foundryBaseLabel = string.Empty;
            var foundryLabel = PrepareFoundryLabelContext(PlayObject, sLabel, out foundryBaseLabel);
            if (sLabel.StartsWith("@TakeOn", StringComparison.OrdinalIgnoreCase))
            {
                sC = sLabel.Substring("@TakeOn".Length);
            }
            else if (sLabel.StartsWith("@TakeOff", StringComparison.OrdinalIgnoreCase))
            {
                sC = sLabel.Substring("@TakeOff".Length);
            }
            var legacyLogicKey = string.Empty;
            if (PlayObject.m_NPC != this)
            {
                PlayObject.m_NPC = null;
                PlayObject.m_Script = null;
            }
            if (TryGotoCSharpNpcPage(PlayObject, sLabel, sMsg))
            {
                return;
            }
            var legacyLookup = GetLegacyScriptLookup();
            if (string.Compare(sLabel, "@main", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (legacyLookup != null)
                {
                    if (legacyLookup.FirstScriptsByLabel.TryGetValue(sLabel, out Script3C))
                    {
                        ScriptCacheMetrics.RecordHit(ScriptCacheArea.Label);
                        Script = Script3C;
                        PlayObject.m_Script = Script;
                        PlayObject.m_NPC = this;
                    }
                    else
                    {
                        ScriptCacheMetrics.RecordMiss(ScriptCacheArea.Label);
                    }
                }
                else
                {
                    for (var i = 0; i < m_ScriptList.Count; i++)
                    {
                        Script3C = m_ScriptList[i];
                        if (Script3C.RecordList.TryGetValue(sLabel, out SayingRecord))
                        {
                            Script = Script3C;
                            PlayObject.m_Script = Script;
                            PlayObject.m_NPC = this;
                            break;
                        }
                    }
                }
            }
            if (Script == null)
            {
                if (PlayObject.m_Script != null)
                {
                    if (legacyLookup != null)
                    {
                        if (legacyLookup.Scripts.Contains(PlayObject.m_Script))
                        {
                            ScriptCacheMetrics.RecordHit(ScriptCacheArea.Label);
                            Script = PlayObject.m_Script;
                        }
                        else
                        {
                            ScriptCacheMetrics.RecordMiss(ScriptCacheArea.Label);
                        }
                    }
                    else
                    {
                        for (var i = m_ScriptList.Count - 1; i >= 0; i--)
                        {
                            if (m_ScriptList[i] == PlayObject.m_Script)
                            {
                                Script = m_ScriptList[i];
                            }
                        }
                    }
                }
                if (Script == null)
                {
                    for (var i = m_ScriptList.Count - 1; i >= 0; i--)
                    {
                        if (GotoLable_CheckQuestStatus(PlayObject, m_ScriptList[i]))
                        {
                            Script = m_ScriptList[i];
                            PlayObject.m_Script = Script;
                            PlayObject.m_NPC = this;
                        }
                    }
                }
            }
            // 跳转到指定示签，执行
            if (Script != null)
            {
                var metricsEnabled = M2Share.g_Config?.ScriptsRuntimeMetricsEnabled ?? false;
                var legacyStartTicks = metricsEnabled ? GameSvr.Scripting.ScriptRuntimeMetrics.GetTimestamp() : 0;
                var legacyStartAllocatedBytes = metricsEnabled ? GameSvr.Scripting.ScriptRuntimeMetrics.GetAllocatedBytesForCurrentThread() : 0;
                var scriptException = false;
                try
                {
                    legacyLogicKey = GameSvr.Scripting.LogicKey.NormalizeOrThrow("NPCs/" + GetCSharpNpcFileName() + "/" + sLabel);
                    GameSvr.Scripting.TxtUsageTracker.RecordDispatchKey(legacyLogicKey, "NormNpc.GotoLable");
                    if (GameSvr.Scripting.ScriptTrace.IsEnabled(PlayObject))
                    {
                        GameSvr.Scripting.ScriptTrace.Record(PlayObject, "[TXT] NPC_PAGE " + legacyLogicKey);
                    }

                    if (Script.RecordList.TryGetValue(sLabel, out SayingRecord)
                        || foundryLabel && Script.RecordList.TryGetValue(foundryBaseLabel, out SayingRecord))
                    {
                        if (boExtJmp && SayingRecord.boExtJmp == false)
                        {
                            return;
                        }
                        sSendMsg = "";
                        for (var i = 0; i < SayingRecord.ProcedureList.Count; i++)
                        {
                            SayingProcedure = SayingRecord.ProcedureList[i];
                            bo11 = false;
                            var conditionPassed = GotoLableQuestCheckCondition(PlayObject, SayingProcedure.ConditionList, sMsg, ref sC, ref UserItem);
                            if (ScriptExecutionBudget.IsCurrentInvocationStopRequested)
                            {
                                break;
                            }

                            if (conditionPassed)
                            {
                                sSendMsg = sSendMsg + SayingProcedure.sSayMsg;
                                if (!GotoLableQuestActionProcess(PlayObject, SayingProcedure.ActionList, ref sC, ref UserItem, ref bo11))
                                {
                                    break;
                                }
                                if (bo11)
                                {
                                    GotoLableSendMerChantSayMsg(PlayObject, sSendMsg, true);
                                }
                            }
                            else
                            {
                                sSendMsg = sSendMsg + SayingProcedure.sElseSayMsg;
                                if (!GotoLableQuestActionProcess(PlayObject, SayingProcedure.ElseActionList, ref sC, ref UserItem, ref bo11))
                                {
                                    break;
                                }
                                if (bo11)
                                {
                                    GotoLableSendMerChantSayMsg(PlayObject, sSendMsg, true);
                                }
                            }
                        }
                        if (!ScriptExecutionBudget.IsCurrentInvocationStopRequested && !string.IsNullOrEmpty(sSendMsg))
                        {
                            GotoLableSendMerChantSayMsg(PlayObject, sSendMsg, false);
                        }
                    }

                    if (GameSvr.Scripting.ScriptTrace.IsEnabled(PlayObject))
                    {
                        GameSvr.Scripting.ScriptTrace.Record(PlayObject, "[TXT] NPC_PAGE_DONE " + legacyLogicKey);
                    }
                }
                catch
                {
                    scriptException = true;
                    throw;
                }
                finally
                {
                    if (metricsEnabled)
                    {
                        GameSvr.Scripting.ScriptRuntimeMetrics.RecordLegacyNpcPage(
                            GetCSharpNpcFileName(),
                            sLabel,
                            GameSvr.Scripting.ScriptRuntimeMetrics.GetTimestamp() - legacyStartTicks,
                            GameSvr.Scripting.ScriptRuntimeMetrics.GetAllocatedBytesForCurrentThread() - legacyStartAllocatedBytes,
                            scriptException);
                    }
                }
            }
        }

        public void GotoLable(TPlayObject PlayObject, string sLabel, bool boExtJmp)
        {
            GotoLable(PlayObject, sLabel, boExtJmp, "");
        }

        private bool GotoLable_CheckQuestStatus(TPlayObject PlayObject, TScript ScriptInfo)
        {
            bool result = true;
            int I;
            if (!ScriptInfo.boQuest)
            {
                return result;
            }
            I = 0;
            while (true)
            {
                if ((ScriptInfo.QuestInfo[I].nRandRage > 0) && (M2Share.RandomNumber.Random(ScriptInfo.QuestInfo[I].nRandRage) != 0))
                {
                    result = false;
                    break;
                }
                if (PlayObject.GetQuestFalgStatus(ScriptInfo.QuestInfo[I].wFlag) != ScriptInfo.QuestInfo[I].btValue)
                {
                    result = false;
                    break;
                }
                I++;
                if (I >= 10)
                {
                    break;
                }
            }
            return result;
        }

        private TUserItem GotoLable_CheckItemW(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, string errorCommand = null)
        {
            var sItemType = ResolveActionTextOrLiteral(PlayObject, QuestConditionInfo.sParam1).Trim();
            var nParam = string.IsNullOrWhiteSpace(QuestConditionInfo.sParam2)
                ? 1
                : ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            if (string.IsNullOrWhiteSpace(sItemType) || nParam <= 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, errorCommand ?? M2Share.sCHECKITEMW);
                return null;
            }

            var partialMatch = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, 0) != 0;
            int nCount = 0;
            if (HUtil32.CompareLStr(sItemType, "[NECKLACE]", 4))
            {
                return GotoLable_CheckItemWSlots(PlayObject, nParam, Grobal2.U_NECKLACE);
            }
            if (HUtil32.CompareLStr(sItemType, "[RING]", 4))
            {
                return GotoLable_CheckItemWSlots(PlayObject, nParam, Grobal2.U_RINGL, Grobal2.U_RINGR);
            }
            if (HUtil32.CompareLStr(sItemType, "[ARMRING]", 4))
            {
                return GotoLable_CheckItemWSlots(PlayObject, nParam, Grobal2.U_ARMRINGL, Grobal2.U_ARMRINGR);
            }
            if (HUtil32.CompareLStr(sItemType, "[WEAPON]", 4))
            {
                return GotoLable_CheckItemWSlots(PlayObject, nParam, Grobal2.U_WEAPON);
            }
            if (HUtil32.CompareLStr(sItemType, "[HELMET]", 4))
            {
                return GotoLable_CheckItemWSlots(PlayObject, nParam, Grobal2.U_HELMET);
            }
            if (HUtil32.CompareLStr(sItemType, "[BUJUK]", 4))
            {
                return GotoLable_CheckItemWSlots(PlayObject, nParam, Grobal2.U_BUJUK);
            }
            if (HUtil32.CompareLStr(sItemType, "[BELT]", 4))
            {
                return GotoLable_CheckItemWSlots(PlayObject, nParam, Grobal2.U_BELT);
            }
            if (HUtil32.CompareLStr(sItemType, "[BOOTS]", 4))
            {
                return GotoLable_CheckItemWSlots(PlayObject, nParam, Grobal2.U_BOOTS);
            }
            if (HUtil32.CompareLStr(sItemType, "[CHARM]", 4))
            {
                return GotoLable_CheckItemWSlots(PlayObject, nParam, Grobal2.U_CHARM);
            }

            var result = partialMatch
                ? GotoLable_CheckItemWByPartialName(PlayObject, sItemType, ref nCount)
                : PlayObject.CheckItemCount(sItemType, ref nCount);
            if (nCount < nParam)
            {
                result = null;
            }
            return result;
        }

        private bool ConditionOfCheckItemWLooks(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, out TUserItem matchedItem)
        {
            var itemCondition = new TQuestConditionInfo
            {
                nCmdCode = QuestConditionInfo.nCmdCode,
                CommandName = QuestConditionInfo.CommandName,
                sParam1 = QuestConditionInfo.sParam1,
                sParam2 = "1",
                sParam3 = "0"
            };
            matchedItem = GotoLable_CheckItemW(PlayObject, itemCondition, M2Share.sSC_CHECKITEMWLOOKS);
            if (matchedItem == null)
            {
                return false;
            }

            var targetVar = NormalizeScriptVariableTargetName(QuestConditionInfo.sParam2);
            if (string.IsNullOrWhiteSpace(targetVar) || string.Equals(targetVar, "0", StringComparison.Ordinal))
            {
                return true;
            }

            var stdItem = M2Share.UserEngine?.GetStdItem(matchedItem.wIndex);
            if (stdItem == null)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKITEMWLOOKS);
                return false;
            }

            var looks = stdItem.Looks;
            if (SetValValue(PlayObject, targetVar, looks) || SetValValue(PlayObject, targetVar, looks.ToString()))
            {
                return true;
            }

            ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKITEMWLOOKS);
            return false;
        }

        private static TUserItem GotoLable_CheckItemWSlots(TPlayObject PlayObject, int nParam, params int[] slots)
        {
            TUserItem result = null;
            var nCount = 0;
            for (var i = 0; i < slots.Length; i++)
            {
                var userItem = GotoLable_GetUseItem(PlayObject, slots[i]);
                if (userItem == null)
                {
                    continue;
                }

                result = userItem;
                nCount++;
            }

            return nCount >= nParam ? result : null;
        }

        private static TUserItem GotoLable_GetUseItem(TPlayObject PlayObject, int slot)
        {
            if (PlayObject?.m_UseItems == null
                || slot < PlayObject.m_UseItems.GetLowerBound(0)
                || slot > PlayObject.m_UseItems.GetUpperBound(0))
            {
                return null;
            }

            var userItem = PlayObject.m_UseItems[slot];
            return userItem != null && userItem.wIndex > 0 ? userItem : null;
        }

        private static TUserItem GotoLable_CheckItemWByPartialName(TPlayObject PlayObject, string sItemType, ref int nCount)
        {
            TUserItem result = null;
            nCount = 0;
            if (PlayObject?.m_UseItems == null || M2Share.UserEngine == null)
            {
                return null;
            }

            for (var i = PlayObject.m_UseItems.GetLowerBound(0); i <= PlayObject.m_UseItems.GetUpperBound(0); i++)
            {
                var userItem = PlayObject.m_UseItems[i];
                if (userItem == null || userItem.wIndex <= 0)
                {
                    continue;
                }

                var itemName = M2Share.UserEngine.GetStdItemName(userItem.wIndex) ?? string.Empty;
                if (itemName.IndexOf(sItemType, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                result = userItem;
                nCount++;
            }

            return result;
        }

        private bool GotoLable_CheckStringList(TPlayObject PlayObject, string sHumName, string sListFileName)
        {
            bool result = false;
            StringList LoadList;
            sListFileName = ResolveEnvirActionFilePath(PlayObject, sListFileName);
            if (File.Exists(sListFileName))
            {
                LoadList = new StringList();
                try
                {
                    LoadList.LoadFromFile(sListFileName);
                }
                catch
                {
                    M2Share.MainOutMessage("loading fail.... => " + sListFileName);
                }
                for (var i = 0; i < LoadList.Count; i++)
                {
                    if (string.Compare(LoadList[i].Trim(), sHumName, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        result = true;
                        break;
                    }
                }
                LoadList = null;
            }
            else
            {
                M2Share.MainOutMessage("file not found => " + sListFileName);
            }
            return result;
        }

        private bool GotoLable_CheckOprateOnDiskCommand(TPlayObject PlayObject, int commandCode, string commandName, string sListFileName)
        {
            if (GameSvr.Scripting.EnvirRuntimeDataService.IsOprateOnDiskCommandAllowed(commandCode))
            {
                return true;
            }

            M2Share.MainOutMessage("[OprateOnDiskCmd] NPC硬盘命令未在 OprateOnDiskCmd.txt 白名单中，已拒绝执行。"
                + " Cmd:" + commandName
                + "(" + commandCode + ")"
                + " NPC:" + (m_sCharName ?? string.Empty)
                + " Player:" + (PlayObject?.m_sCharName ?? string.Empty)
                + " File:" + (sListFileName ?? string.Empty));
            return false;
        }

        private void GotoLable_QuestCheckCondition_SetVal(TPlayObject PlayObject, string sIndex, int nCount)
        {
            var n14 = M2Share.GetValNameNo(sIndex);
            if (n14 >= 0)
            {
                if (M2Share.IsPlayerPValNo(n14))
                {
                    PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)] = nCount;
                }
                else if (HUtil32.RangeInDefined(n14, 100, 119))
                {
                    M2Share.g_Config.GlobalVal[n14 - 100] = nCount;
                    M2Share.SaveGlobalConfig();
                }
                else if (M2Share.IsPlayerDValNo(n14))
                {
                    PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)] = nCount;
                }
                else if (M2Share.IsPlayerMValNo(n14))
                {
                    PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)] = nCount;
                }
                else if (M2Share.IsGlobalIValNo(n14))
                {
                    M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)] = (short)nCount;
                }
                else if (M2Share.IsPlayerNValNo(n14))
                {
                    PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)] = nCount;
                }
            }
        }

        private bool GotoLable_QuestCheckCondition_CheckDieMon(TPlayObject PlayObject, string MonName)
        {
            bool result = string.IsNullOrEmpty(MonName);
            if ((PlayObject.m_LastHiter != null) && (PlayObject.m_LastHiter.m_sCharName == MonName))
            {
                result = true;
            }
            return result;
        }

        private bool GotoLable_QuestCheckCondition_CheckKillMon(TPlayObject PlayObject, string MonName)
        {
            bool result = string.IsNullOrEmpty(MonName);
            if ((PlayObject.m_TargetCret != null) && (PlayObject.m_TargetCret.m_sCharName == MonName))
            {
                result = true;
            }
            return result;
        }

        public bool GotoLable_QuestCheckCondition_CheckRandomNo(TPlayObject PlayObject, string sNumber)
        {
            return PlayObject != null && string.Equals(PlayObject.m_sRandomNo, sNumber ?? string.Empty, StringComparison.Ordinal);
        }

        public bool GotoLable_QuestCheckCondition_CanVerifyCode(TPlayObject PlayObject)
        {
            return PlayObject != null && !PlayObject.m_boVerifyCodePending;
        }

        public bool GotoLable_QuestCheckCondition_CheckVerifyCode(TPlayObject PlayObject)
        {
            return PlayObject != null && PlayObject.m_boVerifyCodePassed;
        }

        private string GotoLable_QuestCheckCondition_ResolveRandomNoInput(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, string sMsg)
        {
            if (!string.IsNullOrEmpty(sMsg))
            {
                return sMsg;
            }

            var scriptInput = QuestConditionInfo?.sParam1 ?? string.Empty;
            if (string.IsNullOrEmpty(scriptInput))
            {
                return string.Empty;
            }

            var resolvedValue = string.Empty;
            if (GetValValue(PlayObject, scriptInput, ref resolvedValue))
            {
                return resolvedValue;
            }

            return GetLineVariableText(PlayObject, scriptInput);
        }

        private bool GotoLable_QuestCheckCondition_CheckUserDateType(TPlayObject PlayObject, string charName, string sListFileName, string sDay, string param1, string param2)
        {
            string sText = string.Empty;
            string Name = string.Empty;
            string ssDay = string.Empty;
            var result = false;
            sListFileName = ResolveEnvirActionFilePath(PlayObject, sListFileName);
            var LoadList = new StringList();
            try
            {
                if (File.Exists(sListFileName))
                {
                    try
                    {
                        LoadList.LoadFromFile(sListFileName);
                    }
                    catch
                    {
                        M2Share.MainOutMessage("loading fail.... => " + sListFileName);
                    }
                }
                var nDay = HUtil32.Str_ToInt(sDay, 0);
                for (var i = 0; i < LoadList.Count; i++)
                {
                    sText = LoadList[i].Trim();
                    sText = HUtil32.GetValidStrCap(sText, ref Name, new string[] { " ", "\t" });
                    Name = Name.Trim();
                    if (charName == Name)
                    {
                        ssDay = sText.Trim();
                        var nnday = HUtil32.Str_ToDate(ssDay);
                        var UseDay = HUtil32.Round(DateTime.Today.ToOADate() - nnday.ToOADate());
                        var LastDay = nDay - UseDay;
                        if (LastDay < 0)
                        {
                            result = true;
                            LastDay = 0;
                        }
                        GotoLable_QuestCheckCondition_SetVal(PlayObject, param1, UseDay);
                        GotoLable_QuestCheckCondition_SetVal(PlayObject, param2, LastDay);
                        return result;
                    }
                }
            }
            finally
            {
                //LoadList.Free;
            }
            return result;
        }

        private bool GotoLableQuestCheckCondition(TPlayObject PlayObject, IList<TQuestConditionInfo> ConditionList, string sMsg, ref string sC, ref TUserItem UserItem)
        {
            bool result = true;
            TQuestConditionInfo QuestConditionInfo;
            int n10 = 0;
            int n14 = 0;
            int n18 = 0;
            int n1C = 0;
            int nMaxDura = 0;
            int nDura = 0;
            int Hour = 0;
            int Min = 0;
            int Sec = 0;
            int MSec = 0;
            GoodItem StdItem;
            var RootPlayObject = PlayObject;
            for (var i = 0; i < ConditionList.Count; i++)
            {
                if (!ScriptExecutionBudget.TryConsumeInstruction("txt-condition"))
                {
                    return false;
                }

                QuestConditionInfo = ConditionList[i];
                var aggregateBeforeCondition = result;
                var conditionResult = true;
                if (!TryResolveScriptConditionTarget(RootPlayObject, QuestConditionInfo, out var ConditionPlayObject))
                {
                    conditionResult = false;
                }
                else
                {
                    PlayObject = ConditionPlayObject;
                    result = true;
                    try
                    {
                        switch (QuestConditionInfo.nCmdCode)
                {
                    case M2Share.nCHECKUSERDATE:
                        result = ConditionOfCheckUserDate(PlayObject, QuestConditionInfo);
                        break;
                    case M2Share.nSC_CHECKRANDOMNO:
                        result = GotoLable_QuestCheckCondition_CheckRandomNo(
                            PlayObject,
                            GotoLable_QuestCheckCondition_ResolveRandomNoInput(PlayObject, QuestConditionInfo, sMsg));
                        break;
                    case M2Share.nSC_CANVERIFYCODE:
                        result = GotoLable_QuestCheckCondition_CanVerifyCode(PlayObject);
                        break;
                    case M2Share.nSC_CHECKVERIFYCODE:
                        result = GotoLable_QuestCheckCondition_CheckVerifyCode(PlayObject);
                        break;
                    case M2Share.nCheckDiemon:
                        result = GotoLable_QuestCheckCondition_CheckDieMon(PlayObject, QuestConditionInfo.sParam1);
                        break;
                    case M2Share.ncheckkillplaymon:
                        result = GotoLable_QuestCheckCondition_CheckKillMon(PlayObject, QuestConditionInfo.sParam1);
                        break;
                    case M2Share.nCHECK:
                        result = GotoLable_QuestCheckCondition_CheckQuestFlags(PlayObject, QuestConditionInfo);
                        break;
                    case M2Share.nRANDOM:
                        if (M2Share.RandomNumber.Random(QuestConditionInfo.nParam1) != 0)
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_RANDOMEX:
                        if (!ConditionOfRandomEx(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_PRINTUSETIME:
                        result = ConditionOfPrintUseTime(PlayObject, QuestConditionInfo);
                        break;
                    case M2Share.nGENDER:
                        if (String.Compare(QuestConditionInfo.sParam1, M2Share.sMAN, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (PlayObject.m_btGender != PlayGender.Man)
                            {
                                result = false;
                            }
                        }
                        else
                        {
                            if (PlayObject.m_btGender != PlayGender.WoMan)
                            {
                                result = false;
                            }
                        }
                        break;
                    case M2Share.nDAYTIME:
                        if (String.Compare(QuestConditionInfo.sParam1, M2Share.sSUNRAISE, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (M2Share.g_nGameTime != 0)
                            {
                                result = false;
                            }
                        }
                        if (String.Compare(QuestConditionInfo.sParam1, M2Share.sDAY, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (M2Share.g_nGameTime != 1)
                            {
                                result = false;
                            }
                        }
                        if (String.Compare(QuestConditionInfo.sParam1, M2Share.sSUNSET, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (M2Share.g_nGameTime != 2)
                            {
                                result = false;
                            }
                        }
                        if (String.Compare(QuestConditionInfo.sParam1, M2Share.sNIGHT, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (M2Share.g_nGameTime != 3)
                            {
                                result = false;
                            }
                        }
                        break;
                    case M2Share.nCHECKOPEN:
                        n14 = HUtil32.Str_ToInt(QuestConditionInfo.sParam1, 0);
                        n18 = HUtil32.Str_ToInt(QuestConditionInfo.sParam2, 0);
                        n10 = PlayObject.GetQuestUnitOpenStatus(n14);
                        if (n10 == 0)
                        {
                            if (n18 != 0)
                            {
                                result = false;
                            }
                        }
                        else
                        {
                            if (n18 == 0)
                            {
                                result = false;
                            }
                        }
                        break;
                    case M2Share.nCHECKUNIT:
                        n14 = HUtil32.Str_ToInt(QuestConditionInfo.sParam1, 0);
                        n18 = HUtil32.Str_ToInt(QuestConditionInfo.sParam2, 0);
                        n10 = PlayObject.GetQuestUnitStatus(n14);
                        if (n10 == 0)
                        {
                            if (n18 != 0)
                            {
                                result = false;
                            }
                        }
                        else
                        {
                            if (n18 == 0)
                            {
                                result = false;
                            }
                        }
                        break;
                    case M2Share.nCHECKLEVEL:
                        if (!ConditionOfCheckLevel(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nCHECKJOB:
                        if (!ConditionOfCheckJob(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nCHECKBBCOUNT:
                        if (!ConditionOfCheckBBCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nCHECKCREDITPOINT:
                        if (!ConditionOfCheckCreditPoint(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nCHECKITEM:
                        var checkItemName = ResolveFoundryArgument(
                            PlayObject,
                            ResolveActionTextOrLiteral(PlayObject, QuestConditionInfo.sParam1)).Trim();
                        var checkItemCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
                        if (string.IsNullOrWhiteSpace(checkItemName) || checkItemCount <= 0)
                        {
                            ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sCHECKITEM);
                            result = false;
                            break;
                        }

                        var partialItemNameMatch = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, 0) != 0;
                        var includeCustomItemName = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam4, 0) == 1;
                        UserItem = PlayObject.QuestCheckItem(checkItemName, ref n1C, ref nMaxDura, ref nDura, partialItemNameMatch, includeCustomItemName);
                        if (n1C < checkItemCount)
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKITEMS:
                        if (!ConditionOfCheckItems(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKBAGITEMS:
                        if (!ConditionOfCheckBagItems(PlayObject, QuestConditionInfo, false, M2Share.sSC_CHECKBAGITEMS))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CACHECHECKBAGITEMS:
                        if (!ConditionOfCheckBagItems(PlayObject, QuestConditionInfo, true, M2Share.sSC_CACHECHECKBAGITEMS))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nCHECKITEMW:
                        UserItem = GotoLable_CheckItemW(PlayObject, QuestConditionInfo);
                        if (UserItem == null)
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKITEMWLOOKS:
                        if (!ConditionOfCheckItemWLooks(PlayObject, QuestConditionInfo, out UserItem))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nCHECKGOLD:
                        n14 = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
                        if (n14 < 0)
                        {
                            ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sCHECKGOLD);
                            result = false;
                        }
                        else if (PlayObject.m_nGold < n14)
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nISTAKEITEM:
                        if (sC != QuestConditionInfo.sParam1)
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nCHECKDURA:
                        UserItem = PlayObject.QuestCheckItem(QuestConditionInfo.sParam1, ref n1C, ref nMaxDura, ref nDura);
                        if (HUtil32.Round(nDura / 1000) < QuestConditionInfo.nParam2)
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nCHECKDURAEVA:
                        UserItem = PlayObject.QuestCheckItem(QuestConditionInfo.sParam1, ref n1C, ref nMaxDura, ref nDura);
                        if (n1C > 0)
                        {
                            if (HUtil32.Round(nMaxDura / n1C / 1000) < QuestConditionInfo.nParam2)
                            {
                                result = false;
                            }
                        }
                        else
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nDAYOFWEEK:
                        if (HUtil32.CompareLStr(QuestConditionInfo.sParam1, M2Share.sSUN, M2Share.sSUN.Length))
                        {
                            if ((int)DateTime.Now.DayOfWeek != 1)
                            {
                                result = false;
                            }
                        }
                        if (HUtil32.CompareLStr(QuestConditionInfo.sParam1, M2Share.sMON, M2Share.sMON.Length))
                        {
                            if ((int)DateTime.Now.DayOfWeek != 2)
                            {
                                result = false;
                            }
                        }
                        if (HUtil32.CompareLStr(QuestConditionInfo.sParam1, M2Share.sTUE, M2Share.sTUE.Length))
                        {
                            if ((int)DateTime.Now.DayOfWeek != 3)
                            {
                                result = false;
                            }
                        }
                        if (HUtil32.CompareLStr(QuestConditionInfo.sParam1, M2Share.sWED, M2Share.sWED.Length))
                        {
                            if ((int)DateTime.Now.DayOfWeek != 4)
                            {
                                result = false;
                            }
                        }
                        if (HUtil32.CompareLStr(QuestConditionInfo.sParam1, M2Share.sTHU, M2Share.sTHU.Length))
                        {
                            if ((int)DateTime.Now.DayOfWeek != 5)
                            {
                                result = false;
                            }
                        }
                        if (HUtil32.CompareLStr(QuestConditionInfo.sParam1, M2Share.sFRI, M2Share.sFRI.Length))
                        {
                            if ((int)DateTime.Now.DayOfWeek != 6)
                            {
                                result = false;
                            }
                        }
                        if (HUtil32.CompareLStr(QuestConditionInfo.sParam1, M2Share.sSAT, M2Share.sSAT.Length))
                        {
                            if ((int)DateTime.Now.DayOfWeek != 7)
                            {
                                result = false;
                            }
                        }
                        break;
                    case M2Share.nHOUR:
                        if ((QuestConditionInfo.nParam1 != 0) && (QuestConditionInfo.nParam2 == 0))
                        {
                            QuestConditionInfo.nParam2 = QuestConditionInfo.nParam1;
                        }
                        Hour = DateTime.Now.Hour;
                        Min = DateTime.Now.Minute;
                        Sec = DateTime.Now.Second;
                        MSec = DateTime.Now.Millisecond;
                        if ((Hour < QuestConditionInfo.nParam1) || (Hour > QuestConditionInfo.nParam2))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nMIN:
                        if ((QuestConditionInfo.nParam1 != 0) && (QuestConditionInfo.nParam2 == 0))
                        {
                            QuestConditionInfo.nParam2 = QuestConditionInfo.nParam1;
                        }
                        Hour = DateTime.Now.Hour;
                        Min = DateTime.Now.Minute;
                        Sec = DateTime.Now.Second;
                        MSec = DateTime.Now.Millisecond;
                        if ((Min < QuestConditionInfo.nParam1) || (Min > QuestConditionInfo.nParam2))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nCHECKPKPOINT:
                        if (PlayObject.PKLevel() < QuestConditionInfo.nParam1)
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nCHECKLUCKYPOINT:
                        if (PlayObject.m_nBodyLuckLevel < QuestConditionInfo.nParam1)
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKLUCKPOINT:
                        if (!ConditionOfCheckLuckPoint(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nCHECKMONMAP:
                        if (!ConditionOfCheckMonMap(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nCHECKMONAREA:
                        if (!ConditionOfCheckMonArea(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nCHECKHUM:
                        if (M2Share.UserEngine.GetMapHuman(QuestConditionInfo.sParam1) < QuestConditionInfo.nParam2)
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nCHECKBAGGAGE:
                        if (PlayObject.IsEnoughBag())
                        {
                            if (QuestConditionInfo.sParam1 != "")
                            {
                                result = false;
                                StdItem = M2Share.UserEngine.GetStdItem(QuestConditionInfo.sParam1);
                                if (StdItem != null)
                                {
                                    if (PlayObject.IsAddWeightAvailable(StdItem.Weight))
                                    {
                                        result = true;
                                    }
                                }
                            }
                        }
                        else
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nCHECKNAMELIST:
                        if (!GotoLable_CheckOprateOnDiskCommand(PlayObject, QuestConditionInfo.nCmdCode, M2Share.sCHECKNAMELIST, QuestConditionInfo.sParam1)
                            || !GotoLable_CheckStringList(PlayObject, PlayObject.m_sCharName, QuestConditionInfo.sParam1))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nCHECKACCOUNTLIST:
                        if (!GotoLable_CheckOprateOnDiskCommand(PlayObject, QuestConditionInfo.nCmdCode, M2Share.sCHECKACCOUNTLIST, QuestConditionInfo.sParam1)
                            || !GotoLable_CheckStringList(PlayObject, PlayObject.m_sUserID, QuestConditionInfo.sParam1))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nCHECKIPLIST:
                        if (!GotoLable_CheckOprateOnDiskCommand(PlayObject, QuestConditionInfo.nCmdCode, M2Share.sCHECKIPLIST, QuestConditionInfo.sParam1)
                            || !GotoLable_CheckStringList(PlayObject, PlayObject.m_sIPaddr, QuestConditionInfo.sParam1))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nEQUAL:
                        result = EqualData(PlayObject, QuestConditionInfo);
                        break;
                    case M2Share.nLARGE:
                        result = LargeData(PlayObject, QuestConditionInfo);
                        break;
                    case M2Share.nSMALL:
                        result = Smalldata(PlayObject, QuestConditionInfo);
                        break;
                    case M2Share.nSC_ELARGE:
                        result = LargeData(PlayObject, QuestConditionInfo);
                        break;
                    case M2Share.nSC_ESMALL:
                        result = Smalldata(PlayObject, QuestConditionInfo);
                        break;
                    case M2Share.nSC_ISSYSOP:
                        if (!(PlayObject.m_btPermission >= 4))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISADMIN:
                        if (!(PlayObject.m_btPermission >= 6))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKGROUPCOUNT:
                        if (!ConditionOfCheckGroupCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_TESTTEAM:
                        if (!ConditionOfTestTeam(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_STARTDAILYQUEST:
                        if (!ConditionOfStartDailyQuest(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKDAILYQUEST:
                        if (!ConditionOfCheckDailyQuest(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKWEAPONATOM:
                        if (!ConditionOfCheckWeaponAtom(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKWEAPONMCTYPE:
                        if (!ConditionOfCheckWeaponMcType(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CANHAVESHOOTER:
                        if (!ConditionOfCanHaveShooter(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSHOOTER:
                        if (!ConditionOfCheckShooter(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSAVEDSHOOTER:
                        if (!ConditionOfCheckSavedShooter(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CANCHARGESHOOTER:
                        if (!ConditionOfCanChargeShooter(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKGMETERM:
                        if (!ConditionOfCheckGmeTerm(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKOPENGME:
                        if (!ConditionOfCheckOpenGme(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKENTERGMEMAP:
                        if (!ConditionOfCheckEnterGmeMap(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKREFINEITEM:
                        if (!ConditionOfCheckRefineItem(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ONERROR:
                        result = ConditionOfOnError(PlayObject, QuestConditionInfo);
                        break;
                    case M2Share.nSC_HASWEAPONATOM:
                        if (!ConditionOfHasWeaponAtom(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKACCESSORY:
                        if (!ConditionOfCheckAccessory(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKARMOR:
                        if (!ConditionOfCheckArmor(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKPOSEDIR:
                        if (!ConditionOfCheckPoseDir(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKPOSELEVEL:
                        if (!ConditionOfCheckPoseLevel(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKPOSEGENDER:
                        if (!ConditionOfCheckPoseGender(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKPOSEACTOR:
                        if (!ConditionOfCheckPoseActor(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKLEVELEX:
                        if (!ConditionOfCheckLevelEx(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKBONUSPOINT:
                        if (!ConditionOfCheckBonusPoint(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMARRY:
                        if (!ConditionOfCheckMarry(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKDEARONLINE:
                        if (!ConditionOfCheckDearOnline(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKDEARONMAP:
                        if (!ConditionOfCheckDearOnMap(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMARRIAGERING:
                        if (!ConditionOfCheckMarriageRing(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKPOSEMARRY:
                        if (!ConditionOfCheckPoseMarry(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMARRYCOUNT:
                        if (!ConditionOfCheckMarryCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMASTER:
                        if (!ConditionOfCheckMaster(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_HAVEMASTER:
                        if (!ConditionOfHaveMaster(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKPOSEMASTER:
                        if (!ConditionOfCheckPoseMaster(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_POSEHAVEMASTER:
                        if (!ConditionOfPoseHaveMaster(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKISMASTER:
                        if (!ConditionOfCheckIsMaster(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKISPRENTICE:
                        if (!ConditionOfCheckIsPrentice(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMASTERONLINE:
                        if (!ConditionOfCheckMasterOnline(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMASTERONMAP:
                        if (!ConditionOfCheckMasterOnMap(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_HASGUILD:
                        if (!ConditionOfCheckHaveGuild(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISGUILDMASTER:
                        if (!ConditionOfCheckIsGuildMaster(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKCASTLEMASTER:
                        if (!ConditionOfCheckIsCastleMaster(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISCASTLEGUILD:
                        if (!ConditionOfCheckIsCastleaGuild(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISATTACKGUILD:
                        if (!ConditionOfCheckIsAttackGuild(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISDEFENSEGUILD:
                        if (!ConditionOfCheckIsDefenseGuild(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CANPROPOSECASTLEWAR:
                        if (!ConditionOfCanProposeCastleWar(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISONCASTLEWAR:
                        if (!ConditionOfIsOnCastleWar(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISONREADYCASTLEWAR:
                        if (!ConditionOfIsOnReadyCastleWar(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKCASTLEDOOR:
                        if (!ConditionOfCheckCastleDoorStatus(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISATTACKALLYGUILD:
                        if (!ConditionOfCheckIsAttackAllyGuild(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISDEFENSEALLYGUILD:
                        if (!ConditionOfCheckIsDefenseAllyGuild(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKPOSEISMASTER:
                        if (!ConditionOfCheckPoseIsMaster(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKNAMEIPLIST:
                        if (!ConditionOfCheckNameIPList(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKACCOUNTIPLIST:
                        if (!ConditionOfCheckAccountIPList(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSLAVECOUNT:
                        if (!ConditionOfCheckSlaveCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISNEWHUMAN:
                        if (!PlayObject.m_boNewHuman)
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMEMBERTYPE:
                        if (!ConditionOfCheckMemberType(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMEMBERLEVEL:
                        if (!ConditionOfCheckMemBerLevel(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKGAMEGOLD:
                        if (!ConditionOfCheckGameGold(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKGAMEPOINT:
                        if (!ConditionOfCheckGamePoint(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKGAMEGLORY:
                        if (!ConditionOfCheckGameGlory(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKNATION:
                        if (!ConditionOfCheckNation(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKNATIONHUMCOUNT:
                        if (!ConditionOfCheckNationHumCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKNATIONNAMEEXISTS:
                        if (!ConditionOfCheckNationNameExists(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISNATIONKING:
                        if (!ConditionOfIsNationKing(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKNAMELISTPOSITION:
                        if (!GotoLable_CheckOprateOnDiskCommand(PlayObject, QuestConditionInfo.nCmdCode, M2Share.sSC_CHECKNAMELISTPOSITION, QuestConditionInfo.sParam1)
                            || !ConditionOfCheckNameListPostion(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKGUILDLIST:
                        if (PlayObject.m_MyGuild != null)
                        {
                            if (!GotoLable_CheckOprateOnDiskCommand(PlayObject, QuestConditionInfo.nCmdCode, M2Share.sSC_CHECKGUILDLIST, QuestConditionInfo.sParam1)
                                || !GotoLable_CheckStringList(PlayObject, PlayObject.m_MyGuild.sGuildName, QuestConditionInfo.sParam1))
                            {
                                result = false;
                            }
                        }
                        else
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKRENEWLEVEL:
                        if (!ConditionOfCheckReNewLevel(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSLAVELEVEL:
                        if (!ConditionOfCheckSlaveLevel(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSLAVENAME:
                        if (!ConditionOfCheckSlaveName(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKCREDITPOINT:
                        if (!ConditionOfCheckCreditPoint(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKFAME:
                        if (!ConditionOfCheckFame(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKOFGUILD:
                        if (!ConditionOfCheckOfGuild(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKPAYMENT:
                        if (!ConditionOfCheckPayMent(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKUSEITEM:
                        if (!ConditionOfCheckUseItem(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKBAGSIZE:
                        if (!ConditionOfCheckBagSize(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKLISTCOUNT:
                        if (!ConditionOfCheckListCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKHUMBAG:
                        if (!ConditionOfCheckHumBag(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKDUMMYCOUNT:
                        if (!ConditionOfCheckDummyCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMAPDUMMYCOUNT:
                        if (!ConditionOfCheckMapDummyCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKHEROGROUP:
                        if (!ConditionOfCheckHeroGroup(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKHEROLOYAL:
                        if (!ConditionOfCheckHeroLoyal(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKANGRYVALUE:
                        if (!ConditionOfCheckAngryValue(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKBAGITEMCOUNTEX:
                        if (!ConditionOfCheckBagItemCountEx(PlayObject, QuestConditionInfo, out UserItem))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKBOXITEMCOUNT:
                        if (!ConditionOfCheckBoxItemCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKCLIENTHEIGHT:
                        if (!ConditionOfCheckClientHeight(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKCLIENTWIDTH:
                        if (!ConditionOfCheckClientWidth(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKHEROONLINE:
                        if (!ConditionOfCheckHeroOnline(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSHOWGODBLESS:
                        if (!ConditionOfCheckShowGodBless(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKOPENGODBLESS:
                        if (!ConditionOfCheckOpenGodBless(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKHEROPKPOINT:
                        if (!ConditionOfCheckHeroPkPoint(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKHEROJOB:
                        if (!ConditionOfCheckHeroJob(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKHEROLEVEL:
                        if (!ConditionOfCheckHeroLevel(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKASSESSHERO:
                        if (!ConditionOfCheckAssessHero(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKDEPUTYHERO:
                        if (!ConditionOfCheckDeputyHero(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKHEROAUTOPRACTICE:
                        if (!ConditionOfCheckHeroAutoPractice(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKHEROSUCKDAMAGE:
                        if (!ConditionOfCheckHeroSuckDamage(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKDC:
                        if (!ConditionOfCheckDC(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMC:
                        if (!ConditionOfCheckMC(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSC:
                        if (!ConditionOfCheckSC(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKHP:
                        if (!ConditionOfCheckHP(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKHPPER:
                        if (!ConditionOfCheckHpPer(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMP:
                        if (!ConditionOfCheckMP(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMPPER:
                        if (!ConditionOfCheckMpPer(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKITEMTYPE:
                        if (!ConditionOfCheckItemType(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKITEMLIMIT:
                        if (!ConditionOfCheckItemLimit(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKITEMLIMITCOUNT:
                        if (!ConditionOfCheckItemLimitCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_GETDUELMAP:
                        result = ConditionOfGetDuelMap(PlayObject, QuestConditionInfo);
                        break;
                    case M2Share.nSC_CHECKMAPDUELING:
                        result = ConditionOfCheckMapDueling(PlayObject, QuestConditionInfo);
                        break;
                    case M2Share.nSC_CHECKHUMDUELING:
                        result = ConditionOfCheckHumDueling(PlayObject, QuestConditionInfo);
                        break;
                    case M2Share.nSC_CHECKWEAPONLEVEL:
                        if (!ConditionOfCheckWeaponLevel(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKDLGITEMTYPE:
                        if (!ConditionOfCheckDlgItemType(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKEXP:
                        if (!ConditionOfCheckExp(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKCASTLEGOLD:
                        if (!ConditionOfCheckCastleGold(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_PASSWORDERRORCOUNT:
                        if (!ConditionOfCheckPasswordErrorCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISLOCKPASSWORD:
                        if (!ConditionOfIsLockPassword(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISLOCKSTORAGE:
                        if (!ConditionOfIsLockStorage(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKBUILDPOINT:
                        if (!ConditionOfCheckGuildBuildPoint(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKAURAEPOINT:
                        if (!ConditionOfCheckGuildAuraePoint(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSTABILITYPOINT:
                        if (!ConditionOfCheckStabilityPoint(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKFLOURISHPOINT:
                        if (!ConditionOfCheckFlourishPoint(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKCONTRIBUTION:
                        if (!ConditionOfCheckContribution(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKRANGEMONCOUNT:
                        if (!ConditionOfCheckRangeMonCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSTOPM2MAKEMON:
                        if (!ConditionOfCheckStopM2MakeMon(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKVARINLIST:
                        if (!ConditionOfCheckVarInList(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKLISTALLDIGIT:
                        if (!ConditionOfCheckListAllDigit(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSHOPSTALLSTATUS:
                        if (!ConditionOfCheckShopStallStatus(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMYSHOP:
                        if (!ConditionOfCheckMyShop(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CANMOVEECTYPE:
                        if (!ConditionOfCanMoveEctype(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSHOPNAME:
                        if (!ConditionOfCheckShopName(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSELFRANKNO:
                        if (!ConditionOfCheckSelfRankNo(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKDICTALLDIGIT:
                        if (!ConditionOfCheckDictAllDigit(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKFENGHAO:
                        if (!ConditionOfCheckFengHao(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSCRIPTPARAM:
                        if (!ConditionOfCheckScriptParam(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKFULLBEAD:
                        if (!ConditionOfCheckFullBead(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKINDICT:
                        if (!ConditionOfCheckInDict(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKRANGEMAPMAGICEVENTCOUNT:
                        if (!ConditionOfCheckRangeMapMagicEventCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKITEMADDVALUE:
                        if (!ConditionOfCheckItemAddValue(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKITEMFLUTEINDEXHASSTONE:
                        if (!ConditionOfCheckItemFluteIndexHasStone(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKNEWITEMVALUE:
                        if (!ConditionOfCheckNewItemValue(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKCUSTOMITEMVALUE:
                        if (!ConditionOfCheckCustomItemValue(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_GETCUSTOMITEMVALUE:
                        if (!ConditionOfGetCustomItemValue(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKCUSTOMITEMPROGRESSBARVALUE:
                        if (!ConditionOfCheckCustomItemProgressBarValue(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_GETCUSTOMITEMPROGRESSBARVALUE:
                        if (!ConditionOfGetCustomItemProgressBarValue(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_GETNEWITEMVALUE:
                        if (!ConditionOfGetNewItemValue(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKOPENLASTSKILL:
                        if (!ConditionOfCheckOpenLastSkill(PlayObject))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKREADSKILLNG:
                        if (!ConditionOfCheckReadSkillNg(PlayObject))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKNUMOFKICK:
                        if (!ConditionOfCheckNumOfKick(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKINMAPRANGE:
                        if (!ConditionOfCheckInMapRange(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKINMINIMAP:
                        if (!ConditionOfCheckInMiniMap(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CASTLECHANGEDAY:
                        if (!ConditionOfCheckCastleChageDay(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CASTLEWARDAY:
                        if (!ConditionOfCheckCastleWarDay(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ONLINELONGMIN:
                        if (!ConditionOfCheckOnlineLongMin(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKONLINE:
                        if (!ConditionOfCheckOnline(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKONLINEPLAYCOUNT:
                        if (!ConditionOfCheckOnlinePlayCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_COMPARETEXT:
                        if (!ConditionOfCompareText(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKCONTAINSTEXT:
                        if (!ConditionOfAnsiContainsText(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKCONTAINSTEXTLIST:
                        if (!ConditionOfCheCkContAinsTextList(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKCONTAINSTEXTLISTEX:
                        if (!ConditionOfCheCkContAinsTextListEx(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKTEXTLIST:
                        if (!ConditionOfCheckTextList(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_GETSTRINGPOSEX:
                        if (!ConditionOfGetStringPosEx(PlayObject, QuestConditionInfo, false, M2Share.sSC_GETSTRINGPOSEX))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CACHEGETSTRINGPOSEX:
                        if (!ConditionOfGetStringPosEx(PlayObject, QuestConditionInfo, true, M2Share.sSC_CACHEGETSTRINGPOSEX))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKTEXTLENGTH:
                        if (!ConditionOfCheckTextLength(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKITEMSTATE:
                        if (!ConditionOfCheckItemState(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKCANUSEITEM:
                        if (!ConditionOfCheckCanUseItem(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKITEMBIND:
                        if (!ConditionOfCheckItemBind(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKUSEITEMBIND:
                        if (!ConditionOfCheckUseItemBind(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKUSEITEMSTARSLEVEL:
                        if (!ConditionOfCheckUseItemStarsLevel(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKITEMNEWADDVALUE:
                        if (!ConditionOfCheckItemNewAddValue(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKITEMNEWADDVALUECOUNT:
                        if (!ConditionOfCheckItemNewAddValueCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKREFINEWEAPON:
                        if (!ConditionOfCheckRefineWeapon(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKBAGITEMSTARSLEVEL:
                        if (!ConditionOfCheckBagItemStarsLevel(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKBAGITEMINLIST:
                        if (!ConditionOfCheckBagItemInList(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKIPUTTEM:
                        if (!ConditionOfCheckIputtem(PlayObject))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMEMORYITEM:
                        if (!ConditionOfCheckMemoryItem(PlayObject))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKITEMADDVALUEEX:
                        if (!ConditionOfCheckItemAddValueEx(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMINE:
                        if (!ConditionOfCheckMine(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_TAKEMINE:
                        if (!ConditionOfCheckMine(PlayObject, QuestConditionInfo, M2Share.sSC_TAKEMINE))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKFOUNDRYITEM:
                        if (!ConditionOfCheckFoundryItem(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKITEMNAMECOLOR:
                        if (!ConditionOfCheckItemNameColor(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKITEMDURA:
                        if (!ConditionOfCheckItemDura(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKTAKEONITEM:
                        if (!ConditionOfCheckTakeOnItem(PlayObject, QuestConditionInfo, sC))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKTAKEOFFITEM:
                        if (!ConditionOfCheckTakeOffItem(PlayObject, QuestConditionInfo, sC))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKDLGITEMADDVALUE:
                        if (!ConditionOfCheckDlgItemAddValue(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKDLGITEMNAME:
                        if (!ConditionOfCheckDlgItemName(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISDUPMODE:
                        if (!ConditionOfIsDupMode(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_MAPHUMISSAMEGUILD:
                        if (!ConditionOfMapHumIsSameGuild(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISSAMEGUILDONMAP:
                        if (!ConditionOfIsSameGuildOnMap(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_MONTHOFYEAR:
                        if (!ConditionOfMonthOfYear(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_DAYOFMONTH:
                        if (!ConditionOfDayOfMonth(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISDUMMY:
                    case M2Share.nSC_ISAI:
                        if (!ConditionOfIsDummy(PlayObject))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISOFFLINEMODE:
                        if (!ConditionOfIsOfflineMode(PlayObject))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKATTACKMODE:
                        if (!ConditionOfCheckAttackMode(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKGUILDCHIEFITEMCOUNT:
                        if (!ConditionOfCheckChiefItemCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKNAMEDATELIST:
                        if (!ConditionOfCheckNameDateList(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKNAMEDATETIMELIST:
                        if (!ConditionOfCheckNameDateTimeList(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKGUILDMEMBER:
                        if (!ConditionOfCheckGuildMember(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKGUILDNAMEDATELIST:
                        if (!ConditionOfCheckGuildNameDateList(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMAPHUMANCOUNT:
                        if (!ConditionOfCheckMapHumanCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKRANGEHUMCOUNT:
                        if (!ConditionOfCheckRangeHumCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKBATTLESTATUS:
                        if (!ConditionOfCheckBattleStatus(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSELFSTATUS:
                        if (!ConditionOfCheckSelfStatus(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSHIELDSTATEOPEN:
                        if (!ConditionOfCheckShieldStateOpen(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSLAVEINRANGE:
                        if (!ConditionOfCheckSlaveInRange(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSTATEVALUE:
                        if (!ConditionOfCheckStateValue(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSUCKDAMAGE:
                        if (!ConditionOfCheckSuckDamage(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKUPGRADEITEMNAME:
                        if (!ConditionOfCheckUpgradeItemName(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_FINDMONPOINT:
                        if (!ConditionOfFindMonPoint(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMAPMONCOUNT:
                        if (!ConditionOfCheckMapMonCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMAPSAMEMONCOUNT:
                        if (!ConditionOfCheckMapSameMonCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKVAR:
                        if (!ConditionOfCheckVar(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSERVER:
                    case M2Share.nSC_CHECKSERVERNAME:
                        if (!ConditionOfCheckServerName(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKISONMAP:
                        if (!ConditionOfCheckIsOnMap(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_KILLBYHUM:
                        if (!ConditionOfKillByHum(PlayObject))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKKILLBYHUM:
                        if (!ConditionOfCheckKillByHum(PlayObject))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_KILLBYMON:
                        if ((PlayObject.m_LastHiter != null) && (PlayObject.m_LastHiter.m_btRaceServer == Grobal2.RC_PLAYOBJECT))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKINSAFEZONE:
                        if (!PlayObject.InSafeZone())
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMAP:
                        if (!ConditionOfCheckMap(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMAPNAME:
                        if (!ConditionOfCheckMapName(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKDEATH:
                        if (!ConditionOfCheckDeath(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKRECALL:
                        if (!ConditionOfCheckRecall(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMAPMOVE:
                        if (!ConditionOfCheckMapMove(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKCURRTARGETRACE:
                        if (!ConditionOfCheckCurrTargetRace(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKHITMONNAME:
                        if (!ConditionOfCheckHitMonName(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKCURRTARGETSLAVE:
                        if (!ConditionOfCheckCurrTargetSlave(PlayObject))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKPKPOINTEX:
                        if (!ConditionOfCheckPkPointEx(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKINCURRRECT:
                        if (!ConditionOfCheckInCurrRect(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSIGNMAP:
                        if (!ConditionOfCheckSignMap(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMASKED:
                        if (!ConditionOfCheckMasked(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_INCASTLEWARAREA:
                        if (!ConditionOfInCastleWarArea(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISUNDERWAR:
                        if (!ConditionOfIsUnderWar(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKGUILDMEMBERMAXLIMIT:
                        if (!ConditionOfCheckGuildMemberMaxLimit(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKGUILDMEMBERCOUNT:
                        if (!ConditionOfCheckGuildMemberCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_GETGUILDMEMBERCOUNT:
                        if (!ConditionOfGetGuildMemberCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKPOS:
                        if (!ConditionOfCheckPos(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_REVIVESLAVE:
                        if (!ConditionOfReviveSlave(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMAGICLVL:
                        if (!ConditionOfCheckMagicLvl(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMAGIC:
                        if (!ConditionOfCheckMagic(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKMONRECALL:
                        if (!ConditionOfCheckMonRecall(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKHORSE:
                        if (!ConditionOfCheckHorse(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKRIDING:
                        if (!ConditionOfCheckRiding(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKGROUPCLASS:
                        if (!ConditionOfCheckGroupClass(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSKILL:
                        if (!ConditionOfCheckSkill(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKTRANPOINT:
                        if (!ConditionOfCheckTranPoint(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_INDEXOF:
                        if (!ConditionOfIndexOf(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISGROUPMASTER:
                        if (!ConditionOfIsGroupMaster(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_ISHIGH:
                        result = ConditionOfIsHigh(PlayObject, QuestConditionInfo);
                        break;
                    case M2Share.nSCHECKDEATHPLAYMON:
                        var s01 = string.Empty;
                        if (!GetValValue(PlayObject, QuestConditionInfo.sParam1, ref s01))
                        {
                            s01 = GetLineVariableText(PlayObject, QuestConditionInfo.sParam1);
                        }
                        result = CheckDeathOrKillMon(PlayObject, s01);
                        break;
                    case M2Share.nSCHECKKILLMOBNAME:
                        if (!ConditionOfCheckKillMonName(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKKILLSLAVENAME:
                        if (!ConditionOfCheckKillSlaveName(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSTATIONTIME:
                        if (!ConditionOfCheckStationTime(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKRANGEROUPCOUNT:
                        if (!ConditionOfCheckRangeRoupCount(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                    case M2Share.nSC_CHECKSLAVERANGE:
                        if (!ConditionOfCheckSlaveRangeEx(PlayObject, QuestConditionInfo))
                        {
                            result = false;
                        }
                        break;
                }
                }
                    finally
                    {
                        PlayObject = RootPlayObject;
                    }

                    conditionResult = result;
                }

                if (QuestConditionInfo.boNot)
                {
                    conditionResult = !conditionResult;
                }

                result = QuestConditionInfo.boOr
                    ? aggregateBeforeCondition || conditionResult
                    : aggregateBeforeCondition && conditionResult;

                if (!result && !CanNextConditionContinueWithOr(ConditionList, i))
                {
                    break;
                }
            }
            return result;
        }

        private static bool CanNextConditionContinueWithOr(IList<TQuestConditionInfo> ConditionList, int index)
        {
            return index + 1 < ConditionList.Count && ConditionList[index + 1].boOr;
        }

        private bool GotoLable_QuestCheckCondition_CheckQuestFlags(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var flagExpression = GetLineVariableText(PlayObject, QuestConditionInfo.sParam1);
            var expectedText = GetLineVariableText(PlayObject, QuestConditionInfo.sParam2);
            if (!HUtil32.IsStringNumber(expectedText)
                || !TryExpandQuestFlagList(flagExpression, out var flags))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sCHECK);
                return false;
            }

            var expectedValue = HUtil32.Str_ToInt(expectedText, 0);
            foreach (var flag in flags)
            {
                var flagStatus = PlayObject.GetQuestFalgStatus(flag);
                if ((flagStatus == 0 && expectedValue != 0)
                    || (flagStatus != 0 && expectedValue == 0))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool TryExpandQuestFlagList(string expression, out List<int> flags)
        {
            flags = new List<int>();
            if (string.IsNullOrWhiteSpace(expression))
            {
                return false;
            }

            var segments = expression.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var segment in segments)
            {
                var rangeParts = segment.Split('-', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (rangeParts.Length == 1)
                {
                    var flag = HUtil32.Str_ToInt(rangeParts[0], 0);
                    if (flag <= 0)
                    {
                        return false;
                    }

                    flags.Add(flag);
                    continue;
                }

                if (rangeParts.Length != 2)
                {
                    return false;
                }

                var start = HUtil32.Str_ToInt(rangeParts[0], 0);
                var end = HUtil32.Str_ToInt(rangeParts[1], 0);
                if (start <= 0 || end <= 0 || end < start)
                {
                    return false;
                }

                for (var flag = start; flag <= end; flag++)
                {
                    flags.Add(flag);
                }
            }

            return flags.Count > 0;
        }

        private bool TryResolveScriptConditionTarget(TPlayObject rootPlayObject, TQuestConditionInfo questConditionInfo, out TPlayObject target)
        {
            if (TryResolveScriptPrefixedTarget(rootPlayObject, questConditionInfo?.sOpName, questConditionInfo?.sOpHName, out target))
            {
                return true;
            }

            if (CanEvaluateScriptHeroSnapshotCondition(rootPlayObject, questConditionInfo))
            {
                target = rootPlayObject;
                return true;
            }

            target = null;
            return false;
        }

        private bool TryResolveScriptActionTarget(TPlayObject rootPlayObject, TQuestActionInfo questActionInfo, out TPlayObject target)
        {
            if (IsScriptCloneReleaseMagicAction(rootPlayObject, questActionInfo))
            {
                target = rootPlayObject;
                return target != null;
            }

            if (IsScriptCloneHumanAbilityAction(rootPlayObject, questActionInfo))
            {
                target = rootPlayObject;
                return target != null;
            }

            if (IsScriptCloneSpeedAction(rootPlayObject, questActionInfo))
            {
                target = rootPlayObject;
                return target != null;
            }

            if (IsScriptSlaveOrCloneChangeStateAction(rootPlayObject, questActionInfo))
            {
                target = rootPlayObject;
                return target != null;
            }

            return TryResolveScriptPrefixedTarget(rootPlayObject, questActionInfo?.sOpName, questActionInfo?.sOpHName, out target);
        }

        private bool TryResolveScriptPrefixedTarget(TPlayObject rootPlayObject, string prefix, string prefixParam, out TPlayObject target)
        {
            target = rootPlayObject;
            if (string.IsNullOrWhiteSpace(prefix))
            {
                return target != null;
            }

            if (rootPlayObject == null)
            {
                target = null;
                return false;
            }

            var targetName = ResolveScriptPrefixedTargetName(rootPlayObject, prefix);
            if (string.Equals(targetName, "H", StringComparison.OrdinalIgnoreCase))
            {
                return TryResolveScriptHeroTarget(rootPlayObject, prefixParam, out target);
            }

            if (string.Equals(targetName, "L", StringComparison.OrdinalIgnoreCase))
            {
                return TryResolveScriptLastHitterPlayerTarget(rootPlayObject, out target);
            }

            if (string.Equals(targetName, "P", StringComparison.OrdinalIgnoreCase))
            {
                return TryResolveScriptOppositePlayerTarget(rootPlayObject, out target);
            }

            if (string.Equals(targetName, "M", StringComparison.OrdinalIgnoreCase)
                || string.Equals(targetName, "SELF", StringComparison.OrdinalIgnoreCase))
            {
                target = rootPlayObject;
                return true;
            }

            if (string.Equals(targetName, "PET", StringComparison.OrdinalIgnoreCase))
            {
                target = rootPlayObject;
                return true;
            }

            if (int.TryParse(targetName, out var actorId) && M2Share.ObjectManager?.Get(actorId) is TPlayObject actorById)
            {
                target = actorById;
                return true;
            }

            if (!string.IsNullOrWhiteSpace(targetName))
            {
                target = M2Share.UserEngine?.GetPlayObject(targetName);
                if (target != null)
                {
                    return true;
                }
            }

            target = null;
            return false;
        }

        private static bool TryResolveScriptOppositePlayerTarget(TPlayObject rootPlayObject, out TPlayObject target)
        {
            target = null;
            var currentTarget = rootPlayObject?.m_TargetCret;
            if (currentTarget is TPlayObject targetPlayer
                && MatchesScriptTarget(targetPlayer, string.Empty))
            {
                target = targetPlayer;
                return true;
            }

            if (currentTarget?.m_Master is TPlayObject owner
                && MatchesScriptTarget(owner, string.Empty))
            {
                target = owner;
                return true;
            }

            return false;
        }

        private static bool TryResolveScriptLastHitterPlayerTarget(TPlayObject rootPlayObject, out TPlayObject target)
        {
            target = null;
            var lastHitter = rootPlayObject?.m_LastHiter;
            if (lastHitter is TPlayObject lastHitterPlayer)
            {
                target = lastHitterPlayer;
                return true;
            }

            if (lastHitter?.m_Master is TPlayObject masterPlayer)
            {
                target = masterPlayer;
                return true;
            }

            return false;
        }

        private bool IsScriptCloneReleaseMagicAction(TPlayObject rootPlayObject, TQuestActionInfo questActionInfo)
        {
            return questActionInfo != null
                && (questActionInfo.nCmdCode == M2Share.nSC_RELEASEMAGIC
                    || questActionInfo.nCmdCode == M2Share.nSC_RELEASEMAGICEX)
                && IsScriptClonePrefix(rootPlayObject, questActionInfo.sOpName);
        }

        private bool IsScriptCloneHumanAbilityAction(TPlayObject rootPlayObject, TQuestActionInfo questActionInfo)
        {
            return questActionInfo != null
                && (questActionInfo.nCmdCode == M2Share.nSC_HUMANHP
                    || questActionInfo.nCmdCode == M2Share.nSC_HUMANMP
                    || questActionInfo.nCmdCode == M2Share.nSC_ADDHPPER
                    || questActionInfo.nCmdCode == M2Share.nSC_ADDHPPEREX
                    || questActionInfo.nCmdCode == M2Share.nSC_ADDMPPER
                    || questActionInfo.nCmdCode == M2Share.nSC_ADDMPPEREX)
                && IsScriptClonePrefix(rootPlayObject, questActionInfo.sOpName);
        }

        private bool IsScriptCloneSpeedAction(TPlayObject rootPlayObject, TQuestActionInfo questActionInfo)
        {
            return questActionInfo != null
                && questActionInfo.nCmdCode == M2Share.nSC_CHANGESPEED
                && IsScriptClonePrefix(rootPlayObject, questActionInfo.sOpName);
        }

        private bool IsScriptSlaveOrCloneChangeStateAction(TPlayObject rootPlayObject, TQuestActionInfo questActionInfo)
        {
            if (questActionInfo == null || questActionInfo.nCmdCode != M2Share.nSC_CHANGESTATE)
            {
                return false;
            }

            var targetName = ResolveScriptPrefixedTargetName(rootPlayObject, questActionInfo.sOpName);
            return string.Equals(targetName, "FS", StringComparison.OrdinalIgnoreCase)
                || string.Equals(targetName, "BB", StringComparison.OrdinalIgnoreCase);
        }

        private bool IsScriptClonePrefix(TPlayObject rootPlayObject, string prefix)
        {
            var targetName = ResolveScriptPrefixedTargetName(rootPlayObject, prefix);
            return string.Equals(targetName, "FS", StringComparison.OrdinalIgnoreCase);
        }

        private bool CanEvaluateScriptHeroSnapshotCondition(TPlayObject rootPlayObject, TQuestConditionInfo questConditionInfo)
        {
            if (rootPlayObject == null || questConditionInfo == null)
            {
                return false;
            }

            if (questConditionInfo.nCmdCode != M2Share.nSC_CHECKTRANPOINT
                && questConditionInfo.nCmdCode != M2Share.nSC_CHECKUSEITEMSTARSLEVEL)
            {
                return false;
            }

            var targetName = ResolveScriptPrefixedTargetName(rootPlayObject, questConditionInfo.sOpName);
            return string.Equals(targetName, "H", StringComparison.OrdinalIgnoreCase)
                && LimitedHeroSnapshots.HasSnapshot(rootPlayObject);
        }

        private string ResolveScriptPrefixedTargetName(TPlayObject rootPlayObject, string prefix)
        {
            var targetName = (prefix ?? string.Empty).Trim();
            if (targetName.Length == 0)
            {
                return string.Empty;
            }

            if (targetName[0] == '$')
            {
                targetName = '<' + targetName + '>';
            }

            if (targetName.IndexOf(">", StringComparison.Ordinal) > -1)
            {
                targetName = GetLineVariableText(rootPlayObject, targetName).Trim();
            }

            return targetName;
        }

        private bool TryResolveScriptHeroTarget(TPlayObject rootPlayObject, string prefixParam, out TPlayObject target)
        {
            target = null;
            if (rootPlayObject == null)
            {
                return false;
            }

            var targetSelector = ResolveScriptHeroTargetSelector(rootPlayObject, prefixParam);
            if (TryResolveAttachedHeroTarget(rootPlayObject, targetSelector, out target))
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(targetSelector))
            {
                if (int.TryParse(targetSelector, out var actorId) && M2Share.ObjectManager?.Get(actorId) is TPlayObject actorById)
                {
                    target = actorById;
                    return true;
                }

                if (TryFindScriptTargetInPlayers(rootPlayObject.m_MasterList, targetSelector, out target)
                    || TryFindScriptTargetInPlayers(rootPlayObject.m_GroupMembers, targetSelector, out target))
                {
                    return true;
                }
            }

            if (TryFindScriptTargetInSlaves(rootPlayObject, targetSelector, out target))
            {
                return true;
            }

            if (rootPlayObject.m_TargetCret is TPlayObject targetPlayObject
                && MatchesScriptTarget(targetPlayObject, targetSelector))
            {
                target = targetPlayObject;
                return true;
            }

            return false;
        }

        private string ResolveScriptHeroTargetSelector(TPlayObject rootPlayObject, string prefixParam)
        {
            var targetSelector = (prefixParam ?? string.Empty).Trim();
            if (targetSelector.Length == 0 || string.Equals(targetSelector, "H", StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            if (targetSelector[0] == '$')
            {
                targetSelector = '<' + targetSelector + '>';
            }

            if (targetSelector.IndexOf(">", StringComparison.Ordinal) > -1)
            {
                targetSelector = GetLineVariableText(rootPlayObject, targetSelector).Trim();
            }

            return targetSelector;
        }

        private static bool TryResolveAttachedHeroTarget(TPlayObject rootPlayObject, string targetSelector, out TPlayObject target)
        {
            target = null;
            if (rootPlayObject?.m_SlaveList == null)
            {
                return false;
            }

            for (var i = 0; i < rootPlayObject.m_SlaveList.Count; i++)
            {
                if (LimitedHeroSnapshots.TryGetAttachedPlayerHero(rootPlayObject, rootPlayObject.m_SlaveList[i], out var hero)
                    && MatchesScriptTarget(hero, targetSelector))
                {
                    target = hero;
                    return true;
                }
            }

            return false;
        }

        private static bool TryFindScriptTargetInSlaves(TPlayObject rootPlayObject, string targetSelector, out TPlayObject target)
        {
            target = null;
            if (rootPlayObject?.m_SlaveList == null)
            {
                return false;
            }

            for (var i = 0; i < rootPlayObject.m_SlaveList.Count; i++)
            {
                if (rootPlayObject.m_SlaveList[i] is TPlayObject playObject
                    && MatchesScriptTarget(playObject, targetSelector))
                {
                    target = playObject;
                    return true;
                }
            }

            return false;
        }

        private static bool TryFindScriptTargetInPlayers(IList<TPlayObject> players, string targetSelector, out TPlayObject target)
        {
            target = null;
            if (players == null)
            {
                return false;
            }

            for (var i = 0; i < players.Count; i++)
            {
                if (MatchesScriptTarget(players[i], targetSelector))
                {
                    target = players[i];
                    return true;
                }
            }

            return false;
        }

        private static bool MatchesScriptTarget(TPlayObject playObject, string targetSelector)
        {
            if (playObject == null || playObject.m_boDeath || playObject.m_boGhost)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(targetSelector))
            {
                return true;
            }

            return string.Equals(playObject.m_sCharName, targetSelector, StringComparison.OrdinalIgnoreCase)
                || (int.TryParse(targetSelector, out var actorId) && playObject.ObjectId == actorId);
        }

        private bool ConditionOfCheckMonArea(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var envir = PlayObject?.m_PEnvir;
            var x = QuestConditionInfo.nParam1;
            var y = QuestConditionInfo.nParam2;
            var range = QuestConditionInfo.nParam3;
            var count = QuestConditionInfo.nParam4;
            if (envir == null || x < 0 || y < 0 || range < 0 || count < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sCHECKMONAREA);
                return false;
            }

            return M2Share.UserEngine.GetMapRangeMonster(envir, x, y, range, null) >= count;
        }

        private bool CheckDeathOrKillMon(TPlayObject PlayObject, string sMonName)
        {
            if (PlayObject == null)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(sMonName))
            {
                return IsMonsterObject(PlayObject.m_LastHiter) || IsMonsterObject(PlayObject.m_TargetCret);
            }

            return IsNamedMonster(PlayObject.m_LastHiter, sMonName) || IsNamedMonster(PlayObject.m_TargetCret, sMonName);
        }

        private static bool IsNamedMonster(TBaseObject baseObject, string monsterName)
        {
            return IsMonsterObject(baseObject)
                && string.Equals(baseObject.m_sCharName, monsterName, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsMonsterObject(TBaseObject baseObject)
        {
            return baseObject != null
                && baseObject.m_btRaceServer >= Grobal2.RC_ANIMAL
                && baseObject.m_btRaceServer != Grobal2.RC_ARCHERGUARD;
        }

        private bool GotoLable_JmpToLable(TPlayObject PlayObject, string sLabel, string scriptParameterText = "", string[] scriptReturnTargets = null)
        {
            PlayObject.m_nScriptGotoCount++;
            if (PlayObject.m_nScriptGotoCount > M2Share.g_Config.nScriptGotoCountLimit)
            {
                return false;
            }

            PushScriptReturnTargets(PlayObject, scriptReturnTargets ?? Array.Empty<string>());
            try
            {
                GotoLable(PlayObject, sLabel, false, string.Empty, scriptParameterText);
            }
            finally
            {
                PopScriptReturnTargets(PlayObject);
            }

            return true;
        }

        private bool ActionOfLoopGoto(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var label = ResolveActionText(PlayObject, QuestActionInfo.sParam1).Trim();
            if (string.IsNullOrWhiteSpace(label))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_LOOPGOTO);
                return true;
            }

            var count = ResolveActionInt(PlayObject, QuestActionInfo.sParam2, QuestActionInfo.nParam2, 1);
            if (count <= 0)
            {
                count = 1;
            }

            PlayObject.m_nScriptLoopGotoDepth++;
            try
            {
                for (var i = 0; i < count; i++)
                {
                    if (!GotoLable_JmpToLable(PlayObject, label))
                    {
                        return false;
                    }

                    if (PlayObject.m_boScriptEndLoopRequested)
                    {
                        PlayObject.m_boScriptEndLoopRequested = false;
                        break;
                    }
                }
            }
            finally
            {
                PlayObject.m_nScriptLoopGotoDepth--;
                if (PlayObject.m_nScriptLoopGotoDepth <= 0)
                {
                    PlayObject.m_nScriptLoopGotoDepth = 0;
                    PlayObject.m_boScriptEndLoopRequested = false;
                }
            }

            return true;
        }

        private static void ActionOfEndLoop(TPlayObject PlayObject)
        {
            if (PlayObject != null && PlayObject.m_nScriptLoopGotoDepth > 0)
            {
                PlayObject.m_boScriptEndLoopRequested = true;
            }
        }

        private bool ActionOfRefreshBag(TPlayObject RootPlayObject, TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (PlayObject == null)
            {
                return false;
            }

            var refreshPlayObject = PlayObject;
            TPlayObject hero = null;
            var refreshHeroBag = RootPlayObject != null
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(RootPlayObject, PlayObject, out hero);
            if (refreshHeroBag)
            {
                refreshPlayObject = RootPlayObject;
            }

            var nowTick = HUtil32.GetTickCount();
            var queryBagItemsTick = M2Share.g_Config?.dwQueryBagItemsTick ?? 0;
            if ((nowTick - refreshPlayObject.m_dwQueryBagItemsTick) <= queryBagItemsTick)
            {
                refreshPlayObject.SysMsg(M2Share.g_sQUERYBAGITEMS, MsgColor.Red, MsgType.Hint);
                return true;
            }

            refreshPlayObject.m_dwQueryBagItemsTick = nowTick;
            if (refreshHeroBag)
            {
                if (RootPlayObject.RefreshAttachedHeroBagForScript(hero))
                {
                    return true;
                }

                ScriptActionError(RootPlayObject, "刷新英雄背包失败", QuestActionInfo, M2Share.sSC_QUERYBAGITEMS);
                return false;
            }

            PlayObject.ClientQueryBagItems();
            return true;
        }

        private bool TryEvaluateScriptWhileCondition(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo, out bool result)
        {
            result = false;
            var method = ResolveScriptWhileOperator(PlayObject, QuestActionInfo.sParam2);
            var rightArg = JoinActionParams(QuestActionInfo, 2);
            if (string.IsNullOrWhiteSpace(QuestActionInfo.sParam1)
                || string.IsNullOrWhiteSpace(method)
                || string.IsNullOrWhiteSpace(rightArg)
                || !IsCompareOperator(method))
            {
                ScriptActionError(PlayObject, "WHILE invalid parameters", QuestActionInfo, M2Share.sSC_WHILE);
                return false;
            }

            if (TryResolveScriptWhileLong(PlayObject, QuestActionInfo.sParam1, out var leftValue)
                && TryResolveScriptWhileLong(PlayObject, rightArg, out var rightValue))
            {
                result = CompareScriptValue(leftValue, method, rightValue);
                return true;
            }

            var leftText = ResolveActionTextOrLiteral(PlayObject, QuestActionInfo.sParam1).Trim();
            var rightText = ResolveActionTextOrLiteral(PlayObject, rightArg).Trim();
            var comparison = string.Compare(leftText, rightText, StringComparison.OrdinalIgnoreCase);
            switch (method)
            {
                case "=":
                case "==":
                    result = comparison == 0;
                    return true;
                case "!":
                case "!=":
                case "<>":
                    result = comparison != 0;
                    return true;
                default:
                    ScriptActionError(PlayObject, "WHILE non-numeric comparison", QuestActionInfo, M2Share.sSC_WHILE);
                    return false;
            }
        }

        private string ResolveScriptWhileOperator(TPlayObject PlayObject, string value)
        {
            var method = ResolveActionTextOrLiteral(PlayObject, value).Trim();
            return IsCompareOperator(method) ? method : string.Empty;
        }

        private bool TryResolveScriptWhileLong(TPlayObject PlayObject, string value, out long result)
        {
            var text = ResolveActionTextOrLiteral(PlayObject, value).Trim();
            return long.TryParse(text, out result);
        }

        private static bool TryFindMatchingEndWhile(IList<TQuestActionInfo> actionList, int whileIndex, out int endWhileIndex)
        {
            endWhileIndex = -1;
            var depth = 0;
            for (var i = whileIndex + 1; i < actionList.Count; i++)
            {
                switch (actionList[i].nCmdCode)
                {
                    case M2Share.nSC_WHILE:
                        depth++;
                        break;
                    case M2Share.nSC_ENDWHILE:
                        if (depth == 0)
                        {
                            endWhileIndex = i;
                            return true;
                        }
                        depth--;
                        break;
                }
            }

            return false;
        }

        private static bool TryFindMatchingWhile(IList<TQuestActionInfo> actionList, int endWhileIndex, out int whileIndex)
        {
            whileIndex = -1;
            var depth = 0;
            for (var i = endWhileIndex - 1; i >= 0; i--)
            {
                switch (actionList[i].nCmdCode)
                {
                    case M2Share.nSC_ENDWHILE:
                        depth++;
                        break;
                    case M2Share.nSC_WHILE:
                        if (depth == 0)
                        {
                            whileIndex = i;
                            return true;
                        }
                        depth--;
                        break;
                }
            }

            return false;
        }

        private void GotoLable_GoToQuest(TPlayObject PlayObject, int nQuest)
        {
            TScript Script;
            for (var i = 0; i < m_ScriptList.Count; i++)
            {
                Script = m_ScriptList[i];
                if (Script.nQuest == nQuest)
                {
                    PlayObject.m_Script = Script;
                    PlayObject.m_NPC = this;
                    GotoLable(PlayObject, M2Share.sMAIN, false);
                    break;
                }
            }
        }

        private void GotoLable_AddUseDateList(TPlayObject PlayObject, string sHumName, string sListFileName)
        {
            StringList LoadList;
            string s10 = string.Empty;
            string sText;
            bool bo15;
            sListFileName = ResolveEnvirActionFilePath(PlayObject, sListFileName);
            LoadList = new StringList();
            if (File.Exists(sListFileName))
            {
                try
                {
                    LoadList.LoadFromFile(sListFileName);
                }
                catch
                {
                    M2Share.MainOutMessage("loading fail.... => " + sListFileName);
                }
            }
            bo15 = false;
            for (var i = 0; i < LoadList.Count; i++)
            {
                sText = LoadList[i].Trim();
                sText = HUtil32.GetValidStrCap(sText, ref s10, new string[] { " ", "\t" });
                if (String.Compare(sHumName, s10, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    bo15 = true;
                    break;
                }
            }
            if (!bo15)
            {
                s10 = string.Format("{0}    {1}", new object[] { sHumName, DateTime.Today });
                LoadList.Add(s10);
                try
                {
                    EnsureActionParentDirectory(sListFileName);
                    LoadList.SaveToFile(sListFileName);
                }
                catch
                {
                    M2Share.MainOutMessage("saving fail.... => " + sListFileName);
                }
            }
        }

        private void GotoLable_AddList(TPlayObject PlayObject, string sHumName, string sListFileName)
        {
            string s10 = string.Empty;
            sListFileName = ResolveEnvirActionFilePath(PlayObject, sListFileName);
            var LoadList = new StringList();
            if (File.Exists(sListFileName))
            {
                try
                {
                    LoadList.LoadFromFile(sListFileName);
                }
                catch
                {
                    M2Share.MainOutMessage("loading fail.... => " + sListFileName);
                }
            }
            var bo15 = false;
            for (var i = 0; i < LoadList.Count; i++)
            {
                s10 = LoadList[i].Trim();
                if (string.Compare(sHumName, s10, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    bo15 = true;
                    break;
                }
            }
            if (!bo15)
            {
                LoadList.Add(sHumName);
                try
                {
                    EnsureActionParentDirectory(sListFileName);
                    LoadList.SaveToFile(sListFileName);
                }
                catch
                {
                    M2Share.MainOutMessage("saving fail.... => " + sListFileName);
                }
            }
        }

        private void GotoLable_DELUseDateList(TPlayObject PlayObject, string sHumName, string sListFileName)
        {
            string s10 = string.Empty;
            string sText;
            sListFileName = ResolveEnvirActionFilePath(PlayObject, sListFileName);
            var LoadList = new StringList();
            if (File.Exists(sListFileName))
            {
                LoadList.LoadFromFile(sListFileName);
            }
            var bo15 = false;
            for (var i = 0; i < LoadList.Count; i++)
            {
                sText = LoadList[i].Trim();
                sText = HUtil32.GetValidStrCap(sText, ref s10, new string[] { " ", "\t" });
                if (String.Compare(sHumName, s10, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    bo15 = true;
                    LoadList.RemoveAt(i);
                    break;
                }
            }
            if (bo15)
            {
                EnsureActionParentDirectory(sListFileName);
                LoadList.SaveToFile(sListFileName);
            }
        }

        private void GotoLable_DelList(TPlayObject PlayObject, string sHumName, string sListFileName)
        {
            string s10 = string.Empty;
            bool bo15;
            sListFileName = ResolveEnvirActionFilePath(PlayObject, sListFileName);
            var LoadList = new StringList();
            if (File.Exists(sListFileName))
            {
                try
                {
                    LoadList.LoadFromFile(sListFileName);
                }
                catch
                {
                    M2Share.MainOutMessage("loading fail.... => " + sListFileName);
                }
            }
            bo15 = false;
            for (var i = 0; i < LoadList.Count; i++)
            {
                s10 = LoadList[i].Trim();
                if (String.Compare(sHumName, s10, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    LoadList.RemoveAt(i);
                    bo15 = true;
                    break;
                }
            }
            if (bo15)
            {
                LoadList.SaveToFile(sListFileName);
            }
        }

        private void GotoLable_TakeItem(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo, ref string sC)
        {
            var argCount = GetActionArgCount(QuestActionInfo);
            var sItemName = ResolveActionTextOrLiteral(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
            var nItemCount = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 1), QuestActionInfo.nParam2, -1);
            var detectCustomName = argCount > 2
                ? ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 2), QuestActionInfo.nParam3, -1)
                : 0;
            var partialMatch = argCount > 3
                ? ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 3), QuestActionInfo.nParam4, -1)
                : 0;
            var skipSelectedDlgItem = argCount > 4
                ? ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 4), QuestActionInfo.nParam5, -1)
                : 0;
            var duraMode = argCount > 5
                ? ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 5), QuestActionInfo.nParam6, -3)
                : 0;

            if (argCount < 2
                || argCount > 6
                || PlayObject == null
                || string.IsNullOrWhiteSpace(sItemName)
                || nItemCount <= 0
                || detectCustomName is not 0 and not 1
                || partialMatch is not 0 and not 1
                || skipSelectedDlgItem is not 0 and not 1
                || duraMode is not 0 and not -1 and not -2)
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sTAKE);
                return;
            }

            if (String.Compare(sItemName, Grobal2.sSTRING_GOLDNAME, StringComparison.OrdinalIgnoreCase) == 0)
            {
                PlayObject.DecGold(nItemCount);
                PlayObject.GoldChanged();
                if (M2Share.g_boGameLogGold)
                {
                    M2Share.AddGameDataLog("10" + "\t" + PlayObject.m_sMapName + "\t" + PlayObject.m_nCurrX + "\t" + PlayObject.m_nCurrY + "\t" + PlayObject.m_sCharName + "\t" + Grobal2.sSTRING_GOLDNAME + "\t" + nItemCount + "\t" + '1' + "\t" + this.m_sCharName);
                }
                return;
            }

            var removedCount = 0;
            var selectedDlgItem = PlayObject.GetSelectedDlgItem();
            if (skipSelectedDlgItem == 0
                && selectedDlgItem != null
                && TakeItemMatches(selectedDlgItem, sItemName, detectCustomName == 1, partialMatch == 1, duraMode))
            {
                sC = M2Share.UserEngine.GetStdItemName(selectedDlgItem.wIndex);
                RemoveSelectedDlgItem(PlayObject, selectedDlgItem);
                removedCount++;
            }

            for (var i = PlayObject.m_ItemList.Count - 1; i >= 0 && removedCount < nItemCount; i--)
            {
                var UserItem = PlayObject.m_ItemList[i];
                if (UserItem == null
                    || (skipSelectedDlgItem == 1 && selectedDlgItem != null && UserItem.MakeIndex == selectedDlgItem.MakeIndex)
                    || !TakeItemMatches(UserItem, sItemName, detectCustomName == 1, partialMatch == 1, duraMode))
                {
                    continue;
                }

                var StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                if (StdItem?.NeedIdentify == 1)
                {
                    M2Share.AddGameDataLog("10" + "\t" + PlayObject.m_sMapName + "\t" + PlayObject.m_nCurrX + "\t" + PlayObject.m_nCurrY + "\t" + PlayObject.m_sCharName + "\t" + sItemName + "\t" + UserItem.MakeIndex + "\t" + '1' + "\t" + this.m_sCharName);
                }
                PlayObject.SendDelItems(UserItem);
                sC = M2Share.UserEngine.GetStdItemName(UserItem.wIndex);
                if (UserItem.btValue != null && UserItem.btValue.Length > 13 && UserItem.btValue[13] == 1)
                {
                    M2Share.ItemUnit?.DelCustomItemName(UserItem.MakeIndex, UserItem.wIndex);
                    UserItem.btValue[13] = 0;
                }
                Dispose(UserItem);
                PlayObject.m_ItemList.RemoveAt(i);
                removedCount++;
            }
        }

        private static bool TakeItemMatches(TUserItem userItem, string itemName, bool detectCustomName, bool partialMatch, int duraMode)
        {
            if (userItem == null || userItem.wIndex <= 0 || M2Share.UserEngine == null)
            {
                return false;
            }

            if (duraMode == -1 && userItem.Dura < userItem.DuraMax)
            {
                return false;
            }

            if (duraMode == -2 && userItem.Dura >= userItem.DuraMax)
            {
                return false;
            }

            var candidateName = GetTakeItemMatchName(userItem, detectCustomName);
            return partialMatch
                ? candidateName.IndexOf(itemName, StringComparison.OrdinalIgnoreCase) >= 0
                : string.Equals(candidateName, itemName, StringComparison.OrdinalIgnoreCase);
        }

        private static string GetTakeItemMatchName(TUserItem userItem, bool detectCustomName)
        {
            if (userItem == null || M2Share.UserEngine == null)
            {
                return string.Empty;
            }

            if (detectCustomName)
            {
                if (userItem.btValue != null
                    && userItem.btValue.Length > 13
                    && userItem.btValue[13] == 1
                    && M2Share.ItemUnit == null)
                {
                    return M2Share.UserEngine.GetStdItemName(userItem.wIndex) ?? string.Empty;
                }

                var displayName = ItmUnit.GetItemName(userItem);
                if (!string.IsNullOrWhiteSpace(displayName))
                {
                    return displayName;
                }
            }

            return M2Share.UserEngine.GetStdItemName(userItem.wIndex) ?? string.Empty;
        }

        public void GotoLable_GiveItem(TPlayObject PlayObject, string sItemName, int nItemCount)
        {
            TUserItem UserItem;
            GoodItem StdItem;
            if (PlayObject != null)
            {
                PlayObject.m_nLastGiveItemMakeIndex = 0;
            }
            if (String.Compare(sItemName, Grobal2.sSTRING_GOLDNAME, StringComparison.OrdinalIgnoreCase) == 0)
            {
                PlayObject.IncGold(nItemCount);
                PlayObject.GoldChanged();
                if (M2Share.g_boGameLogGold)
                {
                    M2Share.AddGameDataLog('9' + "\t" + PlayObject.m_sMapName + "\t" + PlayObject.m_nCurrX + "\t" + PlayObject.m_nCurrY + "\t" + PlayObject.m_sCharName + "\t" + Grobal2.sSTRING_GOLDNAME + "\t" + nItemCount + "\t" + '1' + "\t" + this.m_sCharName);
                }
                return;
            }
            if (M2Share.UserEngine.GetStdItemIdx(sItemName) > 0)
            {
                if (!(nItemCount >= 1 && nItemCount <= 50))
                {
                    nItemCount = 1;
                }
                for (var i = 0; i < nItemCount; i++)
                {
                    if (PlayObject.IsEnoughBag())
                    {
                        UserItem = new TUserItem();
                        if (M2Share.UserEngine.CopyToUserItemFromName(sItemName, ref UserItem))
                        {
                            if (PlayObject.AddItemToBag(UserItem))
                            {
                                PlayObject.m_nLastGiveItemMakeIndex = UserItem.MakeIndex;
                                PlayObject.SendAddItem(UserItem);
                                StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                                if (StdItem.NeedIdentify == 1)
                                {
                                    M2Share.AddGameDataLog('9' + "\t" + PlayObject.m_sMapName + "\t" + PlayObject.m_nCurrX + "\t" + PlayObject.m_nCurrY + "\t" + PlayObject.m_sCharName + "\t" + sItemName + "\t" + UserItem.MakeIndex + "\t" + '1' + "\t" + this.m_sCharName);
                                }
                            }
                            else
                            {
                                Dispose(UserItem);
                            }
                        }
                        else
                        {
                            Dispose(UserItem);
                        }
                    }
                    else
                    {
                        UserItem = new TUserItem();
                        if (M2Share.UserEngine.CopyToUserItemFromName(sItemName, ref UserItem))
                        {
                            StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                            if (StdItem.NeedIdentify == 1)
                            {
                                M2Share.AddGameDataLog('9' + "\t" + PlayObject.m_sMapName + "\t" + PlayObject.m_nCurrX + "\t" + PlayObject.m_nCurrY + "\t" + PlayObject.m_sCharName + "\t" + sItemName + "\t" + UserItem.MakeIndex + "\t" + '1' + "\t" + this.m_sCharName);
                            }
                            PlayObject.DropItemDown(UserItem, 3, false, PlayObject, null);
                        }
                        Dispose(UserItem);
                    }
                }
            }
        }

        private void GotoLable_TakeWItem(TPlayObject PlayObject, string sItemName, int nItemCount)
        {
            if (PlayObject?.m_UseItems == null || string.IsNullOrWhiteSpace(sItemName))
            {
                return;
            }

            sItemName = sItemName.Trim();
            if (HUtil32.IsStringNumber(sItemName))
            {
                TryTakeWItemAt(PlayObject, HUtil32.Str_ToInt(sItemName, -1));
                return;
            }

            if (HUtil32.CompareLStr(sItemName, "[NECKLACE]", 4))
            {
                if (TryTakeWItemAt(PlayObject, Grobal2.U_NECKLACE))
                {
                    return;
                }
            }
            if (HUtil32.CompareLStr(sItemName, "[RING]", 4))
            {
                if (TryTakeWItemAt(PlayObject, Grobal2.U_RINGL))
                {
                    return;
                }
                if (TryTakeWItemAt(PlayObject, Grobal2.U_RINGR))
                {
                    return;
                }
            }
            if (HUtil32.CompareLStr(sItemName, "[ARMRING]", 4))
            {
                if (TryTakeWItemAt(PlayObject, Grobal2.U_ARMRINGL))
                {
                    return;
                }
                if (TryTakeWItemAt(PlayObject, Grobal2.U_ARMRINGR))
                {
                    return;
                }
            }
            if (HUtil32.CompareLStr(sItemName, "[WEAPON]", 4))
            {
                if (TryTakeWItemAt(PlayObject, Grobal2.U_WEAPON))
                {
                    return;
                }
            }
            if (HUtil32.CompareLStr(sItemName, "[HELMET]", 4))
            {
                if (TryTakeWItemAt(PlayObject, Grobal2.U_HELMET))
                {
                    return;
                }
            }
            if (HUtil32.CompareLStr(sItemName, "[DRESS]", 4))
            {
                if (TryTakeWItemAt(PlayObject, Grobal2.U_DRESS))
                {
                    return;
                }
            }
            if (HUtil32.CompareLStr(sItemName, "[U_BUJUK]", 4))
            {
                if (TryTakeWItemAt(PlayObject, Grobal2.U_BUJUK))
                {
                    return;
                }
            }
            if (HUtil32.CompareLStr(sItemName, "[U_BELT]", 4))
            {
                if (TryTakeWItemAt(PlayObject, Grobal2.U_BELT))
                {
                    return;
                }
            }
            if (HUtil32.CompareLStr(sItemName, "[U_BOOTS]", 4))
            {
                if (TryTakeWItemAt(PlayObject, Grobal2.U_BOOTS))
                {
                    return;
                }
            }
            if (HUtil32.CompareLStr(sItemName, "[U_CHARM]", 4))
            {
                if (TryTakeWItemAt(PlayObject, Grobal2.U_CHARM))
                {
                    return;
                }
            }
            for (var i = PlayObject.m_UseItems.GetLowerBound(0); i <= PlayObject.m_UseItems.GetUpperBound(0); i++)
            {
                if (nItemCount <= 0)
                {
                    return;
                }
                var userItem = PlayObject.m_UseItems[i];
                if (userItem != null && userItem.wIndex > 0)
                {
                    var sName = M2Share.UserEngine.GetStdItemName(userItem.wIndex);
                    if (String.Compare(sName, sItemName, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        TryTakeWItemAt(PlayObject, i);
                        nItemCount -= 1;
                    }
                }
            }
        }

        private static bool TryTakeWItemAt(TPlayObject PlayObject, int slot)
        {
            if (PlayObject?.m_UseItems == null
                || slot < PlayObject.m_UseItems.GetLowerBound(0)
                || slot > PlayObject.m_UseItems.GetUpperBound(0))
            {
                return false;
            }

            var userItem = PlayObject.m_UseItems[slot];
            if (userItem == null || userItem.wIndex <= 0)
            {
                return false;
            }

            PlayObject.SendDelItems(userItem);
            userItem.wIndex = 0;
            return true;
        }

        private bool GotoLableQuestActionProcess(TPlayObject PlayObject, IList<TQuestActionInfo> ActionList, ref string sC, ref TUserItem UserItem, ref bool bo11)
        {
            bool result = true;
            TQuestActionInfo QuestActionInfo;
            int n28;
            int n2C;
            string s4C = string.Empty;
            string s50 = string.Empty;
            string s54 = string.Empty;
            string s58 = string.Empty;
            string s5C = string.Empty;
            string s60 = string.Empty;
            string s64 = string.Empty;
            string s34 = string.Empty;
            string s44 = string.Empty;
            string s48 = string.Empty;
            Envirnoment Envir;
            IList<TBaseObject> List58;
            TPlayObject User;
            var n18 = 0;
            var n34 = 0;
            var n38 = 0;
            var n3C = 0;
            var n40 = 0;
            var n44 = 0;
            var n48 = 0;
            var n4C = 0;
            var n50 = 0;
            var n54 = 0;
            var RootPlayObject = PlayObject;
            var scriptWhileIterationCount = 0;
            for (var i = 0; i < ActionList.Count; i++)
            {
                if (!ScriptExecutionBudget.TryConsumeInstruction("txt-action"))
                {
                    return false;
                }

                QuestActionInfo = ActionList[i];
                if (!TryResolveScriptActionTarget(RootPlayObject, QuestActionInfo, out var ActionPlayObject))
                {
                    ScriptActionError(RootPlayObject, "未找到脚本前缀目标", QuestActionInfo, QuestActionInfo.CommandName);
                    result = false;
                    break;
                }

                PlayObject = ActionPlayObject;
                if (QuestActionInfo.nCmdCode == M2Share.nSC_WHILE)
                {
                    if (!TryFindMatchingEndWhile(ActionList, i, out var endWhileIndex))
                    {
                        ScriptActionError(PlayObject, "WHILE missing ENDWHILE", QuestActionInfo, M2Share.sSC_WHILE);
                        result = false;
                        break;
                    }

                    if (!TryEvaluateScriptWhileCondition(PlayObject, QuestActionInfo, out var whileCondition))
                    {
                        result = false;
                        break;
                    }

                    if (!whileCondition)
                    {
                        i = endWhileIndex;
                    }

                    continue;
                }

                if (QuestActionInfo.nCmdCode == M2Share.nSC_ENDWHILE)
                {
                    if (!TryFindMatchingWhile(ActionList, i, out var whileIndex))
                    {
                        ScriptActionError(PlayObject, "ENDWHILE missing WHILE", QuestActionInfo, M2Share.sSC_ENDWHILE);
                        result = false;
                        break;
                    }

                    var whileActionInfo = ActionList[whileIndex];
                    if (!TryResolveScriptActionTarget(RootPlayObject, whileActionInfo, out var whilePlayObject)
                        || !TryEvaluateScriptWhileCondition(whilePlayObject, whileActionInfo, out var whileCondition))
                    {
                        result = false;
                        break;
                    }

                    if (whileCondition)
                    {
                        scriptWhileIterationCount++;
                        if (scriptWhileIterationCount > M2Share.g_Config.nScriptGotoCountLimit)
                        {
                            ScriptActionError(PlayObject, "WHILE loop limit exceeded", QuestActionInfo, M2Share.sSC_ENDWHILE);
                            result = false;
                            break;
                        }

                        i = whileIndex;
                    }

                    continue;
                }

                try
                {
                    switch (QuestActionInfo.nCmdCode)
                {
                    case M2Share.nSET:
                        var questFlagExpression = GetLineVariableText(PlayObject, QuestActionInfo.sParam1);
                        var questFlagValueText = GetLineVariableText(PlayObject, QuestActionInfo.sParam2);
                        if (!HUtil32.IsStringNumber(questFlagValueText)
                            || !TryExpandQuestFlagList(questFlagExpression, out var questFlags))
                        {
                            ScriptActionError(PlayObject, "SET invalid quest flag parameters", QuestActionInfo, M2Share.sSET);
                            return false;
                        }

                        n2C = HUtil32.Str_ToInt(questFlagValueText, 0);
                        foreach (var questFlag in questFlags)
                        {
                            PlayObject.SetQuestFlagStatus(questFlag, n2C);
                        }
                        break;
                    case M2Share.nTAKE:
                        GotoLable_TakeItem(PlayObject, QuestActionInfo, ref sC);
                        break;
                    case M2Share.nSC_GIVE:
                        ActionOfGiveItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GIVEONGROUND:
                        ActionOfGiveOnGround(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETITEMSTATE:
                        ActionOfSetItemState(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GIVESTATEITEM:
                        ActionOfGiveStateItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nTAKEW:
                        var takeWItemName = ResolveActionTextOrLiteral(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
                        var takeWCountText = GetActionArg(QuestActionInfo, 1);
                        var takeWCount = string.IsNullOrWhiteSpace(takeWCountText)
                            ? 1
                            : ResolveActionInt(PlayObject, takeWCountText, QuestActionInfo.nParam2, 0);
                        GotoLable_TakeWItem(PlayObject, takeWItemName, takeWCount);
                        break;
                    case M2Share.nCLOSE:
                        PlayObject.SendMsg(this, Grobal2.RM_MERCHANTDLGCLOSE, 0, this.ObjectId, 0, 0, "");
                        break;
                    case M2Share.nRESET:
                        var resetStartText = GetLineVariableText(PlayObject, QuestActionInfo.sParam1);
                        var resetCountText = GetLineVariableText(PlayObject, QuestActionInfo.sParam2);
                        if (!HUtil32.IsStringNumber(resetStartText) || !HUtil32.IsStringNumber(resetCountText))
                        {
                            ScriptActionError(PlayObject, "RESET invalid quest flag parameters", QuestActionInfo, M2Share.sRESET);
                            return false;
                        }

                        var resetStartFlag = HUtil32.Str_ToInt(resetStartText, 0);
                        var resetCount = HUtil32.Str_ToInt(resetCountText, 0);
                        if (resetStartFlag <= 0 || resetCount < 0)
                        {
                            ScriptActionError(PlayObject, "RESET invalid quest flag parameters", QuestActionInfo, M2Share.sRESET);
                            return false;
                        }

                        for (var k = 0; k < resetCount; k++)
                        {
                            PlayObject.SetQuestFlagStatus(resetStartFlag + k, 0);
                        }
                        break;
                    case M2Share.nSETOPEN:
                        n28 = HUtil32.Str_ToInt(QuestActionInfo.sParam1, 0);
                        n2C = HUtil32.Str_ToInt(QuestActionInfo.sParam2, 0);
                        PlayObject.SetQuestUnitOpenStatus(n28, n2C);
                        break;
                    case M2Share.nSETUNIT:
                        n28 = HUtil32.Str_ToInt(QuestActionInfo.sParam1, 0);
                        n2C = HUtil32.Str_ToInt(QuestActionInfo.sParam2, 0);
                        PlayObject.SetQuestUnitStatus(n28, n2C);
                        break;
                    case M2Share.nRESETUNIT:
                        for (var k = 0; k < QuestActionInfo.nParam2; k++)
                        {
                            PlayObject.SetQuestUnitStatus(QuestActionInfo.nParam1 + k, 0);
                        }
                        break;
                    case M2Share.nBREAK:
                        if (!TryApplyScriptReturnValues(PlayObject, QuestActionInfo))
                        {
                            ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_RETURN);
                        }

                        return false;
                    case M2Share.nTIMERECALL:
                        var timeRecallMinutesText = ResolveActionTextOrLiteral(PlayObject, QuestActionInfo.sParam1).Trim();
                        if (!int.TryParse(timeRecallMinutesText, out var timeRecallMinutes) || timeRecallMinutes < 0)
                        {
                            ScriptActionError(PlayObject, "TIMERECALL invalid minutes", QuestActionInfo, M2Share.sTIMERECALL);
                            break;
                        }

                        var timeRecallMilliseconds = Math.Min(int.MaxValue, (long)timeRecallMinutes * 60 * 1000);
                        PlayObject.m_boTimeRecall = true;
                        PlayObject.m_sMoveMap = PlayObject.m_sMapName;
                        PlayObject.m_nMoveX = PlayObject.m_nCurrX;
                        PlayObject.m_nMoveY = PlayObject.m_nCurrY;
                        PlayObject.m_dwTimeRecallTick = unchecked(HUtil32.GetTickCount() + (int)timeRecallMilliseconds);
                        break;
                    case M2Share.nSC_PARAM1:
                        n34 = QuestActionInfo.nParam1;
                        s44 = QuestActionInfo.sParam1;
                        break;
                    case M2Share.nSC_PARAM2:
                        n38 = QuestActionInfo.nParam1;
                        s48 = QuestActionInfo.sParam1;
                        break;
                    case M2Share.nSC_PARAM3:
                        n3C = QuestActionInfo.nParam1;
                        s4C = QuestActionInfo.sParam1;
                        break;
                    case M2Share.nSC_PARAM4:
                        n40 = QuestActionInfo.nParam1;
                        s50 = QuestActionInfo.sParam1;
                        break;
                    case M2Share.nSC_PARAM5:
                        n44 = QuestActionInfo.nParam1;
                        s54 = QuestActionInfo.sParam1;
                        break;
                    case M2Share.nSC_PARAM6:
                        n48 = QuestActionInfo.nParam1;
                        s58 = QuestActionInfo.sParam1;
                        break;
                    case M2Share.nSC_PARAM7:
                        n4C = QuestActionInfo.nParam1;
                        s5C = QuestActionInfo.sParam1;
                        break;
                    case M2Share.nSC_PARAM8:
                        n50 = QuestActionInfo.nParam1;
                        s60 = QuestActionInfo.sParam1;
                        break;
                    case M2Share.nSC_PARAM9:
                        n54 = QuestActionInfo.nParam1;
                        s64 = QuestActionInfo.sParam1;
                        break;
                    case M2Share.nSC_EXEACTION:
                        n40 = QuestActionInfo.nParam1;
                        s50 = QuestActionInfo.sParam1;
                        ExeAction(PlayObject, QuestActionInfo.sParam1, QuestActionInfo.sParam2, QuestActionInfo.sParam3, QuestActionInfo.nParam1, QuestActionInfo.nParam2, QuestActionInfo.nParam3);
                        break;
                    case M2Share.nMAPMOVE:
                    {
                        var mapName = ResolveActionText(PlayObject, QuestActionInfo.sParam1).Trim();
                        var mapX = ResolveActionInt(PlayObject, QuestActionInfo.sParam2, QuestActionInfo.nParam2, QuestActionInfo.nParam2);
                        var mapY = ResolveActionInt(PlayObject, QuestActionInfo.sParam3, QuestActionInfo.nParam3, QuestActionInfo.nParam3);
                        var range = ResolveActionInt(PlayObject, QuestActionInfo.sParam4, QuestActionInfo.nParam4, 0);
                        if (range < 0)
                        {
                            ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sMAPMOVE);
                            break;
                        }

                        if (range > 0 && TryResolveMapMoveRangeTarget(mapName, mapX, mapY, range, out var rangeX, out var rangeY))
                        {
                            mapX = rangeX;
                            mapY = rangeY;
                        }

                        PlayObject.SendRefMsg(Grobal2.RM_SPACEMOVE_FIRE, 0, 0, 0, 0, "");
                        PlayObject.SpaceMove(mapName, (short)mapX, (short)mapY, 0);
                        bo11 = true;
                        break;
                    }
                    case M2Share.nMAP:
                    {
                        var mapName = ResolveActionText(PlayObject, QuestActionInfo.sParam1).Trim();
                        PlayObject.SendRefMsg(Grobal2.RM_SPACEMOVE_FIRE, 0, 0, 0, 0, "");
                        PlayObject.MapRandomMove(mapName, 0);
                        bo11 = true;
                        break;
                    }
                    case M2Share.nTAKECHECKITEM:
                        if (UserItem != null)
                        {
                            PlayObject.QuestTakeCheckItem(UserItem);
                        }
                        else
                        {
                            ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sTAKECHECKITEM);
                        }
                        break;
                    case M2Share.nMONGEN:
                        ActionOfMonGenWithPreParams(PlayObject, QuestActionInfo, s44, n38, n3C, s54, n44, s58, n48, s5C, n4C, s60, n50, s64, n54);
                        break;
                    case M2Share.nMONCLEAR:
                    {
                        var mapName = ResolveActionText(PlayObject, QuestActionInfo.sParam1).Trim();
                        List58 = new List<TBaseObject>();
                        M2Share.UserEngine.GetMapMonster(M2Share.MapManager.FindMap(mapName), List58);
                        for (var k = 0; k < List58.Count; k++)
                        {
                            List58[k].m_boNoItem = true;
                            List58[k].m_WAbil.HP = 0;
                        }
                        //List58.Free;
                        break;
                    }
                    case M2Share.nMOV:
                        MovData(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nINC:
                        IncInteger(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nDEC:
                        DecInteger(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSUM:
                        SumData(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DIV:
                        DivData(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MUL:
                        MulData(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_PERCENT:
                        PercentData(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CALCPERCENT:
                        ActionOfCalcPercent(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nBREAKTIMERECALL:
                        PlayObject.m_boTimeRecall = false;
                        break;
                    case M2Share.nCHANGEMODE:
                        switch (QuestActionInfo.nParam1)
                        {
                            case 1:
                                M2Share.CommandSystem.ExecCmd("ChangeAdminMode", PlayObject);
                                break;
                            case 2:
                                M2Share.CommandSystem.ExecCmd("ChangeSuperManMode", PlayObject);
                                break;
                            case 3:
                                M2Share.CommandSystem.ExecCmd("ChangeObMode", PlayObject);
                                break;
                            default:
                                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sCHANGEMODE);
                                break;
                        }
                        break;
                    case M2Share.nPKPOINT:
                        if (QuestActionInfo.nParam1 == 0)
                        {
                            PlayObject.m_nPkPoint = 0;
                        }
                        else
                        {
                            if (QuestActionInfo.nParam1 < 0)
                            {
                                if ((PlayObject.m_nPkPoint + QuestActionInfo.nParam1) >= 0)
                                {
                                    PlayObject.m_nPkPoint += QuestActionInfo.nParam1;
                                }
                                else
                                {
                                    PlayObject.m_nPkPoint = 0;
                                }
                            }
                            else
                            {
                                if ((PlayObject.m_nPkPoint + QuestActionInfo.nParam1) > 10000)
                                {
                                    PlayObject.m_nPkPoint = 10000;
                                }
                                else
                                {
                                    PlayObject.m_nPkPoint += QuestActionInfo.nParam1;
                                }
                            }
                        }
                        PlayObject.RefNameColor();
                        break;
                    case M2Share.nCHANGEXP:
                        ActionOfChangeExp(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RECALLMOB:
                        ActionOfRecallmob(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RECALLMOBEX:
                        ActionOfRecallMobEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RECALLMOBEX2:
                        ActionOfRecallMobEx2(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RECALLSELF:
                        ActionOfRecallSelf(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RECTMAPEFFECT:
                        ActionOfRectMapEffect(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELMAPEFFECT:
                        result = ActionOfDelMapEffect(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_MAPEFFECT:
                        result = ActionOfMapEffect(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SELFMAPEFFECT:
                        result = ActionOfSelfMapEffect(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_RELEASEMAGIC:
                        ActionOfReleaseMagic(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RELEASEMAGICEX:
                        ActionOfReleaseMagicEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RANGEHARM:
                        result = ActionOfRangeHarm(PlayObject, QuestActionInfo, false);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_RANGEHARMEX:
                        result = ActionOfRangeHarm(PlayObject, QuestActionInfo, true);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_FILTERGLOBALMSG:
                        ActionOfFilterGlobalMsg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_USEREMERGENCYCLOSE:
                        ActionOfUserEmergencyClose(PlayObject);
                        break;
                    case M2Share.nKICK:
                        PlayObject.m_boReconnection = true;
                        PlayObject.m_boSoftClose = true;
                        break;
                    case M2Share.nTHROWITEM://将指定物品刷新到指定地图坐标范围内
                        ActionOfTHROWITEM(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETTHROWITEMFROM:
                        ActionOfSetThrowItemFrom(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nMOVR:
                        MovrData(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nEXCHANGEMAP:
                    {
                        var mapName = ResolveActionText(PlayObject, QuestActionInfo.sParam1).Trim();
                        Envir = M2Share.MapManager.FindMap(mapName);
                        if (Envir != null)
                        {
                            List58 = new List<TBaseObject>();
                            M2Share.UserEngine.GetMapRageHuman(Envir, 0, 0, 1000, List58);
                            if (List58.Count > 0)
                            {
                                User = (TPlayObject)List58[0];
                                User.MapRandomMove(this.m_sMapName, 0);
                            }
                            PlayObject.MapRandomMove(mapName, 0);
                        }
                        else
                        {
                            ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sEXCHANGEMAP);
                        }
                        break;
                    }
                    case M2Share.nRECALLMAP:
                    {
                        var mapName = ResolveActionText(PlayObject, QuestActionInfo.sParam1).Trim();
                        Envir = M2Share.MapManager.FindMap(mapName);
                        if (Envir != null)
                        {
                            List58 = new List<TBaseObject>();
                            M2Share.UserEngine.GetMapRageHuman(Envir, 0, 0, 1000, List58);
                            for (var k = 0; k < List58.Count; k++)
                            {
                                User = (TPlayObject)List58[k];
                                User.MapRandomMove(this.m_sMapName, 0);
                                if (k > 20)
                                {
                                    break;
                                }
                            }
                            //List58.Free;
                        }
                        else
                        {
                            ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sRECALLMAP);
                        }
                        break;
                    }
                    case M2Share.nADDBATCH:
                        var batchMapName = ResolveActionText(PlayObject, QuestActionInfo.sParam1).Trim();
                        if (string.IsNullOrEmpty(batchMapName))
                        {
                            ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sADDBATCH);
                            result = false;
                            return result;
                        }

                        if (BatchParamsList == null)
                        {
                            BatchParamsList = new List<TScriptParams>();
                        }
                        BatchParamsList.Add(new TScriptParams()
                        {
                            sParams = batchMapName,
                            nParams = Math.Max(0, n18)
                        });
                        break;
                    case M2Share.nBATCHDELAY:
                        var batchDelaySeconds = ResolveActionInt(PlayObject, QuestActionInfo.sParam1, QuestActionInfo.nParam1, 0);
                        if (batchDelaySeconds < 0)
                        {
                            ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sBATCHDELAY);
                            result = false;
                            return result;
                        }

                        n18 = (int)Math.Min(int.MaxValue, (long)batchDelaySeconds * 1000L);
                        break;
                    case M2Share.nBATCHMOVE:
                        if (BatchParamsList == null || BatchParamsList.Count == 0)
                        {
                            break;
                        }

                        long n20 = 0;
                        for (var k = 0; k < BatchParamsList.Count; k++)
                        {
                            var batchParam = BatchParamsList[k];
                            var delay = (int)Math.Min(int.MaxValue, n20 + batchParam.nParams);
                            PlayObject.SendDelayMsg(this.ObjectId, Grobal2.RM_10155, 0, 0, 0, 0, batchParam.sParams, delay);
                            n20 = Math.Min(int.MaxValue, n20 + batchParam.nParams);
                        }
                        BatchParamsList.Clear();
                        n18 = 0;
                        break;
                    case M2Share.nPLAYDICE:
                        PlayObject.m_sPlayDiceLabel = QuestActionInfo.sParam2;
                        PlayObject.SendMsg(this, Grobal2.RM_PLAYDICE, (short)QuestActionInfo.nParam1, HUtil32.MakeLong(HUtil32.MakeWord(PlayObject.m_DyVal[0], PlayObject.m_DyVal[1]), HUtil32.MakeWord(PlayObject.m_DyVal[2], PlayObject.m_DyVal[3])), HUtil32.MakeLong(HUtil32.MakeWord(PlayObject.m_DyVal[4], PlayObject.m_DyVal[5]), HUtil32.MakeWord(PlayObject.m_DyVal[6], PlayObject.m_DyVal[7])), HUtil32.MakeLong(HUtil32.MakeWord(PlayObject.m_DyVal[8], PlayObject.m_DyVal[9]), 0), QuestActionInfo.sParam2);
                        bo11 = true;
                        break;
                    case M2Share.nGETDUMMYNAME:
                        ActionOfGetDummyName(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nADDNAMELIST:
                        if (!GotoLable_CheckOprateOnDiskCommand(PlayObject, QuestActionInfo.nCmdCode, M2Share.sADDNAMELIST, QuestActionInfo.sParam1))
                        {
                            result = false;
                            return result;
                        }
                        GotoLable_AddList(PlayObject, PlayObject.m_sCharName, QuestActionInfo.sParam1);
                        break;
                    case M2Share.nSC_ADDCACHENAMELIST:
                        ActionOfAddCacheNameList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nDELNAMELIST:
                        if (!GotoLable_CheckOprateOnDiskCommand(PlayObject, QuestActionInfo.nCmdCode, M2Share.sDELNAMELIST, QuestActionInfo.sParam1))
                        {
                            result = false;
                            return result;
                        }
                        GotoLable_DelList(PlayObject, PlayObject.m_sCharName, QuestActionInfo.sParam1);
                        break;
                    case M2Share.nSC_DELCACHENAMELIST:
                        ActionOfDelCacheNameList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nADDUSERDATE:
                        GotoLable_AddUseDateList(PlayObject, PlayObject.m_sCharName, QuestActionInfo.sParam1);
                        break;
                    case M2Share.nDELUSERDATE:
                        GotoLable_DELUseDateList(PlayObject, PlayObject.m_sCharName, QuestActionInfo.sParam1);
                        break;
                    case M2Share.nADDGUILDLIST:
                        if (PlayObject.m_MyGuild != null)
                        {
                            if (!GotoLable_CheckOprateOnDiskCommand(PlayObject, QuestActionInfo.nCmdCode, M2Share.sADDGUILDLIST, QuestActionInfo.sParam1))
                            {
                                result = false;
                                return result;
                            }
                            GotoLable_AddList(PlayObject, PlayObject.m_MyGuild.sGuildName, QuestActionInfo.sParam1);
                        }
                        break;
                    case M2Share.nDELGUILDLIST:
                        if (PlayObject.m_MyGuild != null)
                        {
                            if (!GotoLable_CheckOprateOnDiskCommand(PlayObject, QuestActionInfo.nCmdCode, M2Share.sDELGUILDLIST, QuestActionInfo.sParam1))
                            {
                                result = false;
                                return result;
                            }
                            GotoLable_DelList(PlayObject, PlayObject.m_MyGuild.sGuildName, QuestActionInfo.sParam1);
                        }
                        break;
                    case M2Share.nSC_LINEMSG:
                    case M2Share.nSENDMSG:
                        ActionOfLineMsg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nADDACCOUNTLIST:
                        if (!GotoLable_CheckOprateOnDiskCommand(PlayObject, QuestActionInfo.nCmdCode, M2Share.sADDACCOUNTLIST, QuestActionInfo.sParam1))
                        {
                            result = false;
                            return result;
                        }
                        GotoLable_AddList(PlayObject, PlayObject.m_sUserID, QuestActionInfo.sParam1);
                        break;
                    case M2Share.nDELACCOUNTLIST:
                        if (!GotoLable_CheckOprateOnDiskCommand(PlayObject, QuestActionInfo.nCmdCode, M2Share.sDELACCOUNTLIST, QuestActionInfo.sParam1))
                        {
                            result = false;
                            return result;
                        }
                        GotoLable_DelList(PlayObject, PlayObject.m_sUserID, QuestActionInfo.sParam1);
                        break;
                    case M2Share.nADDIPLIST:
                        if (!GotoLable_CheckOprateOnDiskCommand(PlayObject, QuestActionInfo.nCmdCode, M2Share.sADDIPLIST, QuestActionInfo.sParam1))
                        {
                            result = false;
                            return result;
                        }
                        GotoLable_AddList(PlayObject, PlayObject.m_sIPaddr, QuestActionInfo.sParam1);
                        break;
                    case M2Share.nDELIPLIST:
                        if (!GotoLable_CheckOprateOnDiskCommand(PlayObject, QuestActionInfo.nCmdCode, M2Share.sDELIPLIST, QuestActionInfo.sParam1))
                        {
                            result = false;
                            return result;
                        }
                        GotoLable_DelList(PlayObject, PlayObject.m_sIPaddr, QuestActionInfo.sParam1);
                        break;
                    case M2Share.nGOQUEST:
                        GotoLable_GoToQuest(PlayObject, QuestActionInfo.nParam1);
                        break;
                    case M2Share.nENDQUEST:
                        PlayObject.m_Script = null;
                        break;
                    case M2Share.nGOTO:
                    {
                        PrepareGotoScriptCall(PlayObject, QuestActionInfo, out var gotoScriptParameterText, out var scriptReturnTargets);
                        if (!GotoLable_JmpToLable(PlayObject, ResolveActionText(PlayObject, QuestActionInfo.sParam1).Trim(), gotoScriptParameterText, scriptReturnTargets))
                        {
                            // ScriptActionError(PlayObject,'',QuestActionInfo,sGOTO);
                            M2Share.MainOutMessage("[脚本死循环] NPC:" + this.m_sCharName + " 位置:" + this.m_sMapName + '(' + this.m_nCurrX + ':' + this.m_nCurrY + ')' + " 命令:" + M2Share.sGOTO + ' ' + QuestActionInfo.sParam1);
                            result = false;
                            return result;
                        }
                        break;
                    }
                    case M2Share.nSC_LOOPGOTO:
                        if (!ActionOfLoopGoto(PlayObject, QuestActionInfo))
                        {
                            M2Share.MainOutMessage("[脚本死循环] NPC:" + this.m_sCharName + " 位置:" + this.m_sMapName + '(' + this.m_nCurrX + ':' + this.m_nCurrY + ')' + " 命令:" + M2Share.sSC_LOOPGOTO + ' ' + QuestActionInfo.sParam1);
                            result = false;
                            return result;
                        }
                        break;
                    case M2Share.nSC_ENDLOOP:
                        ActionOfEndLoop(PlayObject);
                        break;
                    case M2Share.nSC_HAIRCOLOR:
                        ActionOfHairColor(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_WEARCOLOR:
                        ActionOfWearColor(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_HAIRSTYLE:
                        ActionOfChangeHairStyle(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MONRECALL:
                        ActionOfRecallmob(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_HORSECALL:
                        result = ActionOfHorseCall(PlayObject);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_HAIRRNDCOL:
                        ActionOfHairRandomColor(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETBODYCOLOR:
                        ActionOfSetBodyColor(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETMONCOLOR:
                        ActionOfSetMonColor(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETNPCIMAGETIME:
                        ActionOfSetNpcImageTime(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_KILLHORSE:
                        result = ActionOfKillHorse(PlayObject);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_RANDSETDAILYQUEST:
                        ActionOfRandSetDailyQuest(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RECALLGROUPMEMBERS:
                        ActionOfRecallGroupMembers(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARNAMELIST:
                        ActionOfClearNameList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARCACHENAMELIST:
                        ActionOfClearCacheNameList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MAPTING:
                        ActionOfMapTing(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGELEVEL:
                        ActionOfChangeLevel(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MARRY:
                        ActionOfMarry(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MASTER:
                        ActionOfMaster(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_UNMASTER:
                        ActionOfUnMaster(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_UNMARRY:
                        ActionOfUnMarry(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETMARRY:
                        ActionOfGetMarry(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETMARRIED:
                        ActionOfGetMarried(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETMASTER:
                        ActionOfGetMaster(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETMASTERCOUNT:
                        ActionOfGetMasterCount(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETMASTERLIST:
                        ActionOfGetMasterList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CREATENPC:
                        ActionOfCreateNpc(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARSKILL:
                        ActionOfClearSkill(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARHEROALLSKILL:
                        ActionOfClearHeroAllSkill(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARSKILLCD:
                        ActionOfClearSkillCd(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELNOJOBSKILL:
                        ActionOfDelNoJobSkill(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELSKILL:
                        ActionOfDelSkill(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ADDSKILL:
                        ActionOfAddSkill(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CONVERTSKILL:
                        ActionOfConvertSkill(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SKILLLEVEL:
                        ActionOfSkillLevel(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETSKILLKEY:
                        ActionOfGetSkillKey(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETSKILLKEY:
                        ActionOfSetSkillKey(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_UPDATEITEM:
                        ActionOfUpdateItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_LOCKUPDATEITEM:
                        ActionOfLockUpdateItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_HUMANDROPUSEITEM:
                        ActionOfHumanDropUseItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_HIDEMODEEX:
                        ActionOfHideModeEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OPENLASTSKILL:
                        ActionOfOpenLastSkill(PlayObject);
                        break;
                    case M2Share.nSC_READSKILLNG:
                        ActionOfReadSkillNg(RootPlayObject, PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OPENGAMESHOP:
                        ActionOfOpenGameShop(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGETRANPOINT:
                        ActionOfChangeTranPoint(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEPKPOINT:
                        ActionOfChangePkPoint(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEEXP:
                        ActionOfChangeExp(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEJOB:
                        ActionOfChangeJob(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEWEATHER:
                        ActionOfChangeWeather(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MISSION:
                        ActionOfMission(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MOBPLACE:
                    case M2Share.nSC_APPLYMONMISSION:
                    {
                        var mobPlaceX = ResolveActionInt(PlayObject, s44, n34, n34);
                        var mobPlaceY = ResolveActionInt(PlayObject, s48, n38, n38);
                        var mobPlaceCount = ResolveActionInt(PlayObject, s4C, n3C, n3C);
                        var mobPlaceRange = ResolveActionInt(PlayObject, s50, n40, n40);
                        ActionOfMobPlaceWithPreParams(PlayObject, QuestActionInfo, mobPlaceX, mobPlaceY, mobPlaceCount, mobPlaceRange, s54, n44, s58, n48, s5C, n4C, s60, n50, s64, n54);
                        break;
                    }
                    case M2Share.nSC_SETMEMBERTYPE:
                        ActionOfSetMemberType(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETMEMBERLEVEL:
                        ActionOfSetMemberLevel(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GAMEGOLD:
                        // nSC_SETMEMBERTYPE:   PlayObject.m_nMemberType:=Str_ToInt(QuestActionInfo.sParam1,0);
                        // nSC_SETMEMBERLEVEL:  PlayObject.m_nMemberType:=Str_ToInt(QuestActionInfo.sParam1,0);
                        ActionOfGameGold(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GOLDCOUNT:
                        ActionOfGoldCount(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STARTTAKEGOLD:
                        ActionOfStartTakeGold(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GAMEPOINT:
                        ActionOfGamePoint(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGERECOMMENDGAMEGOLD:
                        ActionOfChangeRecommendGameGold(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGENEWSTATUS:
                        ActionOfChangeNewStatus(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGESTATE:
                        ActionOfChangeState(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TESTSTATUS:
                        ActionOfTestStatus(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DETOXIFCATION:
                        ActionOfDetoxifcation(PlayObject);
                        break;
                    case M2Share.nSC_USEBONUSPOINT:
                        ActionOfUseBonusPoint(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEHUMABILITY:
                        ActionOfChangeHumAbility(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEHUMABILITYEX:
                        ActionOfChangeHumAbilityEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEHUMABILITYPERCENTAGE:
                        ActionOfChangeHumAbilityPercentage(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_LOCKUPDATEABIL:
                        ActionOfLockUpdateAbil(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_UPDATEABIL:
                        ActionOfUpdateAbil(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEHUMGROUPITEMRATE:
                        ActionOfChangeHumGroupItemRate(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ADDHUMNEWVALUE:
                        ActionOfAddHumNewValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARHUMGROUPITEMRATES:
                        ActionOfClearHumGroupItemRates(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETHUMGROUPITEMRATE:
                        ActionOfGetHumGroupItemRate(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETHUMVAR:
                        ActionOfGetHumVar(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETHUMVAR:
                        ActionOfSetHumVar(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETINSURANCECOUNTXX:
                        ActionOfGetInsuranceCountXX(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETINSURANCECOUNTXX:
                        ActionOfSetInsuranceCountXX(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETITEMADDBYTE:
                        ActionOfGetItemAddByte(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETITEMADDINT:
                        ActionOfGetItemAddInt(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETITEMADDTEXT:
                        ActionOfGetItemAddText(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETITEMADDBYTE:
                        ActionOfSetItemAddByte(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETITEMADDINT:
                        ActionOfSetItemAddInt(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETITEMADDTEXT:
                        ActionOfSetItemAddText(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ITEMADDSTONE:
                        ActionOfItemAddStone(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ITEMDELSTONE:
                        ActionOfItemDelStone(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ITEMOFFSTONE:
                        ActionOfItemOffStone(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETITEMEFFECT:
                        ActionOfSetItemEffect(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETITEMWINDOWEFFECTINDEX:
                        ActionOfSetItemWindowEffectIndex(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TAKEBAGITEM:
                        ActionOfTakeBagItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TAKEBAGITEMCOLOR:
                        ActionOfTakeBagItemColor(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TAKEBAGITEMEX:
                        ActionOfTakeBagItemEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETITEMLOOKS:
                        ActionOfSetItemLooks(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETITEMSHAPE:
                        ActionOfSetItemShape(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETMINIMAPRANGE:
                        ActionOfSetMiniMapRange(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETNEXTDAMAGE:
                        ActionOfSetNextDamage(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETIGNORETARGETDEFENSE:
                        ActionOfSetIgnoreTargetDefense(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETSUCKDAMAGE:
                        ActionOfSetSuckDamage(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STRUCKDAMAGEABSORB:
                        ActionOfStruckDamageAbsorb(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETSPACEMOTAEBO:
                        ActionOfSetSpaceMotaebo(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETHEROSUCKDAMAGE:
                        ActionOfSetHeroSuckDamage(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETREBORN:
                        ActionOfSetReborn(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETITEMADDVALUE:
                        ActionOfGetItemAddValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETITEMFIELDVALUE:
                        ActionOfGetItemFieldValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETDBITEMFIELDVALUE:
                        ActionOfGetDbItemFieldValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETDBIDXITEMFIELDVALUE:
                        ActionOfGetDbIdxItemFieldValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETALLDBITEMFIELDVALUE:
                        ActionOfGetAllDbItemFieldValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETITEMREMAININGTIME:
                        ActionOfGetItemRemainingTime(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETITEMTRAININGCOUNT:
                        ActionOfGetItemTrainingCount(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETMAGICINFO:
                        ActionOfGetMagicInfo(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETDBMAGICIDFIELDVALUE:
                        ActionOfGetDbMagicIdFieldValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETDBMAGICFIELDVALUE:
                        ActionOfGetDbMagicFieldValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETDBMONSTERFIELDVALUE:
                        ActionOfGetDbMonsterFieldValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETNODROPITEMCOUNT:
                        ActionOfGetNoDropItemCount(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETNODROPITEMCOUNT:
                        ActionOfSetNoDropItemCount(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETPLAYINFO:
                        ActionOfGetPlayInfo(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETSKILLCD:
                        ActionOfGetSkillCd(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETSKILLPOWER:
                        ActionOfGetSkillPower(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETSKILLDECCD:
                        ActionOfGetSkillDecCd(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETSKILLDECCD:
                        ActionOfSetSkillDecCd(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETSKILLPOWER:
                        ActionOfSetSkillPower(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETSKILL58ATTACKCOUNT:
                        ActionOfSetSkill58AttackCount(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETMAGICEFFECT:
                        ActionOfSetMagicEffect(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETUSERNAME:
                        ActionOfGetUserName(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETBAGITEMCOUNT:
                        ActionOfGetBagItemCount(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELBOXITEM:
                        ActionOfDelBoxItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GIVEBOXITEM:
                        ActionOfGiveBoxItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RETURNBOXITEM:
                        ActionOfReturnBoxItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETUPGRADEITEM:
                        ActionOfSetUpgradeItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETUPGRADEFAIL:
                        ActionOfSetUpgradeFail(PlayObject);
                        break;
                    case M2Share.nSC_STOPWEAPONBROKEN:
                        ActionOfStopWeaponBroken(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STOPWEAPONCURSE:
                        ActionOfStopWeaponCurse(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GIVEBOXITEMEX:
                        ActionOfGiveBoxItemEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_UNALLOWITEMINTOBOX:
                        ActionOfUnallowItemIntoBox(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GIVEFULLBEAD:
                        ActionOfGiveFullBead(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TAKEFULLBEAD:
                        ActionOfTakeFullBead(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GIVEONITEM:
                        ActionOfGiveOnItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLICKNPC:
                        ActionOfClickNpc(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLICKNPCLOCAL:
                        ActionOfClickNpcLocal(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ADDTOLIST:
                        ActionOfAddToList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETLISTVARCOUNT:
                        ActionOfGetListVarCount(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETLISTVARINDEX:
                        ActionOfGetListVarIndex(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETDICTKEYCOUNT:
                        ActionOfGetDictKeyCount(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETDICTMAXVALUE:
                        ActionOfGetDictMaxValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETDICTMINVALUE:
                        ActionOfGetDictMinValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETDICTITEMS:
                        ActionOfGetDictItems(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_FINDNPCPOINT:
                        ActionOfFindNpcPoint(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETFENGHAOREMAININGTIME:
                        ActionOfGetFengHaoRemainingTime(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GIVEFENGHAO:
                        ActionOfGiveFengHao(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RECYCFENGHAO:
                        ActionOfRecycFengHao(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETRANKLEVELBYNAME:
                        ActionOfGetRankLevelByName(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETRANKLEVELBYNO:
                        ActionOfGetRankLevelByNo(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETRANKNAMEBYNO:
                        ActionOfGetRankNameByNo(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETRANKNOBYNAME:
                        ActionOfGetRankNoByName(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_EXTRACTLIST:
                        ActionOfExtractList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_INSERTTOLIST:
                        ActionOfInsertToList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_REMOVELISTBYINDEX:
                        ActionOfRemoveListByIndex(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_REMOVELISTBYCONTENT:
                        ActionOfRemoveListByContent(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_REPLACELISTBYCONTENT:
                        ActionOfReplaceListByContent(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_REPLACELISTBYINDEX:
                        ActionOfReplaceListByIndex(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_REVERSELIST:
                        ActionOfReverseList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SORTLIST:
                        ActionOfSortList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETLISTMAXVAR:
                        ActionOfGetListMaxVar(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETLISTMINVAR:
                        ActionOfGetListMinVar(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_BAGITEMTOSTORAGE:
                        ActionOfBagItemToStorage(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_BAGITEMTOSTORAGEIDX:
                        ActionOfBagItemToStorageIdx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_BAGITEMTOSTORAGEMAKEINDEX:
                        ActionOfBagItemToStorageMakeIndex(PlayObject, QuestActionInfo, M2Share.sSC_BAGITEMTOSTORAGEMAKEINDEX);
                        break;
                    case M2Share.nSC_BAGITEMTOSTORAGEMAKEINDX:
                        ActionOfBagItemToStorageMakeIndex(PlayObject, QuestActionInfo, M2Share.sSC_BAGITEMTOSTORAGEMAKEINDX);
                        break;
                    case M2Share.nSC_CLEARSTORAGEITEM:
                        ActionOfClearStorageItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETSTORAGEITEMCOUNT:
                        ActionOfGetStorageItemCount(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETITEMCOUNT:
                        ActionOfGetItemCount(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELSTORAGEITEM:
                        ActionOfDelStorageItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETMAPMONCOUNT:
                        ActionOfGetMapMonCount(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHECKMAPMONINFO:
                        ActionOfCheckMapMonInfo(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETMAPHUMANCOUNT:
                        ActionOfGetMapHumanCount(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETMAPHUMCOUNT:
                        ActionOfGetMapHumCount(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CANCELHEROFORCEPEACEMODE:
                        ActionOfCancelHeroForcePeaceMode(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_VERIFYCODE:
                        ActionOfVerifyCode(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEAPPR:
                        ActionOfChangeAppr(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEDAMAGEVALUE:
                        ActionOfChangeDamageValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ADDMAXWEIGHT:
                        ActionOfAddMaxWeight(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OffLine:
                        ActionOfOffLine(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETOFFLINEPLAY:
                        ActionOfSetOfflinePlay(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OFFLINEPLAY:
                        ActionOfOffLinePlay(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_AUTOADDGAMEGOLD: // 增加挂机
                        ActionOfAutoAddGameGold(PlayObject, QuestActionInfo, n34, n38);
                        break;
                    case M2Share.nSC_AUTOSUBGAMEGOLD:
                        ActionOfAutoSubGameGold(PlayObject, QuestActionInfo, n34, n38);
                        break;
                    case M2Share.nSC_CHANGENAMECOLOR:
                        ActionOfChangeNameColor(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARPASSWORD:
                        ActionOfClearPassword(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RENEWLEVEL:
                        ActionOfReNewLevel(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_KILLSLAVE:
                        ActionOfKillSlave(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_KILLCALLMOB:
                        ActionOfKillCallMob(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEGENDER:
                        ActionOfChangeGender(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_KILLMONEXPRATE:
                        ActionOfKillMonExpRate(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_KILLMONBURSTRATE:
                        ActionOfKillMonBurstRate(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_LOADMONITEMS:
                        ActionOfLoadMonItems(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RESETMONITEMS:
                        ActionOfResetMonItems(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RESETALLMONITEMS:
                        ActionOfResetAllMonItems(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_HIGHLEVELKILLMONFIXEXP:
                        ActionOfHighLevelKillMonFixExp(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MAPKILLMONEXPRATE:
                        ActionOfMapKillMonExpRate(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_POWERRATE:
                        ActionOfPowerRate(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETBLASTHITRATE:
                        ActionOfSetBlastHitRate(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETGUILDMASTER:
                        ActionOfSetGuildMaster(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEMODE:
                        ActionOfChangeMode(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEMODEEX:
                        ActionOfChangeModeEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEPERMISSION:
                        ActionOfChangePerMission(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_KILL:
                        ActionOfKill(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_KICK:
                        ActionOfKick(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_BONUSPOINT:
                        ActionOfBonusPoint(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RESTRENEWLEVEL:
                        ActionOfRestReNewLevel(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETBACKUPGITEM:
                        ActionOfGetBackUpgItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SAVEPASSWD:
                        ActionOfSavePasswd(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MOVENPC:
                        ActionOfMoveNpc(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELMARRY:
                    case M2Share.nSC_CANCELMARRIAGERING:
                        ActionOfDelMarry(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DIVORCE:
                        ActionOfDivorce(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CAPTURESAYING:
                        ActionOfCaptureSaying(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELMASTER:
                        ActionOfDelMaster(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CREDITPOINT:
                        ActionOfChangeCreditPoint(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_INCFAME:
                        ActionOfIncFame(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DECFAME:
                        ActionOfDecFame(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETFAME:
                        ActionOfSetFame(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARNEEDITEMS:
                        ActionOfClearNeedItems(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARMAEKITEMS:
                        ActionOfClearMakeItems(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETSENDMSGFLAG:
                        PlayObject.m_boSendMsgFlag = true;
                        break;
                    case M2Share.nSC_UPGRADEITEMS:
                        ActionOfUpgradeItems(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_UPGRADEITEMSEX:
                        ActionOfUpgradeItemsEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_REFINEWEAPON:
                        ActionOfRefineWeapon(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RESETREFINEWEAPON:
                        ActionOfResetRefineWeapon(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_WRITEWEAPONNAME:
                        ActionOfWriteWeaponName(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETITEMSLIGHT:
                    case M2Share.nSC_SETITEMSLIGHTEX:
                        ActionOfSetItemsLight(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEMONLEVEL:
                        ActionOfChangeMonLevel(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEMONABILITY:
                        ActionOfChangeMonAbility(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RECALCMONABILITY:
                        ActionOfRecalcMonAbility(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEMAPMONAPPR:
                        ActionOfChangeMapMonAppr(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_EXITNATION:
                        ActionOfExitNation(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_JOINNATION:
                        ActionOfJoinNation(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETNATIONKING:
                        ActionOfSetNationKing(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETNATIONNAME:
                        ActionOfSetNationName(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETNATIONVALUE:
                        ActionOfSetNationValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_NATIONSWAR:
                        ActionOfNationsWar(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MONPWR:
                        ActionOfMonPwr(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MONGENEX:
                    case M2Share.nSC_APPLYMONEX:
                        ActionOfMonGenEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MONGENP:
                        ActionOfMonGenP(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_LOADGEN:
                        ActionOfLoadGen(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARMAPMON:
                        ActionOfClearMapMon(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_KILLMAPMON:
                        ActionOfKillMapMon(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RANDOMKILLMON:
                        ActionOfRandomKillMon(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARMISSION:
                        ActionOfClearMission(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARITEMMAP:
                        ActionOfClearItemMap(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_READVALUESQL:
                        ActionOfReadValueSql(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_READSTRINGSQL:
                        ActionOfReadStringSql(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_WRITEVALUESQL:
                    case M2Share.nSC_INCVALUESQL:
                    case M2Share.nSC_DECVALUESQL:
                    case M2Share.nSC_UPDATEVALUESQL:
                        ActionOfWriteValueSql(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OPENUSERMARKET:
                        ActionOfOpenUserMarket(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CREATEMYSHOP:
                        ActionOfCreateMyShop(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SHOPSTALL:
                        ActionOfShopStall(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_HEROM2ADDUSERITEM:
                        ActionOfHeroM2AddUserItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_HEROM2DELUSERITEM:
                        ActionOfHeroM2DelUserItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_HEROM2STARTSHOPSTALL:
                        ActionOfHeroM2StartShopStall(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_HEROM2STOPSHOPSTALL:
                        ActionOfHeroM2StopShopStall(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETTYPEUSERMARKET:
                        ActionOfSetTypeUserMarket(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHECKSOLDITEMSUSERMARKET:
                        ActionOfCheckSoldItemsUserMarket(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETMAPMODE:
                        ActionOfSetMapMode(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEMAPATTR:
                        ActionOfChangeMapAttr(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RESETMAPATTR:
                        ActionOfResetMapAttr(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_PKZONE:
                        ActionOfPkZone(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RESTBONUSPOINT:
                        ActionOfRestBonusPoint(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TAKECASTLEGOLD:
                        ActionOfTakeCastleGold(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_PROPOSECASTLEWAR:
                        ActionOfProposeCastleWar(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_FINISHCASTLEWAR:
                    case M2Share.nSC_TINGWAR:
                        ActionOfFinishCastleWar(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CAPTURECASTLEFLAG:
                        ActionOfCaptureCastleFlag(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MAKECASTLEDOOR:
                        ActionOfMakeCastleDoor(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_REPAIRCASTLEDOOR:
                        ActionOfRepairCastleDoor(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETBACKCASTLEGOLD:
                        ActionOfGetBackCastleGold(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TINGCASTLEVISITOR:
                        ActionOfTingCastleVisitor(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARCASTLEOWNER:
                        ActionOfClearCastleOwner(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_HUMANHP:
                        ActionOfHumanHP(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ADDHPPER:
                    case M2Share.nSC_ADDHPPEREX:
                        ActionOfAddHpPer(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_PROTECTHP:
                        result = ActionOfProtectHp(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_HUMANMP:
                        ActionOfHumanMP(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ADDMPPER:
                    case M2Share.nSC_ADDMPPEREX:
                        ActionOfAddMpPer(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_BUILDPOINT:
                        ActionOfGuildBuildPoint(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELAYGOTO:
                        if (string.Equals(QuestActionInfo.CommandName, M2Share.sDELAYCALL, StringComparison.OrdinalIgnoreCase))
                        {
                            ActionOfDelayCall(PlayObject, QuestActionInfo);
                        }
                        else
                        {
                            ActionOfDelayGoto(PlayObject, QuestActionInfo);
                        }
                        break;
                    case M2Share.nSC_AURAEPOINT:
                        ActionOfGuildAuraePoint(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STABILITYPOINT:
                        ActionOfGuildstabilityPoint(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_FLOURISHPOINT:
                        ActionOfGuildFlourishPoint(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OPENMAGICBOX:
                        ActionOfOpenMagicBox(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETRANKLEVELNAME:
                        ActionOfSetRankLevelName(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GMEXECUTE:
                        ActionOfGmExecute(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SENDCMD:
                        ActionOfGmExecute(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MOB:
                        ActionOfMob(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GUILDCHIEFITEMCOUNT:
                        ActionOfGuildChiefItemCount(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ADDNAMEDATELIST:
                        ActionOfAddNameDateList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ADDNAMEDATETIMELIST:
                        ActionOfAddNameDateTimeList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELNAMEDATELIST:
                        ActionOfDelNameDateList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ADDGUILDNAMEDATELIST:
                        ActionOfAddGuildNameDateList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELGUILDNAMEDATELIST:
                        ActionOfDelGuildNameDateList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GUILDMEMBERMAXLIMIT:
                        ActionOfGuildMemberMaxLimit(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SHOWRANKLEVLNAME:
                        ActionOfShowRankLevelName(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_LOADROBOTCONFIG:
                        ActionOfLoadRobotConfig(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_BUILDGUILD:
                        ActionOfBuildGuild(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GUILDWAR:
                        ActionOfGuildWar(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DISSOLUTIONGUILD:
                        ActionOfDissolutionGuild(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ADDGUILDMEMBER:
                        ActionOfAddGuildMember(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELGUILDMEMBER:
                        ActionOfDelGuildMember(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SENDDELAYMSG:
                        ActionOfSendDelayMsg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEHEARMSGCOLOR:
                        ActionOfChangeHearMsgColor(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CREATEGROUPFAIL:
                        ActionOfCreateGroupFail(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MOBFIREBURN:
                        ActionOfMobFireBurn(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MESSAGEBOX:
                        ActionOfMessageBox(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETSCRIPTFLAG:
                        ActionOfSetScriptFlag(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETAUTOGETEXP:
                        ActionOfAutoGetExp(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_VAR:
                        ActionOfVar(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_LOADVAR:
                        ActionOfLoadVar(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_READ:
                        ActionOfLoadVar(PlayObject, QuestActionInfo, M2Share.sSC_READ);
                        break;
                    case M2Share.nSC_LOADVALUE:
                        ActionOfLoadValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SAVEVAR:
                        ActionOfSaveVar(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_WRITE:
                        ActionOfSaveVar(PlayObject, QuestActionInfo, M2Share.sSC_WRITE);
                        break;
                    case M2Share.nSC_SAVEVALUE:
                        ActionOfSaveValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SAVELOG:
                        ActionOfSaveLog(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETLISTSTRING:
                        ActionOfGetListString(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CALCVAR:
                        ActionOfCalcVar(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_FORMULATION:
                        ActionOfFormulation(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GUILDRECALL:
                        ActionOfGuildRecall(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETGROUPCOUNT:
                        ActionOfGetGroupCount(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_EXITGROUP:
                        ActionOfExitGroup(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELETEGROUPMENBER:
                        ActionOfDeleteGroupMenber(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CREATGROUP:
                        ActionOfCreatGroup(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GROUPADDLIST:
                        ActionOfGroupAddList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARLIST:
                        ActionOfClearList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GROUPRECALL:
                        ActionOfGroupRecall(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MAPMOVER:
                        ActionOfMapMover(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MOVETOGMEMAP:
                        if (GetActionArgCount(QuestActionInfo) >= 2)
                        {
                            ActionOfMapMover(PlayObject, QuestActionInfo);
                            break;
                        }

                        result = ActionOfMoveToGmeMap(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_GROUPMOVE:
                        ActionOfGroupMove(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GROUPMAPMOVE:
                        ActionOfGroupMapMove(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GROUPMOVEMAP:
                        ActionOfGroupMoveMap(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GUILDMOVE:
                        ActionOfGuildMove(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GUILDMAPMOVE:
                        ActionOfGuildMapMove(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_REPAIRALL:
                        ActionOfRepairAllItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_QUERYBAGITEMS:// 刷新包裹
                        if (!ActionOfRefreshBag(RootPlayObject, PlayObject, QuestActionInfo))
                        {
                            return false;
                        }
                        break;
                    case M2Share.nSC_QUERYVALUE:
                        ActionOfQueryValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_QUERYITEMDLG:
                        ActionOfQueryItemDlg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_QUERYUSERSTATE:
                        if (!ActionOfQueryUserState(PlayObject, QuestActionInfo, M2Share.sSC_QUERYUSERSTATE))
                        {
                            return false;
                        }
                        break;
                    case M2Share.nSC_QUERYUSERSTATEEX:
                        if (!ActionOfQueryUserState(PlayObject, QuestActionInfo, M2Share.sSC_QUERYUSERSTATEEX))
                        {
                            return false;
                        }
                        break;
                    case M2Share.nSC_STOPQUERYUSERSTATE:
                        ActionOfStopQueryUserState(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_THROUGHHUM:
                        if (!ActionOfThroughHum(PlayObject, QuestActionInfo))
                        {
                            return false;
                        }
                        break;
                    case M2Share.nSC_OPENUPGRADEDLG:
                        ActionOfOpenUpgradeDlg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OPENITEMBOXEX:
                        ActionOfOpenItemBoxEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OPENBOOK:
                        ActionOfOpenBook(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OPENBOX:
                        ActionOfOpenBox(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OPENHUMDLG:
                        ActionOfOpenHumDlg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OPENHERODLG:
                        ActionOfOpenHeroDlg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OPENBOOKS:
                        ActionOfOpenBooks(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OPENDRAGONBOX:
                        ActionOfOpenDragonBox(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OPENMISSIONDLG:
                        ActionOfOpenMissionDlg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_REFRESHMISSPAGE:
                        ActionOfRefreshMissPage(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OPENDLG:
                        ActionOfOpenDlg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OPENPLAYDRINK:
                        ActionOfOpenPlayDrink(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_PLAYDRINKMSG:
                        ActionOfPlayDrinkMsg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLOSEDRINK:
                        ActionOfCloseDrink(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SHOWGODBLESS:
                        result = ActionOfShowGodBless(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_OPENGODBLESS:
                        result = ActionOfOpenGodBless(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_CLOSEGODBLESS:
                        result = ActionOfCloseGodBless(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SETSNDACASKET:
                        result = ActionOfSetSndaCasket(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_CREATEECTYPE:
                        result = ActionOfCreateEctype(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_MOVEECTYPE:
                        result = ActionOfMoveEctype(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_MOVEGROUPECTYPE:
                        result = ActionOfMoveGroupEctype(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_MOBECTYPEMON:
                        result = ActionOfMobEctypeMon(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_UPGRADEDLGITEM:
                        ActionOfUpgradeDlgItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETDLGITEMVALUE:
                        ActionOfGetDlgItemValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TAKEDLGITEM:
                        ActionOfTakeDlgItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RECLAIMITEM:
                        ActionOfReclaimItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TAKEONITEM:
                        ActionOfTakeOnItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_AUTOTAKEONITEMEX:
                        ActionOfAutoTakeOnItemEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STOPTAKEON:
                        ActionOfStopTakeOn(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STOPTAKEOFF:
                        ActionOfStopTakeOff(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STOPDEALTRY:
                        ActionOfStopDealTry(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STOPUSEBEAD:
                        ActionOfStopUseBead(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STOPDROPITEM:
                        ActionOfStopDropItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STOPSHOPITEM:
                        ActionOfStopShopItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STOPBUYUSERITEM:
                        ActionOfStopBuyUserItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STOPAUCTIONBUY:
                        ActionOfStopAuctionBuy(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETUSERITEMSETTLED:
                        ActionOfSetUserItemSettled(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STOPSTORAGEITEM:
                        ActionOfStopStorageItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STOPTELEPORT:
                        ActionOfStopTeleport(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_FORBIDMYSHOP:
                        ActionOfForbidMyShop(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STOPEXITGUILD:
                        ActionOfStopExitGuild(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STOPHUMANJOINGUILD:
                        ActionOfStopHumanJoinGuild(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEBMZ:
                        ActionOfChangeBmz(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEDRESSEFFECT:
                        ActionOfChangeDressEffect(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEHEROJOB:
                        ActionOfChangeHeroJob(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEHEROLEVEL:
                        ActionOfChangeHeroLevel(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEHEROPKPOINT:
                        ActionOfChangeHeroPkPoint(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEHEROLOYAL:
                        ActionOfChangeHeroLoyal(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETANGRYVALUE:
                        ActionOfSetAngryValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DECADDANGRYVALUETIME:
                        ActionOfDecAddAngryValueTime(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETUSERITEMNAME:
                        ActionOfGetUserItemName(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TAKEOFFITEM:
                        ActionOfTakeOffItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHECKREPAIRALLGOLD:
                        ActionOfCheckRepairAllGold(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETREPAIRCOST:
                        ActionOfGetRepairCost(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_REPAIRITEM:
                        ActionOfRepairItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RECALLHUMAN:
                        ActionOfRecallHuman(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_REGOTO:
                        ActionOfRegoto(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SENDMOVEMSG:
                        ActionOfSendMoveMsg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SUPERMOVEMSG:
                        ActionOfSuperMoveMsg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TAKEMINE:
                        ActionOfTakeMine(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TAKEITEMLIST:
                        ActionOfTakeItemList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CANUSEITEM:
                        ActionOfCanUseItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEITEMVALUE:
                        ActionOfChangeItemValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEITEMNEWADDVALUE:
                        ActionOfChangeItemNewAddValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETNEWITEMVALUE:
                        ActionOfSetNewItemValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETCUSTOMITEMVALUE:
                        ActionOfSetCustomItemValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETCUSTOMITEMABIL:
                        ActionOfSetCustomItemAbil(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETCUSTOMITEMPROGRESSBAR:
                        ActionOfSetCustomItemProgressBar(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETCUSTOMITEMPROGRESSBARVALUE:
                        ActionOfSetCustomItemProgressBarValue(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETCUSTOMITEMTEXT:
                        ActionOfSetCustomItemText(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETCUSTOMITEMTEXTCOLOR:
                        ActionOfSetCustomItemTextColor(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETNEWITEMVALUEEX:
                        ActionOfSetNewItemValueEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEITEMS:
                        ActionOfChangeItems(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEITEMDURA:
                        ActionOfChangeItemDura(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEITEMINDEX:
                        ActionOfChangeItemIndex(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_BINDBAGITEM:
                        ActionOfBindBagItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RANDOMUPGRADEITEM:
                        ActionOfRandomUpgradeItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEITEMTRAININGCOUNT:
                        ActionOfChangeItemTrainingCount(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEUSEITEMSTARSLEVEL:
                        ActionOfChangeUseItemStarsLevel(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEBAGITEMSTARSLEVEL:
                        ActionOfChangeBagItemStarsLevel(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARSTONEUPGRADE:
                        ActionOfClearStoneUpgrade(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ACTVARLIST:
                        ActionOfActVarList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SORTHUMVARTOLIST:
                        ActionOfSortHumVarToList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SORTHUMVARTOLISTEX:
                        ActionOfSortHumVarToListEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DUMMYLOGON:
                    case M2Share.nSC_AILOGON:
                    case M2Share.nSC_AILOGONEX:
                        ActionOfDummyLogon(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETDUMMYCONFIGFILENAME:
                        ActionOfSetDummyConfigFileName(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_LOADDUMMYCONFIGFILE:
                        ActionOfLoadDummyConfigFile(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETDUMMYPICKITEM:
                        ActionOfSetDummyPickItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETDUMMYPICKITEMFILE:
                        ActionOfSetDummyPickItemFile(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETDUMMYHERONAME:
                        ActionOfSetDummyHeroName(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELNPC:
                        ActionOfDelNpc(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TIMEOPEN:
                        ActionOfTimeOpen(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TIMECLOSE:
                        ActionOfTimeClose(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ADDFUNITEMDURA:
                        ActionOfAddFunItemDura(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DUMMYSTART:
                    case M2Share.nSC_AISTART:
                        ActionOfDummyStart(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DUMMYSTOP:
                    case M2Share.nSC_AISTOP:
                        ActionOfDummyStop(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DUMMYAUTOTARGET:
                        ActionOfDummyAutoTarget(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_AUTOUSEMAGIC:
                        ActionOfAutoUseMagic(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STOPAUTOUSEMAGIC:
                        ActionOfStopAutoUseMagic(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STOPM2MAKEMON:
                        ActionOfStopM2MakeMon(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_AUTOGOTOXY:
                        ActionOfAutoGotoXY(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GOTONOW:
                        ActionOfGotoNow(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETCALLMOB:
                        ActionOfGetCallMob(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_LINKPICKUPITEM:
                        ActionOfLinkPickupItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_FORCEPICKITEM:
                        ActionOfForcePickItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OPENAUTOPICKITEM:
                        ActionOfOpenAutoPickItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLOSEAUTOPICKITEM:
                        ActionOfCloseAutoPickItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OPENAUTOUSEPICKITEM:
                        ActionOfOpenAutoUsePickItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLOSEAUTOUSEPICKITEM:
                        ActionOfCloseAutoUsePickItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ENABLEUSECLIENTPICKITEMS:
                        ActionOfEnableUseClientPickItems(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_NOAUTORANGEPICKITEM:
                        ActionOfNoAutoRangePickItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_LINKGIVEITEM:
                        ActionOfLinkGiveItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARLINKITEM:
                        ActionOfClearLinkItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GIVEFOUNDRYITEM:
                        ActionOfGiveFoundryItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SHOWFOUNDRYITEM:
                        ActionOfShowFoundryItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGERANGEMONPOS:
                        ActionOfChangeRangeMonPos(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ADDRANDOMMAPGATE:
                        ActionOfAddRandomMapGate(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELRANDOMMAPGATE:
                        ActionOfDelRandomMapGate(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETRANDOMMAPGATE:
                        ActionOfGetRandomMapGate(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ADDMAPGATE:
                        ActionOfAddMapGate(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELMAPGATE:
                        ActionOfDelMapGate(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETMAPGATE:
                        ActionOfGetMapGate(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ADDPATH:
                        ActionOfAddPath(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_APPLYPATH:
                        ActionOfApplyPath(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARPATH:
                        ActionOfClearPath(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETMAPROUTEINFO:
                        ActionOfGetMapRouteInfo(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SPELL:
                    case M2Share.nSC_MAPSPELL:
                        ActionOfMapSpell(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_PASTEMAP:
                        result = ActionOfChangeMapDesc(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ADDMAPMAGICEVENT:
                        ActionOfAddMapMagicEvent(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RANDOMADDMAPMAGICEVENT:
                        ActionOfRandomAddMapMagicEvent(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MAKEHEALZONE:
                        ActionOfMakeHealZone(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MAKEDAMAGEZONE:
                        ActionOfMakeDamageZone(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARZONE:
                        ActionOfClearZone(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHALLENGMAPMOVE:
                        ActionOfChallengeMapMove(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEGUILDMASTER:
                        ActionOfChangeGuildMaster(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_LOCK:
                        ActionOfLock(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_UNLOCK:
                        ActionOfUnlock(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GOTOLABEL:
                        ActionOfGotoLabel(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GOTOLABELEX:
                        ActionOfGotoLabelEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_HCALL:
                        ActionOfHCall(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ABILITYADD:
                        ActionOfAbilityAdd(PlayObject, QuestActionInfo, false);
                        break;
                    case M2Share.nSC_HABILITYADD:
                        ActionOfAbilityAdd(PlayObject, QuestActionInfo, true);
                        break;
                    case M2Share.nSC_ADDLINELIST:
                        ActionOfAddLineList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELLINELIST:
                        ActionOfDelLineList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SENDSCROLLMSG:
                        ActionOfSendScrollMsg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SENDCENTERMSG:
                        ActionOfSendCenterMsg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SENDNEWLINEMSG:
                        ActionOfSendNewLineMsg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SENDCLIENTTITLEMSG:
                        ActionOfSendClientTitleMsg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SENDTOPCHATBOARDMSG:
                        ActionOfSendTopChatBoardMsg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SENDMOVEHINTMSG:
                        result = ActionOfSendMoveHintMsg(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_PREVIEWMONDROPITEM:
                        result = ActionOfPreviewMonDropItem(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_PREVIEWMONDROPITEMREFRESH:
                        result = ActionOfPreviewMonDropItemRefresh(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SHOWCUSTOMBUTTON:
                        result = ActionOfShowCustomButton(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_ADDNUMBERBUTTON:
                        result = ActionOfAddNumberButtonCompatibleNoOp(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_DELNUMBERBUTTON:
                        result = ActionOfDelNumberButtonCompatibleNoOp(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_ADDBUTTON:
                        result = ActionOfAddButtonCompatibleNoOp(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_DELBUTTON:
                        result = ActionOfDelButtonCompatibleNoOp(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SHOWPHANTOM:
                        result = ActionOfShowPhantomCompatibleNoOp(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_MAPTOGGLE:
                        result = ActionOfMapToggleCompatibleNoOp(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_ADDARRBUTTON:
                        result = ActionOfAddArrButtonCompatibleNoOp(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SETCLIENTBUFF:
                        result = ActionOfSetClientBuffCompatibleNoOp(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_CLOSECLIENTBUFF:
                        result = ActionOfCloseClientBuffCompatibleNoOp(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SHOWCLIENTBUFF:
                        result = ActionOfShowClientBuffCompatibleNoOp(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SETARRBUFF:
                        result = ActionOfSetArrBuffCompatibleNoOp(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_CLOSEARRBUFF:
                        result = ActionOfCloseArrBuffCompatibleNoOp(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SHOWARRBUFF:
                        result = ActionOfShowArrBuffCompatibleNoOp(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_CHANGEBODYSIZE:
                        result = ActionOfChangeBodySizeCompatibleNoOp(PlayObject, QuestActionInfo, M2Share.sSC_CHANGEBODYSIZE);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_CHANGEGAMEPETBODYSIZE:
                        result = ActionOfChangeBodySizeCompatibleNoOp(PlayObject, QuestActionInfo, M2Share.sSC_CHANGEGAMEPETBODYSIZE);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_CHANGEMAPMONBODYSIZE:
                        result = ActionOfChangeBodySizeCompatibleNoOp(PlayObject, QuestActionInfo, M2Share.sSC_CHANGEMAPMONBODYSIZE);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_CHANGESLAVEBODYSIZE:
                        result = ActionOfChangeBodySizeCompatibleNoOp(PlayObject, QuestActionInfo, M2Share.sSC_CHANGESLAVEBODYSIZE);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SETTEMPDBMODE:
                        result = ActionOfSetTempDbMode(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SETSHADOWSHOW:
                        result = ActionOfSetShadowShow(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SETTARGET:
                        ActionOfSetTarget(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETCURRTARGET:
                        ActionOfSetCurrTarget(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DOTAUNT:
                        result = ActionOfDoTaunt(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SYSMSG:
                        ActionOfSysMsg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_EVENTMSG:
                        ActionOfEventMsg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SOUNDMSG:
                        ActionOfSoundMsg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SPEAK:
                        ActionOfSpeak(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SENDCOLORMSG:
                        ActionOfSendColorMsg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_WEBBROWSER:
                        ActionOfWebBrowser(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_WEBBROWSERTEST:
                        ActionOfWebBrowserTest(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GUIDE:
                        ActionOfGuide(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OPENBIGDIALOGBOX:
                        ActionOfOpenBigDialogBox(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLOSEBIGDIALOGBOX:
                        ActionOfCloseBigDialogBox(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RECALLHERO:
                        ActionOfRecallHero(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CREATEHERO:
                        ActionOfCreateHero(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELETEHERO:
                        ActionOfDeleteHero(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ASSESSMENTHERO:
                        ActionOfAssessmentHero(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETHERO:
                        ActionOfGetHero(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SAVEHERO:
                        ActionOfSaveHero(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TAKEHERO:
                        ActionOfTakeHero(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_OPENHEROAUTOPRACTICE:
                        ActionOfOpenHeroAutoPractice(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STOPHEROAUTOPRACTICE:
                        ActionOfStopHeroAutoPractice(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TAKEPOSW:
                        ActionOfTakePosW(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEATTATCKMODE:
                        ActionOfChangeAttackMode(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_NOSWITCHATTACKMODE:
                        ActionOfNoSwitchAttackMode(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_INTTOSTR:
                        ActionOfIntToStr(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_STRTOINT:
                        ActionOfStrToInt(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ENCODETEXT:
                        ActionOfEncodeText(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DECODETEXT:
                        ActionOfDecodeText(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TEXTLENGTH:
                        ActionOfTextLength(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TEXTLENGTHW:
                        ActionOfTextLengthW(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TEXTPOS:
                        ActionOfTextPos(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TEXTPOSW:
                        ActionOfTextPosW(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TEXTCOPY:
                        ActionOfTextCopy(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TEXTCOPYW:
                        ActionOfTextCopyW(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ADDSTR:
                        ActionOfAddStr(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_FORMATSTR:
                        ActionOfFormatStr(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GIVEEXP:
                        ActionOfGiveExp(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GIVEEXPMAP:
                        ActionOfGiveExpMap(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETSTRINGPOS:
                        ActionOfGetStringPos(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETSTRINGPOSEX:
                        ActionOfGetStringPosEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CACHEGETSTRINGPOSEX:
                        ActionOfCacheGetStringPosEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETSTRINGBLANK:
                        ActionOfSetStringBlank(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARVAR:
                        ActionOfClearVar(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARVARP:
                        ActionOfClearVarP(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ANSIREPLACETEXT:
                        ActionOfAnsiReplaceText(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TEXTREPLACE:
                        ActionOfTextReplace(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETRANDOMTEXT:
                        ActionOfGetRandomText(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_READRANDOMSTR:
                        ActionOfReadRandomStr(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ADDTEXTLIST:
                        ActionOfAddTextList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELTEXTLIST:
                        ActionOfDelTextList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELTEXTLISTLINE:
                        ActionOfDelTextListLine(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETTEXTLINECOUNT:
                        ActionOfGetTextLineCount(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_INSERTLINE:
                        ActionOfInsertLine(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETCACHERANDOMTEXT:
                        ActionOfGetCacheRandomText(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_WRITELINE:
                        ActionOfWriteLine(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TEXTSPLIT:
                        ActionOfTextSplit(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_EXTRACTSTRINGEX:
                        ActionOfExtractStringEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_EXTRACTSTRING:
                        ActionOfExtractString(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RANDOMSPLIT:
                        ActionOfRandomSplit(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETINTERVAL:
                        ActionOfGetInterval(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_EXCHANGELINETEXT:
                        ActionOfExchangeLineText(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CACHEEXCHANGELINETEXT:
                        ActionOfCacheExchangeLineText(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELCONFIGFILEITEM:
                        ActionOfDelConfigFileItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELCONFIGFILESECTION:
                        ActionOfDelConfigFileSection(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_READCONFIGFILEITEM:
                        ActionOfReadConfigFileItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_WRITECONFIGFILEITEM:
                        ActionOfWriteConfigFileItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_READCACHECONFIGFILEITEM:
                        ActionOfReadCacheConfigFileItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_WRITECACHECONFIGFILEITEM:
                        ActionOfWriteCacheConfigFileItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELCACHECONFIGFILEITEM:
                        ActionOfDelCacheConfigFileItem(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_DELCACHECONFIGFILESECTION:
                        ActionOfDelCacheConfigFileSection(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_REALIVE:
                        ActionOfRealive(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ADDTEXTLISTEX:
                        ActionOfAddTextListEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CREATEFILE:
                        ActionOfCreateFile(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_FORCEDIRECTORIES:
                        ActionOfForceDirectories(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_COPYFILE:
                        ActionOfCopyFile(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TAGMAPINFO:
                        result = ActionOfTagMapInfo(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_TAGMAPMOVE:
                        result = ActionOfTagMapMove(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CLEARREMEMBER:
                        result = ActionOfClearRemember(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETONTIMER:
                        result = ActionOfSetOnTimer(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETOFFTIMER:
                        result = ActionOfKillScTimer(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETONTIMEREX:
                        result = ActionOfSetOnTimerEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETOFFTIMEREX:
                        result = ActionOfKillScTimerEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETMASKED:
                        result = ActionOfSetMasked(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RANDOMMOVE:
                        result = ActionOfRandomMove(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GOHOME:
                        result = ActionOfGoHome(PlayObject, QuestActionInfo);
                        if (result)
                        {
                            bo11 = true;
                        }
                        break;
                    case M2Share.nSC_OPENHOMEPAGE:
                        result = ActionOfOpenHomePage(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_KICKALL:
                        result = ActionOfKickAll();
                        break;
                    case M2Share.nSC_KICKOFFLINE:
                        result = ActionOfKickOffline();
                        break;
                    case M2Share.nSC_SHOWEFFECT:
                        result = ActionOfShowEffect(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ENABLESENDSAY:
                        result = ActionOfEnableSendSay(PlayObject);
                        break;
                    case M2Share.nSC_GETPOSENAME:
                        result = ActionOfGetPoseName(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ADDBLOCKIPLIST:
                        result = ActionOfAddBlockIpList(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGEIPADDRESS:
                        result = ActionOfChangeIpAddress(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_HORSERIDINGBAN:
                        result = ActionOfHorseRidingBan(PlayObject);
                        break;
                    case M2Share.nSC_KILLSLAVENAME:
                        result = ActionOfKillSlaveName(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SAVESLAVES:
                        result = ActionOfSaveSlaves(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGESLAVEABILITY:
                        result = ActionOfChangeSlaveAbility(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGESLAVEABILITYEX:
                        result = ActionOfChangeSlaveAbilityEx(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_RECALCSLAVEABILITY:
                        result = ActionOfRecalcSlaveAbility(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGESLAVEAPPR:
                        result = ActionOfChangeSlaveAppr(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGESLAVELEVEL:
                        result = ActionOfChangeSlaveLevel(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGESPEED:
                        result = ActionOfChangeSpeed(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_CHANGESLAVENAMECOLOR:
                        result = ActionOfChangeSlaveNameColor(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETSLAVEPOSITION:
                        result = ActionOfGetSlavePosition(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_GETUPGRADECOUNT:
                        result = ActionOfGetUpgradeCount(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETSHOWITEMMSG:
                        result = ActionOfSetShowItemMsg(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_SETSHOPITEMPRICERATE:
                        result = ActionOfSetShopItemPriceRate(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ENABLECMD:
                        ActionOfEnableCmd(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ENTER_OK:
                        ActionOfEnterOk(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_ENTER_FAIL:
                        ActionOfEnterFail(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nSC_MONADDITEM:
                        result = ActionOfMonAddItem(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_CHANGEWEAPONATOM:
                        result = ActionOfChangeWeaponAtom(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_CHANGEUSERNAME:
                        result = ActionOfChangeUserName(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_MAKESHOOTER:
                        result = ActionOfMakeShooter(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_KILLSHOOTER:
                        result = ActionOfKillShooter(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_LEAVESHOOTER:
                        result = ActionOfLeaveShooter(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_CHARGESHOOTER:
                        result = ActionOfChargeShooter(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SETAREAATTR:
                        result = ActionOfSetAreaAttr(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_TESTFLAG:
                        result = ActionOfTestFlag(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_APPLYFLAG:
                        result = ActionOfApplyFlag(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_PASTEFLAG:
                        result = ActionOfPasteFlag(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SETGMEMAP:
                        result = ActionOfSetGmeMap(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SETGMEPOINT:
                        result = ActionOfSetGmePoint(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SETGMETIME:
                        result = ActionOfSetGmeTime(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_STARTNEWGME:
                        result = ActionOfStartNewGme(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_FINISHGME:
                        result = ActionOfFinishGme(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_CONTINUEGME:
                        result = ActionOfContinueGme(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SETGMEPLAYTIME:
                        result = ActionOfSetGmePlayTime(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SETGMEPAUSETIME:
                        result = ActionOfSetGmePauseTime(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SETGMELIMITUSER:
                        result = ActionOfSetGmeLimitUser(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SETEVENTMAP:
                        result = ActionOfSetEventMap(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_RESETEVENTMAP:
                        result = ActionOfResetEventMap(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SETEVENTDAMAGE:
                        result = ActionOfSetEventDamage(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_TESTREFINEPOINTS:
                        result = ActionOfTestRefinePoints(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_TESTREFINEACCESSORIES:
                        result = ActionOfTestRefineAccessories(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_REFINEACCESSORIES:
                        result = ActionOfRefineAccessories(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SETITEMEVENT:
                        result = ActionOfSetItemEvent(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_REMOVEITEMEVENT:
                        result = ActionOfRemoveItemEvent(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SNOW:
                        result = ActionOfSnow(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_GETDUELITEMS:
                        result = ActionOfGetDuelItems(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_GETCHALLENGEBAKITEM:
                        result = ActionOfGetChallengeBakItem(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_PLAYSOUND:
                        result = ActionOfPlaySound(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_PLAYEFFECT:
                        result = ActionOfPlayEffect(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_CLEARPLAYEFFECT:
                        result = ActionOfClearPlayEffect(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_STOPPLAYEFFECT:
                        result = ActionOfStopPlayEffect(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SCREENEFFECT:
                        result = ActionOfScreenEffect(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_CLEARSCREENEFFECT:
                        result = ActionOfClearScreenEffect(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_STOPSCREENEFFECT:
                        result = ActionOfStopScreenEffect(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_PLAYSOUNDEXT:
                        result = ActionOfPlaySoundExt(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_STOPSOUND:
                        result = ActionOfStopSound(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SCENESHAKE:
                        result = ActionOfSceneShake(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_PRINTUSETIME:
                        result = ActionOfPrintUseTime(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_VIBRATION:
                        result = ActionOfVibration(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nSC_SETRANDOMNO:
                        result = ActionOfSetRandomNo(PlayObject, QuestActionInfo);
                        if (!result)
                        {
                            return result;
                        }
                        break;
                    case M2Share.nCHECKUSERDATE:
                        ScriptReferenceNoBusinessAction(PlayObject, QuestActionInfo, M2Share.sCHECKUSERDATE);
                        break;
                    case M2Share.nOPENYBDEAL:
                        ActionOfOPENYBDEAL(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nQUERYYBSELL:
                        ActionOfQUERYYBSELL(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nQUERYYBDEAL:
                        ActionOfQUERYYBDEAL(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nDELAYGOTO:
                        ActionOfDelayGoto(PlayObject, QuestActionInfo);
                        break;
                    case M2Share.nCLEARDELAYGOTO:
                        ClearTimeGoto(PlayObject);
                        break;
                }
                }
                finally
                {
                    PlayObject = RootPlayObject;
                }
            }
            return result;
        }

        private void GotoLableSendMerChantSayMsg(TPlayObject PlayObject, string sMsg, bool boFlag)
        {
            ReplaceScriptVariables(PlayObject, ref sMsg);
            PlayObject.GetScriptLabel(sMsg);
            if (boFlag)
            {
                PlayObject.SendFirstMsg(this, Grobal2.RM_MERCHANTSAY, 0, 0, 0, 0, this.m_sCharName + '/' + sMsg);
            }
            else
            {
                PlayObject.SendMsg(this, Grobal2.RM_MERCHANTSAY, 0, 0, 0, 0, this.m_sCharName + '/' + sMsg);
            }
        }

        private const int TagMapSlotMin = 1;
        private const int TagMapSlotMax = 6;
        private const string TagMapNamePrefix = "$TAGMAPNAME";
        private const string TagMapXPrefix = "$TAGX";
        private const string TagMapYPrefix = "$TAGY";

        private bool TryGetTagMapVariableText(TPlayObject PlayObject, string sVariable, out string sValue)
        {
            sValue = string.Empty;
            if (!TryParseTagMapVariableName(sVariable, out var prefix, out var slot))
            {
                return false;
            }

            sValue = GetTagMapDynamicValueText(PlayObject, slot, prefix);
            return true;
        }

        private bool TryGetTagMapVariableInt(TPlayObject PlayObject, string sVariable, ref int nValue)
        {
            if (!TryParseTagMapVariableName(sVariable, out var prefix, out var slot))
            {
                return false;
            }

            if (string.Equals(prefix, TagMapNamePrefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            nValue = GetTagMapDynamicValueInt(PlayObject, slot, prefix);
            return true;
        }

        private bool ActionOfTagMapInfo(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveTagMapSlot(PlayObject, QuestActionInfo.sParam1, out var slot))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_TAGMAPINFO);
                return false;
            }

            SetTagMapDynamicValue(PlayObject, slot, TagMapNamePrefix, PlayObject.m_sMapName ?? string.Empty, VarType.String);
            SetTagMapDynamicValue(PlayObject, slot, TagMapXPrefix, PlayObject.m_nCurrX.ToString(), VarType.Integer);
            SetTagMapDynamicValue(PlayObject, slot, TagMapYPrefix, PlayObject.m_nCurrY.ToString(), VarType.Integer);
            return true;
        }

        private bool ActionOfTagMapMove(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveTagMapSlot(PlayObject, QuestActionInfo.sParam1, out var slot))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_TAGMAPMOVE);
                return false;
            }

            var mapName = GetTagMapDynamicValueText(PlayObject, slot, TagMapNamePrefix).Trim();
            var xText = GetTagMapDynamicValueText(PlayObject, slot, TagMapXPrefix);
            var yText = GetTagMapDynamicValueText(PlayObject, slot, TagMapYPrefix);
            var x = HUtil32.Str_ToInt(xText, -1);
            var y = HUtil32.Str_ToInt(yText, -1);
            if (string.IsNullOrWhiteSpace(mapName) || x < 0 || y < 0 || M2Share.MapManager.FindMap(mapName) == null)
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_TAGMAPMOVE);
                return false;
            }

            PlayObject.SendRefMsg(Grobal2.RM_SPACEMOVE_FIRE, 0, 0, 0, 0, "");
            PlayObject.SpaceMove(mapName, (short)x, (short)y, 0);
            return true;
        }

        private bool ActionOfClearRemember(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (PlayObject?.m_DynamicVarList == null)
            {
                return true;
            }

            var slotArg = (QuestActionInfo.sParam1 ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(slotArg))
            {
                for (var slot = TagMapSlotMin; slot <= TagMapSlotMax; slot++)
                {
                    ClearTagMapDynamicValue(PlayObject, slot);
                }
                return true;
            }

            if (!TryResolveTagMapSlot(PlayObject, slotArg, out var slotIndex))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_CLEARREMEMBER);
                return false;
            }

            ClearTagMapDynamicValue(PlayObject, slotIndex);
            return true;
        }

        private bool ActionOfSetOnTimer(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (PlayObject == null)
            {
                return false;
            }

            var index = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, QuestActionInfo.sParam1), int.MinValue);
            var seconds = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, QuestActionInfo.sParam2), int.MinValue);
            var runCount = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, QuestActionInfo.sParam3), 0);
            if (!HUtil32.RangeInDefined(index, 0, PlayObject.AutoTimerStatus.Length - 1) || seconds <= 0)
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_SETONTIMER);
                return false;
            }

            PlayObject.AutoTimerStatus[index] = seconds * 1000;
            PlayObject.AutoTimerTick[index] = HUtil32.GetTickCount();
            if (PlayObject.AutoTimerRunCount != null && index < PlayObject.AutoTimerRunCount.Length)
            {
                PlayObject.AutoTimerRunCount[index] = Math.Max(0, runCount);
            }

            return true;
        }

        private bool ActionOfKillScTimer(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (PlayObject == null)
            {
                return false;
            }

            var index = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, QuestActionInfo.sParam1), int.MinValue);
            if (!HUtil32.RangeInDefined(index, 0, PlayObject.AutoTimerStatus.Length - 1))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_SETOFFTIMER);
                return false;
            }

            PlayObject.AutoTimerStatus[index] = 0;
            PlayObject.AutoTimerTick[index] = 0;
            if (PlayObject.AutoTimerRunCount != null && index < PlayObject.AutoTimerRunCount.Length)
            {
                PlayObject.AutoTimerRunCount[index] = 0;
            }

            return true;
        }

        private bool ActionOfSetOnTimerEx(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (PlayObject == null)
            {
                return false;
            }

            EnsureAutoTimerExArrays(PlayObject);
            var index = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, QuestActionInfo.sParam1 ?? string.Empty), int.MinValue);
            var interval = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, QuestActionInfo.sParam2 ?? string.Empty), int.MinValue);
            var runCount = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, QuestActionInfo.sParam3 ?? string.Empty), 0);
            if (!HUtil32.RangeInDefined(index, 0, PlayObject.AutoTimerExStatus.Length - 1) || interval <= 0)
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_SETONTIMEREX);
                return false;
            }

            PlayObject.AutoTimerExStatus[index] = interval;
            PlayObject.AutoTimerExTick[index] = HUtil32.GetTickCount();
            PlayObject.AutoTimerExRunCount[index] = Math.Max(0, runCount);
            return true;
        }

        private bool ActionOfKillScTimerEx(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (PlayObject == null)
            {
                return false;
            }

            EnsureAutoTimerExArrays(PlayObject);
            var index = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, QuestActionInfo.sParam1 ?? string.Empty), int.MinValue);
            if (!HUtil32.RangeInDefined(index, 0, PlayObject.AutoTimerExStatus.Length - 1))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_SETOFFTIMEREX);
                return false;
            }

            PlayObject.AutoTimerExStatus[index] = 0;
            PlayObject.AutoTimerExTick[index] = 0;
            PlayObject.AutoTimerExRunCount[index] = 0;
            return true;
        }

        private static void EnsureAutoTimerExArrays(TPlayObject PlayObject)
        {
            if (PlayObject.AutoTimerExStatus == null || PlayObject.AutoTimerExStatus.Length != TPlayObject.AutoTimerExSlotCount)
            {
                PlayObject.AutoTimerExStatus = new int[TPlayObject.AutoTimerExSlotCount];
            }
            if (PlayObject.AutoTimerExTick == null || PlayObject.AutoTimerExTick.Length != TPlayObject.AutoTimerExSlotCount)
            {
                PlayObject.AutoTimerExTick = new int[TPlayObject.AutoTimerExSlotCount];
            }
            if (PlayObject.AutoTimerExRunCount == null || PlayObject.AutoTimerExRunCount.Length != TPlayObject.AutoTimerExSlotCount)
            {
                PlayObject.AutoTimerExRunCount = new int[TPlayObject.AutoTimerExSlotCount];
            }
        }

        private bool ActionOfSetRandomNo(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (PlayObject == null)
            {
                return false;
            }

            var modeText = GetLineVariableText(PlayObject, QuestActionInfo?.sParam1);
            var charSet = ResolveRandomNoCharacterSet(HUtil32.Str_ToInt(modeText, 0));
            PlayObject.m_sRandomNo = CreateRandomNo(PlayObject.m_sRandomNo, charSet);
            return true;
        }

        private static string ResolveRandomNoCharacterSet(int mode)
        {
            return mode switch
            {
                1 => RandomNoDigitsAndLower,
                2 => RandomNoDigitsAndUpper,
                3 => RandomNoDigitsAndLetters,
                _ => RandomNoDigits
            };
        }

        private static string CreateRandomNo(string previousValue, string charSet)
        {
            for (var attempt = 0; attempt < 32; attempt++)
            {
                var value = CreateRandomNoCandidate(charSet);
                if (!string.Equals(value, previousValue, StringComparison.Ordinal))
                {
                    return value;
                }
            }

            return CreateRandomNoCandidate(charSet);
        }

        private static string CreateRandomNoCandidate(string charSet)
        {
            int numericSeed;
            do
            {
                numericSeed = NextRandomNoValue(999999);
            }
            while (numericSeed < 1000);

            var legacyValue = numericSeed.ToString();
            if (string.Equals(charSet, RandomNoDigits, StringComparison.Ordinal))
            {
                return legacyValue;
            }

            var chars = new char[legacyValue.Length];
            for (var i = 0; i < chars.Length; i++)
            {
                chars[i] = charSet[NextRandomNoValue(charSet.Length)];
            }

            return new string(chars);
        }

        private static int NextRandomNoValue(int maxExclusive)
        {
            return M2Share.RandomNumber != null
                ? M2Share.RandomNumber.Random(maxExclusive)
                : Random.Shared.Next(maxExclusive);
        }

        private bool ActionOfSetMasked(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (PlayObject == null || !TryResolveItemStateBool(PlayObject, QuestActionInfo.sParam1, out var masked))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_SETMASKED);
                return false;
            }

            if (masked && !PlayObject.m_boObMode)
            {
                PlayObject.SendRefMsg(Grobal2.RM_DISAPPEAR, 0, 0, 0, 0, "");
            }

            PlayObject.m_boObMode = masked;
            PlayObject.SysMsg(masked ? M2Share.sObserverMode : M2Share.g_sReleaseObserverMode, MsgColor.Green, MsgType.Hint);
            return true;
        }

        private bool ActionOfRandomMove(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (PlayObject == null)
            {
                return false;
            }

            var mapName = ResolveActionText(PlayObject, QuestActionInfo.sParam1).Trim();
            if (string.IsNullOrWhiteSpace(mapName) || string.Equals(mapName, "*", StringComparison.Ordinal))
            {
                mapName = PlayObject.m_sMapName;
            }

            if (string.IsNullOrWhiteSpace(mapName) || M2Share.MapManager.FindMap(mapName) == null)
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_RANDOMMOVE);
                return false;
            }

            PlayObject.SendRefMsg(Grobal2.RM_SPACEMOVE_FIRE, 0, 0, 0, 0, "");
            PlayObject.MapRandomMove(mapName, 0);
            return true;
        }

        private bool ActionOfGoHome(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (PlayObject == null)
            {
                return false;
            }

            var homeMap = string.IsNullOrWhiteSpace(PlayObject.m_sHomeMap)
                ? M2Share.g_Config.sHomeMap
                : PlayObject.m_sHomeMap;
            var homeX = PlayObject.m_nHomeX > 0 ? PlayObject.m_nHomeX : M2Share.g_Config.nHomeX;
            var homeY = PlayObject.m_nHomeY > 0 ? PlayObject.m_nHomeY : M2Share.g_Config.nHomeY;
            if (string.IsNullOrWhiteSpace(homeMap) || M2Share.MapManager.FindMap(homeMap) == null)
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_GOHOME);
                return false;
            }

            PlayObject.SendRefMsg(Grobal2.RM_SPACEMOVE_FIRE, 0, 0, 0, 0, "");
            if (homeX > 0 && homeY > 0)
            {
                PlayObject.SpaceMove(homeMap, homeX, homeY, 0);
            }
            else
            {
                PlayObject.MapRandomMove(homeMap, 0);
            }

            return true;
        }

        private bool ActionOfOpenHomePage(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (PlayObject == null)
            {
                return false;
            }

            var url = ResolveActionText(PlayObject, JoinActionParams(QuestActionInfo, 0));
            if (string.IsNullOrWhiteSpace(url))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_OPENHOMEPAGE);
                return false;
            }

            PlayObject.SendDefMessage(Grobal2.SM_OPENBROWSER, 0, 0, 0, 0, url);
            return true;
        }

        private bool ActionOfKickAll()
        {
            var playObjects = M2Share.UserEngine?.PlayObjects;
            if (playObjects == null)
            {
                return true;
            }

            foreach (var playObject in playObjects.ToArray())
            {
                if (playObject == null || playObject.m_boAI)
                {
                    continue;
                }

                KickPlayerByScript(playObject);
            }

            return true;
        }

        private bool ActionOfKickOffline()
        {
            var playObjects = M2Share.UserEngine?.PlayObjects;
            if (playObjects == null)
            {
                return true;
            }

            foreach (var playObject in playObjects.ToArray())
            {
                if (playObject == null || playObject.m_boAI || !playObject.m_boOffLineFlag)
                {
                    continue;
                }

                KickPlayerByScript(playObject);
            }

            return true;
        }

        private static void KickPlayerByScript(TPlayObject playObject)
        {
            playObject.RecordKickOffline();
            playObject.m_boOffLineFlag = false;
            playObject.m_dwKickOffLineTick = 0;
            playObject.m_boKickFlag = true;
            playObject.m_boReconnection = true;
            playObject.m_boSoftClose = true;
        }

        private bool ActionOfShowEffect(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (PlayObject?.m_PEnvir == null)
            {
                return false;
            }

            var effectType = ResolveActionInt(PlayObject, QuestActionInfo.sParam1, QuestActionInfo.nParam1, -1);
            if (effectType < 79 || effectType > 86)
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_SHOWEFFECT);
                return false;
            }

            var duration = ResolveActionInt(PlayObject, QuestActionInfo.sParam2, QuestActionInfo.nParam2, 4000);
            if (duration <= 0)
            {
                duration = 4000;
            }
            else if (duration < 1000)
            {
                duration *= 1000;
            }

            duration = Math.Clamp(duration, 100, 10 * 60 * 1000);
            var showEvent = new Event(PlayObject.m_PEnvir, PlayObject.m_nCurrX, PlayObject.m_nCurrY, effectType, duration, true);
            M2Share.EventManager?.AddEvent(showEvent);
            return true;
        }

        private bool ActionOfEnableSendSay(TPlayObject PlayObject)
        {
            if (PlayObject == null)
            {
                return false;
            }

            PlayObject.m_boDisableSayMsg = false;
            PlayObject.m_dwDisableSayMsgTick = 0;
            PlayObject.m_boFilterSendMsg = false;
            M2Share.g_DenySayMsgList?.TryRemove(PlayObject.m_sCharName, out _);
            M2Share.RemoveDisableSendMsgList(PlayObject.m_sCharName);
            return true;
        }

        private bool TryResolveTagMapSlot(TPlayObject PlayObject, string sSlotText, out int slot)
        {
            slot = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, sSlotText ?? string.Empty), int.MinValue);
            return HUtil32.RangeInDefined(slot, TagMapSlotMin, TagMapSlotMax);
        }

        private static bool TryParseTagMapVariableName(string sVariable, out string prefix, out int slot)
        {
            prefix = string.Empty;
            slot = 0;
            if (string.IsNullOrWhiteSpace(sVariable))
            {
                return false;
            }

            if (sVariable.StartsWith(TagMapNamePrefix, StringComparison.OrdinalIgnoreCase))
            {
                prefix = TagMapNamePrefix;
            }
            else if (sVariable.StartsWith(TagMapXPrefix, StringComparison.OrdinalIgnoreCase))
            {
                prefix = TagMapXPrefix;
            }
            else if (sVariable.StartsWith(TagMapYPrefix, StringComparison.OrdinalIgnoreCase))
            {
                prefix = TagMapYPrefix;
            }
            else
            {
                return false;
            }

            var slotText = sVariable.Substring(prefix.Length);
            if (!int.TryParse(slotText, out slot))
            {
                return false;
            }

            return HUtil32.RangeInDefined(slot, TagMapSlotMin, TagMapSlotMax);
        }

        private static string BuildTagMapDynamicVarName(string prefix, int slot)
        {
            return prefix.TrimStart('$') + slot;
        }

        private static bool TryGetTagMapDynamicValue(TPlayObject PlayObject, int slot, string prefix, out TDynamicVar dynamicVar)
        {
            dynamicVar = null;
            if (PlayObject?.m_DynamicVarList == null || !HUtil32.RangeInDefined(slot, TagMapSlotMin, TagMapSlotMax))
            {
                return false;
            }

            return PlayObject.m_DynamicVarList.TryGetValue(BuildTagMapDynamicVarName(prefix, slot), out dynamicVar);
        }

        private string GetTagMapDynamicValueText(TPlayObject PlayObject, int slot, string prefix)
        {
            if (!TryGetTagMapDynamicValue(PlayObject, slot, prefix, out var dynamicVar))
            {
                return string.Equals(prefix, TagMapNamePrefix, StringComparison.OrdinalIgnoreCase) ? string.Empty : "0";
            }

            if (dynamicVar.VarType == VarType.Integer)
            {
                return dynamicVar.nInternet.ToString();
            }

            return dynamicVar.sString ?? string.Empty;
        }

        private int GetTagMapDynamicValueInt(TPlayObject PlayObject, int slot, string prefix)
        {
            if (!TryGetTagMapDynamicValue(PlayObject, slot, prefix, out var dynamicVar))
            {
                return 0;
            }

            if (dynamicVar.VarType == VarType.Integer)
            {
                return dynamicVar.nInternet;
            }

            return HUtil32.Str_ToInt(dynamicVar.sString, 0);
        }

        private static void SetTagMapDynamicValue(TPlayObject PlayObject, int slot, string prefix, string value, VarType varType)
        {
            if (PlayObject == null)
            {
                return;
            }

            PlayObject.m_DynamicVarList ??= new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);
            var varName = BuildTagMapDynamicVarName(prefix, slot);
            if (!PlayObject.m_DynamicVarList.TryGetValue(varName, out var dynamicVar))
            {
                dynamicVar = new TDynamicVar
                {
                    sName = varName
                };
                PlayObject.m_DynamicVarList.Add(varName, dynamicVar);
            }

            dynamicVar.sName = varName;
            dynamicVar.VarType = varType;
            if (varType == VarType.Integer)
            {
                dynamicVar.nInternet = HUtil32.Str_ToInt(value, 0);
                dynamicVar.sString = dynamicVar.nInternet.ToString();
            }
            else
            {
                dynamicVar.sString = value ?? string.Empty;
                dynamicVar.nInternet = HUtil32.Str_ToInt(dynamicVar.sString, 0);
            }
        }

        private static void ClearTagMapDynamicValue(TPlayObject PlayObject, int slot)
        {
            if (PlayObject?.m_DynamicVarList == null || !HUtil32.RangeInDefined(slot, TagMapSlotMin, TagMapSlotMax))
            {
                return;
            }

            PlayObject.m_DynamicVarList.Remove(BuildTagMapDynamicVarName(TagMapNamePrefix, slot));
            PlayObject.m_DynamicVarList.Remove(BuildTagMapDynamicVarName(TagMapXPrefix, slot));
            PlayObject.m_DynamicVarList.Remove(BuildTagMapDynamicVarName(TagMapYPrefix, slot));
        }
    }
}
