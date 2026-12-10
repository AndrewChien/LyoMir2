using GameSvr.Scripting;
using SystemModule;

namespace GameSvr
{
    public partial class NormNpc
    {
        private bool ActionOfGetDuelItems(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var mode = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
            if (string.IsNullOrWhiteSpace(mode)
                || mode.Equals("CLAIM", StringComparison.OrdinalIgnoreCase)
                || mode.Equals("GET", StringComparison.OrdinalIgnoreCase))
            {
                if (!M2Share.RuntimeServices.DuelChallenges.TryClaimDuelItems(PlayObject, out var claimMessage))
                {
                    ScriptActionError(PlayObject, claimMessage, QuestActionInfo, M2Share.sSC_GETDUELITEMS);
                    return false;
                }

                return true;
            }

            var itemName = mode;
            var count = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 1), QuestActionInfo.nParam2, 1);
            var mapName = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 2)).Trim();
            if (count <= 0)
            {
                ScriptActionError(PlayObject, "GETDUELITEMS 数量无效", QuestActionInfo, M2Share.sSC_GETDUELITEMS);
                return false;
            }

            var itemSource = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 3)).Trim();
            var generatedRewards = new List<DuelChallengeItemStack>();
            List<TUserItem> wagerItems = null;
            if (itemSource.Equals("MAKE", StringComparison.OrdinalIgnoreCase)
                || itemSource.Equals("GIVE", StringComparison.OrdinalIgnoreCase)
                || itemSource.Equals("REWARD", StringComparison.OrdinalIgnoreCase))
            {
                if (M2Share.UserEngine?.GetStdItem(itemName) == null)
                {
                    ScriptActionError(PlayObject, "GETDUELITEMS 物品不存在", QuestActionInfo, M2Share.sSC_GETDUELITEMS);
                    return false;
                }

                generatedRewards.Add(new DuelChallengeItemStack
                {
                    ItemName = itemName,
                    Count = count,
                    Source = DuelChallengeItemSource.Generated
                });
            }
            else
            {
                var takeResult = M2Share.RuntimeServices.DuelChallenges.TakeItemsFromBag(PlayObject, itemName, count);
                if (!takeResult.Success)
                {
                    ScriptActionError(PlayObject, takeResult.Message, QuestActionInfo, M2Share.sSC_GETDUELITEMS);
                    return false;
                }

                wagerItems = takeResult.Items;
            }

            if (!M2Share.RuntimeServices.DuelChallenges.TryStartOrJoinDuel(PlayObject, mapName, wagerItems, generatedRewards, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_GETDUELITEMS);
                return false;
            }

            return true;
        }

        private bool ActionOfGetChallengeBakItem(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!M2Share.RuntimeServices.DuelChallenges.TryReturnChallengeBackupItems(PlayObject, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_GETCHALLENGEBAKITEM);
                return false;
            }

            return true;
        }

        private List<TUserItem> TakeDuelChallengeItems(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            int startIndex,
            string commandName,
            out bool hasItemArgs)
        {
            hasItemArgs = false;
            var itemName = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, startIndex)).Trim();
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return new List<TUserItem>(0);
            }

            hasItemArgs = true;
            var count = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, startIndex + 1), 0, 1);
            if (count <= 0)
            {
                ScriptActionError(PlayObject, commandName + " 数量无效", QuestActionInfo, commandName);
                return null;
            }

            var takeResult = M2Share.RuntimeServices.DuelChallenges.TakeItemsFromBag(PlayObject, itemName, count);
            if (!takeResult.Success)
            {
                ScriptActionError(PlayObject, takeResult.Message, QuestActionInfo, commandName);
                return null;
            }

            return takeResult.Items;
        }

        private bool ConditionOfGetDuelMap(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var rawSelectorOrVar = QuestConditionInfo.sParam1;
            var selectorOrVar = ResolveConditionText(PlayObject, rawSelectorOrVar);
            if (!string.IsNullOrWhiteSpace(rawSelectorOrVar) && LooksLikeDuelVariable(rawSelectorOrVar))
            {
                var hasDuelMap = M2Share.RuntimeServices.DuelChallenges.TryGetDuelMap(PlayObject, string.Empty, out var mapName);
                if (!SetConditionScriptVariable(PlayObject, rawSelectorOrVar, mapName))
                {
                    ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_GETDUELMAP);
                    return false;
                }

                return hasDuelMap;
            }

            return M2Share.RuntimeServices.DuelChallenges.TryGetDuelMap(PlayObject, selectorOrVar, out _);
        }

        private bool ConditionOfCheckMapDueling(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var mapName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            if (string.IsNullOrWhiteSpace(mapName))
            {
                mapName = PlayObject?.m_PEnvir?.sMapName ?? PlayObject?.m_sMapName ?? string.Empty;
            }

            return M2Share.RuntimeServices.DuelChallenges.IsMapDueling(mapName);
        }

        private bool ConditionOfCheckHumDueling(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var playerName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            if (string.IsNullOrWhiteSpace(playerName))
            {
                playerName = PlayObject?.m_sCharName ?? string.Empty;
            }

            return M2Share.RuntimeServices.DuelChallenges.IsHumanDueling(playerName);
        }

        private static bool LooksLikeDuelVariable(string value)
        {
            value = (value ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            return value.StartsWith("<", StringComparison.Ordinal)
                || value.StartsWith("$", StringComparison.Ordinal)
                || IsLegacyIndexedDuelVariable(value);
        }

        private static bool IsLegacyIndexedDuelVariable(string value)
        {
            return value.Length >= 2
                && (value[0] == 'S' || value[0] == 's' || value[0] == 'N' || value[0] == 'n')
                && char.IsDigit(value[1]);
        }
    }
}
