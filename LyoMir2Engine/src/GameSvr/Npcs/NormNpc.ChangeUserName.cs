using GameSvr.Scripting;

namespace GameSvr
{
    public partial class NormNpc
    {
        private bool ActionOfChangeUserName(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveChangeUserNameArgs(PlayObject, QuestActionInfo, out var expectedOldName, out var newName))
            {
                ScriptActionError(PlayObject, "\u6539\u540d\u53c2\u6570\u4e0d\u6b63\u786e\u3002", QuestActionInfo, M2Share.sSC_CHANGEUSERNAME);
                return false;
            }

            if (!string.IsNullOrWhiteSpace(expectedOldName)
                && !string.Equals(expectedOldName, PlayObject?.m_sCharName, StringComparison.OrdinalIgnoreCase))
            {
                ScriptActionError(PlayObject, "CHANGEUSERNAME \u53ea\u5141\u8bb8\u4fee\u6539\u5f53\u524d\u5728\u7ebf\u73a9\u5bb6\u3002", QuestActionInfo, M2Share.sSC_CHANGEUSERNAME);
                return false;
            }

            if (!OnlineCharacterRenameService.TryRename(PlayObject, newName, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_CHANGEUSERNAME);
                return false;
            }

            return true;
        }

        private bool TryResolveChangeUserNameArgs(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            out string expectedOldName,
            out string newName)
        {
            expectedOldName = string.Empty;
            newName = string.Empty;

            var argCount = GetActionArgCount(QuestActionInfo);
            if (argCount <= 0)
            {
                return false;
            }

            if (argCount == 1)
            {
                newName = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
                return !string.IsNullOrWhiteSpace(newName);
            }

            expectedOldName = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
            newName = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 1)).Trim();
            return !string.IsNullOrWhiteSpace(expectedOldName)
                && !string.IsNullOrWhiteSpace(newName);
        }
    }
}
