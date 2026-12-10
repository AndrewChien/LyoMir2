using GameSvr.Scripting;
using SystemModule;

namespace GameSvr
{
    public partial class NormNpc
    {
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TPlayObject, ScriptParameterContext> ScriptParameterContexts = new();
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TPlayObject, ScriptReturnContext> ScriptReturnContexts = new();

        private sealed class ScriptParameterContext
        {
            public string Text { get; set; } = string.Empty;

            public string[] Values { get; set; } = Array.Empty<string>();
        }

        private sealed class ScriptReturnContext
        {
            public Stack<string[]> TargetStack { get; } = new();
        }

        /// <summary>
        /// 取随机值赋给变量
        /// 拓展可以随机参数2到参数3之间的数
        /// </summary>
        /// <param name="PlayObject"></param>
        /// <param name="QuestActionInfo"></param>
        private void MovrData(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var targetVar = NormalizeMovrTargetName(QuestActionInfo.sParam1);
            if (!IsMovrNumericTarget(QuestActionInfo, targetVar) || !TryGetMovrRandomValue(PlayObject, QuestActionInfo, out var value))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sMOVR);
                return;
            }

            if (!SetMovDataValNameValue(PlayObject, targetVar, value.ToString(), value, 1, QuestActionInfo, 1))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sMOVR);
            }
        }

        private bool TryGetMovrRandomValue(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo, out int value)
        {
            value = 0;
            var minValue = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, QuestActionInfo.sParam2), 0);
            var maxValue = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, QuestActionInfo.sParam3), 0);
            if (!string.IsNullOrWhiteSpace(QuestActionInfo.sParam3) && maxValue > minValue)
            {
                value = minValue + M2Share.RandomNumber.Random(maxValue - minValue);
                return true;
            }

            if (minValue <= 0)
            {
                return false;
            }

            value = M2Share.RandomNumber.Random(minValue);
            return true;
        }

        private static string NormalizeMovrTargetName(string sVarName)
        {
            var name = (sVarName ?? string.Empty).Trim();
            if (name.StartsWith("<", StringComparison.Ordinal) && name.EndsWith(">", StringComparison.Ordinal))
            {
                name = name[1..^1].Trim();
            }

            if (name.StartsWith("$STR(", StringComparison.OrdinalIgnoreCase) && name.EndsWith(")", StringComparison.Ordinal))
            {
                name = name[5..^1].Trim();
            }

            return name;
        }

        private static bool IsMovrNumericTarget(TQuestActionInfo QuestActionInfo, string sVarName)
        {
            if (!ScriptVariableAccess.TryResolvePrepared(QuestActionInfo, 1, sVarName, out var varNo))
            {
                if (TryResolveNamedScriptVariable(sVarName, out var varKind, out _))
                {
                    return varKind == 'N';
                }

                varNo = ScriptVariableAccess.Resolve(QuestActionInfo, 1, sVarName);
            }

            return HUtil32.RangeInDefined(varNo, 0, 599)
                || M2Share.IsPlayerPValNo(varNo)
                || M2Share.IsPlayerDValNo(varNo)
                || M2Share.IsPlayerMValNo(varNo)
                || M2Share.IsGlobalIValNo(varNo)
                || M2Share.IsHighGlobalGValNo(varNo);
        }

        private void MovData(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            string sParam1 = string.Empty;
            string sParam2 = string.Empty;
            string sParam3 = string.Empty;
            string sValue = string.Empty;
            int nValue = 0;
            int nDataType = 0;
            const string sVarFound = "变量{0}不存在，变量类型:{1}";
            if (HUtil32.CompareLStr(QuestActionInfo.sParam1, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(QuestActionInfo.sParam1, "(", ")", ref sParam1);
            }
            else
            {
                sParam1 = QuestActionInfo.sParam1;
            }
            if (HUtil32.CompareLStr(QuestActionInfo.sParam2, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(QuestActionInfo.sParam2, "(", ")", ref sParam2);
            }
            else
            {
                sParam2 = QuestActionInfo.sParam2;
            }
            if (HUtil32.CompareLStr(QuestActionInfo.sParam3, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(QuestActionInfo.sParam3, "(", ")", ref sParam3);
            }
            else
            {
                sParam3 = QuestActionInfo.sParam3;
            }
            var hasRawSimpleAssignment = TryGetMovRawSimpleAssignment(QuestActionInfo, out var rawTargetName, out var rawValueText);
            if (hasRawSimpleAssignment)
            {
                sParam1 = rawTargetName;
                sParam2 = rawValueText;
                if (TryUnwrapExactStrVariablePlaceholder(sParam2, out var rawValueVariableName))
                {
                    sParam2 = rawValueVariableName;
                }
            }
            if (sParam1 == "")
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sMOV);
                return;
            }
            switch (GetMovDataType(QuestActionInfo))
            {
                case 0:
                    if (GetMovDataHumanInfoValue(PlayObject, sParam3, ref sValue, ref nValue, ref nDataType))
                    {
                        if (!SetMovDataDynamicVarValue(PlayObject, sParam1, sParam2, sValue, nValue, nDataType))
                        {
                            ScriptActionError(PlayObject, string.Format(sVarFound, sParam1, sParam2), QuestActionInfo, M2Share.sMOV);
                        }
                    }
                    else
                    {
                        ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sMOV);
                    }
                    break;
                case 1:
                    if (GetMovDataValNameValue(PlayObject, sParam3, ref sValue, ref nValue, ref nDataType, QuestActionInfo, 3))
                    {
                        if (!SetMovDataDynamicVarValue(PlayObject, sParam1, sParam2, sValue, nValue, nDataType))
                        {
                            ScriptActionError(PlayObject, string.Format(sVarFound, sParam1, sParam2), QuestActionInfo, M2Share.sMOV);
                        }
                    }
                    else
                    {
                        ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sMOV);
                    }
                    break;
                case 2:
                    if (!SetMovDataDynamicVarValue(PlayObject, sParam1, sParam2, QuestActionInfo.sParam3, QuestActionInfo.nParam3, 1))
                    {
                        ScriptActionError(PlayObject, string.Format(sVarFound, sParam1, sParam2), QuestActionInfo, M2Share.sMOV);
                    }
                    break;
                case 3:
                    if (!SetMovDataDynamicVarValue(PlayObject, sParam1, sParam2, QuestActionInfo.sParam3, QuestActionInfo.nParam3, 0))
                    {
                        ScriptActionError(PlayObject, string.Format(sVarFound, sParam1, sParam2), QuestActionInfo, M2Share.sMOV);
                    }
                    break;
                case 4:
                    if (GetMovDataHumanInfoValue(PlayObject, sParam2, ref sValue, ref nValue, ref nDataType))
                    {
                        if (!SetMovDataValNameValue(PlayObject, sParam1, sValue, nValue, nDataType, QuestActionInfo, 1))
                        {
                            ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sMOV);
                        }
                    }
                    else
                    {
                        ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sMOV);
                    }
                    break;
                case 5:
                    if (GetMovDataValNameValue(PlayObject, sParam2, ref sValue, ref nValue, ref nDataType, QuestActionInfo, 2))
                    {
                        if (!SetMovDataValNameValue(PlayObject, sParam1, sValue, nValue, nDataType, QuestActionInfo, 1))
                        {
                            ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sMOV);
                        }
                    }
                    else
                    {
                        ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sMOV);
                    }
                    break;
                case 6:
                    if (GetMovDataDynamicVarValue(PlayObject, sParam2, sParam3, ref sValue, ref nValue, ref nDataType))
                    {
                        if (!SetMovDataValNameValue(PlayObject, sParam1, sValue, nValue, nDataType, QuestActionInfo, 1))
                        {
                            ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sMOV);
                        }
                    }
                    else
                    {
                        ScriptActionError(PlayObject, string.Format(sVarFound, sParam2, sParam3), QuestActionInfo, M2Share.sMOV);
                    }
                    break;
                case 7:
                    if (GetMovDataValNameValue(PlayObject, sParam1, ref sValue, ref nValue, ref nDataType, QuestActionInfo, 1))
                    {
                        if (hasRawSimpleAssignment)
                        {
                            sValue = GetLineVariableText(PlayObject, rawValueText);
                            nValue = HUtil32.Str_ToInt(sValue, 0);
                            nDataType = HUtil32.IsStringNumber(sValue) ? 1 : 0;
                            if (!SetMovDataValNameValue(PlayObject, sParam1, sValue, nValue, nDataType, QuestActionInfo, 1))
                            {
                                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sMOV);
                                return;
                            }
                        }
                        else if ((sParam2 != "") && (sParam2[0] == '<') && (sParam2[1] == '$'))//  支持:MOV A14 <$USERALLNAME>\天下第一战士 的传值
                        {
                            GetMovDataHumanInfoValue(PlayObject, sParam2, ref sValue, ref nValue, ref nDataType);// 取人物信息
                            sValue = sValue + sParam2.Substring(sParam2.IndexOf("\\", StringComparison.CurrentCultureIgnoreCase) - 1, sParam2.Length - sParam2.IndexOf("\\", StringComparison.CurrentCultureIgnoreCase) + 1);
                            if (!SetMovDataValNameValue(PlayObject, sParam1, sValue, nValue, nDataType, QuestActionInfo, 1))
                            {
                                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sMOV);
                                return;
                            }
                        }
                        else
                        {
                            if (!SetMovDataValNameValue(PlayObject, sParam1, QuestActionInfo.sParam2, QuestActionInfo.nParam2, nDataType, QuestActionInfo, 1))
                            {
                                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sMOV);
                                return;
                            }
                        }
                    }
                    else
                    {
                        ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sMOV);
                    }
                    break;
                default:
                    ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sMOV);
                    break;
            }
        }

        private static bool TryGetMovRawSimpleAssignment(TQuestActionInfo QuestActionInfo, out string targetName, out string valueText)
        {
            targetName = string.Empty;
            valueText = string.Empty;
            var rawText = QuestActionInfo?.sRawParamText;
            if (string.IsNullOrWhiteSpace(rawText))
            {
                return false;
            }

            rawText = rawText.TrimStart(' ', '\t');
            var splitIndex = rawText.IndexOfAny(new[] { ' ', '\t' });
            if (splitIndex < 0)
            {
                return false;
            }

            targetName = rawText[..splitIndex].Trim();
            valueText = rawText[(splitIndex + 1)..].TrimStart(' ', '\t');
            if (string.IsNullOrEmpty(targetName)
                || string.IsNullOrEmpty(valueText)
                || HUtil32.IsVarNumber(targetName)
                || !IsMovValueName(QuestActionInfo, 1, targetName))
            {
                targetName = string.Empty;
                valueText = string.Empty;
                return false;
            }

            return true;
        }

        private static bool TryUnwrapExactStrVariablePlaceholder(string value, out string variableName)
        {
            variableName = string.Empty;
            value = (value ?? string.Empty).Trim();
            if (!value.StartsWith("<$STR(", StringComparison.OrdinalIgnoreCase)
                || !value.EndsWith(")>", StringComparison.Ordinal)
                || value.Length <= "<$STR()>".Length)
            {
                return false;
            }

            variableName = value["<$STR(".Length..^2].Trim();
            return !string.IsNullOrEmpty(variableName);
        }

        private static bool IsMovValueName(TQuestActionInfo variableInfo, int parameterIndex, string value)
        {
            if (ScriptVariableAccess.TryResolvePrepared(variableInfo, parameterIndex, value, out _))
            {
                return true;
            }

            if (HUtil32.IsStringNumber(value))
            {
                return false;
            }

            return M2Share.GetValNameNo(value) >= 0
                || TryResolveNamedScriptVariable(value, out _, out _)
                || TryResolveScriptListVariable(value, out _, out _);
        }

        private static bool TryGetPrivatePersistentVariableValue(TPlayObject PlayObject, int valNo, ref int numberValue, ref string stringValue)
        {
            if (M2Share.IsPlayerUValNo(valNo))
            {
                numberValue = PlayObject.GetScriptPersistentIntegerVariable(M2Share.GetPlayerUValIndex(valNo));
                return true;
            }

            if (M2Share.IsPlayerJValNo(valNo))
            {
                numberValue = PlayObject.GetScriptDailyPersistentIntegerVariable(M2Share.GetPlayerJValIndex(valNo));
                return true;
            }

            if (M2Share.IsPlayerZValNo(valNo))
            {
                stringValue = PlayObject.GetScriptDailyPersistentStringVariable(M2Share.GetPlayerZValIndex(valNo));
                return true;
            }

            return false;
        }

        private static bool TryGetPrivatePersistentNumberValue(TPlayObject PlayObject, int valNo, int stringDefaultValue, out int numberValue)
        {
            numberValue = 0;
            if (M2Share.IsPlayerUValNo(valNo))
            {
                numberValue = PlayObject.GetScriptPersistentIntegerVariable(M2Share.GetPlayerUValIndex(valNo));
                return true;
            }

            if (M2Share.IsPlayerJValNo(valNo))
            {
                numberValue = PlayObject.GetScriptDailyPersistentIntegerVariable(M2Share.GetPlayerJValIndex(valNo));
                return true;
            }

            if (M2Share.IsPlayerZValNo(valNo))
            {
                numberValue = HUtil32.Str_ToInt(PlayObject.GetScriptDailyPersistentStringVariable(M2Share.GetPlayerZValIndex(valNo)), stringDefaultValue);
                return true;
            }

            return false;
        }

        private static bool TryGetPrivatePersistentStringValue(TPlayObject PlayObject, int valNo, out string stringValue)
        {
            stringValue = string.Empty;
            if (M2Share.IsPlayerZValNo(valNo))
            {
                stringValue = PlayObject.GetScriptDailyPersistentStringVariable(M2Share.GetPlayerZValIndex(valNo));
                return true;
            }

            return false;
        }

        private static bool TrySetPrivatePersistentNumberValue(TPlayObject PlayObject, int valNo, int numberValue)
        {
            if (M2Share.IsPlayerUValNo(valNo))
            {
                return PlayObject.SetScriptPersistentIntegerVariable(M2Share.GetPlayerUValIndex(valNo), numberValue);
            }

            if (M2Share.IsPlayerJValNo(valNo))
            {
                return PlayObject.SetScriptDailyPersistentIntegerVariable(M2Share.GetPlayerJValIndex(valNo), numberValue);
            }

            return false;
        }

        private static bool TrySetPrivatePersistentStringValue(TPlayObject PlayObject, int valNo, string stringValue)
        {
            if (M2Share.IsPlayerZValNo(valNo))
            {
                return PlayObject.SetScriptDailyPersistentStringVariable(M2Share.GetPlayerZValIndex(valNo), stringValue);
            }

            return false;
        }

        private static bool TryIncrementPrivatePersistentVariable(TPlayObject PlayObject, int valNo, int numberValue, string stringValue)
        {
            var delta = numberValue > 1 ? numberValue : 1;
            if (M2Share.IsPlayerUValNo(valNo))
            {
                var index = M2Share.GetPlayerUValIndex(valNo);
                return PlayObject.SetScriptPersistentIntegerVariable(index, PlayObject.GetScriptPersistentIntegerVariable(index) + delta);
            }

            if (M2Share.IsPlayerJValNo(valNo))
            {
                var index = M2Share.GetPlayerJValIndex(valNo);
                return PlayObject.SetScriptDailyPersistentIntegerVariable(index, PlayObject.GetScriptDailyPersistentIntegerVariable(index) + delta);
            }

            if (M2Share.IsPlayerZValNo(valNo))
            {
                var index = M2Share.GetPlayerZValIndex(valNo);
                return PlayObject.SetScriptDailyPersistentStringVariable(
                    index,
                    PlayObject.GetScriptDailyPersistentStringVariable(index) + (stringValue ?? string.Empty));
            }

            return false;
        }

        private static bool TryDecrementPrivatePersistentVariable(TPlayObject PlayObject, int valNo, int numberValue, string stringValue)
        {
            var delta = numberValue > 1 ? numberValue : 1;
            if (M2Share.IsPlayerUValNo(valNo))
            {
                var index = M2Share.GetPlayerUValIndex(valNo);
                return PlayObject.SetScriptPersistentIntegerVariable(index, PlayObject.GetScriptPersistentIntegerVariable(index) - delta);
            }

            if (M2Share.IsPlayerJValNo(valNo))
            {
                var index = M2Share.GetPlayerJValIndex(valNo);
                return PlayObject.SetScriptDailyPersistentIntegerVariable(index, PlayObject.GetScriptDailyPersistentIntegerVariable(index) - delta);
            }

            if (M2Share.IsPlayerZValNo(valNo))
            {
                var index = M2Share.GetPlayerZValIndex(valNo);
                return PlayObject.SetScriptDailyPersistentStringVariable(
                    index,
                    RemoveFirstScriptString(PlayObject.GetScriptDailyPersistentStringVariable(index), stringValue));
            }

            return false;
        }

        private void IncInteger(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            int n14;
            int n3C = 0;
            string s01 = string.Empty;
            TDynamicVar DynamicVar;
            Dictionary<string, TDynamicVar> DynamicVarList;
            string sName = string.Empty;
            bool boVarFound;
            string sParam1 = string.Empty;
            string sParam2 = string.Empty;
            string sParam3 = string.Empty;
            const string sVarFound = "变量{0}不存在，变量类型:{1}";
            const string sVarTypeError = "变量类型错误，错误类型:{0} 当前支持类型(HUMAN、GUILD、GLOBAL)";
            int n10 = 0;
            if (HUtil32.CompareLStr(QuestActionInfo.sParam1, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(QuestActionInfo.sParam1, "(", ")", ref sParam1);
            }
            else
            {
                sParam1 = QuestActionInfo.sParam1;
            }
            if (HUtil32.CompareLStr(QuestActionInfo.sParam2, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(QuestActionInfo.sParam2, "(", ")", ref sParam2);
            }
            else
            {
                sParam2 = QuestActionInfo.sParam2;
            }
            if (HUtil32.CompareLStr(QuestActionInfo.sParam3, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(QuestActionInfo.sParam3, "(", ")", ref sParam3);
            }
            else
            {
                sParam3 = QuestActionInfo.sParam3;
            }
            if ((sParam1 == "") || (sParam2 == ""))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sINC);
                return;
            }
            if (sParam3 != "")
            {
                if ((!HUtil32.IsVarNumber(sParam1)) && (HUtil32.IsVarNumber(sParam2)))
                {
                    n10 = 1;
                    boVarFound = false;
                    DynamicVarList = GetDynamicVarList(PlayObject, sParam2, ref sName);
                    if (DynamicVarList == null)
                    {
                        ScriptActionError(PlayObject, string.Format(sVarTypeError, sParam2), QuestActionInfo, M2Share.sINC);
                        return;
                    }
                    if (DynamicVarList.TryGetValue(sParam3, out DynamicVar))
                    {
                        switch (DynamicVar.VarType)
                        {
                            case VarType.Integer:
                                n3C = DynamicVar.nInternet;
                                break;
                            case VarType.String:
                                s01 = DynamicVar.sString;
                                break;
                        }
                        boVarFound = true;
                    }
                    if (!boVarFound)
                    {
                        ScriptActionError(PlayObject, string.Format(sVarFound, sParam3, sParam2), QuestActionInfo, M2Share.sINC);
                        return;
                    }
                    n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 1, sParam1);
                    if (n14 >= 0)
                    {
                        if (M2Share.IsPlayerPValNo(n14))
                        {
                            if (n3C > 1)
                            {
                                PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)] += n3C;
                            }
                            else
                            {
                                PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)]++;
                            }
                        }
                        else if (HUtil32.RangeInDefined(n14, 100, 199))
                        {
                            if (n3C > 1)
                            {
                                M2Share.g_Config.GlobalVal[n14 - 100] += n3C;
                                M2Share.SaveGlobalConfig();
                            }
                            else
                            {
                                M2Share.g_Config.GlobalVal[n14 - 100]++;
                                M2Share.SaveGlobalConfig();
                            }
                        }
                        else if (M2Share.IsPlayerDValNo(n14))
                        {
                            if (n3C > 1)
                            {
                                PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)] += n3C;
                            }
                            else
                            {
                                PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)]++;
                            }
                        }
                        else if (M2Share.IsPlayerMValNo(n14))
                        {
                            if (n3C > 1)
                            {
                                PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)] += n3C;
                            }
                            else
                            {
                                PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)]++;
                            }
                        }
                        else if (M2Share.IsGlobalIValNo(n14))
                        {
                            if (n3C > 1)
                            {
                                M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)] += n3C;
                            }
                            else
                            {
                                M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)]++;
                            }
                        }
                        else if (M2Share.IsPlayerNValNo(n14))
                        {
                            if (n3C > 1)
                            {
                                PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)] += n3C;
                            }
                            else
                            {
                                PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)]++;
                            }
                        }
                        else if (TryIncrementPrivatePersistentVariable(PlayObject, n14, n3C, s01))
                        {
                        }
                        else if (M2Share.IsPlayerSValNo(n14))
                        {
                            PlayObject.m_sString[M2Share.GetPlayerSValIndex(n14)] = PlayObject.m_sString[M2Share.GetPlayerSValIndex(n14)] + s01;
                        }
                        else if (HUtil32.RangeInDefined(n14, 700, 799))
                        {
                            M2Share.g_Config.GlobalAVal[n14 - 700] = M2Share.g_Config.GlobalAVal[n14 - 700] + s01;
                            M2Share.SaveGlobalConfig();
                        }
                        else if (M2Share.IsHighGlobalGValNo(n14)) // G变量
                        {
                            if (n3C > 1)
                            {
                                M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)] += n3C;
                                M2Share.SaveGlobalConfig();
                            }
                            else
                            {
                                M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)]++;
                                M2Share.SaveGlobalConfig();
                            }
                        }
                        else if (M2Share.IsHighGlobalAValNo(n14)) // A变量
                        {
                            M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n14)] = M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n14)] + s01;
                            M2Share.SaveGlobalConfig();
                        }
                        else
                        {
                            ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sINC);
                        }
                    }
                    else
                    {
                        ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sINC);
                        return;
                    }
                    return;
                }
                if ((HUtil32.IsVarNumber(sParam1)) && (!HUtil32.IsVarNumber(sParam2)))
                {
                    if ((sParam3 != "") && (!HUtil32.IsStringNumber(sParam3)))
                    {
                        n10 = 1;
                        n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 3, sParam3);
                        if (n14 >= 0)
                        {
                            if (M2Share.IsPlayerPValNo(n14))
                            {
                                n3C = PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)];
                            }
                            else if (HUtil32.RangeInDefined(n14, 100, 199))
                            {
                                n3C = M2Share.g_Config.GlobalVal[n14 - 100];
                            }
                            else if (M2Share.IsPlayerDValNo(n14))
                            {
                                n3C = PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)];
                            }
                            else if (M2Share.IsPlayerMValNo(n14))
                            {
                                n3C = PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)];
                            }
                            else if (M2Share.IsGlobalIValNo(n14))
                            {
                                n3C = M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)];
                            }
                            else if (M2Share.IsPlayerNValNo(n14))
                            {
                                n3C = PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)];
                            }
                            else if (TryGetPrivatePersistentVariableValue(PlayObject, n14, ref n3C, ref s01))
                            {
                            }
                            else if (M2Share.IsPlayerSValNo(n14))
                            {
                                s01 = PlayObject.m_sString[M2Share.GetPlayerSValIndex(n14)];
                            }
                            else if (HUtil32.RangeInDefined(n14, 700, 799))
                            {
                                s01 = M2Share.g_Config.GlobalAVal[n14 - 700];
                            }
                            else if (M2Share.IsHighGlobalGValNo(n14)) // G变量
                            {
                                n3C = M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)];
                            }
                            else if (M2Share.IsHighGlobalAValNo(n14)) // A变量
                            {
                                s01 = M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n14)];
                            }
                            else
                            {
                                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sINC);
                            }
                        }
                        else
                        {
                            s01 = sParam3;
                        }
                    }
                    else
                    {
                        n3C = QuestActionInfo.nParam3;
                    }
                    boVarFound = false;
                    DynamicVarList = GetDynamicVarList(PlayObject, sParam1, ref sName);
                    if (DynamicVarList == null)
                    {
                        ScriptActionError(PlayObject, string.Format(sVarTypeError, sParam1), QuestActionInfo, M2Share.sINC);
                        return;
                    }
                    if (DynamicVarList.TryGetValue(sParam2, out DynamicVar))
                    {
                        switch (DynamicVar.VarType)
                        {
                            case VarType.Integer:
                                if (n3C > 1)
                                {
                                    DynamicVar.nInternet += n3C;
                                }
                                else
                                {
                                    DynamicVar.nInternet++;
                                }
                                break;
                            case VarType.String:
                                DynamicVar.sString = DynamicVar.sString + s01;
                                break;
                        }
                        boVarFound = true;
                    }
                    if (!boVarFound)
                    {
                        ScriptActionError(PlayObject, string.Format(sVarFound, sParam2, sParam1), QuestActionInfo, M2Share.sINC);
                        return;
                    }
                    return;
                }
                if (n10 == 0)
                {
                    ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sINC);
                }
            }
            else
            {
                if ((sParam2 != "") && (!HUtil32.IsStringNumber(sParam2)))
                {
                    // 获取第2个变量值
                    n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 2, sParam2);
                    if (n14 >= 0)
                    {
                        if (M2Share.IsPlayerPValNo(n14))
                        {
                            n3C = PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)];
                        }
                        else if (HUtil32.RangeInDefined(n14, 100, 199))
                        {
                            n3C = M2Share.g_Config.GlobalVal[n14 - 100];
                        }
                        else if (M2Share.IsPlayerDValNo(n14))
                        {
                            n3C = PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)];
                        }
                        else if (M2Share.IsPlayerMValNo(n14))
                        {
                            n3C = PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)];
                        }
                        else if (M2Share.IsGlobalIValNo(n14))
                        {
                            n3C = M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)];
                        }
                        else if (M2Share.IsPlayerNValNo(n14))
                        {
                            n3C = PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)];
                        }
                        else if (TryGetPrivatePersistentVariableValue(PlayObject, n14, ref n3C, ref s01))
                        {
                        }
                        else if (M2Share.IsPlayerSValNo(n14))
                        {
                            s01 = PlayObject.m_sString[M2Share.GetPlayerSValIndex(n14)];
                        }
                        else if (HUtil32.RangeInDefined(n14, 700, 799))
                        {
                            s01 = M2Share.g_Config.GlobalAVal[n14 - 700];
                        }
                        else if (M2Share.IsHighGlobalGValNo(n14)) // G变量
                        {
                            n3C = M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)];
                        }
                        else if (M2Share.IsHighGlobalAValNo(n14)) // A变量
                        {
                            s01 = M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n14)];
                        }
                        else
                        {
                            ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sINC);
                        }
                    }
                    else
                    {
                        n3C = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, sParam2), 0);// 个人变量
                        s01 = sParam2;
                    }
                }
                else
                {
                    n3C = QuestActionInfo.nParam2;
                }
                n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 1, sParam1);
                if (n14 >= 0)
                {
                    if (M2Share.IsPlayerPValNo(n14))
                    {
                        if (n3C > 1)
                        {
                            PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)] += n3C;
                        }
                        else
                        {
                            PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)]++;
                        }
                    }
                    else if (HUtil32.RangeInDefined(n14, 100, 199))
                    {
                        if (n3C > 1)
                        {
                            M2Share.g_Config.GlobalVal[n14 - 100] += n3C;
                            M2Share.SaveGlobalConfig();
                        }
                        else
                        {
                            M2Share.g_Config.GlobalVal[n14 - 100]++;
                            M2Share.SaveGlobalConfig();
                        }
                    }
                    else if (M2Share.IsPlayerDValNo(n14))
                    {
                        if (n3C > 1)
                        {
                            PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)] += n3C;
                        }
                        else
                        {
                            PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)]++;
                        }
                    }
                    else if (M2Share.IsPlayerMValNo(n14))
                    {
                        if (n3C > 1)
                        {
                            PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)] += n3C;
                        }
                        else
                        {
                            PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)]++;
                        }
                    }
                    else if (M2Share.IsGlobalIValNo(n14))
                    {
                        if (n3C > 1)
                        {
                            M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)] += n3C;
                        }
                        else
                        {
                            M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)]++;
                        }
                    }
                    else if (M2Share.IsPlayerNValNo(n14))
                    {
                        if (n3C > 1)
                        {
                            PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)] += n3C;
                        }
                        else
                        {
                            PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)]++;
                        }
                    }
                    else if (TryIncrementPrivatePersistentVariable(PlayObject, n14, n3C, s01))
                    {
                    }
                    else if (M2Share.IsPlayerSValNo(n14))
                    {
                        PlayObject.m_sString[M2Share.GetPlayerSValIndex(n14)] = PlayObject.m_sString[M2Share.GetPlayerSValIndex(n14)] + s01;
                    }
                    else if (HUtil32.RangeInDefined(n14, 700, 799))
                    {
                        M2Share.g_Config.GlobalAVal[n14 - 700] = M2Share.g_Config.GlobalAVal[n14 - 700] + s01;
                        M2Share.SaveGlobalConfig();
                    }
                    else if (M2Share.IsHighGlobalGValNo(n14)) // G变量
                    {
                        if (n3C > 1)
                        {
                            M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)] += n3C;
                            M2Share.SaveGlobalConfig();
                        }
                        else
                        {
                            M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)]++;
                            M2Share.SaveGlobalConfig();
                        }
                    }
                    else if (M2Share.IsHighGlobalAValNo(n14)) // A变量
                    {
                        M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n14)] = M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n14)] + s01;
                        M2Share.SaveGlobalConfig();
                    }
                    else
                    {
                        ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sINC);
                    }
                }
                else
                {
                    ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sINC);
                    return;
                }
            }
        }

        private static string RemoveFirstScriptString(string source, string value)
        {
            source ??= string.Empty;
            if (string.IsNullOrEmpty(value))
            {
                return source;
            }

            var removeIndex = source.IndexOf(value, StringComparison.CurrentCultureIgnoreCase);
            return removeIndex < 0 ? source : source.Remove(removeIndex, value.Length);
        }

        private static string RemoveScriptStringByteRange(string source, int startByte, int byteCount)
        {
            source ??= string.Empty;
            if (source.Length == 0 || startByte <= 0 || byteCount <= 0)
            {
                return source;
            }

            var bytes = HUtil32.GetBytes(source);
            var startIndex = startByte - 1;
            if (startIndex >= bytes.Length)
            {
                return source;
            }

            var removeCount = Math.Min(byteCount, bytes.Length - startIndex);
            var resultBytes = new byte[bytes.Length - removeCount];
            Buffer.BlockCopy(bytes, 0, resultBytes, 0, startIndex);
            Buffer.BlockCopy(
                bytes,
                startIndex + removeCount,
                resultBytes,
                startIndex,
                bytes.Length - startIndex - removeCount);

            return HUtil32.GetString(resultBytes, 0, resultBytes.Length);
        }

        private static bool TryRemoveFirstFixedScriptString(TPlayObject PlayObject, string varName, string value)
        {
            var nVarNo = M2Share.GetValNameNo(varName ?? string.Empty);
            if (nVarNo < 0)
            {
                return false;
            }

            if (M2Share.IsPlayerSValNo(nVarNo))
            {
                PlayObject.m_sString[M2Share.GetPlayerSValIndex(nVarNo)] = RemoveFirstScriptString(PlayObject.m_sString[M2Share.GetPlayerSValIndex(nVarNo)], value);
                return true;
            }

            if (M2Share.IsPlayerZValNo(nVarNo))
            {
                var index = M2Share.GetPlayerZValIndex(nVarNo);
                PlayObject.SetScriptDailyPersistentStringVariable(
                    index,
                    RemoveFirstScriptString(PlayObject.GetScriptDailyPersistentStringVariable(index), value));
                return true;
            }

            if (HUtil32.RangeInDefined(nVarNo, 700, 799))
            {
                M2Share.g_Config.GlobalAVal[nVarNo - 700] = RemoveFirstScriptString(M2Share.g_Config.GlobalAVal[nVarNo - 700], value);
                M2Share.SaveGlobalConfig();
                return true;
            }

            if (M2Share.IsHighGlobalAValNo(nVarNo))
            {
                M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(nVarNo)] = RemoveFirstScriptString(M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(nVarNo)], value);
                M2Share.SaveGlobalConfig();
                return true;
            }

            return false;
        }

        private static bool TryRemoveFixedScriptStringByteRange(TPlayObject PlayObject, string varName, int startByte, int byteCount)
        {
            var nVarNo = M2Share.GetValNameNo(varName ?? string.Empty);
            if (nVarNo < 0)
            {
                return false;
            }

            if (M2Share.IsPlayerSValNo(nVarNo))
            {
                PlayObject.m_sString[M2Share.GetPlayerSValIndex(nVarNo)] = RemoveScriptStringByteRange(PlayObject.m_sString[M2Share.GetPlayerSValIndex(nVarNo)], startByte, byteCount);
                return true;
            }

            if (M2Share.IsPlayerZValNo(nVarNo))
            {
                var index = M2Share.GetPlayerZValIndex(nVarNo);
                PlayObject.SetScriptDailyPersistentStringVariable(
                    index,
                    RemoveScriptStringByteRange(PlayObject.GetScriptDailyPersistentStringVariable(index), startByte, byteCount));
                return true;
            }

            if (HUtil32.RangeInDefined(nVarNo, 700, 799))
            {
                M2Share.g_Config.GlobalAVal[nVarNo - 700] = RemoveScriptStringByteRange(M2Share.g_Config.GlobalAVal[nVarNo - 700], startByte, byteCount);
                M2Share.SaveGlobalConfig();
                return true;
            }

            if (M2Share.IsHighGlobalAValNo(nVarNo))
            {
                M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(nVarNo)] = RemoveScriptStringByteRange(M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(nVarNo)], startByte, byteCount);
                M2Share.SaveGlobalConfig();
                return true;
            }

            return false;
        }

        private void DecInteger(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            int n14;
            int n3C = 0;
            TDynamicVar DynamicVar;
            Dictionary<string, TDynamicVar> DynamicVarList;
            string sName = string.Empty;
            string s01 = string.Empty;
            bool boVarFound = false;
            string sParam1 = string.Empty;
            string sParam2 = string.Empty;
            string sParam3 = string.Empty;
            const string sVarFound = "变量{0}不存在，变量类型:{1}";
            const string sVarTypeError = "变量类型错误，错误类型:{0} 当前支持类型(HUMAN、GUILD、GLOBAL)";
            var n10 = 0;
            if (HUtil32.CompareLStr(QuestActionInfo.sParam1, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(QuestActionInfo.sParam1, "(", ")", ref sParam1);
            }
            else
            {
                sParam1 = QuestActionInfo.sParam1;
            }
            if (HUtil32.CompareLStr(QuestActionInfo.sParam2, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(QuestActionInfo.sParam2, "(", ")", ref sParam2);
            }
            else
            {
                sParam2 = QuestActionInfo.sParam2;
            }
            if (HUtil32.CompareLStr(QuestActionInfo.sParam3, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(QuestActionInfo.sParam3, "(", ")", ref sParam3);
            }
            else
            {
                sParam3 = QuestActionInfo.sParam3;
            }
            if ((sParam1 == "") || (sParam2 == ""))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sDEC);
                return;
            }
            if (sParam3 == "" && TryRemoveFirstFixedScriptString(PlayObject, sParam1, sParam2))
            {
                return;
            }
            if (sParam3 != "")
            {
                if (HUtil32.IsStringNumber(sParam2) && HUtil32.IsStringNumber(sParam3))
                {
                    if (!TryRemoveFixedScriptStringByteRange(PlayObject, sParam1, QuestActionInfo.nParam2, QuestActionInfo.nParam3))
                    {
                        ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sDEC);
                    }
                    return;
                }
                if ((!HUtil32.IsVarNumber(sParam1)) && (HUtil32.IsVarNumber(sParam2)))
                {
                    n10 = 1;
                    boVarFound = false;
                    DynamicVarList = GetDynamicVarList(PlayObject, sParam2, ref sName);
                    if (DynamicVarList == null)
                    {
                        ScriptActionError(PlayObject, string.Format(sVarTypeError, sParam2), QuestActionInfo, M2Share.sDEC);
                        return;
                    }
                    if (DynamicVarList.TryGetValue(sParam3, out DynamicVar))
                    {
                        switch (DynamicVar.VarType)
                        {
                            case VarType.Integer:
                                n3C = DynamicVar.nInternet;
                                break;
                            case VarType.String:
                                s01 = DynamicVar.sString;
                                break;
                        }
                        boVarFound = true;
                    }
                    if (!boVarFound)
                    {
                        ScriptActionError(PlayObject, string.Format(sVarFound, sParam3, sParam2), QuestActionInfo, M2Share.sDEC);
                        return;
                    }
                    n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 1, sParam1);
                    if (n14 >= 0)
                    {
                        if (M2Share.IsPlayerPValNo(n14))
                        {
                            if (n3C > 1)
                            {
                                PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)] -= n3C;
                            }
                            else
                            {
                                PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)] -= 1;
                            }
                        }
                        else if (HUtil32.RangeInDefined(n14, 100, 199))
                        {
                            if (n3C > 1)
                            {
                                M2Share.g_Config.GlobalVal[n14 - 100] -= n3C;
                                M2Share.SaveGlobalConfig();
                            }
                            else
                            {
                                M2Share.g_Config.GlobalVal[n14 - 100] -= 1;
                                M2Share.SaveGlobalConfig();
                            }
                        }
                        else if (M2Share.IsPlayerDValNo(n14))
                        {
                            if (n3C > 1)
                            {
                                PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)] -= n3C;
                            }
                            else
                            {
                                PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)] -= 1;
                            }
                        }
                        else if (M2Share.IsPlayerMValNo(n14))
                        {
                            if (n3C > 1)
                            {
                                PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)] -= n3C;
                            }
                            else
                            {
                                PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)] -= 1;
                            }
                        }
                        else if (M2Share.IsGlobalIValNo(n14))
                        {
                            if (n3C > 1)
                            {
                                M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)] -= n3C;
                            }
                            else
                            {
                                M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)] -= 1;
                            }
                        }
                        else if (M2Share.IsPlayerNValNo(n14))
                        {
                            if (n3C > 1)
                            {
                                PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)] -= n3C;
                            }
                            else
                            {
                                PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)] -= 1;
                            }
                        }
                        else if (TryDecrementPrivatePersistentVariable(PlayObject, n14, n3C, s01))
                        {
                        }
                        else if (M2Share.IsPlayerSValNo(n14))
                        {
                            PlayObject.m_sString[M2Share.GetPlayerSValIndex(n14)] = RemoveFirstScriptString(PlayObject.m_sString[M2Share.GetPlayerSValIndex(n14)], s01);
                        }
                        else if (HUtil32.RangeInDefined(n14, 700, 799))
                        {
                            M2Share.g_Config.GlobalAVal[n14 - 700] = RemoveFirstScriptString(M2Share.g_Config.GlobalAVal[n14 - 700], s01);
                            M2Share.SaveGlobalConfig();
                        }
                        else if (M2Share.IsHighGlobalGValNo(n14)) // G变量
                        {
                            if (n3C > 1)
                            {
                                M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)] -= n3C;
                                M2Share.SaveGlobalConfig();
                            }
                            else
                            {
                                M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)] -= 1;
                                M2Share.SaveGlobalConfig();
                            }
                        }
                        else if (M2Share.IsHighGlobalAValNo(n14)) // A变量
                        {
                            M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n14)] = RemoveFirstScriptString(M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n14)], s01);
                            M2Share.SaveGlobalConfig();
                        }
                        else
                        {
                            ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sDEC);
                        }
                    }
                    else
                    {
                        ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sDEC);
                        return;
                    }
                    return;
                }
                if ((HUtil32.IsVarNumber(sParam1)) && (!HUtil32.IsVarNumber(sParam2)))
                {
                    if ((sParam3 != "") && (!HUtil32.IsStringNumber(sParam3)))
                    {
                        n10 = 1;
                        n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 3, sParam3);
                        if (n14 >= 0)
                        {
                            if (M2Share.IsPlayerPValNo(n14))
                            {
                                n3C = PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)];
                            }
                            else if (HUtil32.RangeInDefined(n14, 100, 199))
                            {
                                n3C = M2Share.g_Config.GlobalVal[n14 - 100];
                            }
                            else if (M2Share.IsPlayerDValNo(n14))
                            {
                                n3C = PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)];
                            }
                            else if (M2Share.IsPlayerMValNo(n14))
                            {
                                n3C = PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)];
                            }
                            else if (M2Share.IsGlobalIValNo(n14))
                            {
                                n3C = M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)];
                            }
                            else if (M2Share.IsPlayerNValNo(n14))
                            {
                                n3C = PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)];
                            }
                            else if (TryGetPrivatePersistentVariableValue(PlayObject, n14, ref n3C, ref s01))
                            {
                            }
                            else if (M2Share.IsPlayerSValNo(n14))
                            {
                                s01 = PlayObject.m_sString[M2Share.GetPlayerSValIndex(n14)];
                            }
                            else if (HUtil32.RangeInDefined(n14, 700, 799))
                            {
                                s01 = M2Share.g_Config.GlobalAVal[n14 - 700];
                            }
                            else if (M2Share.IsHighGlobalGValNo(n14)) // G变量
                            {
                                n3C = M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)];
                            }
                            else if (M2Share.IsHighGlobalAValNo(n14)) // A变量
                            {
                                s01 = M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n14)];
                            }
                            else
                            {
                                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sDEC);
                            }
                        }
                        else
                        {
                            s01 = sParam3;
                        }
                    }
                    else
                    {
                        n3C = QuestActionInfo.nParam3;
                    }
                    boVarFound = false;
                    DynamicVarList = GetDynamicVarList(PlayObject, sParam1, ref sName);
                    if (DynamicVarList == null)
                    {
                        ScriptActionError(PlayObject, string.Format(sVarTypeError, sParam1), QuestActionInfo, M2Share.sDEC);
                        return;
                    }
                    if (DynamicVarList.TryGetValue(sParam2, out DynamicVar))
                    {
                        switch (DynamicVar.VarType)
                        {
                            case VarType.Integer:
                                if (n3C > 1)
                                {
                                    DynamicVar.nInternet -= n3C;
                                }
                                else
                                {
                                    DynamicVar.nInternet -= 1;
                                }
                                break;
                            case VarType.String:
                                DynamicVar.sString = RemoveFirstScriptString(DynamicVar.sString, s01);
                                break;
                        }
                        boVarFound = true;
                    }
                    if (!boVarFound)
                    {
                        ScriptActionError(PlayObject, string.Format(sVarFound, sParam2, sParam1), QuestActionInfo, M2Share.sDEC);
                        return;
                    }
                    return;
                }
                if (n10 == 0)
                {
                    ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sDEC);
                }
            }
            else
            {
                if ((sParam2 != "") && (!HUtil32.IsStringNumber(sParam2)))
                {
                    // 获取第2个变量值
                    n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 2, sParam2);
                    if (n14 >= 0)
                    {
                        if (M2Share.IsPlayerPValNo(n14))
                        {
                            n3C = PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)];
                        }
                        else if (HUtil32.RangeInDefined(n14, 100, 199))
                        {
                            n3C = M2Share.g_Config.GlobalVal[n14 - 100];
                        }
                        else if (M2Share.IsPlayerDValNo(n14))
                        {
                            n3C = PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)];
                        }
                        else if (M2Share.IsPlayerMValNo(n14))
                        {
                            n3C = PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)];
                        }
                        else if (M2Share.IsGlobalIValNo(n14))
                        {
                            n3C = M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)];
                        }
                        else if (M2Share.IsPlayerNValNo(n14))
                        {
                            n3C = PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)];
                        }
                        else if (TryGetPrivatePersistentVariableValue(PlayObject, n14, ref n3C, ref s01))
                        {
                        }
                        else if (M2Share.IsPlayerSValNo(n14))
                        {
                            s01 = PlayObject.m_sString[M2Share.GetPlayerSValIndex(n14)];
                        }
                        else if (HUtil32.RangeInDefined(n14, 700, 799))
                        {
                            s01 = M2Share.g_Config.GlobalAVal[n14 - 700];
                        }
                        else if (M2Share.IsHighGlobalGValNo(n14)) // G变量
                        {
                            n3C = M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)];
                        }
                        else if (M2Share.IsHighGlobalAValNo(n14)) // A变量
                        {
                            s01 = M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n14)];
                        }
                        else
                        {
                            ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sDEC);
                        }
                    }
                    else
                    {
                        n3C = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, sParam2), 0);// 个人变量
                        s01 = sParam2;
                    }
                }
                else
                {
                    n3C = QuestActionInfo.nParam2;
                }
                n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 1, sParam1);
                if (n14 >= 0)
                {
                    if (M2Share.IsPlayerPValNo(n14))
                    {
                        if (n3C > 1)
                        {
                            PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)] -= n3C;
                        }
                        else
                        {
                            PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)] -= 1;
                        }
                    }
                    else if (HUtil32.RangeInDefined(n14, 100, 199))
                    {
                        if (n3C > 1)
                        {
                            M2Share.g_Config.GlobalVal[n14 - 100] -= n3C;
                            M2Share.SaveGlobalConfig();
                        }
                        else
                        {
                            M2Share.g_Config.GlobalVal[n14 - 100] -= 1;
                            M2Share.SaveGlobalConfig();
                        }
                    }
                    else if (M2Share.IsPlayerDValNo(n14))
                    {
                        if (n3C > 1)
                        {
                            PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)] -= n3C;
                        }
                        else
                        {
                            PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)] -= 1;
                        }
                    }
                    else if (M2Share.IsPlayerMValNo(n14))
                    {
                        if (n3C > 1)
                        {
                            PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)] -= n3C;
                        }
                        else
                        {
                            PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)] -= 1;
                        }
                    }
                    else if (M2Share.IsGlobalIValNo(n14))
                    {
                        if (n3C > 1)
                        {
                            M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)] -= n3C;
                        }
                        else
                        {
                            M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)] -= 1;
                        }
                    }
                    else if (M2Share.IsPlayerNValNo(n14))
                    {
                        if (n3C > 1)
                        {
                            PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)] -= n3C;
                        }
                        else
                        {
                            PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)] -= 1;
                        }
                    }
                    else if (TryDecrementPrivatePersistentVariable(PlayObject, n14, n3C, s01))
                    {
                    }
                    else if (M2Share.IsPlayerSValNo(n14))
                    {
                        PlayObject.m_sString[M2Share.GetPlayerSValIndex(n14)] = RemoveFirstScriptString(PlayObject.m_sString[M2Share.GetPlayerSValIndex(n14)], s01);
                    }
                    else if (HUtil32.RangeInDefined(n14, 700, 799))
                    {
                        M2Share.g_Config.GlobalAVal[n14 - 700] = RemoveFirstScriptString(M2Share.g_Config.GlobalAVal[n14 - 700], s01);
                        M2Share.SaveGlobalConfig();
                    }
                    else if (M2Share.IsHighGlobalGValNo(n14)) // G变量
                    {
                        if (n3C > 1)
                        {
                            M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)] -= n3C;
                            M2Share.SaveGlobalConfig();
                        }
                        else
                        {
                            M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)] -= 1;
                            M2Share.SaveGlobalConfig();
                        }
                    }
                    else if (M2Share.IsHighGlobalAValNo(n14)) // A变量
                    {
                        M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n14)] = RemoveFirstScriptString(M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n14)], s01);
                        M2Share.SaveGlobalConfig();
                    }
                    else
                    {
                        ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sDEC);
                    }
                }
                else
                {
                    ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sDEC);
                    return;
                }
            }
        }

        /// <summary>
        /// 变量运算 除法  格式: DIV N1 N2 N3 即N1=N2/N3
        /// </summary>
        /// <param name="PlayObject"></param>
        /// <param name="QuestActionInfo"></param>
        private void DivData(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var s34 = string.Empty;
            var n18 = 0;
            var dividendParam = QuestActionInfo.sParam2;
            var dividendParameterIndex = 2;
            var divisorParam = QuestActionInfo.sParam3;
            var divisorParameterIndex = 3;
            if (string.IsNullOrWhiteSpace(divisorParam))
            {
                dividendParam = QuestActionInfo.sParam1;
                dividendParameterIndex = 1;
                divisorParam = QuestActionInfo.sParam2;
                divisorParameterIndex = 2;
            }

            var dividendValNo = ScriptVariableAccess.Resolve(QuestActionInfo, dividendParameterIndex, dividendParam);
            var n14 = dividendValNo >= 0 ? -1 : HUtil32.Str_ToInt(GetLineVariableText(PlayObject, dividendParam), -1);
            if (n14 < 0)
            {
                n14 = dividendValNo;
                if (n14 >= 0)
                {
                    if (M2Share.IsPlayerPValNo(n14))
                    {
                        n18 = PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)];
                    }
                    else if (HUtil32.RangeInDefined(n14, 100, 199))
                    {
                        n18 = M2Share.g_Config.GlobalVal[n14 - 100];
                    }
                    else if (M2Share.IsPlayerDValNo(n14))
                    {
                        n18 = PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)];
                    }
                    else if (M2Share.IsPlayerMValNo(n14))
                    {
                        n18 = PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)];
                    }
                    else if (M2Share.IsGlobalIValNo(n14))
                    {
                        n18 = M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)];
                    }
                    else if (M2Share.IsPlayerNValNo(n14))
                    {
                        n18 = PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)];
                    }
                    else if (TryGetPrivatePersistentNumberValue(PlayObject, n14, 0, out n18))
                    {
                    }
                    else if (M2Share.IsHighGlobalGValNo(n14))//G变量
                    {
                        n18 = M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)];
                    }
                    else
                    {
                        ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_DIV);
                    }
                }
                else
                {
                    ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_DIV);
                }
            }
            else
            {
                n18 = n14;
            }
            var n1C = 0;
            var divisorValNo = ScriptVariableAccess.Resolve(QuestActionInfo, divisorParameterIndex, divisorParam);
            n14 = divisorValNo >= 0 ? -1 : HUtil32.Str_ToInt(GetLineVariableText(PlayObject, divisorParam), -1);
            if (n14 < 0)
            {
                n14 = divisorValNo;
                if (n14 >= 0)
                {
                    if (M2Share.IsPlayerPValNo(n14))
                    {
                        n1C = PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)];
                    }
                    else if (HUtil32.RangeInDefined(n14, 100, 199))
                    {
                        n1C = M2Share.g_Config.GlobalVal[n14 - 100];
                    }
                    else if (M2Share.IsPlayerDValNo(n14))
                    {
                        n1C = PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)];
                    }
                    else if (M2Share.IsPlayerMValNo(n14))
                    {
                        n1C = PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)];
                    }
                    else if (M2Share.IsGlobalIValNo(n14))
                    {
                        n1C = M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)];
                    }
                    else if (M2Share.IsPlayerNValNo(n14))
                    {
                        n1C = PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)];
                    }
                    else if (TryGetPrivatePersistentNumberValue(PlayObject, n14, 0, out n1C))
                    {
                    }
                    else if (M2Share.IsHighGlobalGValNo(n14))//G变量
                    {
                        n1C = M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)];
                    }
                    else
                    {
                        ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_DIV);
                    }
                }
                else
                {
                    // ScriptActionError(PlayObject,'',QuestActionInfo,sSC_DIV);
                }
            }
            else
            {
                n1C = n14;
            }
            if (n1C == 0)
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_DIV);
                return;
            }
            if (HUtil32.CompareLStr(QuestActionInfo.sParam1, "<$STR(", 6))//支持字符串变量
            {
                HUtil32.ArrestStringEx(QuestActionInfo.sParam1, '(', ')', ref s34);
                n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 1, s34);
            }
            else
            {
                n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 1, QuestActionInfo.sParam1);
            }
            if (n14 >= 0)
            {
                if (M2Share.IsPlayerPValNo(n14))
                {
                    PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)] = n18 / n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 100, 199))
                {
                    M2Share.g_Config.GlobalVal[n14 - 100] = n18 / n1C;
                    M2Share.SaveGlobalConfig();
                }
                else if (M2Share.IsPlayerDValNo(n14))
                {
                    PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)] = n18 / n1C;
                }
                else if (M2Share.IsPlayerMValNo(n14))
                {
                    PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)] = n18 / n1C;
                }
                else if (M2Share.IsGlobalIValNo(n14))
                {
                    M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)] = n18 / n1C;
                }
                else if (M2Share.IsPlayerNValNo(n14))
                {
                    PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)] = n18 / n1C;
                }
                else if (TrySetPrivatePersistentNumberValue(PlayObject, n14, n18 / n1C))
                {
                }
                else if (M2Share.IsHighGlobalGValNo(n14))//G变量
                {
                    M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)] = n18 / n1C;
                    M2Share.SaveGlobalConfig();
                }
            }
        }

        /// <summary>
        /// 变量运算 乘法  格式: MUL N1 N2 N3 即N1=N2*N3
        /// </summary>
        /// <param name="PlayObject"></param>
        /// <param name="QuestActionInfo"></param>
        private void MulData(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (TryExecuteMulData(PlayObject, QuestActionInfo))
            {
                return;
            }

            var s34 = string.Empty;
            var n18 = 0;
            var n14 = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, QuestActionInfo.sParam2), -1);
            if (n14 < 0)
            {
                n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 2, QuestActionInfo.sParam2);
                if (n14 >= 0)
                {
                    if (M2Share.IsPlayerPValNo(n14))
                    {
                        n18 = PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)];
                    }
                    else if (HUtil32.RangeInDefined(n14, 100, 199))
                    {
                        n18 = M2Share.g_Config.GlobalVal[n14 - 100];
                    }
                    else if (M2Share.IsPlayerDValNo(n14))
                    {
                        n18 = PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)];
                    }
                    else if (M2Share.IsPlayerMValNo(n14))
                    {
                        n18 = PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)];
                    }
                    else if (M2Share.IsGlobalIValNo(n14))
                    {
                        n18 = M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)];
                    }
                    else if (M2Share.IsPlayerNValNo(n14))
                    {
                        n18 = PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)];
                    }
                    else if (M2Share.IsPlayerSValNo(n14))
                    {
                        n18 = HUtil32.Str_ToInt(PlayObject.m_sString[M2Share.GetPlayerSValIndex(n14)], 1);
                    }
                    else if (HUtil32.RangeInDefined(n14, 700, 799))
                    {
                        n18 = HUtil32.Str_ToInt(M2Share.g_Config.GlobalAVal[n14 - 700], 1);
                    }
                    else if (M2Share.IsHighGlobalGValNo(n14))//G变量
                    {
                        n18 = M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)];
                    }
                    else if (M2Share.IsHighGlobalAValNo(n14))//A变量
                    {
                        n18 = HUtil32.Str_ToInt(M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n14)], 1);
                    }
                    else
                    {
                        ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_MUL);
                    }
                }
                else
                {
                    ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_MUL);
                }
            }
            else
            {
                n18 = n14;
            }
            var n1C = 0;
            n14 = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, QuestActionInfo.sParam3), -1);
            if (n14 < 0)
            {
                n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 3, QuestActionInfo.sParam3);
                if (n14 >= 0)
                {
                    if (M2Share.IsPlayerPValNo(n14))
                    {
                        n1C = PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)];
                    }
                    else if (HUtil32.RangeInDefined(n14, 100, 199))
                    {
                        n1C = M2Share.g_Config.GlobalVal[n14 - 100];
                    }
                    else if (M2Share.IsPlayerDValNo(n14))
                    {
                        n1C = PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)];
                    }
                    else if (M2Share.IsPlayerMValNo(n14))
                    {
                        n1C = PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)];
                    }
                    else if (M2Share.IsGlobalIValNo(n14))
                    {
                        n1C = M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)];
                    }
                    else if (M2Share.IsPlayerNValNo(n14))
                    {
                        n1C = PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)];
                    }
                    else if (M2Share.IsPlayerSValNo(n14))
                    {
                        n1C = HUtil32.Str_ToInt(PlayObject.m_sString[M2Share.GetPlayerSValIndex(n14)], 1);
                    }
                    else if (HUtil32.RangeInDefined(n14, 700, 799))
                    {
                        n1C = HUtil32.Str_ToInt(M2Share.g_Config.GlobalAVal[n14 - 700], 1);
                    }
                    else if (M2Share.IsHighGlobalGValNo(n14)) //G变量
                    {
                        n1C = M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)];
                    }
                    else if (M2Share.IsHighGlobalAValNo(n14))//A变量
                    {
                        n1C = HUtil32.Str_ToInt(M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n14)], 1);
                    }
                    else
                    {
                        ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_MUL);
                    }
                }
                else
                {
                    // ScriptActionError(PlayObject,'',QuestActionInfo,sSC_MUL;
                }
            }
            else
            {
                n1C = n14;
            }
            if (HUtil32.CompareLStr(QuestActionInfo.sParam1, "<$STR(", 6))// 支持字符串变量
            {
                HUtil32.ArrestStringEx(QuestActionInfo.sParam1, '(', ')', ref s34);
                n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 1, s34);
            }
            else
            {
                n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 1, QuestActionInfo.sParam1);// 取第一个变量,并传值给n18
            }
            if (n14 >= 0)
            {
                if (M2Share.IsPlayerPValNo(n14))
                {
                    PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)] = n18 * n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 100, 199))
                {
                    M2Share.g_Config.GlobalVal[n14 - 100] = n18 * n1C;
                    M2Share.SaveGlobalConfig();
                }
                else if (M2Share.IsPlayerDValNo(n14))
                {
                    PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)] = n18 * n1C;
                }
                else if (M2Share.IsPlayerMValNo(n14))
                {
                    PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)] = n18 * n1C;
                }
                else if (M2Share.IsGlobalIValNo(n14))
                {
                    M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)] = n18 * n1C;
                }
                else if (M2Share.IsPlayerNValNo(n14))
                {
                    PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)] = n18 * n1C;
                }
                else if (M2Share.IsPlayerSValNo(n14))
                {
                    PlayObject.m_sString[M2Share.GetPlayerSValIndex(n14)] = (n18 * n1C).ToString();
                }
                else if (HUtil32.RangeInDefined(n14, 700, 799))
                {
                    M2Share.g_Config.GlobalAVal[n14 - 700] = (n18 * n1C).ToString();
                    M2Share.SaveGlobalConfig();
                }
                else if (M2Share.IsHighGlobalGValNo(n14)) //G变量
                {
                    M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)] = n18 * n1C;
                    M2Share.SaveGlobalConfig();
                }
                else if (M2Share.IsHighGlobalAValNo(n14))//A变量(100-999)
                {
                    M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n14)] = (n18 * n1C).ToString();
                    M2Share.SaveGlobalConfig();
                }
            }
        }

        /// <summary>
        /// 变量运算 百分比  格式: PERCENT N1 N2 N3 即N1=(N2/N3)*100
        /// </summary>
        /// <param name="PlayObject"></param>
        /// <param name="QuestActionInfo"></param>
        private bool TryExecuteMulData(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveMulOperand(PlayObject, QuestActionInfo.sParam2, out var leftValue)
                || !TryResolveMulOperand(PlayObject, QuestActionInfo.sParam3, out var rightValue))
            {
                return false;
            }

            var resultValue = leftValue * rightValue;
            var targetVar = NormalizeScriptVariableTargetName(QuestActionInfo.sParam1);
            return SetMovDataValNameValue(PlayObject, targetVar, resultValue.ToString(), resultValue, 1);
        }

        private bool TryResolveMulOperand(TPlayObject PlayObject, string valueText, out int value)
        {
            value = 0;
            var resolvedText = GetLineVariableText(PlayObject, valueText);
            if (int.TryParse(resolvedText, out var resolvedValue) && resolvedValue >= 0)
            {
                value = resolvedValue;
                return true;
            }

            var sValue = string.Empty;
            var nValue = 0;
            var nDataType = 0;
            if (!GetMovDataValNameValue(PlayObject, valueText, ref sValue, ref nValue, ref nDataType))
            {
                return false;
            }

            value = nDataType == 1 ? nValue : HUtil32.Str_ToInt(sValue, 1);
            return true;
        }

        private void ActionOfFormulation(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryGetFormulationArguments(QuestActionInfo, out var formulaText, out var resultVar))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_FORMULATION);
                return;
            }

            formulaText = ReplaceScriptParameterPlaceholders(PlayObject, formulaText);
            var resolvedFormula = GetLineVariableText(PlayObject, formulaText);
            if (!TryEvaluateScriptFormula(resolvedFormula, out var formulaValue))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_FORMULATION);
                return;
            }

            var resultValue = ClampFormulaInteger(formulaValue);
            var targetVar = NormalizeScriptVariableTargetName(resultVar);
            if (!SetMovDataValNameValue(PlayObject, targetVar, resultValue.ToString(), resultValue, 1))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_FORMULATION);
            }
        }

        private bool TryGetFormulationArguments(TQuestActionInfo QuestActionInfo, out string formulaText, out string resultVar)
        {
            formulaText = string.Empty;
            resultVar = string.Empty;

            var argCount = GetActionArgCount(QuestActionInfo);
            if (argCount < 2)
            {
                return false;
            }

            resultVar = GetActionArg(QuestActionInfo, argCount - 1).Trim();
            if (string.IsNullOrWhiteSpace(resultVar))
            {
                return false;
            }

            var rawText = QuestActionInfo?.sRawParamText ?? string.Empty;
            var targetIndex = rawText.LastIndexOf(resultVar, StringComparison.OrdinalIgnoreCase);
            formulaText = targetIndex > 0
                ? rawText[..targetIndex].Trim()
                : JoinActionParams(QuestActionInfo, 0, argCount - 2).Trim();

            return !string.IsNullOrWhiteSpace(formulaText);
        }

        private static string ReplaceScriptParameterPlaceholders(TPlayObject PlayObject, string text)
        {
            return System.Text.RegularExpressions.Regex.Replace(
                text ?? string.Empty,
                @"<\$SCRIPTPARAM(?<index>\d*)>",
                match =>
                {
                    var indexText = match.Groups["index"].Value;
                    if (string.IsNullOrEmpty(indexText))
                    {
                        return GetScriptParameterText(PlayObject);
                    }

                    return int.TryParse(indexText, out var index)
                        ? GetScriptParameterValue(PlayObject, index)
                        : string.Empty;
                },
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }

        private static string GetScriptParameterText(TPlayObject PlayObject)
        {
            return PlayObject != null && ScriptParameterContexts.TryGetValue(PlayObject, out var context)
                ? context.Text ?? string.Empty
                : string.Empty;
        }

        private static string GetScriptParameterValue(TPlayObject PlayObject, int index)
        {
            if (PlayObject == null
                || index <= 0
                || !ScriptParameterContexts.TryGetValue(PlayObject, out var context)
                || context.Values == null
                || index > context.Values.Length)
            {
                return string.Empty;
            }

            return context.Values[index - 1] ?? string.Empty;
        }

        private static bool TryGetScriptParameterReferenceVariableValue(TPlayObject PlayObject, string sVariable, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;

            var variableName = (sVariable ?? string.Empty).Trim();
            const string prefix = "$SCRIPTPARAM";
            if (string.Equals(variableName, prefix, StringComparison.OrdinalIgnoreCase))
            {
                sValue = GetScriptParameterText(PlayObject);
            }
            else if (variableName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                && int.TryParse(variableName[prefix.Length..], out var index))
            {
                sValue = GetScriptParameterValue(PlayObject, index);
            }
            else if (TryParseNpcInputVariable(variableName, out var npcInputIndex))
            {
                sValue = npcInputIndex is >= 1 and <= 40
                    ? GetScriptParameterValue(PlayObject, npcInputIndex)
                    : string.Empty;
            }
            else
            {
                return false;
            }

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

        private static bool TryParseNpcInputVariable(string variableName, out int index)
        {
            index = 0;
            const string prefix = "$NPCINPUT(";
            if (string.IsNullOrWhiteSpace(variableName)
                || !variableName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                || !variableName.EndsWith(")", StringComparison.Ordinal))
            {
                return false;
            }

            return int.TryParse(variableName[prefix.Length..^1], out index);
        }

        private static string ReplaceCustomCommandParameterPlaceholders(TPlayObject PlayObject, string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf("$PARAM", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return text ?? string.Empty;
            }

            return System.Text.RegularExpressions.Regex.Replace(
                text,
                @"\$PARAMS|\$PARAM\((?<index>\d+)\)",
                match =>
                {
                    var token = match.Value;
                    if (string.Equals(token, "$PARAMS", StringComparison.OrdinalIgnoreCase))
                    {
                        return GetCustomCommandParameterText(PlayObject);
                    }

                    return int.TryParse(match.Groups["index"].Value, out var index)
                        ? GetCustomCommandParameterValue(PlayObject, index)
                        : string.Empty;
                },
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }

        private static bool TryGetCustomCommandParameterReferenceVariableValue(TPlayObject PlayObject, string sVariable, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;

            var variableName = (sVariable ?? string.Empty).Trim();
            if (string.Equals(variableName, "$PARAMS", StringComparison.OrdinalIgnoreCase))
            {
                sValue = GetCustomCommandParameterText(PlayObject);
            }
            else if (TryParseCustomCommandParameterVariable(variableName, out var index))
            {
                sValue = GetCustomCommandParameterValue(PlayObject, index);
            }
            else
            {
                return false;
            }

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

        private static bool TryParseCustomCommandParameterVariable(string variableName, out int index)
        {
            index = 0;
            const string prefix = "$PARAM(";
            if (string.IsNullOrWhiteSpace(variableName)
                || !variableName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                || !variableName.EndsWith(")", StringComparison.Ordinal))
            {
                return false;
            }

            return int.TryParse(variableName[prefix.Length..^1], out index) && index >= 0;
        }

        private static string GetCustomCommandParameterText(TPlayObject PlayObject)
        {
            return PlayObject?.m_sScriptCustomCommandParams ?? string.Empty;
        }

        private static string GetCustomCommandParameterValue(TPlayObject PlayObject, int index)
        {
            if (PlayObject == null)
            {
                return string.Empty;
            }

            if (index == 0)
            {
                return PlayObject.m_sScriptCustomCommandParams ?? string.Empty;
            }

            var values = PlayObject.m_ScriptCustomCommandParamValues;
            return values != null && index <= values.Length
                ? values[index - 1] ?? string.Empty
                : string.Empty;
        }

        private static void SetScriptParameterText(TPlayObject PlayObject, string text)
        {
            if (PlayObject == null)
            {
                return;
            }

            var context = ScriptParameterContexts.GetOrCreateValue(PlayObject);
            context.Text = text ?? string.Empty;
            context.Values = SplitScriptParameterText(context.Text);
        }

        private static void PushScriptReturnTargets(TPlayObject PlayObject, string[] targets)
        {
            if (PlayObject == null)
            {
                return;
            }

            var context = ScriptReturnContexts.GetOrCreateValue(PlayObject);
            context.TargetStack.Push(targets ?? Array.Empty<string>());
        }

        private static void PopScriptReturnTargets(TPlayObject PlayObject)
        {
            if (PlayObject == null || !ScriptReturnContexts.TryGetValue(PlayObject, out var context) || context.TargetStack.Count == 0)
            {
                return;
            }

            context.TargetStack.Pop();
        }

        private static string[] PeekScriptReturnTargets(TPlayObject PlayObject)
        {
            return PlayObject != null
                && ScriptReturnContexts.TryGetValue(PlayObject, out var context)
                && context.TargetStack.Count > 0
                    ? context.TargetStack.Peek()
                    : Array.Empty<string>();
        }

        private static string[] SplitScriptParameterText(string text)
        {
            return string.IsNullOrWhiteSpace(text)
                ? Array.Empty<string>()
                : text.Split(new[] { ' ', '\t', ',' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private bool TryApplyScriptReturnValues(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!string.Equals(QuestActionInfo?.CommandName, M2Share.sSC_RETURN, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var targets = PeekScriptReturnTargets(PlayObject);
            if (targets.Length == 0)
            {
                return true;
            }

            var valueCount = Math.Min(targets.Length, GetActionArgCount(QuestActionInfo));
            for (var i = 0; i < valueCount; i++)
            {
                var target = NormalizeScriptVariableTargetName(targets[i]);
                if (string.IsNullOrWhiteSpace(target))
                {
                    return false;
                }

                var valueText = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, i));
                var valueNumber = HUtil32.Str_ToInt(valueText, 0);
                var dataType = IsScriptReturnNumericTarget(target) ? 1 : 0;
                if (!SetMovDataValNameValue(PlayObject, target, valueText, valueNumber, dataType))
                {
                    return false;
                }
            }

            return true;
        }

        private void PrepareGotoScriptCall(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            out string scriptParameterText,
            out string[] scriptReturnTargets)
        {
            scriptParameterText = string.Empty;
            scriptReturnTargets = Array.Empty<string>();

            var lastIndex = GetLastNonEmptyActionParamIndex(QuestActionInfo);
            if (lastIndex <= 0)
            {
                return;
            }

            var returnStartIndex = lastIndex + 1;
            for (var i = lastIndex; i >= 1; i--)
            {
                if (!IsScriptReturnTargetVariable(GetActionArg(QuestActionInfo, i)))
                {
                    break;
                }

                returnStartIndex = i;
            }

            if (returnStartIndex <= lastIndex)
            {
                var targets = new List<string>();
                for (var i = returnStartIndex; i <= lastIndex; i++)
                {
                    targets.Add(NormalizeScriptVariableTargetName(GetActionArg(QuestActionInfo, i)));
                }

                scriptReturnTargets = targets.ToArray();
                scriptParameterText = ResolveActionText(PlayObject, JoinActionParams(QuestActionInfo, 1, returnStartIndex - 1));
                return;
            }

            scriptParameterText = ResolveActionText(PlayObject, JoinActionParams(QuestActionInfo, 1));
        }

        private static bool IsScriptReturnTargetVariable(string value)
        {
            var raw = (value ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(raw) || raw.IndexOf('<') >= 0 || raw.IndexOf('>') >= 0)
            {
                return false;
            }

            var name = NormalizeScriptVariableTargetName(raw);
            return TryResolveNamedScriptVariable(name, out _, out _);
        }

        private static bool IsScriptReturnNumericTarget(string value)
        {
            var name = NormalizeScriptVariableTargetName(value);
            if (TryResolveNamedScriptVariable(name, out var varKind, out _))
            {
                return varKind == 'N';
            }

            var varNo = M2Share.GetValNameNo(name);
            return M2Share.IsPlayerPValNo(varNo)
                || HUtil32.RangeInDefined(varNo, 100, 199)
                || M2Share.IsPlayerDValNo(varNo)
                || M2Share.IsPlayerMValNo(varNo)
                || M2Share.IsGlobalIValNo(varNo)
                || M2Share.IsPlayerNValNo(varNo)
                || M2Share.IsHighGlobalGValNo(varNo);
        }

        internal static bool TryEvaluateScriptFormula(string formulaText, out decimal value)
        {
            var parser = new ScriptFormulaParser(formulaText.AsSpan());
            return parser.TryParse(out value);
        }

        private static int ClampFormulaInteger(decimal value)
        {
            var truncated = decimal.Truncate(value);
            if (truncated > int.MaxValue)
            {
                return int.MaxValue;
            }

            if (truncated < int.MinValue)
            {
                return int.MinValue;
            }

            return (int)truncated;
        }

        private ref struct ScriptFormulaParser
        {
            private const double DecimalLimitExclusive = 7.9228162514264338E28;
            private readonly ReadOnlySpan<char> formulaText;
            private int position;

            public ScriptFormulaParser(ReadOnlySpan<char> formulaText)
            {
                this.formulaText = formulaText;
                position = 0;
            }

            public bool TryParse(out decimal value)
            {
                if (!TryParseAdditive(out value))
                {
                    value = 0;
                    return false;
                }

                SkipWhiteSpace();
                if (position == formulaText.Length)
                {
                    return true;
                }

                value = 0;
                return false;
            }

            private bool TryParseAdditive(out decimal value)
            {
                if (!TryParseMultiplicative(out value))
                {
                    return false;
                }

                while (true)
                {
                    if (Match('+'))
                    {
                        if (!TryParseMultiplicative(out decimal right)
                            || !TryAdd(value, right, out value))
                        {
                            value = 0;
                            return false;
                        }
                    }
                    else if (Match('-'))
                    {
                        if (!TryParseMultiplicative(out decimal right)
                            || !TrySubtract(value, right, out value))
                        {
                            value = 0;
                            return false;
                        }
                    }
                    else
                    {
                        return true;
                    }
                }
            }

            private bool TryParseMultiplicative(out decimal value)
            {
                if (!TryParsePower(out value))
                {
                    return false;
                }

                while (true)
                {
                    if (Match('*'))
                    {
                        if (!TryParsePower(out decimal right)
                            || !TryMultiply(value, right, out value))
                        {
                            value = 0;
                            return false;
                        }
                    }
                    else if (Match('/'))
                    {
                        if (!TryParsePower(out decimal right)
                            || !TryDivide(value, right, out value))
                        {
                            value = 0;
                            return false;
                        }
                    }
                    else if (Match('%'))
                    {
                        if (!TryParsePower(out decimal right)
                            || !TryRemainder(value, right, out value))
                        {
                            value = 0;
                            return false;
                        }
                    }
                    else
                    {
                        return true;
                    }
                }
            }

            private bool TryParsePower(out decimal value)
            {
                if (!TryParseUnary(out value))
                {
                    return false;
                }

                if (!Match('^'))
                {
                    return true;
                }

                if (!TryParsePower(out decimal exponent))
                {
                    value = 0;
                    return false;
                }

                var result = Math.Pow((double)value, (double)exponent);
                if (double.IsNaN(result)
                    || double.IsInfinity(result)
                    || result <= -DecimalLimitExclusive
                    || result >= DecimalLimitExclusive)
                {
                    value = 0;
                    return false;
                }

                value = (decimal)result;
                return true;
            }

            private bool TryParseUnary(out decimal value)
            {
                if (Match('+'))
                {
                    return TryParseUnary(out value);
                }

                if (Match('-'))
                {
                    if (!TryParseUnary(out decimal operand))
                    {
                        value = 0;
                        return false;
                    }

                    value = operand == decimal.MinValue ? decimal.MaxValue : -operand;
                    return true;
                }

                return TryParsePrimary(out value);
            }

            private bool TryParsePrimary(out decimal value)
            {
                SkipWhiteSpace();
                if (Match('('))
                {
                    if (!TryParseAdditive(out value) || !Match(')'))
                    {
                        value = 0;
                        return false;
                    }

                    return true;
                }

                if (position < formulaText.Length && char.IsLetter(formulaText[position]))
                {
                    if (!TryParseIdentifier(out ReadOnlySpan<char> functionName))
                    {
                        value = 0;
                        return false;
                    }

                    return TryParseFunction(functionName, out value);
                }

                return TryParseNumber(out value);
            }

            private bool TryParseFunction(ReadOnlySpan<char> functionName, out decimal value)
            {
                value = 0;
                if (!Match('(') || !TryParseAdditive(out decimal first))
                {
                    return false;
                }

                if (functionName.Equals("TRUNC".AsSpan(), StringComparison.OrdinalIgnoreCase)
                    || functionName.Equals("INT".AsSpan(), StringComparison.OrdinalIgnoreCase))
                {
                    if (!Match(')'))
                    {
                        return false;
                    }

                    value = decimal.Truncate(first);
                    return true;
                }

                if (functionName.Equals("MOD".AsSpan(), StringComparison.OrdinalIgnoreCase))
                {
                    if (!Match(',')
                        || !TryParseAdditive(out decimal second)
                        || !Match(')'))
                    {
                        return false;
                    }

                    return TryRemainder(first, second, out value);
                }

                if (functionName.Equals("RANDOM".AsSpan(), StringComparison.OrdinalIgnoreCase))
                {
                    if (!Match(',')
                        || !TryParseAdditive(out decimal second)
                        || !Match(')'))
                    {
                        return false;
                    }

                    var min = ClampFormulaInteger(first);
                    var max = ClampFormulaInteger(second);
                    if (max < min)
                    {
                        (min, max) = (max, min);
                    }

                    var range = (long)max - min + 1L;
                    if (range <= 0 || range > int.MaxValue)
                    {
                        return false;
                    }

                    var offset = M2Share.RandomNumber != null
                        ? M2Share.RandomNumber.Random((int)range)
                        : System.Random.Shared.Next((int)range);
                    value = min + offset;
                    return true;
                }

                return false;
            }

            private bool TryParseIdentifier(out ReadOnlySpan<char> identifier)
            {
                var start = position;
                while (position < formulaText.Length && char.IsLetter(formulaText[position]))
                {
                    position++;
                }

                if (position == start)
                {
                    identifier = default;
                    return false;
                }

                identifier = formulaText.Slice(start, position - start);
                return true;
            }

            private bool TryParseNumber(out decimal value)
            {
                SkipWhiteSpace();
                var start = position;
                var hasDigit = false;
                while (position < formulaText.Length && char.IsDigit(formulaText[position]))
                {
                    hasDigit = true;
                    position++;
                }

                if (position < formulaText.Length && formulaText[position] == '.')
                {
                    position++;
                    while (position < formulaText.Length && char.IsDigit(formulaText[position]))
                    {
                        hasDigit = true;
                        position++;
                    }
                }

                if (!hasDigit)
                {
                    value = 0;
                    return false;
                }

                return decimal.TryParse(
                        formulaText.Slice(start, position - start),
                        System.Globalization.NumberStyles.Number,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out value);
            }

            private bool Match(char value)
            {
                SkipWhiteSpace();
                if (position >= formulaText.Length || formulaText[position] != value)
                {
                    return false;
                }

                position++;
                return true;
            }

            private static bool TryAdd(decimal left, decimal right, out decimal value)
            {
                if ((right > 0 && left > decimal.MaxValue - right)
                    || (right < 0 && left < decimal.MinValue - right))
                {
                    value = 0;
                    return false;
                }

                value = left + right;
                return true;
            }

            private static bool TrySubtract(decimal left, decimal right, out decimal value)
            {
                if ((right > 0 && left < decimal.MinValue + right)
                    || (right < 0 && left > decimal.MaxValue + right))
                {
                    value = 0;
                    return false;
                }

                value = left - right;
                return true;
            }

            private static bool TryMultiply(decimal left, decimal right, out decimal value)
            {
                if (left == 0 || right == 0)
                {
                    value = 0;
                    return true;
                }

                decimal leftMagnitude = left < 0 ? -left : left;
                decimal rightMagnitude = right < 0 ? -right : right;
                if (leftMagnitude > 1
                    && rightMagnitude > 1
                    && leftMagnitude > decimal.MaxValue / rightMagnitude)
                {
                    value = 0;
                    return false;
                }

                value = left * right;
                return true;
            }

            private static bool TryDivide(decimal left, decimal right, out decimal value)
            {
                if (right == 0)
                {
                    value = 0;
                    return false;
                }

                decimal rightMagnitude = right < 0 ? -right : right;
                decimal leftMagnitude = left < 0 ? -left : left;
                if (rightMagnitude < 1
                    && leftMagnitude > decimal.MaxValue * rightMagnitude)
                {
                    value = 0;
                    return false;
                }

                value = left / right;
                return true;
            }

            private static bool TryRemainder(decimal left, decimal right, out decimal value)
            {
                if (right == 0)
                {
                    value = 0;
                    return false;
                }

                value = left % right;
                return true;
            }

            private void SkipWhiteSpace()
            {
                while (position < formulaText.Length && char.IsWhiteSpace(formulaText[position]))
                {
                    position++;
                }
            }
        }

        private void PercentData(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var s34 = string.Empty;
            var n18 = 0;
            var leftParam = QuestActionInfo.sParam2;
            var leftValNo = ScriptVariableAccess.Resolve(QuestActionInfo, 2, leftParam);
            var n14 = leftValNo >= 0 ? -1 : HUtil32.Str_ToInt(GetLineVariableText(PlayObject, leftParam), -1);
            if (n14 < 0)
            {
                n14 = leftValNo; // 取第一个变量,并传值给n18
                if (n14 >= 0)
                {
                    if (M2Share.IsPlayerPValNo(n14))
                    {
                        n18 = PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)];
                    }
                    else if (HUtil32.RangeInDefined(n14, 100, 199))
                    {
                        n18 = M2Share.g_Config.GlobalVal[n14 - 100];
                    }
                    else if (M2Share.IsPlayerDValNo(n14))
                    {
                        n18 = PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)];
                    }
                    else if (M2Share.IsPlayerMValNo(n14))
                    {
                        n18 = PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)];
                    }
                    else if (M2Share.IsGlobalIValNo(n14))
                    {
                        n18 = M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)];
                    }
                    else if (M2Share.IsPlayerNValNo(n14))
                    {
                        n18 = PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)];
                    }
                    else if (TryGetPrivatePersistentNumberValue(PlayObject, n14, 0, out n18))
                    {
                    }
                    else if (M2Share.IsHighGlobalGValNo(n14))//G变量
                    {
                        n18 = M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)];
                    }
                    else
                    {
                        ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_PERCENT);
                    }
                }
                else
                {
                    ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_PERCENT);
                }
            }
            else
            {
                n18 = n14;
            }
            var n1C = 0;
            var rightParam = QuestActionInfo.sParam3;
            var rightValNo = ScriptVariableAccess.Resolve(QuestActionInfo, 3, rightParam);
            n14 = rightValNo >= 0 ? -1 : HUtil32.Str_ToInt(GetLineVariableText(PlayObject, rightParam), -1);
            if (n14 < 0)
            {
                n14 = rightValNo; // 取第一个变量,并传值给n1C
                if (n14 >= 0)
                {
                    if (M2Share.IsPlayerPValNo(n14))
                    {
                        n1C = PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)];
                    }
                    else if (HUtil32.RangeInDefined(n14, 100, 199))
                    {
                        n1C = M2Share.g_Config.GlobalVal[n14 - 100];
                    }
                    else if (M2Share.IsPlayerDValNo(n14))
                    {
                        n1C = PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)];
                    }
                    else if (M2Share.IsPlayerMValNo(n14))
                    {
                        n1C = PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)];
                    }
                    else if (M2Share.IsGlobalIValNo(n14))
                    {
                        n1C = M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)];
                    }
                    else if (M2Share.IsPlayerNValNo(n14))
                    {
                        n1C = PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)];
                    }
                    else if (TryGetPrivatePersistentNumberValue(PlayObject, n14, 0, out n1C))
                    {
                    }
                    else if (M2Share.IsHighGlobalGValNo(n14))//G变量
                    {
                        n1C = M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)];
                    }
                    else
                    {
                        ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_PERCENT);
                    }
                }
                else
                {
                    // ScriptActionError(PlayObject,'',QuestActionInfo,sSC_PERCENT);
                }
            }
            else
            {
                n1C = n14;
            }
            if (n1C == 0)
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_PERCENT);
                return;
            }
            if (HUtil32.CompareLStr(QuestActionInfo.sParam1, "<$STR(", 6))// 支持字符串变量
            {
                HUtil32.ArrestStringEx(QuestActionInfo.sParam1, '(', ')', ref s34);
                n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 1, s34);
            }
            else
            {
                n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 1, QuestActionInfo.sParam1);
            }
            if (n14 >= 0)
            {
                if (M2Share.IsPlayerPValNo(n14))
                {
                    PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)] = n18 * n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 100, 199))
                {
                    M2Share.g_Config.GlobalVal[n14 - 100] = n18 / n1C * 100;
                    M2Share.SaveGlobalConfig();
                }
                else if (M2Share.IsPlayerDValNo(n14))
                {
                    PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)] = n18 / n1C * 100;
                }
                else if (M2Share.IsPlayerMValNo(n14))
                {
                    PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)] = n18 / n1C * 100;
                }
                else if (M2Share.IsGlobalIValNo(n14))
                {
                    M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)] = n18 / n1C * 100;
                }
                else if (M2Share.IsPlayerNValNo(n14))
                {
                    PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)] = n18 / n1C * 100;
                }
                else if (TrySetPrivatePersistentNumberValue(PlayObject, n14, n18 / n1C * 100))
                {
                }
                else if (M2Share.IsPlayerSValNo(n14))
                {
                    PlayObject.m_sString[M2Share.GetPlayerSValIndex(n14)] = $"{n18 / n1C * 100}%";
                }
                else if (TrySetPrivatePersistentStringValue(PlayObject, n14, $"{n18 / n1C * 100}%"))
                {
                }
                else if (HUtil32.RangeInDefined(n14, 700, 799))
                {
                    M2Share.g_Config.GlobalAVal[n14 - 700] = $"{n18 / n1C * 100}%";
                    M2Share.SaveGlobalConfig();
                }
                else if (M2Share.IsHighGlobalGValNo(n14))//G变量
                {
                    M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)] = n18 / n1C * 100;
                    M2Share.SaveGlobalConfig();
                }
                else if (M2Share.IsHighGlobalAValNo(n14))//A变量
                {
                    M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n14)] = $"{n18 / n1C * 100}%";
                    M2Share.SaveGlobalConfig();
                }
            }
        }

        private void SumData(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var n18 = 0;
            var n14 = 0;
            var s34 = string.Empty;
            var s44 = string.Empty;
            var s48 = string.Empty;
            if (HUtil32.CompareLStr(QuestActionInfo.sParam1, "<$STR(", 6)) //  SUM 支持字符串变量
            {
                HUtil32.ArrestStringEx(QuestActionInfo.sParam1, "(", ")", ref s34);
                n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 1, s34);
            }
            else
            {
                n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 1, QuestActionInfo.sParam1);
            }
            if (n14 >= 0)
            {
                if (M2Share.IsPlayerPValNo(n14))
                {
                    n18 = PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)];
                }
                else if (HUtil32.RangeInDefined(n14, 100, 199))
                {
                    n18 = M2Share.g_Config.GlobalVal[n14 - 100];
                }
                else if (M2Share.IsPlayerDValNo(n14))
                {
                    n18 = PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)];
                }
                else if (M2Share.IsPlayerMValNo(n14))
                {
                    n18 = PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)];
                }
                else if (M2Share.IsGlobalIValNo(n14))
                {
                    n18 = M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)];
                }
                else if (M2Share.IsPlayerNValNo(n14))
                {
                    n18 = PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)];
                }
                else if (M2Share.IsPlayerUValNo(n14) || M2Share.IsPlayerJValNo(n14))
                {
                    TryGetPrivatePersistentNumberValue(PlayObject, n14, 0, out n18);
                }
                else if (M2Share.IsPlayerSValNo(n14))
                {
                    s44 = PlayObject.m_sString[M2Share.GetPlayerSValIndex(n14)];
                }
                else if (TryGetPrivatePersistentStringValue(PlayObject, n14, out s44))
                {
                }
                else if (HUtil32.RangeInDefined(n14, 700, 799))
                {
                    s44 = M2Share.g_Config.GlobalAVal[n14 - 700];
                }
                else if (M2Share.IsHighGlobalGValNo(n14))
                {
                    n18 = M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)];//G变量
                }
                else if (M2Share.IsHighGlobalAValNo(n14))
                {
                    s44 = M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n14)];//A变量
                }
                else
                {
                    ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSUM);
                }
            }
            else
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSUM);
            }
            var n1C = 0;
            if (HUtil32.CompareLStr(QuestActionInfo.sParam2, "<$STR(", 6)) //SUM 支持字符串变量
            {
                HUtil32.ArrestStringEx(QuestActionInfo.sParam2, "(", ")", ref s34);
                n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 2, s34);
            }
            else
            {
                n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 2, QuestActionInfo.sParam2);
            }
            if (n14 >= 0)
            {
                if (M2Share.IsPlayerPValNo(n14))
                {
                    n1C = PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)];
                }
                else if (HUtil32.RangeInDefined(n14, 100, 199))
                {
                    n1C = M2Share.g_Config.GlobalVal[n14 - 100];
                }
                else if (M2Share.IsPlayerDValNo(n14))
                {
                    n1C = PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)];
                }
                else if (M2Share.IsPlayerMValNo(n14))
                {
                    n1C = PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)];
                }
                else if (M2Share.IsGlobalIValNo(n14))
                {
                    n1C = M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)];
                }
                else if (M2Share.IsPlayerNValNo(n14))
                {
                    n1C = PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)];
                }
                else if (M2Share.IsPlayerUValNo(n14) || M2Share.IsPlayerJValNo(n14))
                {
                    TryGetPrivatePersistentNumberValue(PlayObject, n14, 0, out n1C);
                }
                else if (M2Share.IsPlayerSValNo(n14))
                {
                    s48 = PlayObject.m_sString[M2Share.GetPlayerSValIndex(n14)];
                }
                else if (TryGetPrivatePersistentStringValue(PlayObject, n14, out s48))
                {
                }
                else if (HUtil32.RangeInDefined(n14, 700, 799))
                {
                    s48 = M2Share.g_Config.GlobalAVal[n14 - 700];
                }
                else if (M2Share.IsHighGlobalGValNo(n14))
                {
                    n1C = M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)];//G变量
                }
                else if (M2Share.IsHighGlobalAValNo(n14))
                {
                    s48 = M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n14)];//A变量
                }
                else
                {
                    ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSUM);
                }
            }
            if (HUtil32.CompareLStr(QuestActionInfo.sParam1, "<$STR(", 6)) // SUM 支持字符串变量
            {
                HUtil32.ArrestStringEx(QuestActionInfo.sParam1, "(", ")", ref s34);
                n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 1, s34);
            }
            else
            {
                n14 = ScriptVariableAccess.Resolve(QuestActionInfo, 1, QuestActionInfo.sParam1);
            }
            if (n14 >= 0)
            {
                if (M2Share.IsPlayerPValNo(n14))
                {
                    PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n14)] = n18 + n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 100, 199))
                {
                    M2Share.g_Config.GlobalVal[n14 - 100] = n18 + n1C;
                    M2Share.SaveGlobalConfig();
                }
                else if (M2Share.IsPlayerDValNo(n14))
                {
                    PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n14)] = n18 + n1C;
                }
                else if (M2Share.IsPlayerMValNo(n14))
                {
                    PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n14)] = n18 + n1C;
                }
                else if (M2Share.IsGlobalIValNo(n14))
                {
                    M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n14)] = n18 + n1C;
                }
                else if (M2Share.IsPlayerNValNo(n14))
                {
                    PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n14)] = n18 + n1C;
                }
                else if (TrySetPrivatePersistentNumberValue(PlayObject, n14, n18 + n1C))
                {
                }
                else if (M2Share.IsPlayerSValNo(n14))
                {
                    PlayObject.m_sString[M2Share.GetPlayerSValIndex(n14)] = s44 + s48;
                }
                else if (TrySetPrivatePersistentStringValue(PlayObject, n14, s44 + s48))
                {
                }
                else if (HUtil32.RangeInDefined(n14, 700, 799))
                {
                    M2Share.g_Config.GlobalAVal[n14 - 700] = s44 + s48;
                    M2Share.SaveGlobalConfig();
                }
                else if (M2Share.IsHighGlobalGValNo(n14))
                {
                    M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n14)] = n18 + n1C;//G变量
                    M2Share.SaveGlobalConfig();
                }
                else if (M2Share.IsHighGlobalAValNo(n14))
                {
                    M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n14)] = s44 + s48;//A变量
                    M2Share.SaveGlobalConfig();
                }
            }
        }

        private static bool TryGetSlaveDamageVariableValue(TPlayObject PlayObject, string sVariable, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;
            if (PlayObject == null || PlayObject.m_btScriptSlaveDamageContext == 0 || string.IsNullOrWhiteSpace(sVariable))
            {
                return false;
            }

            switch (sVariable.ToUpperInvariant())
            {
                case "$CURSLAVEFULLNAME":
                    sValue = PlayObject.m_ScriptSlaveDamageSlave?.m_sCharName ?? string.Empty;
                    nDataType = 0;
                    return true;
                case "$CURSLAVENAME":
                    sValue = M2Share.FilterShowName(PlayObject.m_ScriptSlaveDamageSlave?.m_sCharName ?? string.Empty);
                    nDataType = 0;
                    return true;
                case "$CURSLAVETARGETNAME":
                    sValue = M2Share.FilterShowName(PlayObject.m_ScriptSlaveDamageTarget?.m_sCharName ?? string.Empty);
                    nDataType = 0;
                    return true;
                case "$DAMAGEVALUE":
                case "$PET.DAMAGEVALUE":
                    nValue = Math.Max(0, PlayObject.m_nScriptSlaveDamageValue);
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                default:
                    return false;
            }
        }

        private sealed class ScriptCurrentItemContext
        {
            public int Position = -1;
            public int MakeIndex;
            public string FallbackName = string.Empty;
            public TUserItem UserItem;
            public bool HasUserShopFields;
            public int Price;
            public string MoneyTypeName = string.Empty;
            public int MoneyTypeValue;
            public int OverlapCount;
        }

        private static bool TryGetHumNewValueScriptVariableValue(TPlayObject PlayObject, string sVariable, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;
            var variableName = (sVariable ?? string.Empty).Trim();
            if (variableName.Length > 2 && variableName[0] == '<' && variableName[^1] == '>')
            {
                variableName = variableName[1..^1].Trim();
            }

            if (!TryGetHumNewValueScriptVariableType(variableName, out var valueType, out var useRawItemValue))
            {
                return false;
            }

            if (PlayObject == null || valueType < 0 || valueType >= TPlayObject.ScriptHumNewValueCount)
            {
                return false;
            }

            nValue = Math.Max(0, useRawItemValue
                ? GetTotalRawHumNewValue(PlayObject, valueType)
                : PlayObject.GetTotalHumNewValue(valueType));
            sValue = nValue.ToString();
            nDataType = 1;
            return true;
        }

        private static bool TryGetHumNewValueScriptVariableType(string variableName, out int valueType, out bool useRawItemValue)
        {
            valueType = -1;
            useRawItemValue = false;
            if (string.IsNullOrWhiteSpace(variableName))
            {
                return false;
            }

            if (variableName.StartsWith("$ELEMENT", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(variableName, "$ELEMENT", StringComparison.OrdinalIgnoreCase))
                {
                    valueType = 0;
                    return true;
                }

                return int.TryParse(variableName["$ELEMENT".Length..], out valueType) && valueType > 0;
            }

            switch (variableName.ToUpperInvariant())
            {
                case "$UNPARALYSISRATE":
                    valueType = 13;
                    useRawItemValue = true;
                    return true;
                case "$UNMAGICSHIELDRATE":
                    valueType = 14;
                    useRawItemValue = true;
                    return true;
                case "$UNREVIVALRATE":
                    valueType = 15;
                    useRawItemValue = true;
                    return true;
                case "$UNPOSIONRATE":
                    valueType = 16;
                    useRawItemValue = true;
                    return true;
                case "$UNTAMMINGRATE":
                    valueType = 17;
                    useRawItemValue = true;
                    return true;
                case "$UNFIRECROSSRATE":
                    valueType = 18;
                    useRawItemValue = true;
                    return true;
                case "$UNFROZENRATE":
                    valueType = 19;
                    useRawItemValue = true;
                    return true;
                case "$UNCOBWEBWINDINGRATE":
                    valueType = 20;
                    useRawItemValue = true;
                    return true;
                default:
                    return false;
            }
        }

        private static int GetTotalRawHumNewValue(TPlayObject PlayObject, int valueType)
        {
            var total = PlayObject.GetScriptHumNewValue(valueType);
            if (PlayObject.m_UseItems == null)
            {
                return total;
            }

            for (var i = 0; i < PlayObject.m_UseItems.Length; i++)
            {
                var userItem = PlayObject.m_UseItems[i];
                if (userItem?.wIndex > 0 && valueType >= 0)
                {
                    total += TPlayObject.GetUserItemNewValue(userItem, valueType);
                }
            }

            return total;
        }

        private static bool TryGetRegMonScriptVariableValue(TPlayObject PlayObject, string sVariable, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;
            var variableName = NormalizeRegMonVariableName(sVariable);
            if (!IsRegMonScriptVariable(variableName))
            {
                return false;
            }

            var hasContext = PlayObject?.m_boRegMonScriptContext == true;
            switch (variableName)
            {
                case SctiptDef.sVAR_REGMONMAP:
                    sValue = hasContext ? PlayObject.m_sRegMonMapName ?? string.Empty : string.Empty;
                    nDataType = 0;
                    return true;
                case SctiptDef.sVAR_REGMONMAPDESC:
                    sValue = hasContext ? PlayObject.m_sRegMonMapDesc ?? string.Empty : string.Empty;
                    nDataType = 0;
                    return true;
                case SctiptDef.sVAR_REGMONNAME:
                    sValue = hasContext ? PlayObject.m_sRegMonName ?? string.Empty : string.Empty;
                    nDataType = 0;
                    return true;
                case SctiptDef.sVAR_REGMONX:
                    nValue = hasContext ? Math.Max(0, PlayObject.m_nRegMonX) : 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_REGMONY:
                    nValue = hasContext ? Math.Max(0, PlayObject.m_nRegMonY) : 0;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                default:
                    return false;
            }
        }

        private static string NormalizeRegMonVariableName(string sVariable)
        {
            var variableName = (sVariable ?? string.Empty).Trim().ToUpperInvariant();
            if (variableName.Length > 2 && variableName[0] == '<' && variableName[^1] == '>')
            {
                variableName = variableName[1..^1].Trim().ToUpperInvariant();
            }

            return variableName;
        }

        private static bool IsRegMonScriptVariable(string variableName)
        {
            return string.Equals(variableName, SctiptDef.sVAR_REGMONMAP, StringComparison.OrdinalIgnoreCase)
                || string.Equals(variableName, SctiptDef.sVAR_REGMONMAPDESC, StringComparison.OrdinalIgnoreCase)
                || string.Equals(variableName, SctiptDef.sVAR_REGMONNAME, StringComparison.OrdinalIgnoreCase)
                || string.Equals(variableName, SctiptDef.sVAR_REGMONX, StringComparison.OrdinalIgnoreCase)
                || string.Equals(variableName, SctiptDef.sVAR_REGMONY, StringComparison.OrdinalIgnoreCase);
        }

        private static bool TryGetCurrentItemScriptVariableValue(TPlayObject PlayObject, string sVariable, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;
            var variableName = NormalizeCurrentItemVariableName(sVariable, out var heroScope);
            if (string.IsNullOrEmpty(variableName) || !IsCurrentItemScriptVariable(variableName))
            {
                return false;
            }

            if (!TryResolveCurrentItemContext(PlayObject, heroScope, out var context))
            {
                if (string.Equals(variableName, SctiptDef.sVAR_G_BAGITEMNAME, StringComparison.OrdinalIgnoreCase)
                    && TryResolveLinkedItemDisplayName(PlayObject, out sValue))
                {
                    nDataType = 0;
                    return true;
                }

                return false;
            }

            switch (variableName)
            {
                case SctiptDef.sVAR_CURITEMNAME:
                    sValue = GetCurrentItemStandardName(context);
                    nDataType = 0;
                    return true;
                case SctiptDef.sVAR_G_CURITEMNAME:
                    sValue = GetCurrentItemDisplayName(context);
                    nDataType = 0;
                    return true;
                case SctiptDef.sVAR_G_USEITEMNAME:
                    sValue = GetCurrentItemDisplayName(context);
                    nDataType = 0;
                    return true;
                case SctiptDef.sVAR_G_BAGITEMNAME:
                    if (TryResolveLinkedItemDisplayName(PlayObject, out var linkedItemName))
                    {
                        sValue = linkedItemName;
                        nDataType = 0;
                        return true;
                    }

                    return false;
                case SctiptDef.sVAR_CURITEMMAKEINDEX:
                    nValue = Math.Max(0, context.MakeIndex);
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_CURITEMPOS:
                    if (context.Position < 0)
                    {
                        return false;
                    }

                    nValue = context.Position;
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_CURITEMMONEYTYPE when context.HasUserShopFields:
                    sValue = context.MoneyTypeName ?? string.Empty;
                    nDataType = 0;
                    return true;
                case SctiptDef.sVAR_CURITEMMONEYTYPEVALUE when context.HasUserShopFields:
                    nValue = Math.Max(0, context.MoneyTypeValue);
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_CURITEMOVERLAPCOUNT when context.HasUserShopFields:
                    nValue = Math.Max(1, context.OverlapCount);
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                case SctiptDef.sVAR_CURITEMPRICES when context.HasUserShopFields:
                    nValue = Math.Max(0, context.Price);
                    sValue = nValue.ToString();
                    nDataType = 1;
                    return true;
                default:
                    return false;
            }
        }

        private static string NormalizeCurrentItemVariableName(string sVariable, out bool heroScope)
        {
            heroScope = false;
            if (string.IsNullOrWhiteSpace(sVariable))
            {
                return string.Empty;
            }

            var variableName = sVariable.Trim().ToUpperInvariant();
            if (variableName.StartsWith("$H.", StringComparison.OrdinalIgnoreCase))
            {
                heroScope = true;
                variableName = "$" + variableName[3..];
            }

            return variableName;
        }

        private static bool IsCurrentItemScriptVariable(string variableName)
        {
            return string.Equals(variableName, SctiptDef.sVAR_CURITEMNAME, StringComparison.OrdinalIgnoreCase)
                || string.Equals(variableName, SctiptDef.sVAR_G_CURITEMNAME, StringComparison.OrdinalIgnoreCase)
                || string.Equals(variableName, SctiptDef.sVAR_G_BAGITEMNAME, StringComparison.OrdinalIgnoreCase)
                || string.Equals(variableName, SctiptDef.sVAR_G_USEITEMNAME, StringComparison.OrdinalIgnoreCase)
                || string.Equals(variableName, SctiptDef.sVAR_CURITEMMAKEINDEX, StringComparison.OrdinalIgnoreCase)
                || string.Equals(variableName, SctiptDef.sVAR_CURITEMPOS, StringComparison.OrdinalIgnoreCase)
                || string.Equals(variableName, SctiptDef.sVAR_CURITEMMONEYTYPE, StringComparison.OrdinalIgnoreCase)
                || string.Equals(variableName, SctiptDef.sVAR_CURITEMMONEYTYPEVALUE, StringComparison.OrdinalIgnoreCase)
                || string.Equals(variableName, SctiptDef.sVAR_CURITEMOVERLAPCOUNT, StringComparison.OrdinalIgnoreCase)
                || string.Equals(variableName, SctiptDef.sVAR_CURITEMPRICES, StringComparison.OrdinalIgnoreCase);
        }

        private static bool TryResolveCurrentItemContext(TPlayObject PlayObject, bool heroScope, out ScriptCurrentItemContext context)
        {
            context = null;
            if (heroScope)
            {
                return TryResolveHeroCurrentItemContext(PlayObject, out context);
            }

            if (TryResolveCurrentItemContextFromObject(PlayObject, out context))
            {
                return true;
            }

            return TryGetScriptAttachedHero(PlayObject, out var hero)
                && TryResolveCurrentItemContextFromObject(hero, out context);
        }

        private static bool TryResolveHeroCurrentItemContext(TPlayObject PlayObject, out ScriptCurrentItemContext context)
        {
            context = null;
            if (PlayObject == null)
            {
                return false;
            }

            if (PlayObject.m_Master is TPlayObject owner
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(owner, PlayObject, out _))
            {
                return TryResolveCurrentItemContextFromObject(PlayObject, out context);
            }

            return TryGetScriptAttachedHero(PlayObject, out var hero)
                && TryResolveCurrentItemContextFromObject(hero, out context);
        }

        private static bool TryResolveCurrentItemContextFromObject(TPlayObject PlayObject, out ScriptCurrentItemContext context)
        {
            context = null;
            if (PlayObject == null)
            {
                return false;
            }

            if (PlayObject.m_boTakeOnItemScriptContext && PlayObject.m_nScriptTakeOnItemSlot >= 0)
            {
                context = CreateCurrentItemContext(
                    PlayObject,
                    PlayObject.m_nScriptTakeOnItemSlot,
                    PlayObject.m_nScriptTakeOnItemMakeIndex,
                    PlayObject.m_sScriptTakeOnItemName);
                return true;
            }

            if (PlayObject.m_boTakeOffItemScriptContext && PlayObject.m_nScriptTakeOffItemSlot >= 0)
            {
                context = CreateCurrentItemContext(
                    PlayObject,
                    PlayObject.m_nScriptTakeOffItemSlot,
                    PlayObject.m_nScriptTakeOffItemMakeIndex,
                    PlayObject.m_sScriptTakeOffItemName);
                return true;
            }

            if (PlayObject.m_boDropItemScriptContext)
            {
                context = CreateCurrentItemContext(
                    PlayObject,
                    PlayObject.m_nScriptDropItemSlot,
                    PlayObject.m_nScriptDropItemMakeIndex,
                    PlayObject.m_sScriptDropItemName);
                return true;
            }

            if (PlayObject.m_boAddBagItemScriptContext)
            {
                context = CreateCurrentItemContext(
                    PlayObject,
                    PlayObject.m_nScriptAddBagItemSlot,
                    PlayObject.m_nScriptAddBagItemMakeIndex,
                    PlayObject.m_sScriptAddBagItemName);
                return true;
            }

            if (PlayObject.m_boUseBeadScriptContext && PlayObject.m_nScriptUseBeadItemMakeIndex > 0)
            {
                context = CreateCurrentItemContext(
                    PlayObject,
                    -1,
                    PlayObject.m_nScriptUseBeadItemMakeIndex,
                    PlayObject.m_sScriptUseBeadItemName);
                return true;
            }

            if (PlayObject.m_boUserShopItemScriptContext && PlayObject.m_ScriptUserShopItem != null)
            {
                context = CreateUserShopCurrentItemContext(PlayObject);
                return true;
            }

            if (PlayObject.m_boStorageItemScriptContext && PlayObject.m_ScriptStorageItem != null)
            {
                context = CreateStorageCurrentItemContext(PlayObject);
                return true;
            }

            if (PlayObject.m_boWeaponBrokenScriptContext && PlayObject.m_ScriptWeaponBrokenItem != null)
            {
                context = CreateWeaponBrokenCurrentItemContext(PlayObject);
                return true;
            }

            if (PlayObject.m_boItemDamageScriptContext && PlayObject.m_ScriptItemDamageItem != null)
            {
                context = CreateItemDamageCurrentItemContext(PlayObject);
                return true;
            }

            if (PlayObject.m_boUpgradeItemScriptContext && PlayObject.m_ScriptUpgradeItem != null)
            {
                context = CreateUpgradeItemCurrentItemContext(PlayObject);
                return true;
            }

            if (PlayObject.m_boWeaponCurseScriptContext && PlayObject.m_ScriptWeaponCurseItem != null)
            {
                context = CreateWeaponCurseCurrentItemContext(PlayObject);
                return true;
            }

            return false;
        }

        private static ScriptCurrentItemContext CreateCurrentItemContext(TPlayObject PlayObject, int position, int makeIndex, string fallbackName)
        {
            return new ScriptCurrentItemContext
            {
                Position = position,
                MakeIndex = makeIndex,
                FallbackName = fallbackName ?? string.Empty,
                UserItem = FindCurrentItemByMakeIndex(PlayObject, makeIndex)
            };
        }

        private static ScriptCurrentItemContext CreateUserShopCurrentItemContext(TPlayObject PlayObject)
        {
            var userItem = PlayObject.m_ScriptUserShopItem;
            return new ScriptCurrentItemContext
            {
                Position = -1,
                MakeIndex = userItem?.MakeIndex ?? 0,
                FallbackName = GetScriptUserItemName(userItem),
                UserItem = userItem,
                HasUserShopFields = true,
                Price = PlayObject.m_nScriptUserShopPrices,
                MoneyTypeName = PlayObject.m_sScriptUserShopMoneyType ?? string.Empty,
                MoneyTypeValue = PlayObject.m_nScriptUserShopMoneyTypeValue,
                OverlapCount = PlayObject.m_nScriptUserShopOverlapCount
            };
        }

        private static ScriptCurrentItemContext CreateStorageCurrentItemContext(TPlayObject PlayObject)
        {
            var userItem = PlayObject.m_ScriptStorageItem;
            return new ScriptCurrentItemContext
            {
                Position = PlayObject.m_nScriptStorageItemSlot,
                MakeIndex = userItem?.MakeIndex ?? Math.Max(0, PlayObject.m_nScriptStorageItemMakeIndex),
                FallbackName = PlayObject.m_sScriptStorageItemName ?? string.Empty,
                UserItem = userItem
            };
        }

        private static ScriptCurrentItemContext CreateWeaponBrokenCurrentItemContext(TPlayObject PlayObject)
        {
            var userItem = PlayObject.m_ScriptWeaponBrokenItem;
            return new ScriptCurrentItemContext
            {
                Position = PlayObject.m_nScriptWeaponBrokenItemSlot,
                MakeIndex = userItem?.MakeIndex ?? Math.Max(0, PlayObject.m_nScriptWeaponBrokenItemMakeIndex),
                FallbackName = PlayObject.m_sScriptWeaponBrokenItemName ?? string.Empty,
                UserItem = userItem
            };
        }

        private static ScriptCurrentItemContext CreateItemDamageCurrentItemContext(TPlayObject PlayObject)
        {
            var userItem = PlayObject.m_ScriptItemDamageItem;
            return new ScriptCurrentItemContext
            {
                Position = PlayObject.m_nScriptItemDamageItemSlot,
                MakeIndex = userItem?.MakeIndex ?? Math.Max(0, PlayObject.m_nScriptItemDamageItemMakeIndex),
                FallbackName = PlayObject.m_sScriptItemDamageItemName ?? string.Empty,
                UserItem = userItem
            };
        }

        private static ScriptCurrentItemContext CreateUpgradeItemCurrentItemContext(TPlayObject PlayObject)
        {
            var userItem = PlayObject.m_ScriptUpgradeItem;
            return new ScriptCurrentItemContext
            {
                Position = PlayObject.m_nScriptUpgradeItemSlot,
                MakeIndex = userItem?.MakeIndex ?? Math.Max(0, PlayObject.m_nScriptUpgradeItemMakeIndex),
                FallbackName = PlayObject.m_sScriptUpgradeItemName ?? string.Empty,
                UserItem = userItem
            };
        }

        private static ScriptCurrentItemContext CreateWeaponCurseCurrentItemContext(TPlayObject PlayObject)
        {
            var userItem = PlayObject.m_ScriptWeaponCurseItem;
            return new ScriptCurrentItemContext
            {
                Position = PlayObject.m_nScriptWeaponCurseItemSlot,
                MakeIndex = userItem?.MakeIndex ?? Math.Max(0, PlayObject.m_nScriptWeaponCurseItemMakeIndex),
                FallbackName = PlayObject.m_sScriptWeaponCurseItemName ?? string.Empty,
                UserItem = userItem
            };
        }

        private static TUserItem FindCurrentItemByMakeIndex(TPlayObject PlayObject, int makeIndex)
        {
            if (PlayObject == null || makeIndex <= 0)
            {
                return null;
            }

            if (PlayObject.m_UseItems != null)
            {
                for (var i = 0; i < PlayObject.m_UseItems.Length; i++)
                {
                    var item = PlayObject.m_UseItems[i];
                    if (item != null && item.MakeIndex == makeIndex)
                    {
                        return item;
                    }
                }
            }

            if (PlayObject.m_ItemList != null)
            {
                for (var i = 0; i < PlayObject.m_ItemList.Count; i++)
                {
                    var item = PlayObject.m_ItemList[i];
                    if (item != null && item.MakeIndex == makeIndex)
                    {
                        return item;
                    }
                }
            }

            return null;
        }

        private static bool TryResolveLinkedItemDisplayName(TPlayObject PlayObject, out string displayName)
        {
            displayName = string.Empty;
            if (PlayObject == null)
            {
                return false;
            }

            var linkedItem = PlayObject.m_DlgUserItem != null && PlayObject.m_DlgUserItem.wIndex > 0
                ? PlayObject.m_DlgUserItem
                : null;

            if (linkedItem == null && PlayObject.m_nCurrItemMakeIndex > 0)
            {
                linkedItem = FindCurrentItemByMakeIndex(PlayObject, PlayObject.m_nCurrItemMakeIndex);
            }

            if (linkedItem == null)
            {
                return false;
            }

            displayName = GetScriptUserItemName(linkedItem);
            return true;
        }

        private static string GetCurrentItemStandardName(ScriptCurrentItemContext context)
        {
            var userItem = context?.UserItem;
            if (userItem == null || userItem.wIndex <= 0 || M2Share.UserEngine == null)
            {
                return context?.FallbackName ?? string.Empty;
            }

            var name = M2Share.UserEngine.GetStdItemName(userItem.wIndex);
            return string.IsNullOrEmpty(name) ? context.FallbackName : name;
        }

        private static string GetCurrentItemDisplayName(ScriptCurrentItemContext context)
        {
            var userItem = context?.UserItem;
            if (userItem == null || userItem.wIndex <= 0 || M2Share.UserEngine == null)
            {
                return context?.FallbackName ?? string.Empty;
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

        private static bool TryGetExpiredItemNameVariableValue(TPlayObject PlayObject, string sVariable, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;
            if (!string.Equals(sVariable, SctiptDef.sVAR_EXPIREDITEMNAME, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            sValue = PlayObject?.m_sScriptExpiredItemName ?? string.Empty;
            nDataType = 0;
            return true;
        }

        private static bool TryGetPickDropItemVariableValue(TPlayObject PlayObject, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;
            if (PlayObject == null)
            {
                return false;
            }

            if (PlayObject.m_boHeroPickupItemScriptContext)
            {
                sValue = PlayObject.m_ScriptHeroPickupMapItem != null
                    ? GetScriptMapItemName(PlayObject.m_ScriptHeroPickupMapItem)
                    : GetScriptUserItemName(PlayObject.m_ScriptHeroPickupUserItem);
                nDataType = 0;
                return true;
            }

            if (PlayObject.m_boPickupItemScriptContext)
            {
                sValue = GetScriptPickupItemName(PlayObject);
                nDataType = 0;
                return true;
            }

            if (PlayObject.m_boDropItemScriptContext)
            {
                sValue = PlayObject.m_sScriptDropItemName ?? string.Empty;
                nDataType = 0;
                return true;
            }

            if (!string.IsNullOrEmpty(PlayObject.m_sScatterItemName))
            {
                sValue = PlayObject.m_sScatterItemName;
                nDataType = 0;
                return true;
            }

            return false;
        }

        private static string GetScriptPickupItemName(TPlayObject PlayObject)
        {
            if (PlayObject?.m_ScriptPickupMapItem != null)
            {
                return GetScriptMapItemName(PlayObject.m_ScriptPickupMapItem);
            }

            return GetScriptUserItemName(GetLastPickupItem(PlayObject));
        }

        private static string GetScriptMapItemName(MapItem mapItem)
        {
            if (mapItem == null)
            {
                return string.Empty;
            }

            return !string.IsNullOrEmpty(mapItem.Name)
                ? mapItem.Name
                : GetScriptUserItemName(mapItem.UserItem);
        }

        private static string GetScriptUserItemName(TUserItem userItem)
        {
            if (userItem == null || userItem.wIndex == 0 || M2Share.UserEngine == null)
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

        private static bool TryGetHeroScriptVariableValue(TPlayObject PlayObject, string sVariable, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;
            if (string.IsNullOrWhiteSpace(sVariable))
            {
                return false;
            }

            if (TryGetHeroGodBlessItemVariableValue(PlayObject, sVariable, out sValue, out nValue, out nDataType))
            {
                return true;
            }

            if (string.Equals(sVariable, SctiptDef.sVAR_H_LOYALPOINT, StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroLoyalPoint(PlayObject, out var loyalPoint))
                {
                    nValue = loyalPoint;
                }
            }
            else if (string.Equals(sVariable, SctiptDef.sVAR_H_PKPOINT, StringComparison.OrdinalIgnoreCase)
                || string.Equals(sVariable, SctiptDef.sVAR_HEROPKPOINT, StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroPkPoint(PlayObject, out var pkPoint))
                {
                    nValue = pkPoint;
                }
            }
            else if (string.Equals(sVariable, SctiptDef.sVAR_H_ANGRYVALUE, StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroAngryValue(PlayObject, out var angryValue, out _))
                {
                    nValue = angryValue;
                }
            }
            else if (string.Equals(sVariable, SctiptDef.sVAR_H_UPGRADECOUNT, StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroUpgradeCount(PlayObject, out var upgradeCount))
                {
                    nValue = upgradeCount;
                }
            }
            else if (string.Equals(sVariable, SctiptDef.sVAR_H_DIRECTION, StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out var snapshot))
                {
                    nValue = hero != null ? hero.m_btDirection : snapshot.btDir;
                }
            }
            else if (string.Equals(sVariable, SctiptDef.sVAR_H_EXP, StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out var snapshot))
                {
                    nValue = Math.Max(0, hero != null ? hero.m_Abil?.Exp ?? 0 : snapshot.Abil?.Exp ?? 0);
                }
            }
            else if (string.Equals(sVariable, SctiptDef.sVAR_H_MPC, StringComparison.OrdinalIgnoreCase)
                || string.Equals(sVariable, SctiptDef.sVAR_H_MAXMPC, StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out var snapshot))
                {
                    var ability = hero != null ? hero.m_WAbil ?? hero.m_Abil : snapshot?.WAbil ?? snapshot?.Abil;
                    nValue = string.Equals(sVariable, SctiptDef.sVAR_H_MPC, StringComparison.OrdinalIgnoreCase)
                        ? ability?.MP ?? 0
                        : ability?.MaxMP ?? 0;
                }
            }
            else if (string.Equals(sVariable, "$H.GETEXP", StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out _) && hero != null)
                {
                    nValue = Math.Max(0, hero.m_nLastGetExp);
                }
            }
            else if (string.Equals(sVariable, SctiptDef.sVAR_H_LEARNMAGICID, StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out _) && hero != null)
                {
                    nValue = Math.Max(0, hero.m_nLastScriptLearnMagicId);
                }
            }
            else if (string.Equals(sVariable, SctiptDef.sVAR_H_CURSLAVENAME, StringComparison.OrdinalIgnoreCase))
            {
                sValue = TryGetHeroSlaveDamageVariableValue(PlayObject, out var heroSlaveName)
                    ? heroSlaveName
                    : string.Empty;
                nDataType = 0;
                return true;
            }
            else if (string.Equals(sVariable, "$HEROKILLER", StringComparison.OrdinalIgnoreCase))
            {
                sValue = TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out _) && hero != null
                    ? GetHumanKillerName(hero, requireDeath: true)
                    : "未知";
                nDataType = 0;
                return true;
            }
            else if (string.Equals(sVariable, SctiptDef.sVAR_H_MAP, StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out var snapshot))
                {
                    sValue = hero != null
                        ? hero.m_PEnvir?.sMapName ?? hero.m_sMapName ?? string.Empty
                        : snapshot.sMapName ?? string.Empty;
                }

                nDataType = 0;
                return true;
            }
            else if (string.Equals(sVariable, "$H.MAPTITLE", StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out var snapshot))
                {
                    sValue = hero != null ? GetMapTitleText(hero) : snapshot.sMapName ?? string.Empty;
                }

                nDataType = 0;
                return true;
            }
            else if (string.Equals(sVariable, "$H.SCATTERITEMNAME", StringComparison.OrdinalIgnoreCase))
            {
                sValue = TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out _) && hero != null
                    ? hero.m_sScatterItemName ?? string.Empty
                    : string.Empty;
                nDataType = 0;
                return true;
            }
            else if (string.Equals(sVariable, SctiptDef.sVAR_H_EXPIREDITEMNAME, StringComparison.OrdinalIgnoreCase))
            {
                sValue = TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out _) && hero != null
                    ? hero.m_sScriptExpiredItemName ?? string.Empty
                    : string.Empty;
                nDataType = 0;
                return true;
            }
            else if (string.Equals(sVariable, "$H.SCATTERITEMX", StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out _) && hero != null)
                {
                    nValue = hero.m_nScatterItemX;
                }
            }
            else if (string.Equals(sVariable, "$H.SCATTERITEMY", StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out _) && hero != null)
                {
                    nValue = hero.m_nScatterItemY;
                }
            }
            else if (string.Equals(sVariable, SctiptDef.sVAR_H_JOB, StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroJob(PlayObject, out var job))
                {
                    nValue = job;
                }
            }
            else if (string.Equals(sVariable, SctiptDef.sVAR_H_X, StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out var snapshot))
                {
                    nValue = hero != null ? hero.m_nCurrX : snapshot.wCurrX;
                }
            }
            else if (string.Equals(sVariable, SctiptDef.sVAR_H_Y, StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out var snapshot))
                {
                    nValue = hero != null ? hero.m_nCurrY : snapshot.wCurrY;
                }
            }
            else if (string.Equals(sVariable, "$H.CURRRTARGETNAME", StringComparison.OrdinalIgnoreCase))
            {
                sValue = TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out _)
                    && hero != null
                    ? GetCurrentTargetName(hero)
                    : "未知";
                nDataType = 0;
                return true;
            }
            else if (string.Equals(sVariable, "$H.CURTARGETMASTERNAME", StringComparison.OrdinalIgnoreCase))
            {
                sValue = TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out _)
                    && hero != null
                    ? GetCurrentTargetMasterName(hero)
                    : string.Empty;
                nDataType = 0;
                return true;
            }
            else if (string.Equals(sVariable, "$H.CURRRUSEMAGICID", StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out _) && hero != null)
                {
                    nValue = hero.m_nCurrUseMagicId;
                }
            }
            else if (string.Equals(sVariable, "$H.KILLMONNAME", StringComparison.OrdinalIgnoreCase)
                || string.Equals(sVariable, "$H.KILLMONNAMEEX", StringComparison.OrdinalIgnoreCase))
            {
                sValue = TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out _) && hero != null
                    ? hero.LastKillMonName ?? string.Empty
                    : string.Empty;
                nDataType = 0;
                return true;
            }
            else if (TryGetHeroAttackMonsterVariableValue(PlayObject, sVariable, out sValue, out nValue, out nDataType))
            {
                return true;
            }
            else if (string.Equals(sVariable, "$H.POWERRATE", StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out var snapshot))
                {
                    nValue = hero != null ? hero.m_nPowerRate : GetHeroSnapshotPowerRate(snapshot, false);
                }
            }
            else if (string.Equals(sVariable, "$H.POWERRATETIME", StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out var snapshot))
                {
                    nValue = hero != null ? hero.m_dwPowerRateTime : GetHeroSnapshotPowerRate(snapshot, true);
                }
            }
            else if (string.Equals(sVariable, "$H.ATTACKMONPOWERRATE", StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out var snapshot))
                {
                    nValue = hero != null ? hero.m_nAttackMonPowerRate : GetHeroSnapshotAttackMonPowerRate(snapshot, false);
                }
            }
            else if (string.Equals(sVariable, "$H.ATTACKMONPOWERRATETIME", StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out var snapshot))
                {
                    nValue = hero != null ? hero.m_dwAttackMonPowerRateTime : GetHeroSnapshotAttackMonPowerRate(snapshot, true);
                }
            }
            else if (string.Equals(sVariable, "$H.COMBATPOWER", StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out var snapshot))
                {
                    nValue = hero != null
                        ? GetScriptCombatPower(hero.m_WAbil ?? hero.m_Abil, hero.m_btReLevel)
                        : GetScriptCombatPower(snapshot?.WAbil ?? snapshot?.Abil, 0);
                }
            }
            else if (string.Equals(sVariable, "$H.RELEVEL", StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out _) && hero != null)
                {
                    nValue = hero.m_btReLevel;
                }
            }
            else if (string.Equals(sVariable, "$H.LUCK", StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out _) && hero != null)
                {
                    nValue = hero.m_nLuck;
                }
            }
            else if (string.Equals(sVariable, SctiptDef.sVAR_H_ARC, StringComparison.OrdinalIgnoreCase)
                || string.Equals(sVariable, SctiptDef.sVAR_H_MAXARC, StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out _) && hero != null)
                {
                    nValue = hero.m_btHitPoint;
                }
            }
            else if (string.Equals(sVariable, SctiptDef.sVAR_H_ASC, StringComparison.OrdinalIgnoreCase)
                || string.Equals(sVariable, SctiptDef.sVAR_H_MAXASC, StringComparison.OrdinalIgnoreCase))
            {
                if (TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out _) && hero != null)
                {
                    nValue = hero.m_btSpeedPoint;
                }
            }
            else if (string.Equals(sVariable, "$H.G_DRESS", StringComparison.OrdinalIgnoreCase))
            {
                sValue = TryResolveHeroUseItemDisplayName(PlayObject, Grobal2.U_DRESS, out var displayName) ? displayName : string.Empty;
                nDataType = 0;
                return true;
            }
            else
            {
                return false;
            }

            sValue = nValue.ToString();
            nDataType = 1;
            return true;
        }

        private static bool TryGetHeroGodBlessItemVariableValue(TPlayObject PlayObject, string sVariable, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;

            if (!TryParseGodBlessItemVariable(sVariable, "$H.GODBLESSITEM", "$H.FASHION_GODBLESSITEM", out var fashion, out var slot))
            {
                return false;
            }

            sValue = TryResolveHeroGodBlessItemDisplayName(PlayObject, fashion, slot, out var displayName)
                ? displayName
                : string.Empty;
            nDataType = 0;
            return true;
        }

        private static bool TryGetHeroSlaveDamageVariableValue(TPlayObject PlayObject, out string slaveName)
        {
            slaveName = string.Empty;
            if (PlayObject == null
                || PlayObject.m_btScriptSlaveDamageContext == 0
                || PlayObject.m_ScriptSlaveDamageHero == null
                || PlayObject.m_ScriptSlaveDamageSlave == null
                || !ReferenceEquals(PlayObject.m_ScriptSlaveDamageSlave.m_Master, PlayObject.m_ScriptSlaveDamageHero))
            {
                return false;
            }

            if (!LimitedHeroSnapshots.TryGetAttachedPlayerHero(PlayObject, PlayObject.m_ScriptSlaveDamageHero, out var hero)
                || !ReferenceEquals(hero, PlayObject.m_ScriptSlaveDamageHero))
            {
                return false;
            }

            slaveName = M2Share.FilterShowName(PlayObject.m_ScriptSlaveDamageSlave.m_sCharName ?? string.Empty);
            return true;
        }

        private static bool TryGetHeroAttackMonsterVariableValue(TPlayObject PlayObject, string sVariable, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;

            const string prefix = "$H.ATTACKMONSTER_";
            if (string.IsNullOrWhiteSpace(sVariable) || !sVariable.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var target = TryResolveHeroRuntimeOrSnapshot(PlayObject, out var hero, out _) && hero != null
                ? GetCurrentAttackMonsterObject(hero)
                : null;
            var memberName = sVariable[prefix.Length..];
            switch (memberName.ToUpperInvariant())
            {
                case "NAME":
                    sValue = M2Share.FilterShowName(target?.m_sCharName ?? "未知");
                    nDataType = 0;
                    return true;
                case "NAMEEX":
                    sValue = target?.m_sCharName ?? "未知";
                    nDataType = 0;
                    return true;
                case "HP":
                case "HPEX":
                    nValue = target?.m_WAbil?.HP ?? target?.m_Abil?.HP ?? 0;
                    break;
                case "MAXHP":
                case "MAXHPEX":
                    nValue = target?.m_WAbil?.MaxHP ?? target?.m_Abil?.MaxHP ?? 0;
                    break;
                case "X":
                case "XEX":
                    nValue = target?.m_nCurrX ?? 0;
                    break;
                case "Y":
                case "YEX":
                    nValue = target?.m_nCurrY ?? 0;
                    break;
                default:
                    return false;
            }

            sValue = nValue.ToString();
            nDataType = 1;
            return true;
        }

        private static bool TryGetHumanCloneCountVariableValue(TPlayObject PlayObject, string sVariable, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;
            if (!string.Equals(sVariable, "$HUMCLONECOUNT", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            nValue = CountLivingHumanClones(PlayObject);
            sValue = nValue.ToString();
            nDataType = 1;
            return true;
        }

        private static int CountLivingHumanClones(TPlayObject PlayObject)
        {
            if (PlayObject?.m_SlaveList == null)
            {
                return 0;
            }

            var count = 0;
            for (var i = 0; i < PlayObject.m_SlaveList.Count; i++)
            {
                var slave = PlayObject.m_SlaveList[i];
                if (slave == null
                    || slave.m_boDeath
                    || slave.m_boGhost
                    || !ReferenceEquals(slave.m_Master, PlayObject)
                    || (slave is not TPlayCloneObject && slave.m_btRaceServer != Grobal2.RC_PLAYCLONE))
                {
                    continue;
                }

                count++;
            }

            return count;
        }

        private static bool TryResolveHeroRuntimeOrSnapshot(TPlayObject PlayObject, out TPlayObject hero, out TLimitedHeroData snapshot)
        {
            hero = null;
            snapshot = null;
            if (PlayObject == null)
            {
                return false;
            }

            if (PlayObject.m_Master is TPlayObject owner
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(owner, PlayObject, out _))
            {
                hero = PlayObject;
                return true;
            }

            if (TryGetScriptAttachedHero(PlayObject, out hero))
            {
                return true;
            }

            snapshot = LimitedHeroSnapshots.GetRecallSnapshot(PlayObject);
            return snapshot != null;
        }

        private static int GetHeroSnapshotPowerRate(TLimitedHeroData snapshot, bool time)
        {
            var state = ScriptCommandStateCodec.Decode(snapshot?.sScriptCommandState);
            if (!state.PowerRateSaveRemainingTime)
            {
                return 0;
            }

            return time ? state.SavedPowerRateTime : state.SavedPowerRate;
        }

        private static int GetHeroSnapshotAttackMonPowerRate(TLimitedHeroData snapshot, bool time)
        {
            var state = ScriptCommandStateCodec.Decode(snapshot?.sScriptCommandState);
            if (!state.AttackMonPowerRateSaveRemainingTime)
            {
                return 0;
            }

            return time ? state.SavedAttackMonPowerRateTime : state.SavedAttackMonPowerRate;
        }

        private static int GetScriptCombatPower(TAbility ability, int reLevel)
        {
            if (ability == null)
            {
                return 0;
            }

            var attack = HUtil32.LoWord(ability.DC) + HUtil32.HiWord(ability.DC);
            var magic = HUtil32.LoWord(ability.MC) + HUtil32.HiWord(ability.MC);
            var tao = HUtil32.LoWord(ability.SC) + HUtil32.HiWord(ability.SC);
            var defense = HUtil32.LoWord(ability.AC) + HUtil32.HiWord(ability.AC)
                + HUtil32.LoWord(ability.MAC) + HUtil32.HiWord(ability.MAC);
            var score = Math.Max(0, reLevel) * 10_000_000L
                + ability.Level * 100_000L
                + ability.MaxHP * 5L
                + ability.MaxMP * 3L
                + (attack + magic + tao) * 1_000L
                + defense * 500L;
            return (int)Math.Clamp(score, 0, int.MaxValue);
        }

        private static bool TryResolveHeroUseItemDisplayName(TPlayObject PlayObject, int slot, out string displayName)
        {
            displayName = string.Empty;
            if (PlayObject == null)
            {
                return false;
            }

            if (PlayObject.m_Master is TPlayObject owner
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(owner, PlayObject, out _))
            {
                displayName = GetUseItemDisplayName(PlayObject.m_UseItems, slot);
                return true;
            }

            if (TryGetScriptAttachedHero(PlayObject, out var hero))
            {
                displayName = GetUseItemDisplayName(hero.m_UseItems, slot);
                return true;
            }

            var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(PlayObject);
            if (snapshot == null)
            {
                return false;
            }

            displayName = GetUseItemDisplayName(snapshot.HumItems, slot);
            return true;
        }

        private static bool TryResolveHeroGodBlessItemDisplayName(TPlayObject PlayObject, bool fashion, int slot, out string displayName)
        {
            displayName = string.Empty;
            if (PlayObject == null)
            {
                return false;
            }

            if (PlayObject.m_Master is TPlayObject owner
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(owner, PlayObject, out _))
            {
                displayName = GetUseItemDisplayName(PlayObject.GetScriptGodBlessItems(fashion), slot);
                return true;
            }

            if (TryGetScriptAttachedHero(PlayObject, out var hero))
            {
                displayName = GetUseItemDisplayName(hero.GetScriptGodBlessItems(fashion), slot);
                return true;
            }

            var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(PlayObject);
            if (snapshot == null)
            {
                return false;
            }

            displayName = GetUseItemDisplayName(fashion ? snapshot.FashionGodBlessItems : snapshot.GodBlessItems, slot);
            return true;
        }

        private bool GetMovDataHumanInfoValue(TPlayObject PlayObject, string sVariable, ref string sValue, ref int nValue, ref int nDataType)
        {
            string s10 = string.Empty;
            string sVarValue2 = string.Empty;
            int nSecond;
            TDynamicVar DynamicVar;
            sValue = "";
            nValue = -1;
            nDataType = -1;
            var result = false;
            if (sVariable == "")
            {
                return result;
            }
            var sMsg = sVariable;
            if (!TryExtractQuestFlagVariableName(sMsg, out s10))
            {
                HUtil32.ArrestStringEx(sMsg, "<", ">", ref s10);
            }
            if (s10 == "")
            {
                return result;
            }
            sVariable = s10;
            if (TryGetConstScriptVariableValue(sVariable, out sValue, out nValue, out nDataType))
            {
                return true;
            }
            if (TryGetReferenceVariableValue(PlayObject, sVariable, out sValue, out nValue, out nDataType))
            {
                return true;
            }
            if (TryGetCurrentItemScriptVariableValue(PlayObject, sVariable, out sValue, out nValue, out nDataType))
            {
                return true;
            }
            if (TryGetRegMonScriptVariableValue(PlayObject, sVariable, out sValue, out nValue, out nDataType))
            {
                return true;
            }
            if (TryGetExpiredItemNameVariableValue(PlayObject, sVariable, out sValue, out nValue, out nDataType))
            {
                return true;
            }
            if (TryGetSlaveDamageVariableValue(PlayObject, sVariable, out sValue, out nValue, out nDataType))
            {
                return true;
            }
            if (TryGetDialogItemScriptVariableValue(PlayObject, sVariable, out sValue, out nValue, out nDataType))
            {
                return true;
            }
            if (TryGetHumNewValueScriptVariableValue(PlayObject, sVariable, out sValue, out nValue, out nDataType))
            {
                return true;
            }
            //全局信息
            if (TryGetUpgradeCountScriptVariableValue(PlayObject, sVariable, out sValue, out nValue, out nDataType))
            {
                return true;
            }
            if (TryGetHumanCloneCountVariableValue(PlayObject, sVariable, out sValue, out nValue, out nDataType))
            {
                return true;
            }
            if (TryGetHeroScriptVariableValue(PlayObject, sVariable, out sValue, out nValue, out nDataType))
            {
                return true;
            }
            if (TryGetScriptNumberUnitVariableValue(PlayObject, sVariable, out sValue))
            {
                nValue = HUtil32.Str_ToInt(sValue, 0);
                nDataType = 0;
                return true;
            }
            if (TryGetScriptUiVariableValue(PlayObject, sVariable, out sValue, out nValue, out nDataType))
            {
                return true;
            }
            if (string.Equals(sVariable, SctiptDef.sVAR_HELMET, StringComparison.OrdinalIgnoreCase)
                || string.Equals(sVariable, SctiptDef.sVAR_HAT, StringComparison.OrdinalIgnoreCase))
            {
                sValue = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_HELMET].wIndex);
                nDataType = 0;
                result = true;
                return result;
            }
            if (string.Equals(sVariable, "$ARCHERFEE", StringComparison.OrdinalIgnoreCase))
            {
                nValue = M2Share.g_Config.nHireArcherPrice;
                nDataType = 1;
                result = true;
                return result;
            }
            if (string.Equals(sVariable, "$BUILDGUILDFEE", StringComparison.OrdinalIgnoreCase))
            {
                nValue = M2Share.g_Config.nBuildGuildPrice;
                nDataType = 1;
                result = true;
                return result;
            }
            if (string.Equals(sVariable, "$GUILDWARFEE", StringComparison.OrdinalIgnoreCase))
            {
                nValue = M2Share.g_Config.nGuildWarPrice;
                nDataType = 1;
                result = true;
                return result;
            }
            if (string.Equals(sVariable, "$REPAIRDOORGOLD", StringComparison.OrdinalIgnoreCase))
            {
                nValue = M2Share.g_Config.nRepairDoorPrice;
                nDataType = 1;
                result = true;
                return result;
            }
            if (string.Equals(sVariable, "$REPAIRWALLGOLD", StringComparison.OrdinalIgnoreCase))
            {
                nValue = M2Share.g_Config.nRepairWallPrice;
                nDataType = 1;
                result = true;
                return result;
            }
            if (string.Equals(sVariable, "$REQUESTBUILDGUILDITEM", StringComparison.OrdinalIgnoreCase))
            {
                sValue = M2Share.g_Config.sWomaHorn;
                nDataType = 0;
                result = true;
                return result;
            }
            if (string.Equals(sVariable, "$REQUESTCASTLEWARDAY", StringComparison.OrdinalIgnoreCase))
            {
                nValue = M2Share.g_Config.nStartCastleWarDays;
                nDataType = 1;
                result = true;
                return result;
            }
            if (string.Equals(sVariable, "$PHONE", StringComparison.OrdinalIgnoreCase))
            {
                sValue = M2Share.g_Config.sPhone;
                nDataType = 0;
                result = true;
                return result;
            }
            if (string.Equals(sVariable, "$QUERYYBDEALLOG", StringComparison.OrdinalIgnoreCase))
            {
                sValue = PlayObject.SelectSellDate();
                nDataType = 0;
                result = true;
                return result;
            }
            if (string.Equals(sVariable, "$CASTLEDOORSTATE", StringComparison.OrdinalIgnoreCase))
            {
                sValue = GetCastleDoorStateText(m_Castle);
                nDataType = 0;
                result = true;
                return result;
            }
            if (string.Equals(sVariable, "$CASTLEGETDAYS", StringComparison.OrdinalIgnoreCase))
            {
                if (m_Castle != null)
                {
                    nValue = HUtil32.GetDayCount(DateTime.Now, m_Castle.ChangeDate);
                    nDataType = 1;
                }
                else
                {
                    sValue = GetCastleGetDaysText(m_Castle);
                    nDataType = 0;
                }
                result = true;
                return result;
            }
            if (string.Equals(sVariable, "$CASTLEGOLD", StringComparison.OrdinalIgnoreCase))
            {
                if (m_Castle != null)
                {
                    nValue = m_Castle.TotalGold;
                    nDataType = 1;
                }
                else
                {
                    sValue = GetCastleGoldText(m_Castle);
                    nDataType = 0;
                }
                result = true;
                return result;
            }
            if (string.Equals(sVariable, "$TODAYINCOME", StringComparison.OrdinalIgnoreCase))
            {
                if (m_Castle != null)
                {
                    nValue = m_Castle.TodayIncome;
                    nDataType = 1;
                }
                else
                {
                    sValue = "????";
                    nDataType = 0;
                }
                result = true;
                return result;
            }
            if (string.Equals(sVariable, "$CASTLENAME", StringComparison.OrdinalIgnoreCase))
            {
                sValue = GetCastleNameText(m_Castle);
                nDataType = 0;
                result = true;
                return result;
            }
            if (string.Equals(sVariable, "$OWNERGUILD", StringComparison.OrdinalIgnoreCase))
            {
                sValue = GetCastleOwnerGuildText(m_Castle);
                nDataType = 0;
                result = true;
                return result;
            }
            if (string.Equals(sVariable, "$LORD", StringComparison.OrdinalIgnoreCase))
            {
                sValue = GetCastleLordText(m_Castle);
                nDataType = 0;
                result = true;
                return result;
            }
            if (string.Equals(sVariable, "$CASTLEWARDATE", StringComparison.OrdinalIgnoreCase))
            {
                sValue = GetCastleWarDateText(GetCastleWarDateContext());
                nDataType = 0;
                result = true;
                return result;
            }
            if (string.Equals(sVariable, "$CASTLEWARLASTDATE", StringComparison.OrdinalIgnoreCase))
            {
                sValue = GetCastleWarLastDateText(m_Castle);
                nDataType = 0;
                result = true;
                return result;
            }
            if (string.Equals(sVariable, "$LISTOFWAR", StringComparison.OrdinalIgnoreCase))
            {
                sValue = GetCastleListOfWarText(m_Castle);
                nDataType = 0;
                result = true;
                return result;
            }
            switch (sVariable)
            {
                case "$SERVERNAME":
                    sValue = M2Share.g_Config.sServerName;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$SERVERIP":
                    sValue = M2Share.g_Config.sServerIPaddr;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$WEBSITE":
                    sValue = M2Share.g_Config.sWebSite;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$BBSSITE":
                    sValue = M2Share.g_Config.sBbsSite;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$CLIENTDOWNLOAD":
                    sValue = M2Share.g_Config.sClientDownload;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$QQ":
                    sValue = M2Share.g_Config.sQQ;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$PHONE":
                    sValue = M2Share.g_Config.sPhone;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$BANKACCOUNT0":
                    sValue = M2Share.g_Config.sBankAccount0;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$BANKACCOUNT1":
                    sValue = M2Share.g_Config.sBankAccount1;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$BANKACCOUNT2":
                    sValue = M2Share.g_Config.sBankAccount2;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$BANKACCOUNT3":
                    sValue = M2Share.g_Config.sBankAccount3;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$BANKACCOUNT4":
                    sValue = M2Share.g_Config.sBankAccount4;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$BANKACCOUNT5":
                    sValue = M2Share.g_Config.sBankAccount5;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$BANKACCOUNT6":
                    sValue = M2Share.g_Config.sBankAccount6;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$BANKACCOUNT7":
                    sValue = M2Share.g_Config.sBankAccount7;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$BANKACCOUNT8":
                    sValue = M2Share.g_Config.sBankAccount8;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$BANKACCOUNT9":
                    sValue = M2Share.g_Config.sBankAccount9;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$GAMEGOLDNAME":
                    sValue = M2Share.g_Config.sGameGoldName;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$GAMEPOINTNAME":
                    sValue = M2Share.g_Config.sGamePointName;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$USERCOUNT":
                    sValue = (M2Share.UserEngine.PlayObjectCount).ToString();
                    nDataType = 0;
                    result = true;
                    return result;
                case "$MACRUNTIME":
                    // (24 * 60 * 60 * 1000)
                    sValue = (HUtil32.GetTickCount() / 86400000).ToString();
                    nDataType = 0;
                    result = true;
                    return result;
                case "$SERVERRUNTIME":
                    nSecond = (HUtil32.GetTickCount() - M2Share.g_dwStartTick) / 1000;
                    //wHour = nSecond / 3600;
                    //wMinute = (nSecond / 60) % 60;
                    //wSecond = nSecond % 60;
                    //sValue = string.Format("%d:%d:%d", new short[] { wHour, wMinute, wSecond });
                    nDataType = 0;
                    result = true;
                    return result;
                case "$DATETIME":
                    //sValue = FormatDateTime("dddddd,dddd,hh:mm:nn", DateTime.Now);
                    sValue = FormatScriptDateTime(DateTime.Now);
                    nDataType = 0;
                    result = true;
                    return result;
                case "$DATE":
                    sValue = DateTime.Now.ToString("yyyy-MM-dd");
                    nDataType = 0;
                    result = true;
                    return result;
                case "$TIME":
                    sValue = DateTime.Now.ToString("HH:mm:ss");
                    nDataType = 0;
                    result = true;
                    return result;
                case "$YEAR":
                    sValue = DateTime.Now.ToString("yyyy");
                    nDataType = 0;
                    result = true;
                    return result;
                case "$MONTH":
                    sValue = DateTime.Now.ToString("MM");
                    nDataType = 0;
                    result = true;
                    return result;
                case "$DAY":
                    sValue = DateTime.Now.ToString("dd");
                    nDataType = 0;
                    result = true;
                    return result;
                case "$CASTLEWARDATE":
                    {
                        // 申请攻城的日期
                        if (m_Castle == null)
                        {
                            m_Castle = M2Share.CastleManager.GetCastle(0);
                        }
                        if (m_Castle != null)
                        {
                            if (!m_Castle.IsUnderWar)
                            {
                                sValue = m_Castle.GetWarDate();
                                if (sValue != "")
                                {
                                    sMsg = ReplaceVariableText(sMsg, "<$CASTLEWARDATE>", sValue);
                                }
                                else
                                {
                                    sMsg = "暂时没有行会攻城！！！\\ \\<返回/@main>";
                                }
                            }
                            else
                            {
                                sMsg = "现正在攻城中！！！\\ \\<返回/@main>";
                            }
                        }
                        else
                        {
                            sValue = "????";
                        }
                        nDataType = 0;
                        result = true;
                        return result;
                    }
                case "$USERNAME":// 个人信息
                    sValue = PlayObject.m_sCharName;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$KILLER":// 杀人者变量 
                    {
                        if (PlayObject.m_boDeath && (PlayObject.m_LastHiter != null))
                        {
                            sValue = PlayObject.m_LastHiter.m_sCharName;
                        }
                        else
                        {
                            sValue = "未知";
                        }
                        nDataType = 0;
                        result = true;
                        return result;
                    }
                case SctiptDef.sVAR_HUMKILLER:
                case "$HumKiller":
                    {
                        sValue = GetHumanKillerName(PlayObject, requireDeath: true);
                        nDataType = 0;
                        result = true;
                        return result;
                    }
                case "$MONKILLER":// 杀人的怪物变量 
                    {
                        if (PlayObject.m_boDeath
                            && (PlayObject.m_LastHiter != null)
                            && (PlayObject.m_LastHiter.m_btRaceServer != Grobal2.RC_PLAYOBJECT))
                        {
                            sValue = PlayObject.m_LastHiter.m_sCharName;
                        }
                        else
                        {
                            sValue = "未知";
                        }
                        nDataType = 0;
                        result = true;
                        return result;
                    }
                case "$USERALLNAME":// 全名 
                    sValue = PlayObject.GetShowName();
                    nDataType = 0;
                    result = true;
                    return result;
                case "$SFNAME":// 师傅名 
                    sValue = PlayObject.m_sMasterName;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$STATSERVERTIME":// 显示M2启动时间
                                       // sValue = FormatDateTime("dddddd,dddd,hh:mm:nn", M2Share.g_dwRunStartTick);
                    nDataType = 0;
                    result = true;
                    return result;
                case "$RUNDATETIME":// 开区间隔时间 显示为XX小时。
                                    // IntDays = MinutesBetween(DateTime.Now, M2Share.g_dwDiyStartTick);
                                    //sValue = (IntDays / 60).ToString();
                    nDataType = 0;
                    result = true;
                    return result;
                case "$RANDOMNO":// 随机值变量
                    nValue = (new System.Random(Int32.MaxValue)).Next();
                    nDataType = 1;
                    result = true;
                    return result;
                case "$USERID":// 登录账号
                    sValue = PlayObject.m_sUserID;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$IPADDR":// 登录IP
                    sValue = PlayObject.m_sIPaddr;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$X": // 人物X坐标
                    nValue = GetHeroPickupContextActor(PlayObject)?.m_nCurrX ?? PlayObject.m_nCurrX;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$Y": // 人物Y坐标
                    nValue = GetHeroPickupContextActor(PlayObject)?.m_nCurrY ?? PlayObject.m_nCurrY;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$MAP":
                    {
                        var mapActor = GetHeroPickupContextActor(PlayObject) ?? PlayObject;
                        sValue = mapActor.m_PEnvir?.sMapName ?? mapActor.m_sMapName ?? string.Empty;
                    }
                    nDataType = 0;
                    result = true;
                    return result;
                case "$GUILDNAME":
                    {
                        if (PlayObject.m_MyGuild != null)
                        {
                            sValue = PlayObject.m_MyGuild.sGuildName;
                        }
                        else
                        {
                            sValue = "无";
                        }
                        nDataType = 0;
                        result = true;
                        return result;
                    }
                case "$RANKNAME":
                    sValue = PlayObject.m_sGuildRankName;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$RELEVEL":
                    nValue = PlayObject.m_btReLevel;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$LEVEL":
                    nValue = PlayObject.m_Abil.Level;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$HP":
                    nValue = PlayObject.m_WAbil.HP;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$MAXHP":
                    nValue = PlayObject.m_WAbil.MaxHP;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$MP":
                    nValue = PlayObject.m_WAbil.MP;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$MAXMP":
                    nValue = PlayObject.m_WAbil.MaxMP;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$AC":
                    nValue = HUtil32.LoWord(PlayObject.m_WAbil.AC);
                    nDataType = 1;
                    result = true;
                    return result;
                case "$MAXAC":
                    nValue = HUtil32.HiWord(PlayObject.m_WAbil.AC);
                    nDataType = 1;
                    result = true;
                    return result;
                case "$MAC":
                    nValue = HUtil32.LoWord(PlayObject.m_WAbil.MAC);
                    nDataType = 1;
                    result = true;
                    return result;
                case "$MAXMAC":
                    nValue = HUtil32.HiWord(PlayObject.m_WAbil.MAC);
                    nDataType = 1;
                    result = true;
                    return result;
                case "$DC":
                    nValue = HUtil32.LoWord(PlayObject.m_WAbil.DC);
                    nDataType = 1;
                    result = true;
                    return result;
                case "$MAXDC":
                    nValue = HUtil32.HiWord(PlayObject.m_WAbil.DC);
                    nDataType = 1;
                    result = true;
                    return result;
                case "$MC":
                    nValue = HUtil32.LoWord(PlayObject.m_WAbil.MC);
                    nDataType = 1;
                    result = true;
                    return result;
                case "$MAXMC":
                    nValue = HUtil32.HiWord(PlayObject.m_WAbil.MC);
                    nDataType = 1;
                    result = true;
                    return result;
                case "$SC":
                    nValue = HUtil32.LoWord(PlayObject.m_WAbil.SC);
                    nDataType = 1;
                    result = true;
                    return result;
                case "$MAXSC":
                    nValue = HUtil32.HiWord(PlayObject.m_WAbil.SC);
                    nDataType = 1;
                    result = true;
                    return result;
                case "$EXP":
                    nValue = PlayObject.m_Abil.Exp;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$MAXEXP":
                    nValue = PlayObject.m_Abil.MaxExp;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$PKPOINT":
                    nValue = PlayObject.m_nPkPoint;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$CREDITPOINT":
                    nValue = PlayObject.m_btCreditPoint;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$HW":
                    nValue = PlayObject.m_WAbil.HandWeight;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$MAXHW":
                    nValue = PlayObject.m_WAbil.MaxHandWeight;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$BW":
                    nValue = PlayObject.m_WAbil.Weight;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$MAXBW":
                    nValue = PlayObject.m_WAbil.MaxWeight;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$ADDMAXBW":
                case "$AddMaxBW":
                case "$addmaxbw":
                    nValue = PlayObject.m_nAddMaxBagWeight;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$WW":
                    nValue = PlayObject.m_WAbil.WearWeight;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$MAXWW":
                    nValue = PlayObject.m_WAbil.MaxWearWeight;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$GOLDCOUNT":
                    nValue = PlayObject.m_nGold;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$GOLDCOUNTX":
                    nValue = PlayObject.m_nGoldMax;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$GAMEGOLD":
                    nValue = PlayObject.m_nGameGold;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$DEALGOLDPLAY":
                case "$161":
                    sValue = GetDealGoldPlayerName(PlayObject);
                    nDataType = 0;
                    result = true;
                    return result;
                case "$GAMEPOINT":
                case "$GAMEGOLDEX":
                    nValue = PlayObject.m_nGamePoint;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$HUNGER":
                    nValue = PlayObject.GetMyStatus();
                    nDataType = 1;
                    result = true;
                    return result;
                case "$LOGINTIME":
                    sValue = (PlayObject.m_dLogonTime).ToString();
                    nDataType = 0;
                    result = true;
                    return result;
                case "$LOGINLONG":
                    nValue = (HUtil32.GetTickCount() - PlayObject.m_dwLogonTick) / 60000;
                    nDataType = 1;
                    result = true;
                    return result;
                case "$DRESS":
                    sValue = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_DRESS].wIndex);
                    nDataType = 0;
                    result = true;
                    return result;
                case "$WEAPON":
                    sValue = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_WEAPON].wIndex);
                    nDataType = 0;
                    result = true;
                    return result;
                case "$RIGHTHAND":
                    sValue = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_RIGHTHAND].wIndex);
                    nDataType = 0;
                    result = true;
                    return result;
                case "$NECKLACE":
                    sValue = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_NECKLACE].wIndex);
                    nDataType = 0;
                    result = true;
                    return result;
                case "$RING_R":
                    sValue = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_RINGR].wIndex);
                    nDataType = 0;
                    result = true;
                    return result;
                case "$RING_L":
                    sValue = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_RINGL].wIndex);
                    nDataType = 0;
                    result = true;
                    return result;
                case "$ARMRING_R":
                    sValue = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_ARMRINGR].wIndex);
                    nDataType = 0;
                    result = true;
                    return result;
                case "$ARMRING_L":
                    sValue = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_ARMRINGL].wIndex);
                    nDataType = 0;
                    result = true;
                    return result;
                case "$BUJUK":
                    sValue = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_BUJUK].wIndex);
                    nDataType = 0;
                    result = true;
                    return result;
                case "$BELT":
                    sValue = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_BELT].wIndex);
                    nDataType = 0;
                    result = true;
                    return result;
                case "$BOOTS":
                    sValue = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_BOOTS].wIndex);
                    nDataType = 0;
                    result = true;
                    return result;
                case "$CHARM":
                    sValue = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_CHARM].wIndex);
                    nDataType = 0;
                    result = true;
                    return result;
                case "$IPLOCAL":
                    sValue = PlayObject.m_sIPLocal;
                    nDataType = 0;
                    result = true;
                    return result;
                case "$GUILDBUILDPOINT":
                    {
                        if (PlayObject.m_MyGuild != null)
                        {
                            nValue = PlayObject.m_MyGuild.BuildPoint;
                            nDataType = 1;
                        }
                        else
                        {
                            sValue = "无";
                            nDataType = 0;
                        }
                        result = true;
                        return result;
                    }
                case "$GUILDAURAEPOINT":
                    {
                        if (PlayObject.m_MyGuild != null)
                        {
                            nValue = PlayObject.m_MyGuild.Aurae;
                            nDataType = 1;
                        }
                        else
                        {
                            sValue = "无";
                            nDataType = 0;
                        }
                        result = true;
                        return result;
                    }
                case "$GUILDSTABILITYPOINT":
                    {
                        if (PlayObject.m_MyGuild != null)
                        {
                            nValue = PlayObject.m_MyGuild.Stability;
                            nDataType = 1;
                        }
                        else
                        {
                            sValue = "无";
                            nDataType = 0;
                        }
                        result = true;
                        return result;
                    }
                case "$GUILDFLOURISHPOINT":
                    {
                        if (PlayObject.m_MyGuild != null)
                        {
                            nValue = PlayObject.m_MyGuild.Flourishing;
                            nDataType = 1;
                        }
                        else
                        {
                            sValue = "无";
                            nDataType = 0;
                        }
                        result = true;
                        return result;
                    }
            }
            if (HUtil32.CompareLStr(sVariable, "$GLOBAL", 6))//  全局变量
            {
                HUtil32.ArrestStringEx(sVariable, "(", ")", ref sVarValue2);
                if (M2Share.g_DynamicVarList.TryGetValue(sVarValue2, out DynamicVar))
                {
                    switch (DynamicVar.VarType)
                    {
                        case VarType.Integer:
                            nValue = DynamicVar.nInternet;
                            nDataType = 1;
                            result = true;
                            return result;
                        case VarType.String:
                            sValue = DynamicVar.sString;
                            nDataType = 0;
                            result = true;
                            return result;
                    }
                }
            }
            if (HUtil32.CompareLStr(sVariable, "$HUMAN", 6))//  人物变量
            {
                HUtil32.ArrestStringEx(sVariable, "(", ")", ref sVarValue2);
                if (PlayObject.m_DynamicVarList.TryGetValue(sVarValue2, out DynamicVar))
                {
                    switch (DynamicVar.VarType)
                    {
                        case VarType.Integer:
                            nValue = DynamicVar.nInternet;
                            nDataType = 1;
                            result = true;
                            return result;
                        case VarType.String:
                            sValue = DynamicVar.sString;
                            nDataType = 0;
                            result = true;
                            return result;
                    }
                }
            }
            if (HUtil32.CompareLStr(sVariable, "$ACCOUNT", 8)) //  人物变量
            {
                HUtil32.ArrestStringEx(sVariable, "(", ")", ref sVarValue2);
                if (PlayObject.m_DynamicVarList.TryGetValue(sVarValue2, out DynamicVar))
                {
                    switch (DynamicVar.VarType)
                    {
                        case VarType.Integer:
                            nValue = DynamicVar.nInternet;
                            nDataType = 1;
                            result = true;
                            return result;
                        case VarType.String:
                            sValue = DynamicVar.sString;
                            nDataType = 0;
                            result = true;
                            return result;
                    }
                }
            }
            return result;
        }

        private static bool TryResolveNamedScriptVariable(string sVarName, out char varKind, out string varKey)
        {
            if (ScriptVariableLookupCache.TryGetNamedVariable(sVarName, out var cached))
            {
                varKind = cached.Kind;
                varKey = cached.Key;
                return cached.Success;
            }

            var success = TryResolveNamedScriptVariableCore(sVarName, out varKind, out varKey);
            ScriptVariableLookupCache.SetNamedVariable(
                sVarName,
                new NamedScriptVariablePlan(success, varKind, varKey));
            return success;
        }

        private static bool TryResolveNamedScriptVariableCore(string sVarName, out char varKind, out string varKey)
        {
            varKind = '\0';
            varKey = string.Empty;
            var name = (sVarName ?? string.Empty).Trim();
            if (name.StartsWith("<", StringComparison.Ordinal) && name.EndsWith(">", StringComparison.Ordinal))
            {
                name = name[1..^1].Trim();
            }

            if (name.StartsWith("$STR(", StringComparison.OrdinalIgnoreCase) && name.EndsWith(")", StringComparison.Ordinal))
            {
                name = name[5..^1].Trim();
            }

            if (name.Length <= 2 || name[1] != '$')
            {
                return false;
            }

            var kind = char.ToUpperInvariant(name[0]);
            if (kind != 'S' && kind != 'N')
            {
                return false;
            }

            var dynamicName = name[2..].Trim();
            if (string.IsNullOrWhiteSpace(dynamicName))
            {
                return false;
            }

            varKind = kind;
            varKey = kind + "$" + dynamicName;
            return true;
        }

        private static bool TryGetNamedScriptVariableValue(TPlayObject PlayObject, string sVarName, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;
            if (TryGetScriptListVariableValue(PlayObject, sVarName, out sValue))
            {
                nValue = HUtil32.Str_ToInt(sValue, 0);
                nDataType = 0;
                return true;
            }

            if (PlayObject == null || !TryResolveNamedScriptVariable(sVarName, out var varKind, out var varKey))
            {
                return false;
            }

            if (PlayObject.m_DynamicVarList != null && PlayObject.m_DynamicVarList.TryGetValue(varKey, out var dynamicVar))
            {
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

            nDataType = varKind == 'N' ? 1 : 0;
            return true;
        }

        private static bool SetNamedScriptVariableValue(TPlayObject PlayObject, string sVarName, string sValue, int nValue, int nDataType)
        {
            if (PlayObject == null || !TryResolveNamedScriptVariable(sVarName, out var varKind, out var varKey))
            {
                return false;
            }

            PlayObject.m_DynamicVarList ??= new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);
            if (!PlayObject.m_DynamicVarList.TryGetValue(varKey, out var dynamicVar))
            {
                dynamicVar = new TDynamicVar
                {
                    sName = varKey
                };
                PlayObject.m_DynamicVarList[varKey] = dynamicVar;
            }

            if (varKind == 'N')
            {
                var value = nDataType == 0 ? HUtil32.Str_ToInt(sValue, nValue) : nValue;
                dynamicVar.VarType = VarType.Integer;
                dynamicVar.nInternet = value;
                dynamicVar.sString = value.ToString();
                return true;
            }

            dynamicVar.VarType = VarType.String;
            dynamicVar.sString = nDataType == 1 ? nValue.ToString() : (sValue ?? string.Empty);
            dynamicVar.nInternet = HUtil32.Str_ToInt(dynamicVar.sString, nValue);
            return true;
        }

        private static bool TryResolveScriptListVariable(string sVarName, out string listKey, out int? itemIndex)
        {
            listKey = string.Empty;
            itemIndex = null;
            var name = NormalizeScriptVariableTargetName(sVarName);
            if (name.Length <= 2 || !name.StartsWith("L$", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var listName = name[2..].Trim();
            if (listName.EndsWith("]", StringComparison.Ordinal))
            {
                var bracketIndex = listName.LastIndexOf('[', listName.Length - 1);
                if (bracketIndex < 0)
                {
                    return false;
                }

                var indexText = listName[(bracketIndex + 1)..^1].Trim();
                if (!int.TryParse(indexText, out var index))
                {
                    return false;
                }

                itemIndex = index;
                listName = listName[..bracketIndex].Trim();
            }

            if (string.IsNullOrWhiteSpace(listName))
            {
                return false;
            }

            listKey = "L$" + listName;
            return true;
        }

        private static bool TryGetScriptListVariableValue(TPlayObject PlayObject, string sVarName, out string value)
        {
            value = string.Empty;
            if (!TryResolveScriptListVariable(sVarName, out var listKey, out var itemIndex))
            {
                return false;
            }

            if (PlayObject?.m_ScriptListVars == null
                || !PlayObject.m_ScriptListVars.TryGetValue(listKey, out var list)
                || list == null)
            {
                value = itemIndex.HasValue ? string.Empty : "[]";
                return true;
            }

            if (!itemIndex.HasValue)
            {
                value = "[" + string.Join(",", list) + "]";
                return true;
            }

            var index = itemIndex.Value < 0 ? list.Count + itemIndex.Value : itemIndex.Value;
            value = index >= 0 && index < list.Count ? list[index] ?? string.Empty : string.Empty;
            return true;
        }

        private static List<string> EnsureScriptListVariable(TPlayObject PlayObject, string listKey)
        {
            PlayObject.m_ScriptListVars ??= new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            if (!PlayObject.m_ScriptListVars.TryGetValue(listKey, out var list) || list == null)
            {
                list = new List<string>();
                PlayObject.m_ScriptListVars[listKey] = list;
            }

            return list;
        }

        private static bool SetScriptListVariableValue(TPlayObject PlayObject, string sVarName, string value)
        {
            if (PlayObject == null
                || !TryResolveScriptListVariable(sVarName, out var listKey, out var itemIndex)
                || !itemIndex.HasValue)
            {
                return false;
            }

            var list = EnsureScriptListVariable(PlayObject, listKey);
            var index = itemIndex.Value < 0 ? list.Count + itemIndex.Value : itemIndex.Value;
            if (index < 0)
            {
                return false;
            }

            while (list.Count <= index)
            {
                list.Add(string.Empty);
            }

            list[index] = value ?? string.Empty;
            return true;
        }

        private static bool TryResolveScriptDictVariable(string sVarName, out string dictKey)
        {
            dictKey = string.Empty;
            var name = NormalizeScriptVariableTargetName(sVarName);
            if (name.Length <= 2 || !name.StartsWith("D$", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var dictName = name[2..].Trim();
            if (string.IsNullOrWhiteSpace(dictName))
            {
                return false;
            }

            dictKey = "D$" + dictName;
            return true;
        }

        private bool SetMovDataValNameValue(TPlayObject PlayObject, string sVarName, string sValue, int nValue, int nDataType, TQuestActionInfo variableInfo = null, int variableParameterIndex = 0)
        {
            bool result = false;
            int n100;
            if (variableInfo == null || !ScriptVariableAccess.TryResolvePrepared(variableInfo, variableParameterIndex, sVarName, out n100))
            {
                var listValue = nDataType == 1 ? nValue.ToString() : (sValue ?? string.Empty);
                if (SetScriptListVariableValue(PlayObject, sVarName, listValue))
                {
                    return true;
                }

                if (SetNamedScriptVariableValue(PlayObject, sVarName, sValue, nValue, nDataType))
                {
                    return true;
                }

                n100 = variableInfo == null
                    ? M2Share.GetValNameNo(sVarName)
                    : ScriptVariableAccess.Resolve(variableInfo, variableParameterIndex, sVarName);
            }
            if (n100 >= 0)
            {
                switch (nDataType)
                {
                    case 1:
                        if (M2Share.IsPlayerPValNo(n100))
                        {
                            PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n100)] = nValue;
                            result = true;
                        }
                        else if (HUtil32.RangeInDefined(n100, 100, 199))
                        {
                            M2Share.g_Config.GlobalVal[n100 - 100] = nValue;
                            M2Share.SaveGlobalConfig();
                            result = true;
                        }
                        else if (M2Share.IsPlayerDValNo(n100))
                        {
                            PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n100)] = nValue;
                            result = true;
                        }
                        else if (M2Share.IsPlayerMValNo(n100))
                        {
                            PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n100)] = nValue;
                            result = true;
                        }
                        else if (M2Share.IsGlobalIValNo(n100))
                        {
                            M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n100)] = nValue;
                            result = true;
                        }
                        else if (M2Share.IsPlayerNValNo(n100))
                        {
                            PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n100)] = nValue;
                            result = true;
                        }
                        else if (M2Share.IsPlayerSValNo(n100))
                        {
                            PlayObject.m_sString[M2Share.GetPlayerSValIndex(n100)] = (nValue).ToString();
                            result = true;
                        }
                        else if (M2Share.IsPlayerTValNo(n100))
                        {
                            result = PlayObject.SetScriptPersistentStringVariable(M2Share.GetPlayerTValIndex(n100), nValue.ToString());
                        }
                        else if (M2Share.IsPlayerUValNo(n100))
                        {
                            result = PlayObject.SetScriptPersistentIntegerVariable(M2Share.GetPlayerUValIndex(n100), nValue);
                        }
                        else if (M2Share.IsPlayerJValNo(n100))
                        {
                            result = PlayObject.SetScriptDailyPersistentIntegerVariable(M2Share.GetPlayerJValIndex(n100), nValue);
                        }
                        else if (M2Share.IsPlayerZValNo(n100))
                        {
                            result = PlayObject.SetScriptDailyPersistentStringVariable(M2Share.GetPlayerZValIndex(n100), nValue.ToString());
                        }
                        else if (HUtil32.RangeInDefined(n100, 700, 799))
                        {
                            M2Share.g_Config.GlobalAVal[n100 - 700] = (nValue).ToString();
                            M2Share.SaveGlobalConfig();
                            result = true;
                        }
                        else if (M2Share.IsHighGlobalGValNo(n100)) // G变量
                        {
                            M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n100)] = nValue;
                            M2Share.SaveGlobalConfig();
                            result = true;
                        }
                        else if (M2Share.IsHighGlobalAValNo(n100)) // A变量
                        {
                            M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n100)] = (nValue).ToString();
                            M2Share.SaveGlobalConfig();
                            result = true;
                        }
                        else
                        {
                            result = false;
                        }
                        break;
                    case 0:
                        if (M2Share.IsPlayerPValNo(n100))
                        {
                            PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n100)] = HUtil32.Str_ToInt(sValue, 0);
                            result = true;
                        }
                        else if (HUtil32.RangeInDefined(n100, 100, 199))
                        {
                            M2Share.g_Config.GlobalVal[n100 - 100] = HUtil32.Str_ToInt(sValue, 0);
                            M2Share.SaveGlobalConfig();
                            result = true;
                        }
                        else if (M2Share.IsPlayerDValNo(n100))
                        {
                            PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n100)] = HUtil32.Str_ToInt(sValue, 0);
                            result = true;
                        }
                        else if (M2Share.IsPlayerMValNo(n100))
                        {
                            PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n100)] = HUtil32.Str_ToInt(sValue, 0);
                            result = true;
                        }
                        else if (M2Share.IsGlobalIValNo(n100))
                        {
                            M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n100)] = HUtil32.Str_ToInt(sValue, 0);
                            result = true;
                        }
                        else if (M2Share.IsPlayerNValNo(n100))
                        {
                            PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n100)] = HUtil32.Str_ToInt(sValue, 0);
                            result = true;
                        }
                        else if (M2Share.IsPlayerSValNo(n100))
                        {
                            PlayObject.m_sString[M2Share.GetPlayerSValIndex(n100)] = sValue;
                            result = true;
                        }
                        else if (M2Share.IsPlayerTValNo(n100))
                        {
                            result = PlayObject.SetScriptPersistentStringVariable(M2Share.GetPlayerTValIndex(n100), sValue);
                        }
                        else if (M2Share.IsPlayerUValNo(n100))
                        {
                            result = PlayObject.SetScriptPersistentIntegerVariable(M2Share.GetPlayerUValIndex(n100), HUtil32.Str_ToInt(sValue, 0));
                        }
                        else if (M2Share.IsPlayerJValNo(n100))
                        {
                            result = PlayObject.SetScriptDailyPersistentIntegerVariable(M2Share.GetPlayerJValIndex(n100), HUtil32.Str_ToInt(sValue, 0));
                        }
                        else if (M2Share.IsPlayerZValNo(n100))
                        {
                            result = PlayObject.SetScriptDailyPersistentStringVariable(M2Share.GetPlayerZValIndex(n100), sValue);
                        }
                        else if (HUtil32.RangeInDefined(n100, 700, 799))
                        {
                            M2Share.g_Config.GlobalAVal[n100 - 700] = sValue;
                            M2Share.SaveGlobalConfig();
                            result = true;
                        }
                        else if (M2Share.IsHighGlobalGValNo(n100)) // G变量
                        {
                            M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n100)] = HUtil32.Str_ToInt(sValue, 0);
                            M2Share.SaveGlobalConfig();
                            result = true;
                        }
                        else if (M2Share.IsHighGlobalAValNo(n100)) // A变量
                        {
                            M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n100)] = sValue;
                            M2Share.SaveGlobalConfig();
                            result = true;
                        }
                        else
                        {
                            result = false;
                        }
                        break;
                    case 3:
                        if (M2Share.IsPlayerPValNo(n100))
                        {
                            PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n100)] = nValue;
                            result = true;
                        }
                        else if (HUtil32.RangeInDefined(n100, 100, 199))
                        {
                            M2Share.g_Config.GlobalVal[n100 - 100] = nValue;
                            M2Share.SaveGlobalConfig();
                            result = true;
                        }
                        else if (M2Share.IsPlayerDValNo(n100))
                        {
                            PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n100)] = nValue;
                            result = true;
                        }
                        else if (M2Share.IsPlayerMValNo(n100))
                        {
                            PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n100)] = nValue;
                            result = true;
                        }
                        else if (M2Share.IsGlobalIValNo(n100))
                        {
                            M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n100)] = nValue;
                            result = true;
                        }
                        else if (M2Share.IsPlayerNValNo(n100))
                        {
                            PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n100)] = nValue;
                            result = true;
                        }
                        else if (M2Share.IsPlayerSValNo(n100))
                        {
                            PlayObject.m_sString[M2Share.GetPlayerSValIndex(n100)] = sValue;
                            result = true;
                        }
                        else if (M2Share.IsPlayerTValNo(n100))
                        {
                            result = PlayObject.SetScriptPersistentStringVariable(M2Share.GetPlayerTValIndex(n100), sValue);
                        }
                        else if (M2Share.IsPlayerUValNo(n100))
                        {
                            result = PlayObject.SetScriptPersistentIntegerVariable(M2Share.GetPlayerUValIndex(n100), nValue);
                        }
                        else if (M2Share.IsPlayerJValNo(n100))
                        {
                            result = PlayObject.SetScriptDailyPersistentIntegerVariable(M2Share.GetPlayerJValIndex(n100), nValue);
                        }
                        else if (M2Share.IsPlayerZValNo(n100))
                        {
                            result = PlayObject.SetScriptDailyPersistentStringVariable(M2Share.GetPlayerZValIndex(n100), sValue);
                        }
                        else if (HUtil32.RangeInDefined(n100, 700, 799))
                        {
                            M2Share.g_Config.GlobalAVal[n100 - 700] = sValue;
                            M2Share.SaveGlobalConfig();
                            result = true;
                        }
                        else if (M2Share.IsHighGlobalGValNo(n100)) // G变量
                        {
                            M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n100)] = nValue;
                            M2Share.SaveGlobalConfig();
                            result = true;
                        }
                        else if (M2Share.IsHighGlobalAValNo(n100)) // A变量
                        {
                            M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n100)] = sValue;
                            M2Share.SaveGlobalConfig();
                            result = true;
                        }
                        else
                        {
                            result = false;
                        }
                        break;
                }
            }
            else
            {
                result = false;
            }
            return result;
        }

        private bool GetMovDataValNameValue(TPlayObject PlayObject, string sVarName, ref string sValue, ref int nValue, ref int nDataType, TQuestActionInfo variableInfo = null, int variableParameterIndex = 0)
        {
            bool result = false;
            nValue = -1;
            sValue = "";
            nDataType = -1;
            int n100;
            if (variableInfo == null || !ScriptVariableAccess.TryResolvePrepared(variableInfo, variableParameterIndex, sVarName, out n100))
            {
                if (TryGetNamedScriptVariableValue(PlayObject, sVarName, out sValue, out nValue, out nDataType))
                {
                    return true;
                }

                n100 = variableInfo == null
                    ? M2Share.GetValNameNo(sVarName)
                    : ScriptVariableAccess.Resolve(variableInfo, variableParameterIndex, sVarName);
            }
            if (n100 >= 0)
            {
                if (M2Share.IsPlayerPValNo(n100))
                {
                    nValue = PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n100)];
                    nDataType = 1;
                    result = true;
                }
                else if (HUtil32.RangeInDefined(n100, 100, 199))
                {
                    nValue = M2Share.g_Config.GlobalVal[n100 - 100];
                    nDataType = 1;
                    result = true;
                }
                else if (M2Share.IsPlayerDValNo(n100))
                {
                    nValue = PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n100)];
                    nDataType = 1;
                    result = true;
                }
                else if (M2Share.IsPlayerMValNo(n100))
                {
                    nValue = PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n100)];
                    nDataType = 1;
                    result = true;
                }
                else if (M2Share.IsGlobalIValNo(n100))
                {
                    nValue = M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n100)];
                    nDataType = 1;
                    result = true;
                }
                else if (M2Share.IsPlayerNValNo(n100))
                {
                    nValue = PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n100)];
                    nDataType = 1;
                    result = true;
                }
                else if (M2Share.IsPlayerSValNo(n100))
                {
                    sValue = PlayObject.m_sString[M2Share.GetPlayerSValIndex(n100)];
                    nDataType = 0;
                    result = true;
                }
                else if (M2Share.IsPlayerTValNo(n100))
                {
                    sValue = PlayObject.GetScriptPersistentStringVariable(M2Share.GetPlayerTValIndex(n100));
                    nDataType = 0;
                    result = true;
                }
                else if (M2Share.IsPlayerUValNo(n100))
                {
                    nValue = PlayObject.GetScriptPersistentIntegerVariable(M2Share.GetPlayerUValIndex(n100));
                    nDataType = 1;
                    result = true;
                }
                else if (M2Share.IsPlayerJValNo(n100))
                {
                    nValue = PlayObject.GetScriptDailyPersistentIntegerVariable(M2Share.GetPlayerJValIndex(n100));
                    nDataType = 1;
                    result = true;
                }
                else if (M2Share.IsPlayerZValNo(n100))
                {
                    sValue = PlayObject.GetScriptDailyPersistentStringVariable(M2Share.GetPlayerZValIndex(n100));
                    nDataType = 0;
                    result = true;
                }
                else if (HUtil32.RangeInDefined(n100, 700, 799))
                {
                    sValue = M2Share.g_Config.GlobalAVal[n100 - 700];
                    nDataType = 0;
                    result = true;
                }
                else if (M2Share.IsHighGlobalGValNo(n100))//G变量
                {
                    nValue = M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n100)];
                    nDataType = 1;
                    result = true;
                }
                else if (M2Share.IsHighGlobalAValNo(n100))//A变量
                {
                    sValue = M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n100)];
                    nDataType = 0;
                    result = true;
                }
            }
            else
            {
                result = false;
            }
            return result;
        }

        private bool GetMovDataDynamicVarValue(TPlayObject PlayObject, string sVarType, string sVarName, ref string sValue, ref int nValue, ref int nDataType)
        {
            TDynamicVar DynamicVar;
            string sName = string.Empty;
            sValue = "";
            nValue = -1;
            nDataType = -1;
            Dictionary<string, TDynamicVar> DynamicVarList = GetDynamicVarList(PlayObject, sVarType, ref sName);
            if (DynamicVarList == null)
            {
                return false;
            }
            if (DynamicVarList.TryGetValue(sVarName, out DynamicVar))
            {
                switch (DynamicVar.VarType)
                {
                    case VarType.Integer:
                        nValue = DynamicVar.nInternet;
                        nDataType = 1;
                        break;
                    case VarType.String:
                        sValue = DynamicVar.sString;
                        nDataType = 0;
                        break;
                }
                return true;
            }
            return false;
        }

        private bool SetMovDataDynamicVarValue(TPlayObject PlayObject, string sVarType, string sVarName, string sValue, int nValue, int nDataType)
        {
            TDynamicVar DynamicVar;
            string sName = string.Empty;
            bool boVarFound = false;
            Dictionary<string, TDynamicVar> DynamicVarList = GetDynamicVarList(PlayObject, sVarType, ref sName);
            if (DynamicVarList == null)
            {
                return false;
            }
            if (DynamicVarList.TryGetValue(sVarName, out DynamicVar))
            {
                if (nDataType == 1)
                {
                    switch (DynamicVar.VarType)
                    {
                        case VarType.Integer:
                            DynamicVar.nInternet = nValue;
                            boVarFound = true;
                            break;
                    }
                }
                else
                {
                    switch (DynamicVar.VarType)
                    {
                        case VarType.String:
                            DynamicVar.sString = sValue;
                            boVarFound = true;
                            break;
                    }
                }
            }
            return boVarFound;
        }

        private int GetMovDataType(TQuestActionInfo QuestActionInfo)
        {
            string sParam1 = string.Empty;
            string sParam2 = string.Empty;
            string sParam3 = string.Empty;
            int result = -1;
            if (HUtil32.CompareLStr(QuestActionInfo.sParam1, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(QuestActionInfo.sParam1, "(", ")", ref sParam1);
            }
            else
            {
                sParam1 = QuestActionInfo.sParam1;
            }
            if (HUtil32.CompareLStr(QuestActionInfo.sParam2, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(QuestActionInfo.sParam2, "(", ")", ref sParam2);
            }
            else
            {
                sParam2 = QuestActionInfo.sParam2;
            }
            if (HUtil32.CompareLStr(QuestActionInfo.sParam3, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(QuestActionInfo.sParam3, "(", ")", ref sParam3);
            }
            else
            {
                sParam3 = QuestActionInfo.sParam3;
            }
            if (HUtil32.IsVarNumber(sParam1))
            {
                if ((sParam3 != "") && (sParam3[0] == '<') && (sParam3[sParam3.Length - 1] == '>'))
                {
                    result = 0;
                }
                else if ((sParam3 != "") && HUtil32.IsStringNumber(sParam3))
                {
                    result = 2;
                }
                else if ((sParam3 != "") && IsMovValueName(QuestActionInfo, 3, sParam3))
                {
                    result = 1;
                }
                else
                {
                    result = 3;
                }
                return result;
            }
            if (IsMovValueName(QuestActionInfo, 1, sParam1))
            {
                if ((sParam2 != "") && (sParam2[0] == '<') && (sParam2[sParam2.Length - 1] == '>'))
                {
                    result = 4;
                }
                else if ((sParam2 != "") && HUtil32.IsVarNumber(sParam2))
                {
                    result = 6;
                }
                else if ((sParam2 != "") && IsMovValueName(QuestActionInfo, 2, sParam2))
                {
                    result = 5;
                }
                else
                {
                    result = 7;
                }
                return result;
            }
            return result;
        }

    }
}
