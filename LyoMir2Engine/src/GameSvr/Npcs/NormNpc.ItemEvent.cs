using GameSvr.Scripting;

namespace GameSvr
{
    public partial class NormNpc
    {
        private bool ActionOfSetItemEvent(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryBuildItemEventRequest(PlayObject, QuestActionInfo, out var request, out var error))
            {
                ScriptActionError(PlayObject, error, QuestActionInfo, M2Share.sSC_SETITEMEVENT);
                return false;
            }

            if (!M2Share.RuntimeServices.ItemEvents.TrySetItemEvent(request, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_SETITEMEVENT);
                return false;
            }

            return true;
        }

        private bool ActionOfRemoveItemEvent(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var selector = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
            if (!M2Share.RuntimeServices.ItemEvents.TryRemoveItemEvent(selector, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_REMOVEITEMEVENT);
                return false;
            }

            return true;
        }

        private bool TryBuildItemEventRequest(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            out ItemEventRequest request,
            out string error)
        {
            request = new ItemEventRequest();
            error = string.Empty;
            var argCount = GetActionArgCount(QuestActionInfo);
            if (argCount <= 0)
            {
                error = "SETITEMEVENT requires item name";
                return false;
            }

            var positional = new List<string>();
            for (var i = 0; i < argCount; i++)
            {
                var arg = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, i)).Trim();
                if (string.IsNullOrWhiteSpace(arg))
                {
                    continue;
                }

                if (TryApplyItemEventNamedArg(PlayObject, request, arg, out error))
                {
                    if (!string.IsNullOrWhiteSpace(error))
                    {
                        return false;
                    }

                    continue;
                }

                positional.Add(arg);
            }

            ApplyItemEventPositionalArgs(PlayObject, request, positional);
            if (string.IsNullOrWhiteSpace(request.ItemName))
            {
                error = "SETITEMEVENT item name is empty";
                return false;
            }

            return true;
        }

        private bool TryApplyItemEventNamedArg(
            TPlayObject PlayObject,
            ItemEventRequest request,
            string arg,
            out string error)
        {
            error = string.Empty;
            var splitIndex = arg.IndexOf('=');
            if (splitIndex <= 0)
            {
                return false;
            }

            var name = arg.Substring(0, splitIndex).Trim().ToUpperInvariant();
            var value = arg.Substring(splitIndex + 1).Trim();
            switch (name)
            {
                case "KEY":
                case "ID":
                    request.Key = value;
                    return true;
                case "ITEM":
                case "ITEMNAME":
                case "NAME":
                    request.ItemName = value;
                    return true;
                case "TYPE":
                case "EVENT":
                case "ACTION":
                    request.EventType = value;
                    return true;
                case "LABEL":
                case "GOTO":
                case "CALL":
                    request.Label = value;
                    return true;
                case "MAP":
                    request.MapName = value;
                    return true;
                case "NPC":
                    request.NpcName = value;
                    return true;
                case "ENABLE":
                case "ENABLED":
                    if (!TryResolveItemEventBool(PlayObject, value, out var enabled))
                    {
                        error = "SETITEMEVENT enabled invalid";
                        return true;
                    }

                    request.Enabled = enabled;
                    return true;
                case "COUNT":
                case "MAX":
                case "MAXCOUNT":
                    if (!TryResolveActionInt(PlayObject, value, out var maxCount) || maxCount < 0)
                    {
                        error = "SETITEMEVENT max count invalid";
                        return true;
                    }

                    request.MaxTriggerCount = maxCount;
                    return true;
                case "ONCE":
                case "REMOVE":
                    if (!TryResolveItemEventBool(PlayObject, value, out var remove))
                    {
                        error = "SETITEMEVENT remove flag invalid";
                        return true;
                    }

                    request.RemoveAfterTrigger = remove;
                    if (remove && request.MaxTriggerCount == 0)
                    {
                        request.MaxTriggerCount = 1;
                    }
                    return true;
                default:
                    return false;
            }
        }

        private void ApplyItemEventPositionalArgs(TPlayObject PlayObject, ItemEventRequest request, IList<string> args)
        {
            if (args == null || args.Count == 0)
            {
                return;
            }

            var index = 0;
            request.ItemName = args[index++];
            if (index < args.Count && IsItemEventTypeToken(args[index]))
            {
                request.EventType = args[index++];
            }

            if (index < args.Count && IsItemEventLabelToken(args[index]))
            {
                request.Label = args[index++];
            }

            if (index < args.Count && string.IsNullOrWhiteSpace(request.MapName) && IsActionMapName(PlayObject, args[index]))
            {
                request.MapName = args[index++];
            }

            if (index < args.Count && string.IsNullOrWhiteSpace(request.Label) && IsItemEventLabelToken(args[index]))
            {
                request.Label = args[index++];
            }

            if (index < args.Count && string.IsNullOrWhiteSpace(request.Key))
            {
                request.Key = args[index++];
            }

            if (index < args.Count && TryResolveActionInt(PlayObject, args[index], out var maxCount) && maxCount >= 0)
            {
                request.MaxTriggerCount = maxCount;
                request.RemoveAfterTrigger = maxCount == 1;
                index++;
            }

            if (index < args.Count && TryResolveItemEventBool(PlayObject, args[index], out var enabled))
            {
                request.Enabled = enabled;
            }
        }

        private static bool IsItemEventTypeToken(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var normalized = ItemEventRuntimeService.NormalizeEventType(value);
            return string.Equals(normalized, ItemEventTypes.Any, StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, ItemEventTypes.Use, StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, ItemEventTypes.TakeOn, StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, ItemEventTypes.TakeOff, StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, ItemEventTypes.PickUp, StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, ItemEventTypes.Drop, StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, ItemEventTypes.MapTouch, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsItemEventLabelToken(string value)
        {
            return !string.IsNullOrWhiteSpace(value) && value.TrimStart().StartsWith("@", StringComparison.Ordinal);
        }

        private bool TryResolveItemEventBool(TPlayObject PlayObject, string value, out bool result)
        {
            var text = ResolveActionText(PlayObject, value).Trim();
            switch (text.ToUpperInvariant())
            {
                case "1":
                case "TRUE":
                case "ON":
                case "YES":
                case "ENABLE":
                case "ENABLED":
                    result = true;
                    return true;
                case "0":
                case "FALSE":
                case "OFF":
                case "NO":
                case "DISABLE":
                case "DISABLED":
                    result = false;
                    return true;
                default:
                    result = false;
                    return false;
            }
        }
    }
}
