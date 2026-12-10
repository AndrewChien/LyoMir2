using GameSvr.Scripting;

namespace GameSvr
{
    public partial class NormNpc
    {
        private bool ActionOfSetAreaAttr(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryBuildSetAreaAttrRequest(PlayObject, QuestActionInfo, out var request, out var error))
            {
                ScriptActionError(PlayObject, error, QuestActionInfo, M2Share.sSC_SETAREAATTR);
                return false;
            }

            if (!M2Share.RuntimeServices.AreaFlags.TrySetAreaAttr(request, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_SETAREAATTR);
                return false;
            }

            return true;
        }

        private bool ActionOfTestFlag(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryBuildTestFlagRequest(PlayObject, QuestActionInfo, out var request, out var error))
            {
                ScriptActionError(PlayObject, error, QuestActionInfo, M2Share.sSC_TESTFLAG);
                return false;
            }

            if (!M2Share.RuntimeServices.AreaFlags.TryTestFlag(request, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_TESTFLAG);
                return false;
            }

            return true;
        }

        private bool ActionOfApplyFlag(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryBuildApplyFlagRequest(PlayObject, QuestActionInfo, out var key, out var hasAttribute, out var attribute, out var restoreOriginal, out var error))
            {
                ScriptActionError(PlayObject, error, QuestActionInfo, M2Share.sSC_APPLYFLAG);
                return false;
            }

            if (!M2Share.RuntimeServices.AreaFlags.TryApplyFlag(key, hasAttribute, attribute, restoreOriginal, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_APPLYFLAG);
                return false;
            }

            return true;
        }

        private bool ActionOfPasteFlag(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryBuildPasteFlagRequest(PlayObject, QuestActionInfo, out var request, out var error))
            {
                ScriptActionError(PlayObject, error, QuestActionInfo, M2Share.sSC_PASTEFLAG);
                return false;
            }

            if (!M2Share.RuntimeServices.AreaFlags.TryPasteFlag(request, out var message))
            {
                ScriptActionError(PlayObject, message, QuestActionInfo, M2Share.sSC_PASTEFLAG);
                return false;
            }

            return true;
        }

        private bool TryBuildSetAreaAttrRequest(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            out AreaFlagRequest request,
            out string error)
        {
            request = new AreaFlagRequest();
            error = string.Empty;

            if (GetActionArgCount(QuestActionInfo) < 6)
            {
                error = "SETAREAATTR 参数不足，格式: SETAREAATTR 地图 X Y 宽 高 属性 [Key] [Flag]";
                return false;
            }

            if (!TryResolveAreaFlagRectangle(PlayObject, QuestActionInfo, out request, out error))
            {
                return false;
            }

            if (!TryResolveAreaFlagAttribute(PlayObject, GetActionArg(QuestActionInfo, 5), out var attribute))
            {
                error = "区域属性无效";
                return false;
            }

            request.HasAttribute = true;
            request.Attribute = attribute;
            request.Key = ResolveAreaFlagActionKey(PlayObject, GetActionArg(QuestActionInfo, 6));
            request.Flag = ResolveAreaFlagActionInt(PlayObject, QuestActionInfo, 7, 0);
            return true;
        }

        private bool TryBuildTestFlagRequest(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            out AreaFlagRequest request,
            out string error)
        {
            request = new AreaFlagRequest();
            error = string.Empty;
            var argCount = GetActionArgCount(QuestActionInfo);
            if (argCount < 5)
            {
                request.Key = ResolveAreaFlagActionKey(PlayObject, GetActionArg(QuestActionInfo, 0));
                return true;
            }

            if (!TryResolveAreaFlagRectangle(PlayObject, QuestActionInfo, out request, out error))
            {
                return false;
            }

            var tailIndex = 5;
            if (TryResolveAreaFlagAttribute(PlayObject, GetActionArg(QuestActionInfo, tailIndex), out var attribute))
            {
                request.HasAttribute = true;
                request.Attribute = attribute;
                tailIndex++;
            }

            request.Key = ResolveAreaFlagActionKey(PlayObject, GetActionArg(QuestActionInfo, tailIndex));
            request.Flag = ResolveAreaFlagActionInt(PlayObject, QuestActionInfo, tailIndex + 1, 0);
            return true;
        }

        private bool TryBuildApplyFlagRequest(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            out string key,
            out bool hasAttribute,
            out int attribute,
            out bool restoreOriginal,
            out string error)
        {
            key = AreaFlagRuntimeService.NormalizeKey(string.Empty);
            hasAttribute = false;
            attribute = 0;
            restoreOriginal = false;
            error = string.Empty;

            var argCount = GetActionArgCount(QuestActionInfo);
            if (argCount <= 0)
            {
                return true;
            }

            var firstArg = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
            if (IsAreaFlagRestoreToken(firstArg))
            {
                restoreOriginal = true;
                return true;
            }

            key = AreaFlagRuntimeService.NormalizeKey(firstArg);
            if (argCount <= 1)
            {
                return true;
            }

            var secondArg = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 1)).Trim();
            if (IsAreaFlagRestoreToken(secondArg))
            {
                restoreOriginal = true;
                return true;
            }

            if (!TryResolveAreaFlagAttribute(PlayObject, GetActionArg(QuestActionInfo, 1), out attribute))
            {
                error = "区域属性无效";
                return false;
            }

            hasAttribute = true;
            return true;
        }

        private bool TryBuildPasteFlagRequest(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            out AreaFlagPasteRequest request,
            out string error)
        {
            request = new AreaFlagPasteRequest();
            error = string.Empty;
            var argCount = GetActionArgCount(QuestActionInfo);
            if (argCount < 3)
            {
                error = "PASTEFLAG 参数不足，格式: PASTEFLAG SourceKey 地图 X Y [DestKey] [属性]";
                return false;
            }

            request.SourceKey = ResolveAreaFlagActionKey(PlayObject, GetActionArg(QuestActionInfo, 0));
            var coordinateIndex = 1;
            if (!TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, coordinateIndex), out var x)
                || !TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, coordinateIndex + 1), out var y))
            {
                if (argCount < 4)
                {
                    error = "PASTEFLAG 坐标参数无效";
                    return false;
                }

                request.MapName = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 1)).Trim();
                coordinateIndex = 2;
                if (!TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, coordinateIndex), out x)
                    || !TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, coordinateIndex + 1), out y))
                {
                    error = "PASTEFLAG 坐标参数无效";
                    return false;
                }
            }

            if (!TryNormalizeAreaFlagCoordinate(x, y, out var mapX, out var mapY))
            {
                error = "PASTEFLAG 坐标超出范围";
                return false;
            }

            request.X = mapX;
            request.Y = mapY;
            ResolveAreaFlagPasteTail(PlayObject, QuestActionInfo, coordinateIndex + 2, request, out error);
            return string.IsNullOrEmpty(error);
        }

        private bool TryResolveAreaFlagRectangle(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            out AreaFlagRequest request,
            out string error)
        {
            request = new AreaFlagRequest();
            error = string.Empty;

            var mapName = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
            if (string.IsNullOrWhiteSpace(mapName)
                || !TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 1), out var x)
                || !TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 2), out var y)
                || !TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 3), out var width)
                || !TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 4), out var height))
            {
                error = "区域坐标参数无效";
                return false;
            }

            if (!TryNormalizeAreaFlagCoordinate(x, y, out var mapX, out var mapY))
            {
                error = "区域坐标超出范围";
                return false;
            }

            if (width <= 0 || height <= 0)
            {
                error = "区域尺寸无效";
                return false;
            }

            request.MapName = mapName;
            request.HasArea = true;
            request.X = mapX;
            request.Y = mapY;
            request.Width = width;
            request.Height = height;
            return true;
        }

        private void ResolveAreaFlagPasteTail(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            int tailIndex,
            AreaFlagPasteRequest request,
            out string error)
        {
            error = string.Empty;
            var tailArg = GetActionArg(QuestActionInfo, tailIndex);
            if (string.IsNullOrWhiteSpace(tailArg))
            {
                return;
            }

            if (TryResolveAreaFlagAttribute(PlayObject, tailArg, out var attribute))
            {
                request.HasAttribute = true;
                request.Attribute = attribute;
                return;
            }

            request.DestinationKey = ResolveAreaFlagActionKey(PlayObject, tailArg);
            var attributeArg = GetActionArg(QuestActionInfo, tailIndex + 1);
            if (string.IsNullOrWhiteSpace(attributeArg))
            {
                return;
            }

            if (!TryResolveAreaFlagAttribute(PlayObject, attributeArg, out attribute))
            {
                error = "区域属性无效";
                return;
            }

            request.HasAttribute = true;
            request.Attribute = attribute;
        }

        private bool TryResolveAreaFlagAttribute(TPlayObject PlayObject, string value, out int attribute)
        {
            attribute = 0;
            var text = ResolveActionText(PlayObject, value).Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            if (TryResolveActionInt(PlayObject, value, out var numeric))
            {
                if (numeric >= 0 && numeric <= 2)
                {
                    attribute = numeric;
                    return true;
                }

                return false;
            }

            switch (text.ToUpperInvariant())
            {
                case "WALK":
                case "CANWALK":
                case "PASS":
                case "OPEN":
                    attribute = 0;
                    return true;
                case "HIGHWALL":
                case "HIGH":
                    attribute = 1;
                    return true;
                case "LOWWALL":
                case "LOW":
                case "WALL":
                case "BLOCK":
                case "BLOCKED":
                case "NOWALK":
                case "CLOSE":
                    attribute = 2;
                    return true;
                default:
                    return false;
            }
        }

        private int ResolveAreaFlagActionInt(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo, int index, int defaultValue)
        {
            var arg = GetActionArg(QuestActionInfo, index);
            if (string.IsNullOrWhiteSpace(arg))
            {
                return defaultValue;
            }

            return ResolveActionInt(PlayObject, arg, 0, defaultValue);
        }

        private string ResolveAreaFlagActionKey(TPlayObject PlayObject, string value)
        {
            return AreaFlagRuntimeService.NormalizeKey(ResolveActionText(PlayObject, value));
        }

        private static bool TryNormalizeAreaFlagCoordinate(int x, int y, out short mapX, out short mapY)
        {
            mapX = 0;
            mapY = 0;
            if (x < 0 || x > short.MaxValue || y < 0 || y > short.MaxValue)
            {
                return false;
            }

            mapX = (short)x;
            mapY = (short)y;
            return true;
        }

        private static bool IsAreaFlagRestoreToken(string value)
        {
            switch ((value ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "RESTORE":
                case "RESET":
                case "ORIGINAL":
                case "UNDO":
                    return true;
                default:
                    return false;
            }
        }
    }
}
