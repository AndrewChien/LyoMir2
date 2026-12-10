using GameSvr.Scripting;

namespace GameSvr
{
    public partial class NormNpc
    {
        private delegate bool SetGmeIntegerValue(string key, int value, out string message);

        private bool ActionOfSetGmeMap(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var argCount = GetActionArgCount(QuestActionInfo);
            var key = string.Empty;
            var mapIndex = 0;
            if (argCount >= 2 && !IsActionMapName(PlayObject, GetActionArg(QuestActionInfo, 0)))
            {
                key = ResolveGmeActionKey(PlayObject, GetActionArg(QuestActionInfo, 0));
                mapIndex = 1;
            }

            var mapName = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, mapIndex)).Trim();
            if (!M2Share.RuntimeServices.Gme.TrySetMap(key, mapName, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_SETGMEMAP);
                return false;
            }

            return true;
        }

        private bool ActionOfSetGmePoint(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveSetGmePointArgs(PlayObject, QuestActionInfo, out var key, out var mapName, out var x, out var y))
            {
                ScriptActionError(PlayObject, "GME 坐标参数无效", QuestActionInfo, M2Share.sSC_SETGMEPOINT);
                return false;
            }

            if (!M2Share.RuntimeServices.Gme.TrySetPoint(key, mapName, x, y, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_SETGMEPOINT);
                return false;
            }

            return true;
        }

        private bool ActionOfSetGmeTime(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            return ActionOfSetGmeInteger(PlayObject, QuestActionInfo, M2Share.sSC_SETGMETIME, M2Share.RuntimeServices.Gme.TrySetTime);
        }

        private bool ActionOfStartNewGme(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var key = ResolveGmeActionKey(PlayObject, GetActionArg(QuestActionInfo, 0));
            if (!M2Share.RuntimeServices.Gme.TryStart(key, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_STARTNEWGME);
                return false;
            }

            return true;
        }

        private bool ActionOfFinishGme(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var key = ResolveGmeActionKey(PlayObject, GetActionArg(QuestActionInfo, 0));
            if (!M2Share.RuntimeServices.Gme.TryFinish(key, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_FINISHGME);
                return false;
            }

            return true;
        }

        private bool ActionOfContinueGme(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var key = ResolveGmeActionKey(PlayObject, GetActionArg(QuestActionInfo, 0));
            if (!M2Share.RuntimeServices.Gme.TryContinue(key, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_CONTINUEGME);
                return false;
            }

            return true;
        }

        private bool ActionOfSetGmePlayTime(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            return ActionOfSetGmeInteger(PlayObject, QuestActionInfo, M2Share.sSC_SETGMEPLAYTIME, M2Share.RuntimeServices.Gme.TrySetPlayTime);
        }

        private bool ActionOfSetGmePauseTime(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var mode = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
            if (string.Equals(mode, "PAUSE", StringComparison.OrdinalIgnoreCase))
            {
                if (!M2Share.RuntimeServices.Gme.TryPause(string.Empty, out var message))
                {
                    ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_SETGMEPAUSETIME);
                    return false;
                }

                return true;
            }

            return ActionOfSetGmeInteger(PlayObject, QuestActionInfo, M2Share.sSC_SETGMEPAUSETIME, M2Share.RuntimeServices.Gme.TrySetPauseTime);
        }

        private bool ActionOfSetGmeLimitUser(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            return ActionOfSetGmeInteger(PlayObject, QuestActionInfo, M2Share.sSC_SETGMELIMITUSER, M2Share.RuntimeServices.Gme.TrySetLimitUser);
        }

        private bool ActionOfMoveToGmeMap(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var key = ResolveGmeActionKey(PlayObject, GetActionArg(QuestActionInfo, 0));
            if (!M2Share.RuntimeServices.Gme.TryEnter(PlayObject, key, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_MOVETOGMEMAP);
                return false;
            }

            return true;
        }

        private bool ConditionOfCheckGmeTerm(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var key = string.Empty;
            var fieldIndex = 0;
            if (!IsGmeConditionField(ResolveConditionText(PlayObject, GetGmeConditionArg(QuestConditionInfo, 0)))
                && !string.IsNullOrWhiteSpace(GetGmeConditionArg(QuestConditionInfo, 1)))
            {
                key = ResolveGmeConditionKey(PlayObject, GetGmeConditionArg(QuestConditionInfo, 0));
                fieldIndex = 1;
            }

            if (!M2Share.RuntimeServices.Gme.TryGetSnapshot(key, out var snapshot))
            {
                return false;
            }

            var field = ResolveConditionText(PlayObject, GetGmeConditionArg(QuestConditionInfo, fieldIndex)).Trim();
            if (string.IsNullOrWhiteSpace(field))
            {
                return snapshot.Open && !snapshot.Paused;
            }

            if (!TryGetGmeSnapshotValue(snapshot, field, out var currentValue))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKGMETERM);
                return false;
            }

            var method = ResolveConditionOperator(PlayObject, GetGmeConditionArg(QuestConditionInfo, fieldIndex + 1));
            var compareValue = ResolveConditionInt(PlayObject, GetGmeConditionArg(QuestConditionInfo, fieldIndex + 2), int.MinValue);
            if (!IsCompareOperator(method) || compareValue == int.MinValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKGMETERM);
                return false;
            }

            return CompareScriptValue(currentValue, method, compareValue);
        }

        private bool ConditionOfCheckOpenGme(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var key = ResolveGmeConditionKey(PlayObject, QuestConditionInfo.sParam1);
            return M2Share.RuntimeServices.Gme.CheckOpen(key);
        }

        private bool ConditionOfCheckEnterGmeMap(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var key = ResolveGmeConditionKey(PlayObject, QuestConditionInfo.sParam1);
            return M2Share.RuntimeServices.Gme.CanEnter(PlayObject, key, out _);
        }

        private bool ActionOfSetGmeInteger(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            string commandName,
            SetGmeIntegerValue setter)
        {
            if (!TryResolveGmeIntegerArgs(PlayObject, QuestActionInfo, out var key, out var value))
            {
                ScriptActionError(PlayObject, "GME 数值参数无效", QuestActionInfo, commandName);
                return false;
            }

            if (!setter(key, value, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, commandName);
                return false;
            }

            return true;
        }

        private bool TryResolveSetGmePointArgs(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            out string key,
            out string mapName,
            out int x,
            out int y)
        {
            key = string.Empty;
            mapName = string.Empty;
            x = -1;
            y = -1;

            var argCount = GetActionArgCount(QuestActionInfo);
            if (argCount >= 4 && !IsActionMapName(PlayObject, GetActionArg(QuestActionInfo, 0)))
            {
                key = ResolveGmeActionKey(PlayObject, GetActionArg(QuestActionInfo, 0));
                mapName = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 1)).Trim();
                return TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 2), out x)
                    && TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 3), out y);
            }

            if (argCount >= 3 && IsActionMapName(PlayObject, GetActionArg(QuestActionInfo, 0)))
            {
                mapName = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
                return TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 1), out x)
                    && TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 2), out y);
            }

            return argCount >= 2
                && TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 0), out x)
                && TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 1), out y);
        }

        private bool TryResolveGmeIntegerArgs(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo, out string key, out int value)
        {
            key = string.Empty;
            value = 0;
            var argCount = GetActionArgCount(QuestActionInfo);
            if (argCount <= 0)
            {
                return false;
            }

            if (argCount >= 2 && !TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 0), out value))
            {
                key = ResolveGmeActionKey(PlayObject, GetActionArg(QuestActionInfo, 0));
                return TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 1), out value);
            }

            return TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 0), out value);
        }

        private bool TryGetGmeSnapshotValue(GmeRuntimeSnapshot snapshot, string field, out int value)
        {
            value = 0;
            switch ((field ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "OPEN":
                case "ISOPEN":
                    value = snapshot.Open ? 1 : 0;
                    return true;
                case "PAUSED":
                case "PAUSE":
                    value = snapshot.Paused ? 1 : 0;
                    return true;
                case "HASPOINT":
                    value = snapshot.HasPoint ? 1 : 0;
                    return true;
                case "X":
                    value = snapshot.PointX;
                    return true;
                case "Y":
                    value = snapshot.PointY;
                    return true;
                case "TIME":
                case "DURATION":
                case "DURATIONSECONDS":
                    value = snapshot.DurationSeconds;
                    return true;
                case "PLAYTIME":
                    value = snapshot.PlayTimeSeconds;
                    return true;
                case "PAUSETIME":
                    value = snapshot.PauseTimeSeconds;
                    return true;
                case "LIMIT":
                case "LIMITUSER":
                case "USERLIMIT":
                    value = snapshot.LimitUser;
                    return true;
                case "USERCOUNT":
                case "COUNT":
                    value = snapshot.OpenUserCount;
                    return true;
                case "REMAIN":
                case "REMAINING":
                case "REMAININGSECONDS":
                    value = snapshot.RemainingSeconds > int.MaxValue ? int.MaxValue : (int)snapshot.RemainingSeconds;
                    return true;
                default:
                    return false;
            }
        }

        private bool IsActionMapName(TPlayObject PlayObject, string value)
        {
            var mapName = ResolveActionText(PlayObject, value).Trim();
            return !string.IsNullOrWhiteSpace(mapName) && M2Share.MapManager?.FindMap(mapName) != null;
        }

        private static bool IsGmeConditionField(string value)
        {
            switch ((value ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "":
                case "OPEN":
                case "ISOPEN":
                case "PAUSED":
                case "PAUSE":
                case "HASPOINT":
                case "X":
                case "Y":
                case "TIME":
                case "DURATION":
                case "DURATIONSECONDS":
                case "PLAYTIME":
                case "PAUSETIME":
                case "LIMIT":
                case "LIMITUSER":
                case "USERLIMIT":
                case "USERCOUNT":
                case "COUNT":
                case "REMAIN":
                case "REMAINING":
                case "REMAININGSECONDS":
                    return true;
                default:
                    return false;
            }
        }

        private string ResolveGmeActionKey(TPlayObject PlayObject, string value)
        {
            return GmeRuntimeService.NormalizeKey(ResolveActionText(PlayObject, value));
        }

        private string ResolveGmeConditionKey(TPlayObject PlayObject, string value)
        {
            return GmeRuntimeService.NormalizeKey(ResolveConditionText(PlayObject, value));
        }

        private static string GetGmeConditionArg(TQuestConditionInfo QuestConditionInfo, int index)
        {
            if (QuestConditionInfo == null)
            {
                return string.Empty;
            }

            return index switch
            {
                0 => QuestConditionInfo.sParam1,
                1 => QuestConditionInfo.sParam2,
                2 => QuestConditionInfo.sParam3,
                3 => QuestConditionInfo.sParam4,
                4 => QuestConditionInfo.sParam5,
                5 => QuestConditionInfo.sParam6,
                6 => QuestConditionInfo.sParam7,
                7 => QuestConditionInfo.sParam8,
                _ => string.Empty
            } ?? string.Empty;
        }
    }
}
