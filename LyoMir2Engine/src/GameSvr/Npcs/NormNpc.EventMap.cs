using GameSvr.Scripting;

namespace GameSvr
{
    public partial class NormNpc
    {
        private bool ActionOfSetEventMap(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryBuildSetEventMapRequest(PlayObject, QuestActionInfo, out var request, out var error))
            {
                ScriptActionError(PlayObject, error, QuestActionInfo, M2Share.sSC_SETEVENTMAP);
                return false;
            }

            if (!M2Share.RuntimeServices.EventMaps.TrySetEventMap(request, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_SETEVENTMAP);
                return false;
            }

            return true;
        }

        private bool ActionOfResetEventMap(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var selector = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
            if (!M2Share.RuntimeServices.EventMaps.TryResetEventMap(selector, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_RESETEVENTMAP);
                return false;
            }

            return true;
        }

        private bool ActionOfSetEventDamage(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryBuildSetEventDamageRequest(PlayObject, QuestActionInfo, out var request, out var error))
            {
                ScriptActionError(PlayObject, error, QuestActionInfo, M2Share.sSC_SETEVENTDAMAGE);
                return false;
            }

            if (!M2Share.RuntimeServices.EventMaps.TrySetEventDamage(request, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_SETEVENTDAMAGE);
                return false;
            }

            return true;
        }

        private bool TryBuildSetEventMapRequest(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            out EventMapRequest request,
            out string error)
        {
            request = new EventMapRequest();
            error = string.Empty;
            var argCount = GetActionArgCount(QuestActionInfo);
            if (argCount <= 0)
            {
                error = "SETEVENTMAP requires map";
                return false;
            }

            var mapIndex = 0;
            if (argCount >= 2
                && !IsActionMapName(PlayObject, GetActionArg(QuestActionInfo, 0))
                && IsActionMapName(PlayObject, GetActionArg(QuestActionInfo, 1)))
            {
                request.Key = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
                mapIndex = 1;
            }

            request.MapName = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, mapIndex)).Trim();
            if (string.IsNullOrWhiteSpace(request.MapName))
            {
                error = "SETEVENTMAP map is empty";
                return false;
            }

            for (var index = mapIndex + 1; index < argCount; index++)
            {
                var value = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, index)).Trim();
                if (TryResolveEventBool(value, out var enabled))
                {
                    request.Enabled = enabled;
                    continue;
                }

                if (string.IsNullOrWhiteSpace(request.EnterLabel))
                {
                    request.EnterLabel = NormalizeEventLabel(value);
                    continue;
                }

                if (string.IsNullOrWhiteSpace(request.LeaveLabel))
                {
                    request.LeaveLabel = NormalizeEventLabel(value);
                }
            }

            return true;
        }

        private bool TryBuildSetEventDamageRequest(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            out EventDamageRequest request,
            out string error)
        {
            request = new EventDamageRequest();
            error = string.Empty;
            var argCount = GetActionArgCount(QuestActionInfo);
            if (argCount <= 0)
            {
                error = "SETEVENTDAMAGE requires map or clear selector";
                return false;
            }

            var firstArg = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
            if (IsEventClearToken(firstArg))
            {
                request.Clear = true;
                request.Key = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 1)).Trim();
                request.MapName = request.Key;
                return true;
            }

            var mapIndex = 0;
            if (argCount >= 2
                && !IsActionMapName(PlayObject, GetActionArg(QuestActionInfo, 0))
                && IsActionMapName(PlayObject, GetActionArg(QuestActionInfo, 1)))
            {
                request.Key = firstArg;
                mapIndex = 1;
            }

            request.MapName = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, mapIndex)).Trim();
            if (string.IsNullOrWhiteSpace(request.MapName))
            {
                error = "SETEVENTDAMAGE map is empty";
                return false;
            }

            var tailIndex = mapIndex + 1;
            if (tailIndex >= argCount)
            {
                error = "SETEVENTDAMAGE requires damage rule";
                return false;
            }

            var tailFirst = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, tailIndex)).Trim();
            if (IsEventClearToken(tailFirst))
            {
                request.Clear = true;
                return true;
            }

            return TryResolveEventDamageTail(PlayObject, QuestActionInfo, tailIndex, argCount, request, out error);
        }

        private bool TryResolveEventDamageTail(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            int startIndex,
            int argCount,
            EventDamageRequest request,
            out string error)
        {
            error = string.Empty;
            var index = startIndex;
            if (TryResolveEventDamageKind(PlayObject, GetActionArg(QuestActionInfo, index), out var leadingKind))
            {
                request.DamageKind = leadingKind;
                index++;
            }

            if (index >= argCount)
            {
                error = "SETEVENTDAMAGE rule is empty";
                return false;
            }

            if (TryResolveEventDamageMode(PlayObject, GetActionArg(QuestActionInfo, index), out var mode))
            {
                request.Mode = mode;
                index++;
                if (index >= argCount || !TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, index), out var modeValue))
                {
                    error = "SETEVENTDAMAGE value invalid";
                    return false;
                }

                ApplyEventDamageModeValue(request, mode, modeValue);
                index++;
            }
            else if (TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, index), out var percent))
            {
                request.Mode = EventDamageMode.Percent;
                request.Percent = percent;
                index++;
            }
            else
            {
                error = "SETEVENTDAMAGE rule invalid";
                return false;
            }

            var addDamageSet = request.Mode == EventDamageMode.Add;
            for (; index < argCount; index++)
            {
                if (TryResolveEventDamageKind(PlayObject, GetActionArg(QuestActionInfo, index), out var damageKind))
                {
                    request.DamageKind = damageKind;
                    continue;
                }

                if (!addDamageSet && TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, index), out var addDamage))
                {
                    request.AddDamage = addDamage;
                    addDamageSet = true;
                    continue;
                }

                error = "SETEVENTDAMAGE extra argument invalid";
                return false;
            }

            return true;
        }

        private static void ApplyEventDamageModeValue(EventDamageRequest request, EventDamageMode mode, int value)
        {
            switch (mode)
            {
                case EventDamageMode.Add:
                    request.AddDamage = value;
                    break;
                case EventDamageMode.Fixed:
                    request.FixedDamage = value;
                    break;
                default:
                    request.Percent = value;
                    break;
            }
        }

        private bool TryResolveEventDamageMode(TPlayObject PlayObject, string value, out EventDamageMode mode)
        {
            var modeText = ResolveActionText(PlayObject, value).Trim().ToUpperInvariant();
            switch (modeText)
            {
                case "PERCENT":
                case "RATE":
                case "MUL":
                case "MULTIPLY":
                case "*":
                    mode = EventDamageMode.Percent;
                    return true;
                case "ADD":
                case "PLUS":
                case "+":
                    mode = EventDamageMode.Add;
                    return true;
                case "FIXED":
                case "SET":
                case "=":
                    mode = EventDamageMode.Fixed;
                    return true;
                default:
                    mode = EventDamageMode.Percent;
                    return false;
            }
        }

        private bool TryResolveEventDamageKind(TPlayObject PlayObject, string value, out string damageKind)
        {
            var kindText = ResolveActionText(PlayObject, value).Trim();
            var normalized = EventMapRuntimeService.NormalizeDamageKind(kindText);
            if (string.IsNullOrWhiteSpace(kindText))
            {
                damageKind = EventDamageKinds.All;
                return false;
            }

            switch (kindText.ToUpperInvariant())
            {
                case "ALL":
                case "*":
                case "HIT":
                case "PHYSIC":
                case "PHYSICAL":
                case "PHY":
                case "MAG":
                case "MAGIC":
                case "SPELL":
                    damageKind = normalized;
                    return true;
                default:
                    damageKind = EventDamageKinds.All;
                    return false;
            }
        }

        private static bool TryResolveEventBool(string value, out bool result)
        {
            switch ((value ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "1":
                case "ON":
                case "OPEN":
                case "TRUE":
                case "ENABLE":
                case "ENABLED":
                    result = true;
                    return true;
                case "0":
                case "OFF":
                case "CLOSE":
                case "FALSE":
                case "DISABLE":
                case "DISABLED":
                    result = false;
                    return true;
                default:
                    result = true;
                    return false;
            }
        }

        private static bool IsEventClearToken(string value)
        {
            switch ((value ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "CLEAR":
                case "RESET":
                case "REMOVE":
                case "OFF":
                    return true;
                default:
                    return false;
            }
        }

        private static string NormalizeEventLabel(string value)
        {
            value = (value ?? string.Empty).Trim();
            return value == "-" || value.Equals("NONE", StringComparison.OrdinalIgnoreCase)
                ? string.Empty
                : value;
        }
    }
}
