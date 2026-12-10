using System;

namespace GameSvr
{
    public partial class NormNpc
    {
        private const string ScriptEnterOkLabel = "@ENTER_OK";
        private const string ScriptEnterFailLabel = "@ENTER_FAIL";

        private void ActionOfEnableCmd(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var argCount = GetActionArgCount(QuestActionInfo);
            if (argCount <= 0)
            {
                ScriptActionError(PlayObject, "命令标签为空", QuestActionInfo, M2Share.sSC_ENABLECMD);
                return;
            }

            var firstArg = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
            var secondArg = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 1)).Trim();
            var label = firstArg;
            var enabled = true;

            if (TryParseEnableCmdFlag(firstArg, out var firstFlag))
            {
                enabled = firstFlag;
                label = secondArg;
            }
            else if (TryParseEnableCmdFlag(secondArg, out var secondFlag))
            {
                enabled = secondFlag;
            }

            if (string.IsNullOrWhiteSpace(label))
            {
                label = "*";
            }

            PlayObject.SetScriptCommandLabelEnabled(label, enabled);
        }

        private void ActionOfEnterOk(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            ActionOfScriptEnterBranch(PlayObject, QuestActionInfo, true, ScriptEnterOkLabel, M2Share.sSC_ENTER_OK);
        }

        private void ActionOfEnterFail(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            ActionOfScriptEnterBranch(PlayObject, QuestActionInfo, false, ScriptEnterFailLabel, M2Share.sSC_ENTER_FAIL);
        }

        private void ActionOfScriptEnterBranch(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            bool accepted,
            string defaultLabel,
            string commandName)
        {
            var context = PlayObject?.m_ScriptCommandEnterContext;
            if (context == null || context.Accepted != accepted)
            {
                return;
            }

            var targetLabel = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
            if (string.IsNullOrWhiteSpace(targetLabel))
            {
                targetLabel = defaultLabel;
            }

            targetLabel = NormalizeScriptCommandActionLabel(targetLabel);
            if (string.IsNullOrWhiteSpace(targetLabel))
            {
                ScriptActionError(PlayObject, "确认分支标签为空", QuestActionInfo, commandName);
                return;
            }

            if (string.Equals(PlayObject.m_sScriptCurrLable, targetLabel, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            GotoLable(PlayObject, targetLabel, false, context.Message);
        }

        private static bool TryParseEnableCmdFlag(string value, out bool enabled)
        {
            enabled = true;
            var normalized = (value ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(normalized))
            {
                return false;
            }

            switch (normalized.ToUpperInvariant())
            {
                case "1":
                case "TRUE":
                case "ON":
                case "YES":
                case "ENABLE":
                case "ENABLED":
                case "OK":
                    enabled = true;
                    return true;
                case "0":
                case "FALSE":
                case "OFF":
                case "NO":
                case "DISABLE":
                case "DISABLED":
                case "FAIL":
                    enabled = false;
                    return true;
                default:
                    return false;
            }
        }

        private static string NormalizeScriptCommandActionLabel(string label)
        {
            var normalized = (label ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(normalized))
            {
                return string.Empty;
            }

            return normalized[0] == '@' ? normalized : "@" + normalized;
        }
    }
}
