using System;
using SystemModule;

namespace GameSvr
{
    public partial class NormNpc
    {
        private bool ActionOfChangeWeaponAtom(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveChangeWeaponAtomArgs(
                    PlayObject,
                    QuestActionInfo,
                    out var selectorArg,
                    out var atomType,
                    out var method,
                    out var changeValue,
                    out var magicType))
            {
                ScriptActionError(PlayObject, string.Empty, QuestActionInfo, M2Share.sSC_CHANGEWEAPONATOM);
                return false;
            }

            if (!TryGetWeaponAtomTarget(PlayObject, selectorArg, out var userItem, out var useItemIndex))
            {
                ScriptActionError(PlayObject, "未找到可写入元素的武器", QuestActionInfo, M2Share.sSC_CHANGEWEAPONATOM);
                return false;
            }

            var nextPower = CalculateChangedItemValue(userItem.WeaponAtomPower, method, changeValue);
            var atomPower = (byte)ClampChangedItemValue(nextPower, byte.MaxValue);
            if (atomType == 0 || atomPower == 0)
            {
                userItem.WeaponAtomType = 0;
                userItem.WeaponAtomPower = 0;
                userItem.WeaponMagicType = 0;
            }
            else
            {
                userItem.WeaponAtomType = atomType;
                userItem.WeaponAtomPower = atomPower;
                userItem.WeaponMagicType = magicType == 0 ? atomType : magicType;
            }

            PlayObject.SendUpdateItem(userItem);
            if (useItemIndex >= 0)
            {
                RefreshUseItemsAfterScriptChange(PlayObject, useItemIndex == Grobal2.U_WEAPON);
            }

            return true;
        }

        private bool ConditionOfCheckWeaponAtom(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var argCount = GetWeaponAtomConditionArgCount(QuestConditionInfo);
            if (!TryResolveWeaponAtomConditionArgs(
                    PlayObject,
                    QuestConditionInfo,
                    argCount,
                    out var selectorArg,
                    out var expectedAtomType,
                    out var compareMethod,
                    out var compareValue))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKWEAPONATOM);
                return false;
            }

            if (!TryGetWeaponAtomTarget(PlayObject, selectorArg, out var userItem, out _))
            {
                return false;
            }

            if (expectedAtomType.HasValue)
            {
                if (expectedAtomType.Value == 0)
                {
                    return !HasWeaponAtom(userItem);
                }

                if (!HasWeaponAtom(userItem) || userItem.WeaponAtomType != expectedAtomType.Value)
                {
                    return false;
                }
            }
            else if (!HasWeaponAtom(userItem) && string.IsNullOrWhiteSpace(compareMethod))
            {
                return false;
            }

            return string.IsNullOrWhiteSpace(compareMethod)
                || CompareScriptValue(userItem.WeaponAtomPower, compareMethod, compareValue);
        }

        private bool ConditionOfCheckWeaponMcType(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var argCount = GetWeaponAtomConditionArgCount(QuestConditionInfo);
            if (!TryResolveWeaponMcTypeConditionArgs(
                    PlayObject,
                    QuestConditionInfo,
                    argCount,
                    out var selectorArg,
                    out var expectedMagicType,
                    out var compareMethod,
                    out var compareValue))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKWEAPONMCTYPE);
                return false;
            }

            if (!TryGetWeaponAtomTarget(PlayObject, selectorArg, out var userItem, out _))
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(compareMethod))
            {
                return CompareScriptValue(userItem.WeaponMagicType, compareMethod, compareValue);
            }

            return HasWeaponAtom(userItem) && userItem.WeaponMagicType == expectedMagicType;
        }

        private bool ConditionOfHasWeaponAtom(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var selectorArg = GetWeaponAtomConditionArg(QuestConditionInfo, 0);
            return TryGetWeaponAtomTarget(PlayObject, selectorArg, out var userItem, out _)
                && HasWeaponAtom(userItem);
        }

        private bool TryResolveChangeWeaponAtomArgs(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            out string selectorArg,
            out byte atomType,
            out string method,
            out int changeValue,
            out byte magicType)
        {
            selectorArg = string.Empty;
            atomType = 0;
            method = "=";
            changeValue = 0;
            magicType = 0;

            var argCount = GetActionArgCount(QuestActionInfo);
            if (argCount < 2)
            {
                return false;
            }

            var typeIndex = 0;
            var valueIndex = 1;
            var magicIndex = 2;
            if (argCount >= 3 && TryResolveWeaponAtomChangeOperator(PlayObject, GetActionArg(QuestActionInfo, 1), out method))
            {
                typeIndex = 0;
                valueIndex = 2;
                magicIndex = 3;
            }
            else if (argCount >= 4 && TryResolveWeaponAtomChangeOperator(PlayObject, GetActionArg(QuestActionInfo, 2), out method))
            {
                selectorArg = GetActionArg(QuestActionInfo, 0);
                typeIndex = 1;
                valueIndex = 3;
                magicIndex = 4;
            }
            else if (argCount >= 4)
            {
                selectorArg = GetActionArg(QuestActionInfo, 0);
                typeIndex = 1;
                valueIndex = 2;
                magicIndex = 3;
            }

            if (!TryResolveWeaponAtomActionCode(PlayObject, GetActionArg(QuestActionInfo, typeIndex), out atomType))
            {
                return false;
            }

            changeValue = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, valueIndex), 0, int.MinValue);
            if (changeValue < 0 || changeValue > byte.MaxValue)
            {
                return false;
            }

            var magicArg = GetActionArg(QuestActionInfo, magicIndex);
            if (string.IsNullOrWhiteSpace(magicArg))
            {
                magicType = atomType;
                return true;
            }

            return TryResolveWeaponAtomActionCode(PlayObject, magicArg, out magicType);
        }

        private bool TryResolveWeaponAtomConditionArgs(
            TPlayObject PlayObject,
            TQuestConditionInfo QuestConditionInfo,
            int argCount,
            out string selectorArg,
            out byte? atomType,
            out string compareMethod,
            out int compareValue)
        {
            selectorArg = string.Empty;
            atomType = null;
            compareMethod = string.Empty;
            compareValue = 0;

            if (argCount <= 0)
            {
                return true;
            }

            if (argCount >= 2 && IsCompareOperator(GetWeaponAtomConditionArg(QuestConditionInfo, 0)))
            {
                compareMethod = GetWeaponAtomConditionArg(QuestConditionInfo, 0);
                compareValue = ResolveConditionInt(PlayObject, GetWeaponAtomConditionArg(QuestConditionInfo, 1), int.MinValue);
                return compareValue != int.MinValue;
            }

            var typeIndex = 0;
            var methodIndex = -1;
            var valueIndex = -1;
            if (argCount >= 4 && IsCompareOperator(GetWeaponAtomConditionArg(QuestConditionInfo, 2)))
            {
                selectorArg = GetWeaponAtomConditionArg(QuestConditionInfo, 0);
                typeIndex = 1;
                methodIndex = 2;
                valueIndex = 3;
            }
            else if (argCount >= 3 && IsCompareOperator(GetWeaponAtomConditionArg(QuestConditionInfo, 1)))
            {
                typeIndex = 0;
                methodIndex = 1;
                valueIndex = 2;
            }
            else if (argCount >= 2 && IsExplicitWeaponAtomSelectorArg(GetWeaponAtomConditionArg(QuestConditionInfo, 0)))
            {
                selectorArg = GetWeaponAtomConditionArg(QuestConditionInfo, 0);
                typeIndex = 1;
            }

            if (!TryResolveWeaponAtomConditionCode(PlayObject, GetWeaponAtomConditionArg(QuestConditionInfo, typeIndex), out var parsedAtomType))
            {
                return false;
            }

            atomType = parsedAtomType;
            if (methodIndex >= 0)
            {
                compareMethod = GetWeaponAtomConditionArg(QuestConditionInfo, methodIndex);
                compareValue = ResolveConditionInt(PlayObject, GetWeaponAtomConditionArg(QuestConditionInfo, valueIndex), int.MinValue);
                return compareValue != int.MinValue;
            }

            return true;
        }

        private bool TryResolveWeaponMcTypeConditionArgs(
            TPlayObject PlayObject,
            TQuestConditionInfo QuestConditionInfo,
            int argCount,
            out string selectorArg,
            out byte expectedMagicType,
            out string compareMethod,
            out int compareValue)
        {
            selectorArg = string.Empty;
            expectedMagicType = 0;
            compareMethod = string.Empty;
            compareValue = 0;

            if (argCount <= 0)
            {
                return false;
            }

            if (argCount >= 2 && IsCompareOperator(GetWeaponAtomConditionArg(QuestConditionInfo, 0)))
            {
                compareMethod = GetWeaponAtomConditionArg(QuestConditionInfo, 0);
                compareValue = ResolveConditionInt(PlayObject, GetWeaponAtomConditionArg(QuestConditionInfo, 1), int.MinValue);
                return compareValue != int.MinValue;
            }

            if (argCount >= 3
                && IsExplicitWeaponAtomSelectorArg(GetWeaponAtomConditionArg(QuestConditionInfo, 0))
                && IsCompareOperator(GetWeaponAtomConditionArg(QuestConditionInfo, 1)))
            {
                selectorArg = GetWeaponAtomConditionArg(QuestConditionInfo, 0);
                compareMethod = GetWeaponAtomConditionArg(QuestConditionInfo, 1);
                compareValue = ResolveConditionInt(PlayObject, GetWeaponAtomConditionArg(QuestConditionInfo, 2), int.MinValue);
                return compareValue != int.MinValue;
            }

            var typeIndex = 0;
            if (argCount >= 2 && IsExplicitWeaponAtomSelectorArg(GetWeaponAtomConditionArg(QuestConditionInfo, 0)))
            {
                selectorArg = GetWeaponAtomConditionArg(QuestConditionInfo, 0);
                typeIndex = 1;
            }

            return TryResolveWeaponAtomConditionCode(PlayObject, GetWeaponAtomConditionArg(QuestConditionInfo, typeIndex), out expectedMagicType);
        }

        private bool TryGetWeaponAtomTarget(TPlayObject PlayObject, string selectorArg, out TUserItem userItem, out int useItemIndex)
        {
            var useDefaultWeapon = string.IsNullOrWhiteSpace(selectorArg) || IsDefaultWeaponAtomSelectorArg(selectorArg);
            var defaultIndex = useDefaultWeapon ? Grobal2.U_WEAPON : -2;
            var resolvedSelector = useDefaultWeapon ? string.Empty : selectorArg;
            if (!TryGetUseOrSelectedItem(PlayObject, resolvedSelector, defaultIndex, out userItem, out useItemIndex))
            {
                return false;
            }

            return IsScriptWeaponItem(userItem);
        }

        private bool IsScriptWeaponItem(TUserItem userItem)
        {
            if (userItem == null || userItem.wIndex <= 0)
            {
                return false;
            }

            var stdItem = M2Share.UserEngine?.GetStdItem(userItem.wIndex);
            return stdItem?.StdMode is 5 or 6;
        }

        private static bool HasWeaponAtom(TUserItem userItem)
        {
            return userItem != null && userItem.WeaponAtomType > 0 && userItem.WeaponAtomPower > 0;
        }

        private bool TryResolveWeaponAtomActionCode(TPlayObject PlayObject, string value, out byte atomCode)
        {
            return TryParseWeaponAtomCode(ResolveActionText(PlayObject, value), out atomCode);
        }

        private bool TryResolveWeaponAtomConditionCode(TPlayObject PlayObject, string value, out byte atomCode)
        {
            return TryParseWeaponAtomCode(ResolveConditionText(PlayObject, value), out atomCode);
        }

        private bool TryResolveWeaponAtomChangeOperator(TPlayObject PlayObject, string value, out string method)
        {
            method = ResolveActionText(PlayObject, value).Trim();
            return IsChangeItemValueOperator(method);
        }

        private static bool TryParseWeaponAtomCode(string value, out byte atomCode)
        {
            atomCode = 0;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            switch (value.Trim().ToUpperInvariant())
            {
                case "NONE":
                case "CLEAR":
                case "OFF":
                    atomCode = 0;
                    return true;
                case "FIRE":
                    atomCode = 1;
                    return true;
                case "ICE":
                case "COLD":
                    atomCode = 2;
                    return true;
                case "LIGHTNING":
                case "THUNDER":
                case "ELECTRIC":
                    atomCode = 3;
                    return true;
                case "WIND":
                    atomCode = 4;
                    return true;
                case "HOLY":
                    atomCode = 5;
                    return true;
                case "DARK":
                case "DARKNESS":
                    atomCode = 6;
                    return true;
                case "PHANTOM":
                case "MAGIC":
                    atomCode = 7;
                    return true;
            }

            var numericCode = HUtil32.Str_ToInt(value, int.MinValue);
            if (numericCode < 0 || numericCode > byte.MaxValue)
            {
                return false;
            }

            atomCode = (byte)numericCode;
            return true;
        }

        private static int GetWeaponAtomConditionArgCount(TQuestConditionInfo QuestConditionInfo)
        {
            for (var i = 6; i >= 0; i--)
            {
                if (!string.IsNullOrWhiteSpace(GetWeaponAtomConditionArg(QuestConditionInfo, i)))
                {
                    return i + 1;
                }
            }

            return 0;
        }

        private static string GetWeaponAtomConditionArg(TQuestConditionInfo QuestConditionInfo, int index)
        {
            return index switch
            {
                0 => QuestConditionInfo.sParam1,
                1 => QuestConditionInfo.sParam2,
                2 => QuestConditionInfo.sParam3,
                3 => QuestConditionInfo.sParam4,
                4 => QuestConditionInfo.sParam5,
                5 => QuestConditionInfo.sParam6,
                6 => QuestConditionInfo.sParam7,
                7 => QuestConditionInfo.sParam8,
                _ => string.Empty
            } ?? string.Empty;
        }

        private static bool IsExplicitWeaponAtomSelectorArg(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            return value.Equals("OK", StringComparison.OrdinalIgnoreCase)
                || value.Equals("DLG", StringComparison.OrdinalIgnoreCase)
                || value.Equals("SELECTED", StringComparison.OrdinalIgnoreCase)
                || IsDefaultWeaponAtomSelectorArg(value);
        }

        private static bool IsDefaultWeaponAtomSelectorArg(string value)
        {
            return value.Equals("WEAPON", StringComparison.OrdinalIgnoreCase)
                || value.Equals("CURRENT", StringComparison.OrdinalIgnoreCase)
                || value.Equals("CURWEAPON", StringComparison.OrdinalIgnoreCase);
        }
    }
}
