using SystemModule;

namespace GameSvr
{
    public partial class NormNpc
    {
        private bool ConditionOfOnError(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var selector = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1).Trim();
            var resultTarget = QuestConditionInfo.sParam2;
            var mode = ResolveConditionText(PlayObject, QuestConditionInfo.sParam3).Trim();
            if (IsOnErrorMode(selector) && string.IsNullOrWhiteSpace(mode))
            {
                mode = selector;
                selector = string.Empty;
            }

            var resolvedTarget = ResolveConditionText(PlayObject, resultTarget).Trim();
            if (IsOnErrorMode(resolvedTarget) && string.IsNullOrWhiteSpace(mode))
            {
                mode = resolvedTarget;
                resultTarget = string.Empty;
                resolvedTarget = string.Empty;
            }

            if (selector.StartsWith("@", StringComparison.Ordinal))
            {
                selector = string.Empty;
            }

            if (!TryGetScriptErrorContext(PlayObject, selector, out var context))
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(resultTarget)
                && !resolvedTarget.StartsWith("@", StringComparison.Ordinal)
                && !IsOnErrorMode(resolvedTarget)
                && !SetConditionScriptVariable(PlayObject, resultTarget, context.ToScriptText()))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_ONERROR);
                return false;
            }

            if (!mode.Equals("KEEP", StringComparison.OrdinalIgnoreCase))
            {
                ClearScriptErrorContext(PlayObject);
            }

            return true;
        }

        private static bool IsOnErrorMode(string value)
        {
            return value.Equals("CLEAR", StringComparison.OrdinalIgnoreCase)
                || value.Equals("KEEP", StringComparison.OrdinalIgnoreCase);
        }
    }
}
