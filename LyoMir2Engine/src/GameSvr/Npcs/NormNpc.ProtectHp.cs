namespace GameSvr
{
    public partial class NormNpc
    {
        private bool ActionOfProtectHp(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var checkHp = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 0), QuestActionInfo.nParam1, int.MinValue);
            var reserveHp = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 1), QuestActionInfo.nParam2, int.MinValue);
            var durationSeconds = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 2), QuestActionInfo.nParam3, int.MinValue);
            var percentMode = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 3), QuestActionInfo.nParam4, 0);
            var percent = percentMode != 0;

            if (PlayObject == null
                || checkHp < 0
                || reserveHp < 0
                || durationSeconds == int.MinValue
                || percentMode < 0
                || (percent && (checkHp > 100 || reserveHp > 100)))
            {
                ScriptActionError(PlayObject, "PROTECTHP invalid parameters", QuestActionInfo, M2Share.sSC_PROTECTHP);
                return false;
            }

            if (durationSeconds <= 0)
            {
                PlayObject.ClearScriptProtectHp();
                return true;
            }

            PlayObject.SetScriptProtectHp(checkHp, reserveHp, durationSeconds, percent);
            return true;
        }
    }
}
