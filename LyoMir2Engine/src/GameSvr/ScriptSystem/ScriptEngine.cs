using GameSvr.Scripting;

namespace GameSvr
{
    public class ScriptEngine
    {
        public delegate void ScriptCondition(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, ref bool Result);
        public delegate void ScriptAction(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo, ref bool Result);

        private readonly Func<ScriptRegistry> _registryAccessor;
        private readonly Action<string> _log;

        public ScriptEngine()
            : this(
                () =>
                {
                    var manager = M2Share.CSharpScriptManager;
                    return manager != null && manager.Enabled ? manager.CurrentRegistry : null;
                },
                message => M2Share.MainOutMessage(message))
        {
        }

        internal ScriptEngine(ScriptRegistry registry)
            : this(registry, null)
        {
        }

        internal ScriptEngine(ScriptRegistry registry, Action<string> log)
            : this(() => registry, log)
        {
        }

        internal ScriptEngine(Func<ScriptRegistry> registryAccessor, Action<string> log)
        {
            _registryAccessor = registryAccessor ?? (() => null);
            _log = log ?? (_ => { });
        }

        public void Condition(NormNpc normNpc, TPlayObject playObject, TQuestConditionInfo questConditionInfo, ref bool result)
        {
            TryDispatchCondition(normNpc, playObject, questConditionInfo, ref result);
        }

        public void Action(NormNpc normNpc, TPlayObject playObject, TQuestActionInfo questActionInfo, ref bool result)
        {
            TryDispatchAction(normNpc, playObject, questActionInfo, ref result);
        }

        public ScriptHookResult TryDispatchCondition(NormNpc normNpc, TPlayObject playObject, TQuestConditionInfo questConditionInfo, ref bool result)
        {
            var registry = ResolveRegistry();
            if (registry == null || questConditionInfo == null)
            {
                return ScriptHookResult.Continue;
            }

            if (!TryGetConditionHandler(registry, questConditionInfo.nCmdCode, out var hookKey, out var handler))
            {
                return ScriptHookResult.Continue;
            }

            return InvokeConditionHandler(hookKey, handler, normNpc, playObject, questConditionInfo, ref result);
        }

        public ScriptHookResult TryDispatchAction(NormNpc normNpc, TPlayObject playObject, TQuestActionInfo questActionInfo, ref bool result)
        {
            var registry = ResolveRegistry();
            if (registry == null || questActionInfo == null)
            {
                return ScriptHookResult.Continue;
            }

            if (!TryGetActionHandler(registry, questActionInfo.nCmdCode, out var hookKey, out var handler))
            {
                return ScriptHookResult.Continue;
            }

            return InvokeActionHandler(hookKey, handler, normNpc, playObject, questActionInfo, ref result);
        }

        private ScriptRegistry ResolveRegistry()
        {
            try
            {
                return _registryAccessor();
            }
            catch (Exception ex)
            {
                _log("[CSharpScripts] Legacy ScriptEngine 获取注册表失败: " + ex);
                return null;
            }
        }

        private static bool TryGetConditionHandler(
            ScriptRegistry registry,
            int cmdCode,
            out string hookKey,
            out OnLegacyQuestConditionHook handler)
        {
            hookKey = string.Empty;
            handler = null;

            if (cmdCode > 0)
            {
                var commandKey = ScriptHookKeys.OnLegacyQuestConditionCommand(cmdCode);
                if (ScriptDispatchPolicy.ShouldTryCSharp(commandKey)
                    && registry.TryGetHandler(commandKey, out handler))
                {
                    hookKey = commandKey;
                    return true;
                }
            }

            var generalKey = ScriptHookKeys.OnLegacyQuestCondition;
            if (ScriptDispatchPolicy.ShouldTryCSharp(generalKey)
                && registry.TryGetHandler(generalKey, out handler))
            {
                hookKey = generalKey;
                return true;
            }

            return false;
        }

        private static bool TryGetActionHandler(
            ScriptRegistry registry,
            int cmdCode,
            out string hookKey,
            out OnLegacyQuestActionHook handler)
        {
            hookKey = string.Empty;
            handler = null;

            if (cmdCode > 0)
            {
                var commandKey = ScriptHookKeys.OnLegacyQuestActionCommand(cmdCode);
                if (ScriptDispatchPolicy.ShouldTryCSharp(commandKey)
                    && registry.TryGetHandler(commandKey, out handler))
                {
                    hookKey = commandKey;
                    return true;
                }
            }

            var generalKey = ScriptHookKeys.OnLegacyQuestAction;
            if (ScriptDispatchPolicy.ShouldTryCSharp(generalKey)
                && registry.TryGetHandler(generalKey, out handler))
            {
                hookKey = generalKey;
                return true;
            }

            return false;
        }

        private ScriptHookResult InvokeConditionHandler(
            string hookKey,
            OnLegacyQuestConditionHook handler,
            NormNpc normNpc,
            TPlayObject playObject,
            TQuestConditionInfo questConditionInfo,
            ref bool result)
        {
            if (!ScriptExecutionBudget.TryEnterInvocation("csharp-legacy-condition:" + hookKey, out var executionBudgetScope))
            {
                return ScriptHookResult.Continue;
            }

            using var scriptExecutionBudget = executionBudgetScope;
            var originalResult = result;
            var handlerResult = result;
            var normalizedHookKey = LogicKey.NormalizeOrThrow(hookKey);
            var metricsEnabled = M2Share.g_Config?.ScriptsRuntimeMetricsEnabled ?? false;
            var startTicks = metricsEnabled ? ScriptRuntimeMetrics.GetTimestamp() : 0;
            var startAllocatedBytes = metricsEnabled ? ScriptRuntimeMetrics.GetAllocatedBytesForCurrentThread() : 0;
            var scriptException = false;

            try
            {
                if (ScriptTrace.IsEnabled(playObject))
                {
                    ScriptTrace.Record(playObject, "[C#] LEGACY_CONDITION " + normalizedHookKey);
                }

                var hookResult = handler(new ScriptContext(playObject), normNpc, playObject, questConditionInfo, ref handlerResult);
                ApplyHookResult(hookResult, originalResult, handlerResult, ref result);

                if (ScriptTrace.IsEnabled(playObject))
                {
                    ScriptTrace.Record(playObject, "[C#] LEGACY_CONDITION_DONE " + normalizedHookKey + " -> " + hookResult);
                }

                return hookResult;
            }
            catch (Exception ex)
            {
                scriptException = true;
                result = originalResult;
                _log("[CSharpScripts] Legacy Quest Condition 执行失败 key="
                    + normalizedHookKey
                    + " npc="
                    + (normNpc?.m_sCharName ?? string.Empty)
                    + " player="
                    + (playObject?.m_sCharName ?? string.Empty)
                    + " cmd="
                    + (questConditionInfo?.nCmdCode ?? 0)
                    + " "
                    + ex);
                return ScriptHookResult.Continue;
            }
            finally
            {
                if (metricsEnabled)
                {
                    ScriptRuntimeMetrics.RecordCSharpHandler(
                        normalizedHookKey,
                        ScriptRuntimeMetrics.GetTimestamp() - startTicks,
                        ScriptRuntimeMetrics.GetAllocatedBytesForCurrentThread() - startAllocatedBytes,
                        scriptException);
                }
            }
        }

        private ScriptHookResult InvokeActionHandler(
            string hookKey,
            OnLegacyQuestActionHook handler,
            NormNpc normNpc,
            TPlayObject playObject,
            TQuestActionInfo questActionInfo,
            ref bool result)
        {
            if (!ScriptExecutionBudget.TryEnterInvocation("csharp-legacy-action:" + hookKey, out var executionBudgetScope))
            {
                return ScriptHookResult.Continue;
            }

            using var scriptExecutionBudget = executionBudgetScope;
            var originalResult = result;
            var handlerResult = result;
            var normalizedHookKey = LogicKey.NormalizeOrThrow(hookKey);
            var metricsEnabled = M2Share.g_Config?.ScriptsRuntimeMetricsEnabled ?? false;
            var startTicks = metricsEnabled ? ScriptRuntimeMetrics.GetTimestamp() : 0;
            var startAllocatedBytes = metricsEnabled ? ScriptRuntimeMetrics.GetAllocatedBytesForCurrentThread() : 0;
            var scriptException = false;

            try
            {
                if (ScriptTrace.IsEnabled(playObject))
                {
                    ScriptTrace.Record(playObject, "[C#] LEGACY_ACTION " + normalizedHookKey);
                }

                var hookResult = handler(new ScriptContext(playObject), normNpc, playObject, questActionInfo, ref handlerResult);
                ApplyHookResult(hookResult, originalResult, handlerResult, ref result);

                if (ScriptTrace.IsEnabled(playObject))
                {
                    ScriptTrace.Record(playObject, "[C#] LEGACY_ACTION_DONE " + normalizedHookKey + " -> " + hookResult);
                }

                return hookResult;
            }
            catch (Exception ex)
            {
                scriptException = true;
                result = originalResult;
                _log("[CSharpScripts] Legacy Quest Action 执行失败 key="
                    + normalizedHookKey
                    + " npc="
                    + (normNpc?.m_sCharName ?? string.Empty)
                    + " player="
                    + (playObject?.m_sCharName ?? string.Empty)
                    + " cmd="
                    + (questActionInfo?.nCmdCode ?? 0)
                    + " "
                    + ex);
                return ScriptHookResult.Continue;
            }
            finally
            {
                if (metricsEnabled)
                {
                    ScriptRuntimeMetrics.RecordCSharpHandler(
                        normalizedHookKey,
                        ScriptRuntimeMetrics.GetTimestamp() - startTicks,
                        ScriptRuntimeMetrics.GetAllocatedBytesForCurrentThread() - startAllocatedBytes,
                        scriptException);
                }
            }
        }

        private static void ApplyHookResult(ScriptHookResult hookResult, bool originalResult, bool handlerResult, ref bool result)
        {
            switch (hookResult)
            {
                case ScriptHookResult.Handled:
                    result = handlerResult;
                    break;
                case ScriptHookResult.Cancel:
                    result = false;
                    break;
                default:
                    result = originalResult;
                    break;
            }
        }
    }
}
