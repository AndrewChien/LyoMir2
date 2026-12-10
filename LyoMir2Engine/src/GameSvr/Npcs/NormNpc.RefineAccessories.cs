using GameSvr.Scripting;
using SystemModule;

namespace GameSvr
{
    public partial class NormNpc
    {
        private static readonly int[] ScriptAccessoryLocations =
        {
            Grobal2.U_NECKLACE,
            Grobal2.U_ARMRINGL,
            Grobal2.U_ARMRINGR,
            Grobal2.U_RINGL,
            Grobal2.U_RINGR,
            Grobal2.U_BELT,
            Grobal2.U_BOOTS,
            Grobal2.U_CHARM
        };
        private const int AccessoryAccuracyValueIndex = 11;
        private const int AccessoryAgilityValueIndex = 12;

        private bool ActionOfTestRefinePoints(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveRefineAccessoryValueArgs(PlayObject, QuestActionInfo, out var slot, out var valueIndex, out var method, out var value, out _, out var error))
            {
                ScriptActionError(PlayObject, error, QuestActionInfo, M2Share.sSC_TESTREFINEPOINTS);
                return false;
            }

            var item = GetEquippedRefineAccessory(PlayObject, slot);
            if (item == null || item.btValue == null || valueIndex >= item.btValue.Length)
            {
                ScriptActionError(PlayObject, "refine accessory not found", QuestActionInfo, M2Share.sSC_TESTREFINEPOINTS);
                return false;
            }

            var newValue = CalculateChangedItemValue(item.btValue[valueIndex], method, value);
            item.btValue[valueIndex] = (byte)ClampChangedItemValue(newValue, byte.MaxValue);
            RefreshRefineAccessory(PlayObject, item);
            return true;
        }

        private bool ActionOfTestRefineAccessories(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!ConditionOfCheckRefineItem(PlayObject, ToConditionInfo(QuestActionInfo)))
            {
                ScriptActionError(PlayObject, "refine accessory condition failed", QuestActionInfo, M2Share.sSC_TESTREFINEACCESSORIES);
                return false;
            }

            return true;
        }

        private bool ActionOfRefineAccessories(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveRefineAccessoryValueArgs(PlayObject, QuestActionInfo, out var slot, out var valueIndex, out var method, out var value, out var nextArgIndex, out var error))
            {
                ScriptActionError(PlayObject, error, QuestActionInfo, M2Share.sSC_REFINEACCESSORIES);
                return false;
            }

            if (!TryResolveRefineMaterialArgs(PlayObject, QuestActionInfo, nextArgIndex, out var materialName, out var materialCount, out error))
            {
                ScriptActionError(PlayObject, error, QuestActionInfo, M2Share.sSC_REFINEACCESSORIES);
                return false;
            }

            var item = GetEquippedRefineAccessory(PlayObject, slot);
            if (item == null || item.btValue == null || valueIndex >= item.btValue.Length)
            {
                ScriptActionError(PlayObject, "refine accessory not found", QuestActionInfo, M2Share.sSC_REFINEACCESSORIES);
                return false;
            }

            if (!string.IsNullOrWhiteSpace(materialName) && !TryTakeRefineMaterial(PlayObject, materialName, materialCount))
            {
                ScriptActionError(PlayObject, "refine material not enough", QuestActionInfo, M2Share.sSC_REFINEACCESSORIES);
                return false;
            }

            var newValue = CalculateChangedItemValue(item.btValue[valueIndex], method, value);
            item.btValue[valueIndex] = (byte)ClampChangedItemValue(newValue, byte.MaxValue);
            RefreshRefineAccessory(PlayObject, item);
            M2Share.MainOutMessage("[RefineAccessories] " + (PlayObject?.m_sCharName ?? string.Empty)
                + " slot=" + slot + " value=" + valueIndex + " " + method + value);
            return true;
        }

        private bool ConditionOfCheckRefineItem(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (!TryResolveRefineAccessoryConditionArgs(PlayObject, QuestConditionInfo, out var slot, out var valueIndex, out var method, out var value, out var error))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKREFINEITEM);
                return false;
            }

            var item = GetEquippedRefineAccessory(PlayObject, slot);
            if (item == null || item.btValue == null || valueIndex >= item.btValue.Length)
            {
                return false;
            }

            return CompareScriptValue(item.btValue[valueIndex], method, value);
        }

        private bool ConditionOfCheckItemLimit(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (!TryResolveCheckItemLimitArgs(PlayObject, QuestConditionInfo, out var itemName, out var flagIndex, out _, out _))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKITEMLIMIT);
                return false;
            }

            return CheckItemLimitRule(itemName, flagIndex);
        }

        private bool ConditionOfCheckItemLimitCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (!TryResolveCheckItemLimitArgs(PlayObject, QuestConditionInfo, out var itemName, out var flagIndex, out var method, out var count))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKITEMLIMITCOUNT);
                return false;
            }

            if (!CheckItemLimitRule(itemName, flagIndex))
            {
                return false;
            }

            var currentCount = CountPlayerItemsByName(PlayObject, itemName);
            return CompareScriptValue(currentCount, method, count);
        }

        private bool TryResolveRefineAccessoryValueArgs(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            out int slot,
            out int valueIndex,
            out string method,
            out int value,
            out int nextArgIndex,
            out string error)
        {
            slot = Grobal2.U_NECKLACE;
            valueIndex = 0;
            method = "+";
            value = 1;
            nextArgIndex = 0;
            error = string.Empty;

            var argCount = GetActionArgCount(QuestActionInfo);
            if (argCount <= 0)
            {
                nextArgIndex = 0;
                return true;
            }

            var index = 0;
            var first = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, index)).Trim();
            if (argCount == 1 && TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, index), out value))
            {
                nextArgIndex = 1;
                return IsRefineAccessoryValueIndex(valueIndex, out error);
            }

            if (TryResolveRefineAccessorySlot(first, out var parsedSlot))
            {
                slot = parsedSlot;
                index++;
            }

            if (index < argCount)
            {
                var attrText = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, index)).Trim();
                if (TryResolveAccessoryRefineValueIndex(attrText, out var parsedIndex))
                {
                    valueIndex = parsedIndex;
                    index++;
                }
            }

            if (index < argCount)
            {
                var operatorText = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, index)).Trim();
                if (IsChangeItemValueOperator(operatorText))
                {
                    method = operatorText;
                    index++;
                }
            }

            if (index < argCount)
            {
                if (!TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, index), out value))
                {
                    error = "refine value invalid";
                    return false;
                }

                index++;
            }

            nextArgIndex = index;
            return IsRefineAccessoryValueIndex(valueIndex, out error);
        }

        private bool TryResolveRefineAccessoryConditionArgs(
            TPlayObject PlayObject,
            TQuestConditionInfo QuestConditionInfo,
            out int slot,
            out int valueIndex,
            out string method,
            out int value,
            out string error)
        {
            slot = Grobal2.U_NECKLACE;
            valueIndex = 0;
            method = ">";
            value = 0;
            error = string.Empty;

            var args = new[]
            {
                QuestConditionInfo?.sParam1 ?? string.Empty,
                QuestConditionInfo?.sParam2 ?? string.Empty,
                QuestConditionInfo?.sParam3 ?? string.Empty,
                QuestConditionInfo?.sParam4 ?? string.Empty,
                QuestConditionInfo?.sParam5 ?? string.Empty,
                QuestConditionInfo?.sParam6 ?? string.Empty,
                QuestConditionInfo?.sParam7 ?? string.Empty
            };

            var argCount = 0;
            for (var i = args.Length - 1; i >= 0; i--)
            {
                if (!string.IsNullOrWhiteSpace(args[i]))
                {
                    argCount = i + 1;
                    break;
                }
            }

            if (argCount <= 0)
            {
                return true;
            }

            var index = 0;
            var first = ResolveConditionText(PlayObject, args[index]).Trim();
            if (TryResolveRefineAccessorySlot(first, out var parsedSlot))
            {
                slot = parsedSlot;
                index++;
            }

            if (index < argCount)
            {
                var attrText = ResolveConditionText(PlayObject, args[index]).Trim();
                if (TryResolveAccessoryRefineValueIndex(attrText, out var parsedIndex))
                {
                    valueIndex = parsedIndex;
                    index++;
                }
            }

            if (index < argCount)
            {
                var operatorText = ResolveConditionText(PlayObject, args[index]).Trim();
                if (IsCompareOperator(operatorText))
                {
                    method = operatorText;
                    index++;
                }
            }

            if (index < argCount)
            {
                value = ResolveConditionInt(PlayObject, args[index], int.MinValue);
                if (value == int.MinValue)
                {
                    error = "refine compare value invalid";
                    return false;
                }
            }

            return IsRefineAccessoryValueIndex(valueIndex, out error);
        }

        private bool TryResolveRefineMaterialArgs(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            int startIndex,
            out string materialName,
            out int materialCount,
            out string error)
        {
            materialName = string.Empty;
            materialCount = 0;
            error = string.Empty;
            var argCount = GetActionArgCount(QuestActionInfo);
            if (startIndex >= argCount)
            {
                return true;
            }

            materialName = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, startIndex)).Trim();
            if (string.IsNullOrWhiteSpace(materialName))
            {
                return true;
            }

            materialCount = 1;
            if (argCount > startIndex + 1 && !TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, startIndex + 1), out materialCount))
            {
                error = "refine material count invalid";
                return false;
            }

            if (materialCount <= 0)
            {
                error = "refine material count invalid";
                return false;
            }

            return true;
        }

        private bool TryResolveCheckItemLimitArgs(
            TPlayObject PlayObject,
            TQuestConditionInfo QuestConditionInfo,
            out string itemName,
            out int flagIndex,
            out string method,
            out int count)
        {
            itemName = ResolveConditionText(PlayObject, QuestConditionInfo?.sParam1).Trim();
            flagIndex = ResolveConditionInt(PlayObject, QuestConditionInfo?.sParam2, 1);
            method = ResolveConditionText(PlayObject, QuestConditionInfo?.sParam3).Trim();
            count = ResolveConditionInt(PlayObject, QuestConditionInfo?.sParam4, 1);

            if (string.IsNullOrWhiteSpace(itemName) || flagIndex <= 0)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(method))
            {
                method = ">=";
            }

            return IsCompareOperator(method);
        }

        private static TQuestConditionInfo ToConditionInfo(TQuestActionInfo actionInfo)
        {
            return new TQuestConditionInfo
            {
                sParam1 = actionInfo?.sParam1 ?? string.Empty,
                sParam2 = actionInfo?.sParam2 ?? string.Empty,
                sParam3 = actionInfo?.sParam3 ?? string.Empty,
                sParam4 = actionInfo?.sParam4 ?? string.Empty,
                sParam5 = actionInfo?.sParam5 ?? string.Empty,
                sParam6 = actionInfo?.sParam6 ?? string.Empty,
                sParam7 = actionInfo?.sParam7 ?? string.Empty,
                CommandName = actionInfo?.CommandName ?? M2Share.sSC_TESTREFINEACCESSORIES
            };
        }

        private static bool TryResolveRefineAccessorySlot(string value, out int slot)
        {
            slot = value.Trim().ToUpperInvariant() switch
            {
                "NECKLACE" or "3" => Grobal2.U_NECKLACE,
                "ARMRINGL" or "ARMRINGLEFT" or "BRACELETL" or "BRACELETLEFT" or "5" => Grobal2.U_ARMRINGL,
                "ARMRINGR" or "ARMRINGRIGHT" or "BRACELETR" or "BRACELETRIGHT" or "6" => Grobal2.U_ARMRINGR,
                "RINGL" or "RINGLEFT" or "7" => Grobal2.U_RINGL,
                "RINGR" or "RINGRIGHT" or "8" => Grobal2.U_RINGR,
                "BELT" or "10" => Grobal2.U_BELT,
                "BOOTS" or "SHOES" or "11" => Grobal2.U_BOOTS,
                "CHARM" or "GEM" or "12" => Grobal2.U_CHARM,
                _ => -1
            };

            return slot >= 0;
        }

        private static bool TryResolveAccessoryRefineValueIndex(string value, out int index)
        {
            index = value.Trim().ToUpperInvariant() switch
            {
                "" => 0,
                "AC" => 0,
                "MAC" => 1,
                "DC" => 2,
                "MC" => 3,
                "SC" => 4,
                "HIT" or "ACCURATE" or "ACCURACY" => AccessoryAccuracyValueIndex,
                "SPEED" or "AGILITY" or "AGILE" => AccessoryAgilityValueIndex,
                _ => HUtil32.Str_ToInt(value, -1)
            };

            return IsRefineAccessoryValueIndex(index, out _);
        }

        private static bool IsRefineAccessoryValueIndex(int index, out string error)
        {
            error = index >= 0 && index < 14 ? string.Empty : "refine value index invalid";
            return string.IsNullOrEmpty(error);
        }

        private static TUserItem GetEquippedRefineAccessory(TPlayObject PlayObject, int slot)
        {
            if (PlayObject?.m_UseItems == null || slot < 0 || slot >= PlayObject.m_UseItems.Length)
            {
                return null;
            }

            for (var i = 0; i < ScriptAccessoryLocations.Length; i++)
            {
                if (slot == ScriptAccessoryLocations[i])
                {
                    var item = PlayObject.m_UseItems[slot];
                    return item != null && item.wIndex > 0 ? item : null;
                }
            }

            return null;
        }

        private static void RefreshRefineAccessory(TPlayObject PlayObject, TUserItem item)
        {
            if (PlayObject == null || item == null)
            {
                return;
            }

            PlayObject.SendUpdateItem(item);
            PlayObject.RecalcAbilitys();
            PlayObject.SendMsg(PlayObject, Grobal2.RM_ABILITY, 0, 0, 0, 0, string.Empty);
            PlayObject.SendMsg(PlayObject, Grobal2.RM_SUBABILITY, 0, 0, 0, 0, string.Empty);
            PlayObject.FeatureChanged();
        }

        private bool TryTakeRefineMaterial(TPlayObject PlayObject, string itemName, int count)
        {
            if (PlayObject?.m_ItemList == null || string.IsNullOrWhiteSpace(itemName) || count <= 0)
            {
                return false;
            }

            var matched = new List<TUserItem>();
            for (var i = 0; i < PlayObject.m_ItemList.Count && matched.Count < count; i++)
            {
                var item = PlayObject.m_ItemList[i];
                if (item == null || item.wIndex <= 0)
                {
                    continue;
                }

                var currentName = M2Share.UserEngine?.GetStdItemName(item.wIndex) ?? string.Empty;
                if (string.Equals(currentName, itemName, StringComparison.OrdinalIgnoreCase))
                {
                    matched.Add(item);
                }
            }

            if (matched.Count < count)
            {
                return false;
            }

            foreach (var item in matched)
            {
                PlayObject.SendDelItems(item);
                PlayObject.m_ItemList.Remove(item);
            }

            return true;
        }

        private static bool CheckItemLimitRule(string itemName, int flagIndex)
        {
            return !string.IsNullOrWhiteSpace(itemName)
                && flagIndex > 0
                && M2Share.g_CheckItemList != null
                && M2Share.g_CheckItemList.TryGetValue(itemName.Trim(), out var rule)
                && rule.GetFlag(flagIndex);
        }

        private static int CountPlayerItemsByName(TPlayObject PlayObject, string itemName)
        {
            if (PlayObject == null || string.IsNullOrWhiteSpace(itemName))
            {
                return 0;
            }

            var count = 0;
            if (PlayObject.m_UseItems != null)
            {
                for (var i = 0; i < PlayObject.m_UseItems.Length; i++)
                {
                    count += MatchesItemName(PlayObject.m_UseItems[i], itemName) ? 1 : 0;
                }
            }

            if (PlayObject.m_ItemList != null)
            {
                for (var i = 0; i < PlayObject.m_ItemList.Count; i++)
                {
                    count += MatchesItemName(PlayObject.m_ItemList[i], itemName) ? 1 : 0;
                }
            }

            return count;
        }

        private static bool MatchesItemName(TUserItem item, string itemName)
        {
            return item != null
                && item.wIndex > 0
                && string.Equals(M2Share.UserEngine?.GetStdItemName(item.wIndex) ?? string.Empty, itemName, StringComparison.OrdinalIgnoreCase);
        }
    }
}
