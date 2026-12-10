using GameSvr.Scripting;
using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    public partial class NormNpc
    {
        private void ActionOfGetRankLevelByName(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var rankType = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 0), QuestActionInfo.nParam1, int.MinValue);
            var playerName = ResolveRankPlayerName(PlayObject, GetActionArg(QuestActionInfo, 1));
            var targetVar = NormalizeScriptVariableTargetName(GetActionArg(QuestActionInfo, 2));
            if (!ScriptRankingService.IsSupportedRankType(rankType) || string.IsNullOrWhiteSpace(targetVar))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_GETRANKLEVELBYNAME);
                return;
            }

            var level = 0;
            if (!string.IsNullOrWhiteSpace(playerName)
                && ScriptRankingService.TryGetRankNo(playerName, rankType, out _, out var foundLevel))
            {
                level = foundLevel;
            }

            if (!SetRankNumericVariable(PlayObject, targetVar, level))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_GETRANKLEVELBYNAME);
            }
        }

        private void ActionOfGetRankLevelByNo(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var rankType = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 0), QuestActionInfo.nParam1, int.MinValue);
            var rankNo = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 1), QuestActionInfo.nParam2, int.MinValue);
            var targetVar = NormalizeScriptVariableTargetName(GetActionArg(QuestActionInfo, 2));
            if (!ScriptRankingService.IsSupportedRankType(rankType) || rankNo <= 0 || string.IsNullOrWhiteSpace(targetVar))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_GETRANKLEVELBYNO);
                return;
            }

            var level = ScriptRankingService.TryGetRankEntryByNo(rankType, rankNo, out var entry)
                ? entry.Level
                : 0;
            if (!SetRankNumericVariable(PlayObject, targetVar, level))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_GETRANKLEVELBYNO);
            }
        }

        private void ActionOfGetRankNameByNo(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var rankType = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 0), QuestActionInfo.nParam1, int.MinValue);
            var rankNo = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 1), QuestActionInfo.nParam2, int.MinValue);
            var targetVar = NormalizeScriptVariableTargetName(GetActionArg(QuestActionInfo, 2));
            if (!ScriptRankingService.IsSupportedRankType(rankType) || rankNo <= 0 || string.IsNullOrWhiteSpace(targetVar))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_GETRANKNAMEBYNO);
                return;
            }

            var playerName = ScriptRankingService.TryGetRankEntryByNo(rankType, rankNo, out var entry)
                ? entry.Name
                : string.Empty;
            if (!SetMovDataValNameValue(PlayObject, targetVar, playerName, HUtil32.Str_ToInt(playerName, 0), 0))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_GETRANKNAMEBYNO);
            }
        }

        private void ActionOfGetRankNoByName(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var rankType = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 0), QuestActionInfo.nParam1, int.MinValue);
            var playerName = ResolveRankPlayerName(PlayObject, GetActionArg(QuestActionInfo, 1));
            var targetVar = NormalizeScriptVariableTargetName(GetActionArg(QuestActionInfo, 2));
            if (!ScriptRankingService.IsSupportedRankType(rankType) || string.IsNullOrWhiteSpace(targetVar))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_GETRANKNOBYNAME);
                return;
            }

            var rankNo = 0;
            if (!string.IsNullOrWhiteSpace(playerName)
                && ScriptRankingService.TryGetRankNo(playerName, rankType, out var foundRankNo, out _))
            {
                rankNo = foundRankNo;
            }

            if (!SetRankNumericVariable(PlayObject, targetVar, rankNo))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_GETRANKNOBYNAME);
            }
        }

        private bool SetRankNumericVariable(TPlayObject PlayObject, string targetVar, int value)
        {
            return SetMovDataValNameValue(PlayObject, targetVar, value.ToString(), value, 1);
        }

        private string ResolveRankPlayerName(TPlayObject PlayObject, string value)
        {
            var raw = (value ?? string.Empty).Trim();
            var resolved = ResolveActionTextOrLiteral(PlayObject, raw).Trim();
            return string.IsNullOrWhiteSpace(resolved) ? raw : resolved;
        }
    }
}
