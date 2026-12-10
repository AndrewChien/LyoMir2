using SystemModule;
using SystemModule.Common;
using GameSvr.Scripting;

namespace GameSvr
{
    public partial class NormNpc
    {
        private const int ScriptItemStoneSlotCount = 8;

        private enum FoundryMaterialKind
        {
            Item,
            Gold,
            GameGold,
            CreditPoint,
            GamePoint
        }

        private sealed class FoundryMaterialRequirement
        {
            public string Name;
            public int Count;
            public ushort RequiredDura;
            public int FailDisappear;
            public FoundryMaterialKind Kind;
        }

        private bool ConditionOfCheckAccountIPList(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            bool result = false;
            string sLine;
            string sName = string.Empty;
            string sIPaddr;
            var sCharName = PlayObject.m_sCharName;
            var sCharAccount = PlayObject.m_sUserID;
            var sCharIPaddr = PlayObject.m_sIPaddr;
            var LoadList = new StringList();
            var listFileName = ResolveEnvirConditionFilePath(PlayObject, QuestConditionInfo.sParam1);
            if (File.Exists(listFileName))
            {
                LoadList.LoadFromFile(listFileName);
                for (var i = 0; i < LoadList.Count; i++)
                {
                    sLine = LoadList[i];
                    if (string.IsNullOrWhiteSpace(sLine) || sLine.TrimStart()[0] == ';')
                    {
                        continue;
                    }
                    sIPaddr = HUtil32.GetValidStr3(sLine, ref sName, new string[] { " ", "/", "\t" });
                    sIPaddr = sIPaddr.Trim();
                    if (string.Equals(sName, sCharAccount, StringComparison.OrdinalIgnoreCase)
                        && string.Equals(sIPaddr, sCharIPaddr, StringComparison.OrdinalIgnoreCase))
                    {
                        result = true;
                        break;
                    }
                }
            }
            else
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKACCOUNTIPLIST);
            }
            return result;
        }

        private bool ConditionOfCheckBagSize(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            var nSize = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, QuestConditionInfo.nParam1);
            if ((nSize <= 0) || (nSize > Grobal2.MAXBAGITEM))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKBAGSIZE);
                return result;
            }
            if (PlayObject?.m_ItemList != null && PlayObject.m_ItemList.Count + nSize <= Grobal2.MAXBAGITEM)
            {
                result = true;
            }
            return result;
        }

        private bool ConditionOfCheckBBCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject?.m_SlaveList == null)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sCHECKBBCOUNT);
                return false;
            }

            var slaveCount = PlayObject.m_SlaveList.Count;
            if (!string.IsNullOrWhiteSpace(QuestConditionInfo.sParam2))
            {
                return TryCompareConditionInt(PlayObject, QuestConditionInfo, slaveCount, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sCHECKBBCOUNT, out var result)
                    && result;
            }

            var count = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            if (count < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sCHECKBBCOUNT);
                return false;
            }

            return slaveCount >= count;
        }

        private bool ConditionOfCheckHumBag(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var chrName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam2);
            var compareCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, -1);
            if (string.IsNullOrWhiteSpace(chrName) || string.IsNullOrWhiteSpace(method) || compareCount < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKHUMBAG);
                return false;
            }

            var targetPlayer = M2Share.UserEngine?.GetPlayObject(chrName);
            if (targetPlayer == null)
            {
                return false;
            }

            var freeBagCount = Grobal2.MAXBAGITEM - targetPlayer.m_ItemList.Count;
            return CompareScriptValue(freeBagCount, method, compareCount);
        }

        private bool ConditionOfCheckDummyCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var method = QuestConditionInfo.sParam1;
            var compareCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            if (string.IsNullOrWhiteSpace(method) || compareCount == int.MinValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKDUMMYCOUNT);
                return false;
            }

            var dummyCount = M2Share.UserEngine?.SnapshotActiveAIPlayObjects()?.Count ?? 0;
            return CompareScriptValue(dummyCount, method, compareCount);
        }

        private bool ConditionOfCheckMapDummyCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var mapName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            var method = QuestConditionInfo.sParam2;
            var compareCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, int.MinValue);
            if (string.IsNullOrWhiteSpace(mapName) || string.IsNullOrWhiteSpace(method) || compareCount == int.MinValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKMAPDUMMYCOUNT);
                return false;
            }

            var dummyCount = 0;
            foreach (var robot in M2Share.UserEngine?.SnapshotActiveAIPlayObjects() ?? Array.Empty<RobotPlayObject>())
            {
                var robotMapName = robot.m_PEnvir?.sMapName ?? robot.m_sMapName ?? string.Empty;
                if (string.Equals(robotMapName, mapName, StringComparison.OrdinalIgnoreCase))
                {
                    dummyCount++;
                }
            }

            return CompareScriptValue(dummyCount, method, compareCount);
        }

        private bool ConditionOfCheckBonusPoint(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var nTotlePoint = PlayObject.m_BonusAbil?.GetTotalUsePoint() ?? 0;
            nTotlePoint += PlayObject.m_nBonusPoint;
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, nTotlePoint, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKBONUSPOINT, out var result)
                && result;
        }

        private bool ConditionOfCheckHP(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return TryResolveRangeConditionArgs(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKHP, out var minMethod, out var minValue, out var maxMethod, out var maxValue)
                && CompareScriptValue(PlayObject.m_WAbil.HP, minMethod, minValue)
                && CompareScriptValue(PlayObject.m_WAbil.MaxHP, maxMethod, maxValue);
        }

        private bool ConditionOfCheckHpPer(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return ConditionOfCheckAbilityPer(
                PlayObject,
                QuestConditionInfo,
                M2Share.sSC_CHECKHPPER,
                PlayObject?.m_WAbil.HP ?? 0,
                PlayObject?.m_WAbil.MaxHP ?? 0);
        }

        private bool ConditionOfCheckMP(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return TryResolveRangeConditionArgs(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKMP, out var minMethod, out var minValue, out var maxMethod, out var maxValue)
                && CompareScriptValue(PlayObject.m_WAbil.MP, minMethod, minValue)
                && CompareScriptValue(PlayObject.m_WAbil.MaxMP, maxMethod, maxValue);
        }

        private bool ConditionOfCheckMpPer(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return ConditionOfCheckAbilityPer(
                PlayObject,
                QuestConditionInfo,
                M2Share.sSC_CHECKMPPER,
                PlayObject?.m_WAbil.MP ?? 0,
                PlayObject?.m_WAbil.MaxMP ?? 0);
        }

        private bool ConditionOfCheckAbilityPer(
            TPlayObject PlayObject,
            TQuestConditionInfo QuestConditionInfo,
            string commandName,
            int currentValue,
            int maxValue)
        {
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam1);
            var ratioValue = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            var ratioType = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, 0);
            if (PlayObject == null
                || maxValue <= 0
                || ratioValue < 0
                || !IsCompareOperator(method)
                || !TryResolveAbilityPerDenominator(ratioType, out var denominator))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, commandName);
                return false;
            }

            return CompareScriptValue((long)currentValue * denominator, method, (long)maxValue * ratioValue);
        }

        private static bool TryResolveAbilityPerDenominator(int ratioType, out int denominator)
        {
            switch (ratioType)
            {
                case 0:
                    denominator = 100;
                    return true;
                case 1:
                    denominator = 1000;
                    return true;
                case 2:
                    denominator = 10000;
                    return true;
                default:
                    denominator = 0;
                    return false;
            }
        }

        private bool ConditionOfCheckDC(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return TryResolveRangeConditionArgs(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKDC, out var minMethod, out var minValue, out var maxMethod, out var maxValue)
                && CompareScriptValue(HUtil32.LoWord(PlayObject.m_WAbil.DC), minMethod, minValue)
                && CompareScriptValue(HUtil32.HiWord(PlayObject.m_WAbil.DC), maxMethod, maxValue);
        }

        private bool ConditionOfCheckMC(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return TryResolveRangeConditionArgs(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKMC, out var minMethod, out var minValue, out var maxMethod, out var maxValue)
                && CompareScriptValue(HUtil32.LoWord(PlayObject.m_WAbil.MC), minMethod, minValue)
                && CompareScriptValue(HUtil32.HiWord(PlayObject.m_WAbil.MC), maxMethod, maxValue);
        }

        private bool ConditionOfCheckSC(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return TryResolveRangeConditionArgs(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKSC, out var minMethod, out var minValue, out var maxMethod, out var maxValue)
                && CompareScriptValue(HUtil32.LoWord(PlayObject.m_WAbil.SC), minMethod, minValue)
                && CompareScriptValue(HUtil32.HiWord(PlayObject.m_WAbil.SC), maxMethod, maxValue);
        }

        private bool ConditionOfCheckExp(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return TryCompareConditionLong(PlayObject, QuestConditionInfo, PlayObject.m_Abil.Exp, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 1, M2Share.sSC_CHECKEXP, out var result)
                && result;
        }

        private bool ConditionOfCheckFlourishPoint(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject.m_MyGuild == null)
            {
                return false;
            }
            var Guild = PlayObject.m_MyGuild;
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, Guild.Flourishing, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKFLOURISHPOINT, out var result)
                && result;
        }

        private bool ConditionOfCheckChiefItemCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject.m_MyGuild == null)
            {
                return false;
            }
            var Guild = PlayObject.m_MyGuild;
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, Guild.ChiefItemCount, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKGUILDCHIEFITEMCOUNT, out var result)
                && result;
        }

        private bool ConditionOfCheckGuildAuraePoint(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject.m_MyGuild == null)
            {
                return false;
            }
            var Guild = PlayObject.m_MyGuild;
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, Guild.Aurae, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKAURAEPOINT, out var result)
                && result;
        }

        private bool ConditionOfCheckGuildBuildPoint(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject.m_MyGuild == null)
            {
                return false;
            }
            var Guild = PlayObject.m_MyGuild;
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, Guild.BuildPoint, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKBUILDPOINT, out var result)
                && result;
        }

        private bool ConditionOfCheckStabilityPoint(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject.m_MyGuild == null)
            {
                return false;
            }
            var Guild = PlayObject.m_MyGuild;
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, Guild.Stability, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKSTABILITYPOINT, out var result)
                && result;
        }

        private bool ConditionOfCheckGameGold(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, PlayObject.m_nGameGold, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKGAMEGOLD, out var result)
                && result;
        }

        private bool ConditionOfCheckLuckPoint(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var method = QuestConditionInfo.sParam1;
            var value = QuestConditionInfo.sParam2;
            if (string.IsNullOrWhiteSpace(value))
            {
                method = ">=";
                value = QuestConditionInfo.sParam1;
            }

            return TryCompareConditionInt(PlayObject, QuestConditionInfo, PlayObject.m_nLuck, method, value, int.MinValue + 1, M2Share.sSC_CHECKLUCKPOINT, out var result)
                && result;
        }

        private bool ConditionOfCheckGamePoint(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, PlayObject.m_nGamePoint, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKGAMEPOINT, out var result)
                && result;
        }

        private bool ConditionOfCheckGameGlory(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, PlayObject.m_nPayMentPoint, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKGAMEGLORY, out var result)
                && result;
        }

        private bool ConditionOfCheckNation(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var nationId = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            if (nationId < 0 || nationId > NationRuntimeService.MaxNationId)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKNATION);
                return false;
            }

            var currentNationId = PlayObject?.GetScriptNationId() ?? 0;
            return nationId == 0 ? currentNationId == 0 : currentNationId == nationId;
        }

        private bool ConditionOfCheckNationHumCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var nationId = PlayObject?.GetScriptNationId() ?? 0;
            if (nationId <= 0)
            {
                return false;
            }

            var peopleCount = M2Share.RuntimeServices.Nations.GetNationPeopleCount(nationId);
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, peopleCount, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKNATIONHUMCOUNT, out var result)
                && result;
        }

        private bool ConditionOfCheckNationNameExists(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var nationName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            if (string.IsNullOrWhiteSpace(nationName))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKNATIONNAMEEXISTS);
                return false;
            }

            return M2Share.RuntimeServices.Nations.NationNameExists(nationName);
        }

        private bool ConditionOfIsNationKing(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var nationId = 0;
            if (!string.IsNullOrWhiteSpace(QuestConditionInfo.sParam1))
            {
                nationId = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
                if (nationId <= 0 || nationId > NationRuntimeService.MaxNationId)
                {
                    ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_ISNATIONKING);
                    return false;
                }
            }

            return M2Share.RuntimeServices.Nations.IsNationKing(PlayObject?.m_sCharName, nationId);
        }

        private bool ConditionOfCheckGroupCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (!TryGetGroupOwner(PlayObject, out var groupOwner))
            {
                return false;
            }

            var method = QuestConditionInfo.sParam1;
            var nCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            if (!IsCompareOperator(method) || nCount == int.MinValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKGROUPCOUNT);
                return false;
            }

            return CompareScriptValue(groupOwner.m_GroupMembers.Count, method, nCount);
        }

        private bool ConditionOfTestTeam(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (!TryGetGroupOwner(PlayObject, out var groupOwner))
            {
                return false;
            }

            var method = QuestConditionInfo.sParam1;
            if (string.IsNullOrWhiteSpace(method))
            {
                return true;
            }

            var nCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            if (!IsCompareOperator(method) || nCount == int.MinValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_TESTTEAM);
                return false;
            }

            return CompareScriptValue(groupOwner.m_GroupMembers.Count, method, nCount);
        }

        private static bool TryGetGroupOwner(TPlayObject PlayObject, out TBaseObject groupOwner)
        {
            groupOwner = null;
            if (PlayObject?.m_GroupOwner == null)
            {
                return false;
            }

            groupOwner = PlayObject.m_GroupOwner;
            return groupOwner.m_GroupMembers != null && groupOwner.m_GroupMembers.Count > 0;
        }

        private bool ConditionOfIsHigh(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            var mode = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            if (string.IsNullOrWhiteSpace(mode))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_ISHIGH);
                return false;
            }

            var cMode = char.ToUpperInvariant(mode.Trim()[0]);
            switch (cMode)
            {
                case 'L':
                    result = M2Share.g_HighLevelHuman == PlayObject;
                    break;
                case 'P':
                    result = M2Share.g_HighPKPointHuman == PlayObject;
                    break;
                case 'D':
                    result = M2Share.g_HighDCHuman == PlayObject;
                    break;
                case 'M':
                    result = M2Share.g_HighMCHuman == PlayObject;
                    break;
                case 'S':
                    result = M2Share.g_HighSCHuman == PlayObject;
                    break;
                default:
                    ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_ISHIGH);
                    break;
            }
            return result;
        }

        private bool ConditionOfCheckHaveGuild(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return PlayObject.m_MyGuild != null;
        }

        private bool ConditionOfCheckInMapRange(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var mapArg = QuestConditionInfo.sParam1?.Trim() ?? string.Empty;
            var sMapName = string.Equals(mapArg, "SELF", StringComparison.OrdinalIgnoreCase)
                ? PlayObject.m_sMapName
                : ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);

            var nX = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, -1);
            var nY = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, -1);
            var nRange = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam4, -1);
            if ((sMapName == "") || (nX < 0) || (nY < 0) || (nRange < 0))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKINMAPRANGE);
                return false;
            }
            if (string.Compare(PlayObject.m_sMapName, sMapName, StringComparison.OrdinalIgnoreCase) != 0)
            {
                return false;
            }
            if ((Math.Abs(PlayObject.m_nCurrX - nX) <= nRange) && (Math.Abs(PlayObject.m_nCurrY - nY) <= nRange))
            {
                return true;
            }
            return false;
        }

        private bool ConditionOfCheckInMiniMap(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject?.m_PEnvir == null)
            {
                return true;
            }

            var range = PlayObject.m_PEnvir.MiniMapRange;
            if (range == null)
            {
                return true;
            }

            if (range.IsExpired(DateTime.UtcNow))
            {
                PlayObject.m_PEnvir.MiniMapRange = null;
                return true;
            }

            return IsPointInMiniMapRange(range, PlayObject.m_nCurrX, PlayObject.m_nCurrY);
        }

        private static bool IsPointInMiniMapRange(MiniMapRangeInfo range, int x, int y)
        {
            if (range == null)
            {
                return true;
            }

            switch (range.PointType)
            {
                case 1:
                    return IsPointInPolygonOrOnBoundary(range.Points, x, y);
                case 2:
                    return Math.Abs(x - range.CenterX) <= range.Radius
                        && Math.Abs(y - range.CenterY) <= range.Radius;
                case 3:
                    return Math.Abs(x - range.CenterX) + Math.Abs(y - range.CenterY) <= range.Radius;
                default:
                    return false;
            }
        }

        private static bool IsPointInPolygonOrOnBoundary(IReadOnlyList<PointInfo> points, int x, int y)
        {
            if (points == null || points.Count < 3)
            {
                return false;
            }

            var inside = false;
            for (int i = 0, j = points.Count - 1; i < points.Count; j = i++)
            {
                var pi = points[i];
                var pj = points[j];
                if (IsPointOnSegment(pj.nX, pj.nY, pi.nX, pi.nY, x, y))
                {
                    return true;
                }

                if ((pi.nY > y) != (pj.nY > y))
                {
                    var crossX = (double)(pj.nX - pi.nX) * (y - pi.nY) / (pj.nY - pi.nY) + pi.nX;
                    if (x < crossX)
                    {
                        inside = !inside;
                    }
                }
            }

            return inside;
        }

        private static bool IsPointOnSegment(int x1, int y1, int x2, int y2, int x, int y)
        {
            var cross = (long)(x - x1) * (y2 - y1) - (long)(y - y1) * (x2 - x1);
            if (cross != 0)
            {
                return false;
            }

            return x >= Math.Min(x1, x2)
                && x <= Math.Max(x1, x2)
                && y >= Math.Min(y1, y2)
                && y <= Math.Max(y1, y2);
        }

        private bool ConditionOfCheckIsAttackGuild(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (this.m_Castle == null)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_ISATTACKGUILD);
                return false;
            }
            if (PlayObject.m_MyGuild == null)
            {
                return false;
            }
            return this.m_Castle.IsAttackGuild(PlayObject.m_MyGuild);
        }

        private bool ConditionOfCheckCastleChageDay(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (this.m_Castle == null)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CASTLECHANGEDAY);
                return false;
            }
            var nChangeDay = HUtil32.GetDayCount(DateTime.Now, this.m_Castle.ChangeDate);
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, nChangeDay, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CASTLECHANGEDAY, out var result)
                && result;
        }

        private bool ConditionOfCheckCastleWarDay(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (this.m_Castle == null)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CASTLEWARDAY);
                return false;
            }
            var nWarDay = HUtil32.GetDayCount(DateTime.Now, this.m_Castle.WarDate);
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, nWarDay, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CASTLEWARDAY, out var result)
                && result;
        }

        private bool ConditionOfCheckCastleDoorStatus(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            var nDoorStatus = string.Equals(QuestConditionInfo.CommandName, M2Share.sSC_CHECKCASTLEDOOROPEN, StringComparison.OrdinalIgnoreCase)
                ? 1
                : GetCastleDoorStatusArg(PlayObject, QuestConditionInfo.sParam1);
            if ((this.m_Castle == null) || (nDoorStatus < 0))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKCASTLEDOOR);
                return result;
            }
            CastleDoorRuntimeState doorState = this.m_Castle.GetMainDoorRuntimeState();
            if (doorState == CastleDoorRuntimeState.Unavailable)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKCASTLEDOOR);
                return result;
            }

            switch (nDoorStatus)
            {
                case 0:
                    if (doorState == CastleDoorRuntimeState.Destroyed)
                    {
                        result = true;
                    }
                    break;
                case 1:
                    if (doorState == CastleDoorRuntimeState.Opened)
                    {
                        result = true;
                    }
                    break;
                case 2:
                    if (doorState == CastleDoorRuntimeState.Closed)
                    {
                        result = true;
                    }
                    break;
            }
            return result;
        }

        private int GetCastleDoorStatusArg(TPlayObject PlayObject, string value)
        {
            var status = ResolveConditionText(PlayObject, value);
            if (string.IsNullOrWhiteSpace(status))
            {
                return -1;
            }

            status = status.Trim();
            if (string.Equals(status, "损坏", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "DESTROYED", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "BROKEN", StringComparison.OrdinalIgnoreCase)
                || status == "0")
            {
                return 0;
            }
            if (string.Equals(status, "开启", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "打开", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "OPEN", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "OPENED", StringComparison.OrdinalIgnoreCase)
                || status == "1")
            {
                return 1;
            }
            if (string.Equals(status, "关闭", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "CLOSE", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "CLOSED", StringComparison.OrdinalIgnoreCase)
                || status == "2")
            {
                return 2;
            }

            return -1;
        }

        private bool ConditionOfCheckIsAttackAllyGuild(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (this.m_Castle == null)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_ISATTACKALLYGUILD);
                return false;
            }
            if (PlayObject.m_MyGuild == null)
            {
                return false;
            }
            return this.m_Castle.IsAttackAllyGuild(PlayObject.m_MyGuild);
        }

        private bool ConditionOfCheckIsDefenseAllyGuild(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (this.m_Castle == null)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_ISDEFENSEALLYGUILD);
                return false;
            }
            if (PlayObject.m_MyGuild == null)
            {
                return false;
            }
            return this.m_Castle.IsDefenseAllyGuild(PlayObject.m_MyGuild);
        }

        private bool ConditionOfCheckIsDefenseGuild(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (this.m_Castle == null)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_ISDEFENSEGUILD);
                return false;
            }
            if (PlayObject.m_MyGuild == null)
            {
                return false;
            }
            return this.m_Castle.IsDefenseGuild(PlayObject.m_MyGuild);
        }

        private bool ConditionOfCheckIsCastleaGuild(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return M2Share.CastleManager.IsCastleMember(PlayObject) != null;
        }

        private bool ConditionOfCheckIsCastleMaster(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return PlayObject.IsGuildMaster() && (M2Share.CastleManager.IsCastleMember(PlayObject) != null);
        }

        private bool ConditionOfCheckIsGuildMaster(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return PlayObject.IsGuildMaster();
        }

        private bool ConditionOfCheckIsMaster(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return !string.IsNullOrEmpty(PlayObject.m_sMasterName) && PlayObject.m_boMaster;
        }

        private bool ConditionOfCheckIsPrentice(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return !string.IsNullOrEmpty(PlayObject.m_sMasterName) && !PlayObject.m_boMaster;
        }

        private bool ConditionOfCheckMasterOnline(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject == null || M2Share.UserEngine == null || string.IsNullOrWhiteSpace(PlayObject.m_sMasterName))
            {
                return false;
            }

            if (!PlayObject.m_boMaster)
            {
                return IsMasterRelationPlayerOnline(PlayObject.m_sMasterName);
            }

            if (string.IsNullOrWhiteSpace(QuestConditionInfo.sParam1))
            {
                return IsMasterRelationPlayerOnline(PlayObject.m_sMasterName);
            }

            var apprenticeIndex = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            if (apprenticeIndex <= 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKMASTERONLINE);
                return false;
            }

            var apprentices = PlayObject.m_MasterList;
            if (apprentices == null || apprenticeIndex > apprentices.Count)
            {
                return false;
            }

            return IsMasterRelationPlayerOnline(apprentices[apprenticeIndex - 1]);
        }

        private bool ConditionOfCheckMasterOnMap(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject == null || string.IsNullOrWhiteSpace(QuestConditionInfo.sParam1))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKMASTERONMAP);
                return false;
            }

            var targetPlayer = GetOnlineMasterRelationPlayer(PlayObject.m_sMasterName);
            return targetPlayer != null && IsPlayerOnConditionMap(PlayObject, targetPlayer, QuestConditionInfo.sParam1);
        }

        private bool IsPlayerOnConditionMap(TPlayObject sourcePlayer, TPlayObject targetPlayer, string mapName)
        {
            if (targetPlayer == null)
            {
                return false;
            }

            if (IsCurrentPlayerMap(targetPlayer, mapName))
            {
                return true;
            }

            var resolvedMapName = GetLineVariableText(sourcePlayer, mapName);
            if (IsCurrentPlayerMap(targetPlayer, resolvedMapName))
            {
                return true;
            }

            return GetValValue(sourcePlayer, mapName, ref resolvedMapName)
                && IsCurrentPlayerMap(targetPlayer, resolvedMapName);
        }

        private static bool IsMasterRelationPlayerOnline(TPlayObject playObject)
        {
            if (playObject == null || string.IsNullOrWhiteSpace(playObject.m_sCharName))
            {
                return false;
            }

            return IsMasterRelationPlayerOnline(playObject.m_sCharName);
        }

        private static bool IsMasterRelationPlayerOnline(string charName)
        {
            return GetOnlineMasterRelationPlayer(charName) != null;
        }

        private static TPlayObject GetOnlineMasterRelationPlayer(string charName)
        {
            if (string.IsNullOrWhiteSpace(charName) || M2Share.UserEngine == null)
            {
                return null;
            }

            return M2Share.UserEngine.GetPlayObject(charName.Trim());
        }

        private bool ConditionOfCheckHeroGroup(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject == null)
            {
                return false;
            }

            if (PlayObject.m_Master is TPlayObject owner
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(owner, PlayObject, out _))
            {
                return false;
            }

            if (PlayObject.m_SlaveList != null)
            {
                for (var i = 0; i < PlayObject.m_SlaveList.Count; i++)
                {
                    if (LimitedHeroSnapshots.TryGetAttachedPlayerHero(PlayObject, PlayObject.m_SlaveList[i], out var hero)
                        && !hero.m_boDeath
                        && !hero.m_boGhost)
                    {
                        return true;
                    }
                }
            }

            return LimitedHeroSnapshots.HasSnapshot(PlayObject);
        }

        private bool ConditionOfCheckHeroLoyal(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (!TryResolveHeroLoyalPoint(PlayObject, out var loyalPoint))
            {
                return false;
            }

            return TryCompareConditionInt(PlayObject, QuestConditionInfo, loyalPoint, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKHEROLOYAL, out var result)
                && result;
        }

        private bool ConditionOfCheckAngryValue(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (!TryResolveHeroAngryValue(PlayObject, out var angryValue, out var maxAngryValue))
            {
                return false;
            }

            var valueType = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, int.MinValue);
            if (valueType < 0 || valueType > 1)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKANGRYVALUE);
                return false;
            }

            var currentValue = valueType == 1
                ? CalculateHeroAngryPercent(angryValue, maxAngryValue)
                : angryValue;
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, currentValue, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKANGRYVALUE, out var result)
                && result;
        }

        private bool ConditionOfCheckHeroOnline(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject == null)
            {
                return false;
            }

            if (PlayObject.m_Master is TPlayObject owner
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(owner, PlayObject, out _))
            {
                return IsScriptHeroOnline(PlayObject);
            }

            return TryGetOnlineScriptAttachedHero(PlayObject, out _);
        }

        private bool ConditionOfCheckAssessHero(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return new ScriptApi().CheckHeroAssessed(PlayObject);
        }

        private bool ConditionOfCheckDeputyHero(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return new ScriptApi().CheckDeputyHero(PlayObject);
        }

        private bool ConditionOfCheckHeroAutoPractice(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return new ScriptApi().CheckHeroAutoPractice(PlayObject);
        }

        private bool ConditionOfCheckHeroPkPoint(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (!TryResolveHeroPkPoint(PlayObject, out var pkPoint))
            {
                return false;
            }

            return TryCompareConditionInt(PlayObject, QuestConditionInfo, pkPoint, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKHEROPKPOINT, out var result)
                && result;
        }

        private bool ConditionOfCheckHeroJob(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var jobName = GetLineVariableText(PlayObject, QuestConditionInfo.sParam1 ?? string.Empty);
            if (string.IsNullOrWhiteSpace(jobName))
            {
                jobName = QuestConditionInfo.sParam1 ?? string.Empty;
            }

            if (!TryResolvePlayerJob(jobName, out var expectedJob))
            {
                var resolvedJobName = string.Empty;
                if (!GetValValue(PlayObject, jobName, ref resolvedJobName)
                    || !TryResolvePlayerJob(resolvedJobName, out expectedJob))
                {
                    ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKHEROJOB);
                    return false;
                }
            }

            return TryResolveHeroJob(PlayObject, out var heroJob) && heroJob == expectedJob;
        }

        private bool ConditionOfCheckHeroLevel(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (!TryResolveHeroLevel(PlayObject, out var level))
            {
                return false;
            }

            return TryCompareConditionInt(PlayObject, QuestConditionInfo, level, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKHEROLEVEL, out var result)
                && result;
        }

        private bool ConditionOfCheckHeroSuckDamage(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (!TryResolveHeroSuckDamage(PlayObject, out var suckDamage))
            {
                return false;
            }

            return TryCompareConditionInt(PlayObject, QuestConditionInfo, suckDamage, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKHEROSUCKDAMAGE, out var result)
                && result;
        }

        private static bool TryGetOnlineScriptAttachedHero(TPlayObject owner, out TPlayObject hero)
        {
            hero = null;
            if (owner?.m_SlaveList == null)
            {
                return false;
            }

            for (var i = 0; i < owner.m_SlaveList.Count; i++)
            {
                if (LimitedHeroSnapshots.TryGetAttachedPlayerHero(owner, owner.m_SlaveList[i], out hero)
                    && IsScriptHeroOnline(hero))
                {
                    return true;
                }
            }

            hero = null;
            return false;
        }

        private static bool IsScriptHeroOnline(TPlayObject hero)
        {
            return hero != null && !hero.m_boDeath && !hero.m_boGhost;
        }

        private static bool TryResolveHeroLoyalPoint(TPlayObject PlayObject, out int loyalPoint)
        {
            loyalPoint = 0;
            if (PlayObject == null)
            {
                return false;
            }

            if (PlayObject.m_Master is TPlayObject owner
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(owner, PlayObject, out _))
            {
                loyalPoint = PlayObject.m_nHeroLoyalPoint;
                return true;
            }

            if (TryGetScriptAttachedHero(PlayObject, out var hero))
            {
                loyalPoint = hero.m_nHeroLoyalPoint;
                return true;
            }

            var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(PlayObject);
            if (snapshot == null)
            {
                return false;
            }

            loyalPoint = snapshot.nLoyalPoint;
            return true;
        }

        private static bool TryResolveHeroPkPoint(TPlayObject PlayObject, out int pkPoint)
        {
            pkPoint = 0;
            if (PlayObject == null)
            {
                return false;
            }

            if (PlayObject.m_Master is TPlayObject owner
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(owner, PlayObject, out _))
            {
                pkPoint = PlayObject.m_nPkPoint < 0 ? 0 : PlayObject.m_nPkPoint;
                return true;
            }

            if (TryGetScriptAttachedHero(PlayObject, out var hero))
            {
                pkPoint = hero.m_nPkPoint < 0 ? 0 : hero.m_nPkPoint;
                return true;
            }

            var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(PlayObject);
            if (snapshot == null)
            {
                return false;
            }

            pkPoint = snapshot.nPKPoint < 0 ? 0 : snapshot.nPKPoint;
            return true;
        }

        private static bool TryResolveHeroAngryValue(TPlayObject PlayObject, out int angryValue, out int maxAngryValue)
        {
            angryValue = 0;
            maxAngryValue = 0;
            if (!TryResolveHeroAngryItem(PlayObject, out var item))
            {
                return false;
            }

            maxAngryValue = Math.Max(1, (int)item.DuraMax);
            angryValue = Math.Clamp(item.Dura, 0, maxAngryValue);
            return true;
        }

        private static bool TryResolveHeroAngryItem(TPlayObject PlayObject, out TUserItem item)
        {
            item = null;
            if (PlayObject == null)
            {
                return false;
            }

            if (PlayObject.m_Master is TPlayObject owner
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(owner, PlayObject, out _))
            {
                return TryGetHeroAngryItem(PlayObject.m_UseItems, out item);
            }

            if (TryGetScriptAttachedHero(PlayObject, out var hero)
                && TryGetHeroAngryItem(hero.m_UseItems, out item))
            {
                return true;
            }

            var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(PlayObject);
            return TryGetHeroAngryItem(snapshot?.HumItems, out item);
        }

        private static bool TryGetHeroAngryItem(TUserItem[] useItems, out TUserItem item)
        {
            item = null;
            if (useItems == null || Grobal2.U_BUJUK < 0 || Grobal2.U_BUJUK >= useItems.Length)
            {
                return false;
            }

            item = useItems[Grobal2.U_BUJUK];
            if (item == null || item.wIndex <= 0 || item.DuraMax <= 0)
            {
                item = null;
                return false;
            }

            if (M2Share.UserEngine == null)
            {
                return true;
            }

            var stdItem = M2Share.UserEngine.GetStdItem(item.wIndex);
            if (stdItem == null)
            {
                item = null;
                return false;
            }

            if (stdItem.StdMode == 51 || string.Equals(stdItem.Name, "火龙之心", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            item = null;
            return false;
        }

        private static int CalculateHeroAngryPercent(int angryValue, int maxAngryValue)
        {
            if (maxAngryValue <= 0 || angryValue <= 0)
            {
                return 0;
            }

            return Math.Clamp(HUtil32.Round(angryValue * 100.0 / maxAngryValue), 0, 100);
        }

        private static bool TryResolveHeroJob(TPlayObject PlayObject, out int job)
        {
            job = -1;
            if (PlayObject == null)
            {
                return false;
            }

            if (PlayObject.m_Master is TPlayObject owner
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(owner, PlayObject, out _))
            {
                job = PlayObject.m_btJob;
                return IsSupportedScriptJob(job);
            }

            if (TryGetScriptAttachedHero(PlayObject, out var hero))
            {
                job = hero.m_btJob;
                return IsSupportedScriptJob(job);
            }

            var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(PlayObject);
            if (snapshot == null)
            {
                return false;
            }

            job = snapshot.btJob;
            return IsSupportedScriptJob(job);
        }

        private static bool TryResolveHeroLevel(TPlayObject PlayObject, out int level)
        {
            level = 0;
            if (PlayObject == null)
            {
                return false;
            }

            if (PlayObject.m_Master is TPlayObject owner
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(owner, PlayObject, out _))
            {
                if (PlayObject.m_Abil == null)
                {
                    return false;
                }

                level = PlayObject.m_Abil.Level;
                return true;
            }

            if (TryGetScriptAttachedHero(PlayObject, out var hero))
            {
                if (hero.m_Abil == null)
                {
                    return false;
                }

                level = hero.m_Abil.Level;
                return true;
            }

            var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(PlayObject);
            if (snapshot?.Abil == null)
            {
                return false;
            }

            level = snapshot.Abil.Level;
            return true;
        }

        private static bool TryResolveHeroSuckDamage(TPlayObject PlayObject, out int suckDamage)
        {
            suckDamage = 0;
            if (PlayObject == null)
            {
                return false;
            }

            if (PlayObject.m_Master is TPlayObject owner
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(owner, PlayObject, out _))
            {
                suckDamage = Math.Max(0, PlayObject.m_nScriptSuckDamage);
                return true;
            }

            if (TryGetScriptAttachedHero(PlayObject, out var hero))
            {
                suckDamage = Math.Max(0, hero.m_nScriptSuckDamage);
                return true;
            }

            var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(PlayObject);
            if (snapshot == null)
            {
                return false;
            }

            suckDamage = Math.Max(0, snapshot.nScriptSuckDamage);
            return true;
        }

        private static bool IsSupportedScriptJob(int job)
        {
            return job >= M2Share.jWarr && job <= M2Share.jTaos;
        }

        private bool ConditionOfCheckListCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var filePath = ResolveEnvirConditionFilePath(PlayObject, QuestConditionInfo.sParam1);
            var compareCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, -1);
            if (string.IsNullOrEmpty(filePath) || compareCount < 0 || !File.Exists(filePath))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKLISTCOUNT);
                return false;
            }

            var lineCount = 0;
            using var loadList = new StringList();
            try
            {
                loadList.LoadFromFile(filePath);
            }
            catch
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKLISTCOUNT);
                return false;
            }

            for (var i = 0; i < loadList.Count; i++)
            {
                var line = loadList[i].Trim();
                if (!string.IsNullOrEmpty(line) && line[0] != ';')
                {
                    lineCount++;
                }
            }

            return CompareScriptValue(lineCount, QuestConditionInfo.sParam2, compareCount);
        }

        private bool ConditionOfCheckItemAddValue(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var nWhere = ResolveItemLocation(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            var attrIndex = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam3);
            var compareValue = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam4, int.MinValue);
            if (nWhere == int.MinValue || nWhere < -1 || nWhere > 51 || attrIndex < 0 || attrIndex > 14
                || !IsCompareOperator(method) || compareValue == int.MinValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKITEMADDVALUE);
                return false;
            }

            var userItem = nWhere == -1
                ? GetSelectedDlgItem(PlayObject)
                : nWhere < PlayObject.m_UseItems.Length
                    ? PlayObject.m_UseItems[nWhere]
                    : null;
            if (userItem == null || userItem.wIndex <= 0)
            {
                return false;
            }

            int currentValue;
            if (attrIndex == 14)
            {
                currentValue = HUtil32.Round(userItem.Dura / 1000.0);
            }
            else if (userItem.btValue != null && attrIndex < userItem.btValue.Length)
            {
                currentValue = userItem.btValue[attrIndex];
            }
            else
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKITEMADDVALUE);
                return false;
            }

            if (!string.IsNullOrWhiteSpace(QuestConditionInfo.sParam5)
                && !SetConditionScriptVariable(PlayObject, QuestConditionInfo.sParam5, currentValue))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKITEMADDVALUE);
                return false;
            }

            return CompareScriptValue(currentValue, method, compareValue);
        }

        private bool ConditionOfCheckItemFluteIndexHasStone(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var nWhere = ResolveItemLocation(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            var stoneSlot = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            if (nWhere == int.MinValue || nWhere < -1 || nWhere > 51 || stoneSlot < 1 || stoneSlot > ScriptItemStoneSlotCount)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKITEMFLUTEINDEXHASSTONE);
                return false;
            }

            var userItem = nWhere == -1
                ? GetSelectedDlgItem(PlayObject)
                : nWhere < PlayObject.m_UseItems.Length
                    ? PlayObject.m_UseItems[nWhere]
                    : null;
            if (userItem == null || userItem.wIndex <= 0)
            {
                return false;
            }

            var stoneIndex = stoneSlot - 1;
            return userItem.ItemAddInts != null
                && stoneIndex < userItem.ItemAddInts.Length
                && userItem.ItemAddInts[stoneIndex] > 0;
        }

        private bool ConditionOfCheckNewItemValue(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return ConditionOfCheckNewItemValue(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKNEWITEMVALUE, 10);
        }

        private bool ConditionOfCheckCustomItemValue(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return ConditionOfCheckNewItemValue(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKCUSTOMITEMVALUE, 9);
        }

        private bool ConditionOfCheckNewItemValue(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, string commandName, int maxAttrIndex)
        {
            var nWhere = ResolveItemLocation(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            var attrIndex = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam3);
            var compareValue = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam4, int.MinValue);
            if (nWhere == int.MinValue || nWhere < -1 || nWhere > 18 || attrIndex < 0 || attrIndex > maxAttrIndex
                || !IsCompareOperator(method) || compareValue == int.MinValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, commandName);
                return false;
            }

            var userItem = nWhere == -1
                ? GetSelectedDlgItem(PlayObject)
                : nWhere < PlayObject.m_UseItems.Length
                    ? PlayObject.m_UseItems[nWhere]
                    : null;
            if (userItem == null || userItem.wIndex <= 0)
            {
                return false;
            }

            if (userItem.btValue == null || attrIndex >= userItem.btValue.Length)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, commandName);
                return false;
            }

            return CompareScriptValue(userItem.btValue[attrIndex], method, compareValue);
        }

        private bool ConditionOfGetNewItemValue(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var nWhere = ResolveItemLocation(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            var attrIndex = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            var resultVar = NormalizeConditionVariableName(QuestConditionInfo.sParam3);
            if (nWhere == int.MinValue || nWhere < -1 || nWhere > 18 || attrIndex < 0 || attrIndex > 10
                || string.IsNullOrWhiteSpace(resultVar))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_GETNEWITEMVALUE);
                return false;
            }

            var userItem = nWhere == -1
                ? GetSelectedDlgItem(PlayObject)
                : PlayObject?.m_UseItems != null && nWhere < PlayObject.m_UseItems.Length
                    ? PlayObject.m_UseItems[nWhere]
                    : null;

            var found = userItem != null && userItem.wIndex > 0;
            var itemValue = 0;
            if (found)
            {
                if (userItem.btValue == null || attrIndex >= userItem.btValue.Length)
                {
                    ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_GETNEWITEMVALUE);
                    return false;
                }

                itemValue = userItem.btValue[attrIndex];
            }

            if (!SetConditionScriptVariable(PlayObject, resultVar, itemValue))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_GETNEWITEMVALUE);
                return false;
            }

            return found;
        }

        private bool ConditionOfGetCustomItemValue(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var nWhere = ResolveItemLocation(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            var attrIndex = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            var valueVar = NormalizeConditionVariableName(QuestConditionInfo.sParam3);
            var percentFlagVar = NormalizeConditionVariableName(QuestConditionInfo.sParam4);
            if (nWhere == int.MinValue || nWhere < -1 || nWhere > 18 || attrIndex < 0 || attrIndex >= TUserItem.CustomItemValueCount
                || string.IsNullOrWhiteSpace(valueVar) || string.IsNullOrWhiteSpace(percentFlagVar))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_GETCUSTOMITEMVALUE);
                return false;
            }

            var userItem = nWhere == -1
                ? GetSelectedDlgItem(PlayObject)
                : PlayObject?.m_UseItems != null && nWhere < PlayObject.m_UseItems.Length
                    ? PlayObject.m_UseItems[nWhere]
                    : null;

            var found = userItem != null && userItem.wIndex > 0;
            var itemValue = 0;
            var percentFlag = 0;
            if (found)
            {
                if (userItem.btValue == null || attrIndex >= userItem.btValue.Length)
                {
                    ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_GETCUSTOMITEMVALUE);
                    return false;
                }

                itemValue = userItem.btValue[attrIndex];
                percentFlag = GetCustomItemAbilityFieldValue(userItem, attrIndex, TUserItem.CustomItemAbilityPercentFlagFieldIndex);
            }

            if (!SetConditionScriptVariable(PlayObject, valueVar, itemValue)
                || !SetConditionScriptVariable(PlayObject, percentFlagVar, percentFlag))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_GETCUSTOMITEMVALUE);
                return false;
            }

            return found;
        }

        private bool ConditionOfCheckCustomItemProgressBarValue(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var nWhere = ResolveItemLocation(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            var attrIndex = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            var barIndex = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, int.MinValue);
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam4);
            var compareValue = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam5, int.MinValue);
            if (nWhere == int.MinValue
                || nWhere < -1
                || nWhere > 18
                || !IsValidCustomItemProgressBarIndex(attrIndex, barIndex)
                || !IsCompareOperator(method)
                || compareValue == int.MinValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKCUSTOMITEMPROGRESSBARVALUE);
                return false;
            }

            var userItem = nWhere == -1
                ? GetSelectedDlgItem(PlayObject)
                : PlayObject?.m_UseItems != null && nWhere < PlayObject.m_UseItems.Length
                    ? PlayObject.m_UseItems[nWhere]
                    : null;
            if (userItem == null || userItem.wIndex <= 0)
            {
                return false;
            }

            return CompareScriptValue(GetCustomItemProgressBarValue(userItem, attrIndex, barIndex), method, compareValue);
        }

        private bool ConditionOfGetCustomItemProgressBarValue(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var nWhere = ResolveItemLocation(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            var attrIndex = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            var barIndex = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, int.MinValue);
            var resultVar = NormalizeConditionVariableName(QuestConditionInfo.sParam4);
            if (nWhere == int.MinValue
                || nWhere < -1
                || nWhere > 18
                || !IsValidCustomItemProgressBarIndex(attrIndex, barIndex)
                || string.IsNullOrWhiteSpace(resultVar))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_GETCUSTOMITEMPROGRESSBARVALUE);
                return false;
            }

            var userItem = nWhere == -1
                ? GetSelectedDlgItem(PlayObject)
                : PlayObject?.m_UseItems != null && nWhere < PlayObject.m_UseItems.Length
                    ? PlayObject.m_UseItems[nWhere]
                    : null;

            var found = userItem != null && userItem.wIndex > 0;
            var value = found ? GetCustomItemProgressBarValue(userItem, attrIndex, barIndex) : 0;
            if (!SetConditionScriptVariable(PlayObject, resultVar, value))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_GETCUSTOMITEMPROGRESSBARVALUE);
                return false;
            }

            return found;
        }

        private bool ConditionOfCheckBagItemCountEx(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return ConditionOfCheckBagItemCountEx(PlayObject, QuestConditionInfo, out _);
        }

        private bool ConditionOfCheckBagItemCountEx(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, out TUserItem userItem)
        {
            var itemName = ResolveFoundryArgument(
                PlayObject,
                ResolveActionTextOrLiteral(PlayObject, QuestConditionInfo.sParam1)).Trim();
            var requiredCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            userItem = null;
            if (string.IsNullOrWhiteSpace(itemName) || requiredCount <= 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKBAGITEMCOUNTEX);
                return false;
            }

            var actualCount = 0;
            var totalDura = 0;
            var maxDura = 0;
            userItem = PlayObject.QuestCheckItem(itemName, ref actualCount, ref totalDura, ref maxDura, false, true);
            return actualCount >= requiredCount;
        }

        private bool ConditionOfCheckBoxItemCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var boxIndex = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            var requiredCount = string.IsNullOrWhiteSpace(QuestConditionInfo.sParam2)
                ? 1
                : ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            if (!TPlayObject.IsDlgBoxItemIndex(boxIndex) || requiredCount <= 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKBOXITEMCOUNT);
                return false;
            }

            var userItem = PlayObject?.GetDlgBoxItem(boxIndex);
            if (userItem == null && boxIndex == 0)
            {
                userItem = GetSelectedDlgItem(PlayObject);
            }

            if (userItem == null || userItem.wIndex <= 0)
            {
                return false;
            }

            var stdItem = M2Share.UserEngine?.GetStdItem(userItem.wIndex);
            if (stdItem == null)
            {
                return false;
            }

            return !IsScriptStackItem(stdItem) || GetScriptStackItemCount(userItem) >= requiredCount;
        }

        private static bool IsScriptStackItem(GoodItem stdItem)
        {
            return stdItem != null && (stdItem.NeedIdentify == 1 || stdItem.StackSize > 1);
        }

        private static int GetScriptStackItemCount(TUserItem userItem)
        {
            return userItem == null ? 0 : userItem.Dura;
        }

        private bool ConditionOfCheckClientHeight(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, PlayObject.m_nClientHeight, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 1, M2Share.sSC_CHECKCLIENTHEIGHT, out var result)
                && result;
        }

        private bool ConditionOfCheckClientWidth(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, PlayObject.m_nClientWidth, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 1, M2Share.sSC_CHECKCLIENTWIDTH, out var result)
                && result;
        }

        private bool ConditionOfCheckItemAddValueEx(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var nWhere = ResolveItemLocation(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam2);
            var compareValue = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, int.MinValue);
            var newAttrMode = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam4, 0);
            if (nWhere == int.MinValue || nWhere < -1 || nWhere > 51 || !IsCompareOperator(method)
                || compareValue < 0 || compareValue > 65000 || newAttrMode < 0 || newAttrMode > 1)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKITEMADDVALUEEX);
                return false;
            }

            var userItem = nWhere == -1
                ? GetSelectedDlgItem(PlayObject)
                : nWhere < PlayObject.m_UseItems.Length
                    ? PlayObject.m_UseItems[nWhere]
                    : null;
            if (userItem == null || userItem.wIndex <= 0 || userItem.btValue == null)
            {
                return false;
            }

            var attrSum = 0;
            var lastAttrIndex = nWhere == Grobal2.U_WEAPON ? 2 : 4;
            for (var i = 0; i <= lastAttrIndex && i < userItem.btValue.Length; i++)
            {
                attrSum += userItem.btValue[i];
            }

            return CompareScriptValue(attrSum, method, compareValue);
        }

        private bool ConditionOfCheckIputtem(TPlayObject PlayObject)
        {
            var userItem = GetSelectedDlgItem(PlayObject);
            return userItem != null && userItem.wIndex > 0;
        }

        private bool ConditionOfCheckMemoryItem(TPlayObject PlayObject)
        {
            var userItem = GetSelectedDlgItem(PlayObject);
            if (userItem == null || userItem.wIndex <= 0)
            {
                return false;
            }

            var stdItem = M2Share.UserEngine?.GetStdItem(userItem.wIndex);
            return stdItem != null && stdItem.StdMode == 31 && stdItem.Shape == 1 && stdItem.AniCount != 0;
        }

        private bool ConditionOfCheckMine(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, string commandName = M2Share.sSC_CHECKMINE)
        {
            var itemName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            var itemCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, -1);
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam3);
            var mineDuraArg = QuestConditionInfo.sParam4;
            if (!IsCompareOperator(method))
            {
                method = "=";
                mineDuraArg = QuestConditionInfo.sParam3;
            }

            var mineDura = ResolveConditionInt(PlayObject, mineDuraArg, -1);
            if (string.IsNullOrWhiteSpace(itemName) || itemCount <= 0 || mineDura <= 0 || !IsCompareOperator(method))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, commandName);
                return false;
            }

            var count = 0;
            for (var i = 0; i < PlayObject.m_ItemList.Count; i++)
            {
                if (!IsMatchingMineItem(PlayObject.m_ItemList[i], itemName, method, mineDura))
                {
                    continue;
                }

                count++;
                if (count >= itemCount)
                {
                    return true;
                }
            }

            return false;
        }

        private bool ConditionOfCheckFullBead(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var itemName = ResolveConditionItemNameText(PlayObject, QuestConditionInfo.sParam1);
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam2);
            var compareCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, int.MinValue);
            if (string.IsNullOrWhiteSpace(itemName) || !IsCompareOperator(method) || compareCount < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKFULLBEAD);
                return false;
            }

            var fullBeadCount = 0;
            if (PlayObject?.m_ItemList != null)
            {
                for (var i = 0; i < PlayObject.m_ItemList.Count; i++)
                {
                    if (IsFullBeadItem(PlayObject.m_ItemList[i], itemName))
                    {
                        fullBeadCount++;
                    }
                }
            }

            return CompareScriptValue(fullBeadCount, method, compareCount);
        }

        private bool ConditionOfCheckFoundryItem(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var itemName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            SetFoundryContext(PlayObject, itemName);
            if (string.IsNullOrWhiteSpace(itemName))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKFOUNDRYITEM);
                return false;
            }

            var recipeItems = M2Share.GetMakeItemInfo(itemName);
            if (recipeItems == null || recipeItems.Count <= 0)
            {
                return false;
            }

            var metadata = recipeItems[0];
            if (!CheckFoundryRecipeConditions(PlayObject, metadata))
            {
                return false;
            }

            var selectedTools = SelectFoundryRecipeTools(PlayObject, metadata);
            if (selectedTools == null)
            {
                return false;
            }

            return HasFoundryRecipeMaterials(PlayObject, recipeItems, selectedTools);
        }

        private static bool CheckFoundryRecipeConditions(TPlayObject PlayObject, TMakeItem metadata)
        {
            if (PlayObject == null || metadata == null)
            {
                return false;
            }

            if (metadata.RequiredLevel.HasValue && PlayObject.m_Abil.Level < metadata.RequiredLevel.Value)
            {
                return false;
            }

            return FoundryGenderMatches(PlayObject, metadata.RequiredGender)
                && FoundryClassMatches(PlayObject, metadata.RequiredClasses)
                && FoundryFlagsMatch(PlayObject, metadata.RequiredFlags)
                && FoundryQuestsMatch(PlayObject, metadata.RequiredQuests);
        }

        private static bool FoundryGenderMatches(TPlayObject PlayObject, string requiredGender)
        {
            if (string.IsNullOrWhiteSpace(requiredGender))
            {
                return true;
            }

            var value = requiredGender.Trim().ToUpperInvariant();
            if (value == "*" || value == "ALL" || value == "不限" || value == "性别不限")
            {
                return true;
            }

            if (value == "0" || value == "MAN" || value == "MALE" || value == "男")
            {
                return PlayObject.m_btGender == PlayGender.Man;
            }

            if (value == "1" || value == "WOMAN" || value == "FEMALE" || value == "女")
            {
                return PlayObject.m_btGender == PlayGender.WoMan;
            }

            return false;
        }

        private static bool FoundryClassMatches(TPlayObject PlayObject, string[] requiredClasses)
        {
            if (requiredClasses == null || requiredClasses.Length == 0)
            {
                return true;
            }

            for (var i = 0; i < requiredClasses.Length; i++)
            {
                if (FoundryClassIsAll(requiredClasses[i]))
                {
                    return true;
                }

                if (TryParseFoundryClass(requiredClasses[i], out var job) && PlayObject.m_btJob == job)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool FoundryClassIsAll(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var normalized = value.Trim().ToUpperInvariant();
            return normalized == "*" || normalized == "ALL" || normalized == "不限" || normalized == "职业不限";
        }

        private static bool TryParseFoundryClass(string value, out int job)
        {
            job = -1;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            switch (value.Trim().ToUpperInvariant())
            {
                case "0":
                case "WARRIOR":
                case "WARR":
                case "战士":
                    job = M2Share.jWarr;
                    return true;
                case "1":
                case "WIZARD":
                case "WIZ":
                case "法师":
                    job = M2Share.jWizard;
                    return true;
                case "2":
                case "TAOIST":
                case "TAOS":
                case "道士":
                    job = M2Share.jTaos;
                    return true;
                default:
                    return false;
            }
        }

        private static bool FoundryFlagsMatch(TPlayObject PlayObject, int[] requiredFlags)
        {
            if (requiredFlags == null || requiredFlags.Length == 0)
            {
                return true;
            }

            for (var i = 0; i < requiredFlags.Length; i++)
            {
                if (requiredFlags[i] <= 0 || PlayObject.GetQuestFalgStatus(requiredFlags[i]) == 0)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool FoundryQuestsMatch(TPlayObject PlayObject, int[] requiredQuests)
        {
            if (requiredQuests == null || requiredQuests.Length == 0)
            {
                return true;
            }

            for (var i = 0; i < requiredQuests.Length; i++)
            {
                if (requiredQuests[i] <= 0 || PlayObject.GetQuestUnitStatus(requiredQuests[i]) == 0)
                {
                    return false;
                }
            }

            return true;
        }

        private static IList<TUserItem> SelectFoundryRecipeTools(TPlayObject PlayObject, TMakeItem metadata)
        {
            var result = new List<TUserItem>();
            if (metadata?.RecipeTools == null || metadata.RecipeTools.Length == 0)
            {
                return result;
            }

            if (PlayObject?.m_ItemList == null)
            {
                return null;
            }

            for (var i = 0; i < metadata.RecipeTools.Length; i++)
            {
                var toolName = metadata.RecipeTools[i];
                if (string.IsNullOrWhiteSpace(toolName))
                {
                    continue;
                }

                TUserItem selected = null;
                for (var j = 0; j < PlayObject.m_ItemList.Count; j++)
                {
                    var item = PlayObject.m_ItemList[j];
                    if (item == null || IsSelectedFoundryItem(result, item))
                    {
                        continue;
                    }

                    if (string.Equals(M2Share.UserEngine.GetStdItemName(item.wIndex), toolName, StringComparison.OrdinalIgnoreCase) &&
                        item.Dura >= 1000)
                    {
                        selected = item;
                        break;
                    }
                }

                if (selected == null)
                {
                    return null;
                }

                result.Add(selected);
            }

            return result;
        }

        private static bool HasFoundryRecipeMaterials(TPlayObject PlayObject, IList<TMakeItem> recipeItems, IList<TUserItem> selectedTools)
        {
            if (PlayObject == null || recipeItems == null)
            {
                return false;
            }

            return TrySelectFoundryRecipeIngredients(PlayObject, recipeItems, selectedTools, false, out _)
                && HasEnoughFoundryResourceMaterials(PlayObject, recipeItems);
        }

        private static bool TrySelectFoundryRecipeIngredients(TPlayObject PlayObject, IList<TMakeItem> recipeItems, IList<TUserItem> selectedTools, bool failDisappearOnly, out IList<TUserItem> selectedIngredients)
        {
            selectedIngredients = new List<TUserItem>();
            if (PlayObject?.m_ItemList == null || recipeItems == null)
            {
                return false;
            }

            var requirements = BuildFoundryMaterialRequirements(recipeItems, failDisappearOnly);
            for (var i = 0; i < requirements.Count; i++)
            {
                var requirement = requirements[i];
                if (requirement.Kind != FoundryMaterialKind.Item)
                {
                    continue;
                }

                var remainingCount = requirement.Count;
                for (var j = PlayObject.m_ItemList.Count - 1; j >= 0 && remainingCount > 0; j--)
                {
                    var item = PlayObject.m_ItemList[j];
                    if (item == null || IsSelectedFoundryItem(selectedTools, item) || IsSelectedFoundryItem(selectedIngredients, item))
                    {
                        continue;
                    }

                    if (string.Equals(M2Share.UserEngine.GetStdItemName(item.wIndex), requirement.Name, StringComparison.OrdinalIgnoreCase) &&
                        (requirement.RequiredDura <= 0 || item.Dura >= requirement.RequiredDura))
                    {
                        selectedIngredients.Add(item);
                        remainingCount--;
                    }
                }

                if (remainingCount > 0)
                {
                    selectedIngredients.Clear();
                    return false;
                }
            }

            return true;
        }

        private static bool HasEnoughFoundryResourceMaterials(TPlayObject PlayObject, IList<TMakeItem> recipeItems, bool failDisappearOnly = false)
        {
            if (PlayObject == null || recipeItems == null)
            {
                return false;
            }

            var requirements = BuildFoundryMaterialRequirements(recipeItems, failDisappearOnly);
            for (var i = 0; i < requirements.Count; i++)
            {
                var requirement = requirements[i];
                if (requirement.Kind == FoundryMaterialKind.Item)
                {
                    continue;
                }

                if (GetFoundryResourceCount(PlayObject, requirement.Kind) < requirement.Count)
                {
                    return false;
                }
            }

            return true;
        }

        private static IList<FoundryMaterialRequirement> BuildFoundryMaterialRequirements(IList<TMakeItem> recipeItems, bool failDisappearOnly = false)
        {
            var result = new List<FoundryMaterialRequirement>();
            if (recipeItems == null)
            {
                return result;
            }

            for (var i = 0; i < recipeItems.Count; i++)
            {
                var recipeItem = recipeItems[i];
                var itemName = recipeItem?.ItemName?.Trim();
                var itemCount = recipeItem?.ItemCount ?? 0;
                if (string.IsNullOrWhiteSpace(itemName) || itemCount <= 0 || failDisappearOnly && (recipeItem?.FailDisappear ?? 0) <= 0)
                {
                    continue;
                }

                var kind = GetFoundryMaterialKind(itemName);
                var displayName = GetFoundryMaterialDisplayName(itemName, kind);
                var requirement = FindFoundryMaterialRequirement(result, displayName, kind, recipeItem?.RequiredDura ?? 0);
                if (requirement == null)
                {
                    requirement = new FoundryMaterialRequirement
                    {
                        Name = displayName,
                        Count = 0,
                        RequiredDura = recipeItem?.RequiredDura ?? 0,
                        FailDisappear = recipeItem?.FailDisappear ?? 0,
                        Kind = kind
                    };
                    result.Add(requirement);
                }

                requirement.Count = AddSaturated(requirement.Count, itemCount);
                if ((recipeItem?.FailDisappear ?? 0) > 0)
                {
                    requirement.FailDisappear = 1;
                }
            }

            return result;
        }

        private static FoundryMaterialRequirement FindFoundryMaterialRequirement(IList<FoundryMaterialRequirement> requirements, string name, FoundryMaterialKind kind, ushort requiredDura)
        {
            if (requirements == null)
            {
                return null;
            }

            for (var i = 0; i < requirements.Count; i++)
            {
                var requirement = requirements[i];
                if (requirement != null
                    && requirement.Kind == kind
                    && requirement.RequiredDura == requiredDura
                    && string.Equals(requirement.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return requirement;
                }
            }

            return null;
        }

        private static int AddSaturated(int left, int right)
        {
            var value = (long)Math.Max(0, left) + Math.Max(0, right);
            return value > int.MaxValue ? int.MaxValue : (int)value;
        }

        private static FoundryMaterialKind GetFoundryMaterialKind(string itemName)
        {
            if (MatchesFoundryMaterialName(itemName, Grobal2.sSTRING_GOLDNAME, "Gold"))
            {
                return FoundryMaterialKind.Gold;
            }

            if (MatchesFoundryMaterialName(itemName, M2Share.g_Config?.sGameGoldName, "GameGold"))
            {
                return FoundryMaterialKind.GameGold;
            }

            if (MatchesFoundryMaterialName(itemName, "CreditPoint", "Fame", "声望", "声望点"))
            {
                return FoundryMaterialKind.CreditPoint;
            }

            if (MatchesFoundryMaterialName(itemName, M2Share.g_Config?.sGamePointName, "GamePoint"))
            {
                return FoundryMaterialKind.GamePoint;
            }

            return FoundryMaterialKind.Item;
        }

        private static string GetFoundryMaterialDisplayName(string itemName, FoundryMaterialKind kind)
        {
            return kind switch
            {
                FoundryMaterialKind.Gold => Grobal2.sSTRING_GOLDNAME,
                FoundryMaterialKind.GameGold => string.IsNullOrWhiteSpace(M2Share.g_Config?.sGameGoldName) ? "GameGold" : M2Share.g_Config.sGameGoldName,
                FoundryMaterialKind.CreditPoint => "声望",
                FoundryMaterialKind.GamePoint => string.IsNullOrWhiteSpace(M2Share.g_Config?.sGamePointName) ? "GamePoint" : M2Share.g_Config.sGamePointName,
                _ => itemName
            };
        }

        private static bool MatchesFoundryMaterialName(string itemName, params string[] names)
        {
            if (string.IsNullOrWhiteSpace(itemName) || names == null)
            {
                return false;
            }

            for (var i = 0; i < names.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(names[i]) && string.Equals(itemName, names[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static int GetFoundryResourceCount(TPlayObject PlayObject, FoundryMaterialKind kind)
        {
            return kind switch
            {
                FoundryMaterialKind.Gold => PlayObject?.m_nGold ?? 0,
                FoundryMaterialKind.GameGold => PlayObject?.m_nGameGold ?? 0,
                FoundryMaterialKind.CreditPoint => PlayObject?.m_btCreditPoint ?? 0,
                FoundryMaterialKind.GamePoint => PlayObject?.m_nGamePoint ?? 0,
                _ => 0
            };
        }

        private static bool IsSelectedFoundryItem(IList<TUserItem> selectedItems, TUserItem item)
        {
            if (selectedItems == null || item == null)
            {
                return false;
            }

            for (var i = 0; i < selectedItems.Count; i++)
            {
                var selected = selectedItems[i];
                if (selected != null && selected.MakeIndex == item.MakeIndex)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsMatchingMineItem(TUserItem userItem, string itemName, int mineDura)
        {
            return IsMatchingMineItem(userItem, itemName, "=", mineDura);
        }

        private static bool IsMatchingMineItem(TUserItem userItem, string itemName, string method, int mineDura)
        {
            if (userItem == null || userItem.wIndex <= 0 || string.IsNullOrWhiteSpace(itemName) || mineDura <= 0)
            {
                return false;
            }

            var stdItem = M2Share.UserEngine?.GetStdItem(userItem.wIndex);
            if (stdItem == null || stdItem.StdMode != 43)
            {
                return false;
            }

            var userItemName = M2Share.UserEngine.GetStdItemName(userItem.wIndex);
            return string.Equals(userItemName, itemName, StringComparison.OrdinalIgnoreCase)
                && CompareScriptValue(HUtil32.Round(userItem.Dura / 1000.0), method, mineDura);
        }

        private static bool IsFullBeadItem(TUserItem userItem, string itemName)
        {
            if (userItem == null || userItem.wIndex <= 0 || userItem.DuraMax <= 0 || string.IsNullOrWhiteSpace(itemName))
            {
                return false;
            }

            var userItemName = M2Share.UserEngine?.GetStdItemName(userItem.wIndex) ?? string.Empty;
            return string.Equals(userItemName, itemName, StringComparison.OrdinalIgnoreCase)
                && userItem.Dura >= userItem.DuraMax;
        }

        private bool ConditionOfCheckItems(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var itemName = ResolveFoundryArgument(
                PlayObject,
                ResolveActionTextOrLiteral(PlayObject, QuestConditionInfo.sParam1)).Trim();
            var needCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            if (string.IsNullOrWhiteSpace(itemName) || needCount <= 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKITEMS);
                return false;
            }

            var includeEquipped = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, 0) != 0;
            var actualCount = CountStandardNameItems(PlayObject?.m_ItemList, itemName);
            if (includeEquipped)
            {
                actualCount += CountStandardNameItems(PlayObject?.m_UseItems, itemName);
            }

            return actualCount >= needCount;
        }

        private bool ConditionOfCheckBagItems(
            TPlayObject PlayObject,
            TQuestConditionInfo QuestConditionInfo,
            bool useCache,
            string commandName)
        {
            var filePath = ResolveEnvirConditionFilePath(PlayObject, QuestConditionInfo.sParam1);
            if (string.IsNullOrWhiteSpace(filePath)
                || string.IsNullOrWhiteSpace(QuestConditionInfo.sParam2)
                || string.IsNullOrWhiteSpace(QuestConditionInfo.sParam3))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, commandName);
                return false;
            }

            try
            {
                if (!File.Exists(filePath))
                {
                    M2Share.MainOutMessage("file not found => " + filePath);
                    return false;
                }

                var lines = useCache ? LoadCachedTextActionLines(filePath) : LoadTextActionLines(filePath);
                foreach (var rawLine in lines)
                {
                    var itemName = ExtractCheckBagItemsListItemName(rawLine);
                    if (string.IsNullOrWhiteSpace(itemName))
                    {
                        continue;
                    }

                    var itemCount = CountStandardNameItems(PlayObject?.m_ItemList, itemName);
                    if (itemCount <= 0)
                    {
                        continue;
                    }

                    if (!SetConditionScriptVariable(PlayObject, QuestConditionInfo.sParam2, itemName)
                        || !SetConditionScriptVariable(PlayObject, QuestConditionInfo.sParam3, itemCount))
                    {
                        ScriptConditionError(PlayObject, QuestConditionInfo, commandName);
                        return false;
                    }

                    return true;
                }
            }
            catch
            {
                M2Share.MainOutMessage("loading fail.... => " + filePath);
                ScriptConditionError(PlayObject, QuestConditionInfo, commandName);
            }

            return false;
        }

        private static string ExtractCheckBagItemsListItemName(string line)
        {
            line = (line ?? string.Empty).Trim();
            if (line.Length == 0 || line.StartsWith(";", StringComparison.Ordinal) || line.StartsWith("#", StringComparison.Ordinal))
            {
                return string.Empty;
            }

            var parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length == 0 ? string.Empty : parts[0].Trim();
        }

        private static int CountStandardNameItems(IEnumerable<TUserItem> items, string itemName)
        {
            if (items == null || M2Share.UserEngine == null || string.IsNullOrWhiteSpace(itemName))
            {
                return 0;
            }

            var count = 0;
            foreach (var item in items)
            {
                if (item == null || item.wIndex <= 0)
                {
                    continue;
                }

                var stdName = M2Share.UserEngine.GetStdItemName(item.wIndex) ?? string.Empty;
                if (string.Equals(stdName, itemName, StringComparison.OrdinalIgnoreCase))
                {
                    count++;
                }
            }

            return count;
        }

        private string ResolveConditionItemNameText(TPlayObject PlayObject, string value)
        {
            var raw = (value ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(raw))
            {
                return string.Empty;
            }

            if (raw.Contains('<', StringComparison.Ordinal) && raw.Contains('>', StringComparison.Ordinal))
            {
                var expanded = GetLineVariableText(PlayObject, raw)?.Trim() ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(expanded))
                {
                    return expanded;
                }
            }

            var normalized = NormalizeConditionVariableName(raw);
            if (TryResolveFixedStringConditionVariable(PlayObject, normalized, out var fixedStringValue))
            {
                return fixedStringValue.Trim();
            }

            if (IsConditionStringVariableToken(normalized))
            {
                var resolved = string.Empty;
                if (GetValValue(PlayObject, normalized, ref resolved) && !string.IsNullOrWhiteSpace(resolved))
                {
                    return resolved.Trim();
                }
            }

            return raw;
        }

        private string ResolveConditionDictSearchText(TPlayObject PlayObject, string value)
        {
            var raw = (value ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(raw))
            {
                return string.Empty;
            }

            if (raw.Contains('<', StringComparison.Ordinal) && raw.Contains('>', StringComparison.Ordinal))
            {
                var expanded = GetLineVariableText(PlayObject, raw)?.Trim() ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(expanded))
                {
                    return expanded;
                }
            }

            var normalized = NormalizeConditionVariableName(raw);
            if (TryResolveFixedStringConditionVariable(PlayObject, normalized, out var fixedStringValue))
            {
                return fixedStringValue.Trim();
            }

            var resolved = string.Empty;
            if (IsConditionStringVariableToken(normalized)
                && GetValValue(PlayObject, normalized, ref resolved)
                && !string.IsNullOrWhiteSpace(resolved))
            {
                return resolved.Trim();
            }

            var number = 0;
            if (IsConditionNumberVariableToken(normalized) && GetValValue(PlayObject, normalized, ref number))
            {
                return number.ToString();
            }

            return raw;
        }

        private static bool IsConditionStringVariableToken(string value)
        {
            var name = (value ?? string.Empty).Trim();
            if (name.StartsWith("S$", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return name.Length >= 2
                && (char.ToUpperInvariant(name[0]) == 'S' || char.ToUpperInvariant(name[0]) == 'A')
                && int.TryParse(name[1..], out _);
        }

        private static bool IsConditionNumberVariableToken(string value)
        {
            var name = (value ?? string.Empty).Trim();
            if (name.StartsWith("N$", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return name.Length >= 2
                && (char.ToUpperInvariant(name[0]) == 'N'
                    || char.ToUpperInvariant(name[0]) == 'M'
                    || char.ToUpperInvariant(name[0]) == 'I')
                && int.TryParse(name[1..], out _);
        }

        private static bool TryParseCheckInDictMode(string value, out int mode)
        {
            mode = -1;
            var text = (value ?? string.Empty).Trim();
            switch (text.ToUpperInvariant())
            {
                case "0":
                case "K":
                case "KEY":
                case "KEYS":
                    mode = 0;
                    return true;
                case "1":
                case "V":
                case "VALUE":
                case "VALUES":
                    mode = 1;
                    return true;
                case "2":
                case "*":
                case "ALL":
                case "BOTH":
                    mode = 2;
                    return true;
                default:
                    return false;
            }
        }

        private static bool ContainsDictKey(Dictionary<string, string> dict, string searchText)
        {
            foreach (var key in dict.Keys)
            {
                if (string.Equals((key ?? string.Empty).Trim(), searchText, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ContainsDictValue(Dictionary<string, string> dict, string searchText)
        {
            foreach (var value in dict.Values)
            {
                if (string.Equals((value ?? string.Empty).Trim(), searchText, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private bool ConditionOfCheckItemType(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            var nWhere = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, -1);
            var nType = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, -1);
            if (!(nWhere >= PlayObject.m_UseItems.GetLowerBound(0) && nWhere <= PlayObject.m_UseItems.GetUpperBound(0)) || nType < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKITEMTYPE);
                return result;
            }
            var UserItem = PlayObject.m_UseItems[nWhere];
            if (UserItem == null || UserItem.wIndex == 0)
            {
                return result;
            }
            var Stditem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
            if ((Stditem != null) && (Stditem.StdMode == nType))
            {
                result = true;
            }
            return result;
        }

        private bool ConditionOfCheckDlgItemType(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var userItem = GetSelectedDlgItem(PlayObject);
            if (userItem == null || userItem.wIndex <= 0)
            {
                return false;
            }

            var itemType = ResolveDlgConditionInt(PlayObject, QuestConditionInfo.sParam1, QuestConditionInfo.nParam1, int.MinValue);
            if (itemType < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo,
                    QuestConditionInfo.nCmdCode == M2Share.nSC_CHECKDLGITEMTYPE
                        ? M2Share.sSC_CHECKDLGITEMTYPE
                        : "CHECKPUTITEMTYPE");
                return false;
            }

            var stdItem = M2Share.UserEngine.GetStdItem(userItem.wIndex);
            if (stdItem == null)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo,
                    QuestConditionInfo.nCmdCode == M2Share.nSC_CHECKDLGITEMTYPE
                        ? M2Share.sSC_CHECKDLGITEMTYPE
                        : "CHECKPUTITEMTYPE");
                return false;
            }

            return stdItem.StdMode == itemType;
        }

        private bool ConditionOfCheckLevel(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var level = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, QuestConditionInfo.nParam1);
            return PlayObject.m_Abil.Level >= level;
        }

        private bool ConditionOfCheckLevelEx(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, PlayObject.m_Abil.Level, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKLEVELEX, out var result)
                && result;
        }

        private bool ConditionOfCheckNameListPostion(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            string sLine;
            var result = false;
            var nNamePostion = -1;
            var sCharName = PlayObject.m_sCharName;
            var filePath = ResolveEnvirConditionFilePath(PlayObject, QuestConditionInfo.sParam1);
            if (File.Exists(filePath))
            {
                using var LoadList = new StringList();
                LoadList.LoadFromFile(filePath);
                for (var i = 0; i < LoadList.Count; i++)
                {
                    sLine = LoadList[i].Trim();
                    if (sLine == "" || sLine[0] == ';')
                    {
                        continue;
                    }
                    if (string.Compare(sLine, sCharName, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        nNamePostion = i + 1;
                        break;
                    }
                }
            }
            else
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKNAMELISTPOSITION);
            }
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam2);
            var positionArg = QuestConditionInfo.sParam3;
            var saveVar = QuestConditionInfo.sParam4;
            if (!IsCompareOperator(method))
            {
                method = ">=";
                positionArg = QuestConditionInfo.sParam2;
                saveVar = QuestConditionInfo.sParam3;
            }

            var nPostion = ResolveConditionInt(PlayObject, positionArg, -1);
            if (!string.IsNullOrWhiteSpace(saveVar) && !SetConditionScriptVariable(PlayObject, saveVar, nNamePostion))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKNAMELISTPOSITION);
                return result;
            }

            if (nPostion < 0 || !IsCompareOperator(method))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKNAMELISTPOSITION);
                return result;
            }
            if (nNamePostion > 0 && CompareScriptValue(nNamePostion, method, nPostion))
            {
                result = true;
            }
            return result;
        }

        private bool ConditionOfCheckMarry(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return !string.IsNullOrEmpty(PlayObject.m_sDearName);
        }

        private bool ConditionOfCheckDearOnline(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var targetPlayer = PlayObject;
            if (!string.IsNullOrWhiteSpace(QuestConditionInfo.sParam1))
            {
                var targetName = ResolveConditionPlayerName(PlayObject, QuestConditionInfo.sParam1);
                targetPlayer = string.IsNullOrWhiteSpace(targetName)
                    ? null
                    : M2Share.UserEngine?.GetPlayObject(targetName.Trim());
            }

            return IsDearPlayerOnline(targetPlayer);
        }

        private bool ConditionOfCheckDearOnMap(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject == null)
            {
                return false;
            }

            var targetPlayer = PlayObject;
            if (!string.IsNullOrWhiteSpace(QuestConditionInfo.sParam2))
            {
                var targetName = ResolveConditionPlayerName(PlayObject, QuestConditionInfo.sParam2);
                targetPlayer = string.IsNullOrWhiteSpace(targetName)
                    ? null
                    : M2Share.UserEngine?.GetPlayObject(targetName.Trim());
            }

            var dearPlayer = GetOnlineDearPlayer(targetPlayer);
            return dearPlayer != null && IsDearPlayerOnConditionMap(PlayObject, dearPlayer, QuestConditionInfo.sParam1);
        }

        private string ResolveConditionPlayerName(TPlayObject PlayObject, string playerName)
        {
            if (string.IsNullOrWhiteSpace(playerName))
            {
                return string.Empty;
            }

            var resolvedName = playerName;
            if (resolvedName.StartsWith("<$", StringComparison.OrdinalIgnoreCase))
            {
                return GetLineVariableText(PlayObject, resolvedName);
            }

            if (IsLegacyScriptVariableName(playerName))
            {
                GetValValue(PlayObject, playerName, ref resolvedName);
                return resolvedName;
            }

            return playerName;
        }

        private static bool IsLegacyScriptVariableName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var trimmedValue = value.Trim();
            if (trimmedValue.Length < 2)
            {
                return false;
            }

            switch (char.ToUpperInvariant(trimmedValue[0]))
            {
                case 'P':
                case 'G':
                case 'M':
                case 'I':
                case 'D':
                case 'N':
                case 'S':
                case 'A':
                case 'T':
                case 'U':
                case 'J':
                case 'Z':
                case 'E':
                    break;
                default:
                    return false;
            }

            for (var i = 1; i < trimmedValue.Length; i++)
            {
                if (!char.IsDigit(trimmedValue[i]))
                {
                    return false;
                }
            }

            return M2Share.GetValNameNo(trimmedValue) >= 0;
        }

        private static bool IsDearPlayerOnline(TPlayObject playObject)
        {
            return GetOnlineDearPlayer(playObject) != null;
        }

        private static TPlayObject GetOnlineDearPlayer(TPlayObject playObject)
        {
            if (playObject == null || string.IsNullOrWhiteSpace(playObject.m_sDearName) || M2Share.UserEngine == null)
            {
                return null;
            }

            return M2Share.UserEngine.GetPlayObject(playObject.m_sDearName.Trim());
        }

        private bool IsDearPlayerOnConditionMap(TPlayObject sourcePlayer, TPlayObject dearPlayer, string mapName)
        {
            if (dearPlayer == null)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(mapName) || IsSelfMapArgument(mapName))
            {
                return IsPlayersOnSameCurrentMap(sourcePlayer, dearPlayer);
            }

            if (IsCurrentPlayerMap(dearPlayer, mapName))
            {
                return true;
            }

            var resolvedMapName = GetLineVariableText(sourcePlayer, mapName);
            if (IsSelfMapArgument(resolvedMapName))
            {
                return IsPlayersOnSameCurrentMap(sourcePlayer, dearPlayer);
            }

            if (IsCurrentPlayerMap(dearPlayer, resolvedMapName))
            {
                return true;
            }

            return GetValValue(sourcePlayer, mapName, ref resolvedMapName)
                && (IsSelfMapArgument(resolvedMapName)
                    ? IsPlayersOnSameCurrentMap(sourcePlayer, dearPlayer)
                    : IsCurrentPlayerMap(dearPlayer, resolvedMapName));
        }

        private static bool IsSelfMapArgument(string mapName)
        {
            return string.Equals(mapName?.Trim(), "SELF", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsPlayersOnSameCurrentMap(TPlayObject sourcePlayer, TPlayObject targetPlayer)
        {
            if (sourcePlayer == null || targetPlayer == null)
            {
                return false;
            }

            if (sourcePlayer.m_PEnvir != null && ReferenceEquals(sourcePlayer.m_PEnvir, targetPlayer.m_PEnvir))
            {
                return true;
            }

            return IsCurrentPlayerMap(targetPlayer, sourcePlayer.m_sMapFileName)
                || IsCurrentPlayerMap(targetPlayer, sourcePlayer.m_sMapName)
                || IsCurrentPlayerMap(targetPlayer, sourcePlayer.m_PEnvir?.m_sMapFileName)
                || IsCurrentPlayerMap(targetPlayer, sourcePlayer.m_PEnvir?.sMapName);
        }

        private bool ConditionOfCheckMarriageRing(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return PlayObject != null && PlayObject.m_boStartMarry;
        }

        private bool ConditionOfCheckMarryCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, PlayObject.m_btMarryCount, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKMARRYCOUNT, out var result)
                && result;
        }

        private bool ConditionOfCheckMaster(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return !string.IsNullOrEmpty(PlayObject.m_sMasterName) && !PlayObject.m_boMaster;
        }

        private bool ConditionOfCheckMemBerLevel(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam1);
            var levelArg = QuestConditionInfo.sParam2;
            if (!IsCompareOperator(method))
            {
                var memberType = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
                method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam2);
                levelArg = QuestConditionInfo.sParam3;
                if (memberType == int.MinValue || memberType < 0 || !IsCompareOperator(method))
                {
                    ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKMEMBERLEVEL);
                    return false;
                }

                if (PlayObject.m_nMemberType != Math.Min(memberType, 65535))
                {
                    return false;
                }
            }

            var memberLevel = ResolveConditionInt(PlayObject, levelArg, int.MinValue);
            if (!IsCompareOperator(method) || memberLevel < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKMEMBERLEVEL);
                return false;
            }

            return CompareScriptValue(PlayObject.m_nMemberLevel, method, Math.Min(memberLevel, 65535));
        }

        private bool ConditionOfCheckMemberType(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam1);
            var memberType = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            if (!IsCompareOperator(method) || memberType < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKMEMBERTYPE);
                return false;
            }

            return CompareScriptValue(PlayObject.m_nMemberType, method, Math.Min(memberType, 65535));
        }

        private bool ConditionOfCheckNameIPList(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            StringList LoadList;
            string sLine;
            string sName = string.Empty;
            string sIPaddr;
            var result = false;
            var sCharName = PlayObject.m_sCharName;
            var sCharIPaddr = PlayObject.m_sIPaddr;
            LoadList = new StringList();
            var listFileName = ResolveEnvirConditionFilePath(PlayObject, QuestConditionInfo.sParam1);
            if (File.Exists(listFileName))
            {
                LoadList.LoadFromFile(listFileName);
                for (var i = 0; i < LoadList.Count; i++)
                {
                    sLine = LoadList[i].Trim();
                    if (string.IsNullOrWhiteSpace(sLine) || sLine.TrimStart()[0] == ';')
                    {
                        continue;
                    }
                    sIPaddr = HUtil32.GetValidStr3(sLine, ref sName, new string[] { " ", "/", "\t" });
                    sIPaddr = sIPaddr.Trim();
                    if (string.Equals(sName, sCharName, StringComparison.OrdinalIgnoreCase)
                        && string.Equals(sIPaddr, sCharIPaddr, StringComparison.OrdinalIgnoreCase))
                    {
                        result = true;
                        break;
                    }
                }
            }
            else
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKNAMEIPLIST);
            }
            return result;
        }

        private bool ConditionOfAnsiContainsText(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var sValue1 = ResolveCompareTextValue(PlayObject, QuestConditionInfo.sParam1);
            var sValue2 = ResolveCompareTextValue(PlayObject, QuestConditionInfo.sParam2);
            return sValue1.IndexOf(sValue2, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private bool ConditionOfCompareText(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var sValue1 = ResolveCompareTextValue(PlayObject, QuestConditionInfo.sParam1);
            var sValue2 = ResolveCompareTextValue(PlayObject, QuestConditionInfo.sParam2);
            return string.Compare(sValue1, sValue2, StringComparison.OrdinalIgnoreCase) == 0;
        }

        private string ResolveCompareTextValue(TPlayObject PlayObject, string value)
        {
            var raw = (value ?? string.Empty).Trim();
            var normalized = NormalizeConditionVariableName(raw);
            if (!string.Equals(normalized, raw, StringComparison.Ordinal)
                && TryResolveFixedStringConditionVariable(PlayObject, normalized, out var fixedStringValue))
            {
                return fixedStringValue;
            }

            var expanded = GetLineVariableText(PlayObject, raw) ?? string.Empty;
            if (TryResolveCompareTextVariable(PlayObject, expanded, LooksLikeCompareTextVariable(expanded), out var resolved))
            {
                return resolved;
            }

            if (TryResolveCompareTextVariable(PlayObject, raw, LooksLikeCompareTextVariable(raw), out resolved))
            {
                return resolved;
            }

            if (!string.Equals(normalized, raw, StringComparison.Ordinal)
                && TryResolveCompareTextVariable(PlayObject, normalized, LooksLikeCompareTextVariable(normalized), out resolved))
            {
                return resolved;
            }

            return expanded;
        }

        private bool TryResolveCompareTextVariable(TPlayObject PlayObject, string value, bool allowEmpty, out string result)
        {
            result = string.Empty;
            var resolved = string.Empty;
            if (!GetValValue(PlayObject, value ?? string.Empty, ref resolved))
            {
                return false;
            }

            if (!allowEmpty && string.IsNullOrEmpty(resolved))
            {
                return false;
            }

            result = resolved ?? string.Empty;
            return true;
        }

        private static bool LooksLikeCompareTextVariable(string value)
        {
            var raw = (value ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(raw))
            {
                return false;
            }

            var normalized = NormalizeConditionVariableName(raw);
            return raw.StartsWith("<", StringComparison.Ordinal)
                || raw.StartsWith("$", StringComparison.Ordinal)
                || IsFixedScriptValueName(normalized)
                || TryResolveNamedScriptVariable(normalized, out _, out _);
        }

        private static bool IsFixedScriptValueName(string value)
        {
            var normalized = (value ?? string.Empty).Trim();
            if (normalized.Length < 2 || normalized.Length > 4)
            {
                return false;
            }

            if ("PGMIDNSATUJZEW".IndexOf(char.ToUpperInvariant(normalized[0])) < 0)
            {
                return false;
            }

            for (var i = 1; i < normalized.Length; i++)
            {
                if (!char.IsDigit(normalized[i]))
                {
                    return false;
                }
            }

            return M2Share.GetValNameNo(normalized) >= 0;
        }

        private bool ConditionOfCheCkContAinsTextList(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            var listFileName = ResolveEnvirConditionFilePath(PlayObject, QuestConditionInfo.sParam1);
            var testText = ResolveCheckTextListText(PlayObject, QuestConditionInfo.sParam2);
            if (string.IsNullOrWhiteSpace(listFileName) || string.IsNullOrWhiteSpace(testText))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKCONTAINSTEXTLIST);
                return result;
            }

            return GotoLable_CheckAnsiContainsTextList(testText, listFileName, false);
        }

        private bool ConditionOfCheCkContAinsTextListEx(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            var listFileName = ResolveEnvirConditionFilePath(PlayObject, QuestConditionInfo.sParam1);
            var testText = ResolveCheckTextListText(PlayObject, QuestConditionInfo.sParam2);
            if (string.IsNullOrWhiteSpace(listFileName) || string.IsNullOrWhiteSpace(testText))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKCONTAINSTEXTLISTEX);
                return result;
            }

            return GotoLable_CheckAnsiContainsTextList(testText, listFileName, true);
        }

        private bool ConditionOfCheckTextList(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var useAbsolutePath = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam4, 0) == 1;
            var caseSensitive = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam5, 0) == 1;
            var filePath = ResolveCheckTextListFilePath(PlayObject, QuestConditionInfo.sParam1, useAbsolutePath);
            var firstText = ResolveCheckTextListText(PlayObject, QuestConditionInfo.sParam2);
            var hasSecondText = !string.IsNullOrWhiteSpace(QuestConditionInfo.sParam3)
                && !IsCheckTextListEmptyLiteral(QuestConditionInfo.sParam3);
            var secondText = ResolveCheckTextListText(PlayObject, QuestConditionInfo.sParam3);

            if (!File.Exists(filePath))
            {
                var legacyFilePath = ResolveCheckTextListFilePath(PlayObject, QuestConditionInfo.sParam2, false);
                if (File.Exists(legacyFilePath))
                {
                    filePath = legacyFilePath;
                    firstText = ResolveCheckTextListText(PlayObject, QuestConditionInfo.sParam1);
                    hasSecondText = false;
                    secondText = string.Empty;
                    caseSensitive = false;
                }
            }

            if (string.IsNullOrWhiteSpace(firstText) || string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKTEXTLIST);
                return false;
            }

            return ConditionOfCheckTextListFile(firstText, secondText, hasSecondText, filePath, caseSensitive);
        }

        private bool ConditionOfGetStringPosEx(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, bool useCache, string commandName)
        {
            try
            {
                if (!TryExecuteGetStringPosEx(
                    PlayObject,
                    QuestConditionInfo.sParam1,
                    QuestConditionInfo.sParam2,
                    QuestConditionInfo.sParam3,
                    QuestConditionInfo.sParam4,
                    QuestConditionInfo.sParam5,
                    QuestConditionInfo.nParam5,
                    QuestConditionInfo.sParam6,
                    QuestConditionInfo.nParam6,
                    useCache,
                    out var matched))
                {
                    ScriptConditionError(PlayObject, QuestConditionInfo, commandName);
                    return false;
                }

                return matched;
            }
            catch
            {
                M2Share.MainOutMessage("loading fail.... => " + QuestConditionInfo.sParam1);
                ScriptConditionError(PlayObject, QuestConditionInfo, commandName);
                return false;
            }
        }

        private bool ConditionOfCheckTextLength(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            var text = GetLineVariableText(PlayObject, QuestConditionInfo.sParam1) ?? string.Empty;
            var compareLength = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, -1);
            if (compareLength < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKTEXTLENGTH);
                return result;
            }

            result = CompareDlgConditionValue(GetScriptTextLength(text), QuestConditionInfo.sParam2, compareLength);
            return result;
        }

        private bool ConditionOfCheckItemState(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var nWhere = ResolveItemLocation(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            if (nWhere == int.MinValue || nWhere < -1 || nWhere > 13)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKITEMSTATE);
                return false;
            }

            var stateType = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            if (stateType < 0 || stateType > 6 || !M2Share.TryGetItemStateFlag(stateType, out var stateFlag))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKITEMSTATE);
                return false;
            }

            var userItem = nWhere == -1
                ? GetSelectedDlgItem(PlayObject)
                : nWhere < PlayObject.m_UseItems.Length
                    ? PlayObject.m_UseItems[nWhere]
                    : null;
            return userItem != null && userItem.wIndex > 0 && M2Share.HasItemState(userItem, stateFlag);
        }

        private bool ConditionOfCheckCanUseItem(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (string.IsNullOrWhiteSpace(QuestConditionInfo.sParam1))
            {
                return PlayObject.m_boCanUseItem;
            }

            if (!TryResolveConditionBool(PlayObject, QuestConditionInfo.sParam1, out var expected))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKCANUSEITEM);
                return false;
            }

            return PlayObject.m_boCanUseItem == expected;
        }

        private bool ConditionOfCheckItemBind(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var where = ResolveItemLocation(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            if (where == int.MinValue || where < -1 || where > 13)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKITEMBIND);
                return false;
            }

            var userItem = where == -1
                ? GetSelectedDlgItem(PlayObject)
                : where < PlayObject.m_UseItems.Length
                    ? PlayObject.m_UseItems[where]
                    : null;
            if (userItem == null || userItem.wIndex <= 0)
            {
                return false;
            }

            return HasItemBindRecord(userItem);
        }

        private bool ConditionOfCheckUseItemBind(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var where = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            if (where < 0 || where >= PlayObject.m_UseItems.Length)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKUSEITEMBIND);
                return false;
            }

            var userItem = PlayObject.m_UseItems[where];
            if (userItem == null || userItem.wIndex <= 0)
            {
                return false;
            }

            return PlayObject.CheckItemBindUse(userItem);
        }

        private bool ConditionOfCheckUseItemStarsLevel(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var heroSnapshot = IsHeroConditionPrefix(QuestConditionInfo)
                ? LimitedHeroSnapshots.GetRecallSnapshot(PlayObject)
                : null;
            var legacySyntax = !string.IsNullOrWhiteSpace(QuestConditionInfo.sParam4);
            if (legacySyntax)
            {
                var mode = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
                var nWhere = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
                var compareMethod = QuestConditionInfo.sParam3;
                var compareValue = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam4, int.MinValue);
                if (!TryGetUpgradeCountItemByMode(PlayObject, heroSnapshot, mode, nWhere, out var legacyUserItem) || compareValue == int.MinValue || string.IsNullOrWhiteSpace(compareMethod))
                {
                    ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKUSEITEMSTARSLEVEL);
                    return false;
                }

                return CompareScriptValue(GetUserItemStarsLevel(legacyUserItem), compareMethod, compareValue);
            }

            var where = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            var compareMethod2 = QuestConditionInfo.sParam2;
            var compareValue2 = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, int.MinValue);
            if (!IsValidUpgradeCountItemPosition(PlayObject, heroSnapshot, where) || compareValue2 == int.MinValue || string.IsNullOrWhiteSpace(compareMethod2))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKUSEITEMSTARSLEVEL);
                return false;
            }

            if (!TryGetUpgradeCountItemByPosition(PlayObject, heroSnapshot, where, out var userItem))
            {
                return false;
            }

            return CompareScriptValue(GetUserItemStarsLevel(userItem), compareMethod2, compareValue2);
        }

        private bool ConditionOfCheckBagItemStarsLevel(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var selector = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            var method = QuestConditionInfo.sParam2;
            var compareValue = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, int.MinValue);
            if (string.IsNullOrWhiteSpace(selector) || string.IsNullOrWhiteSpace(method) || compareValue == int.MinValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKBAGITEMSTARSLEVEL);
                return false;
            }

            if (!TryGetBagUpgradeCountItem(PlayObject, selector, out var userItem))
            {
                return false;
            }

            return CompareScriptValue(GetUserItemStarsLevel(userItem), method, compareValue);
        }

        private bool ConditionOfCheckItemNewAddValue(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var nValType = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            var method = QuestConditionInfo.sParam2;
            var compareValue = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, int.MinValue);
            var selector = string.IsNullOrWhiteSpace(QuestConditionInfo.sParam4)
                ? "-1"
                : QuestConditionInfo.sParam4;

            if (!TryGetScriptValueItem(PlayObject, selector, out var userItem)
                || nValType < 0
                || compareValue == int.MinValue
                || string.IsNullOrWhiteSpace(method)
                || !IsCompareOperator(method))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKITEMNEWADDVALUE);
                return false;
            }

            if (!TryGetUserItemScriptValue(userItem, nValType, out var itemValue))
            {
                return false;
            }

            return CompareScriptValue(itemValue, method, compareValue);
        }

        private bool ConditionOfCheckItemNewAddValueCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var method = QuestConditionInfo.sParam1;
            var compareValue = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            var selector = string.IsNullOrWhiteSpace(QuestConditionInfo.sParam3)
                ? "-1"
                : QuestConditionInfo.sParam3;

            if (!TryGetScriptValueItem(PlayObject, selector, out var userItem)
                || compareValue == int.MinValue
                || string.IsNullOrWhiteSpace(method)
                || !IsCompareOperator(method))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKITEMNEWADDVALUECOUNT);
                return false;
            }

            return CompareScriptValue(GetUserItemScriptValueCount(userItem), method, compareValue);
        }

        private bool ConditionOfCheckBagItemInList(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            var sLineText = string.Empty;
            var sListFileName = ResolveEnvirConditionFilePath(PlayObject, QuestConditionInfo.sParam1);
            var nItemCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, -1);
            using var loadList = new StringList();
            if (File.Exists(sListFileName))
            {
                try
                {
                    loadList.LoadFromFile(sListFileName);
                }
                catch
                {
                    M2Share.MainOutMessage("loading fail.... => " + sListFileName);
                }
            }
            else
            {
                M2Share.MainOutMessage("file not found => " + sListFileName);
            }

            if (nItemCount < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKBAGITEMINLIST);
                return result;
            }

            for (var i = 0; i < loadList.Count; i++)
            {
                sLineText = loadList[i].Trim();
                if (string.IsNullOrWhiteSpace(sLineText) || sLineText.StartsWith(";", StringComparison.Ordinal))
                {
                    continue;
                }

                var sItemName = sLineText;
                if (nItemCount <= 0)
                {
                    break;
                }

                for (var j = 0; j < PlayObject.m_ItemList.Count; j++)
                {
                    var userItem = PlayObject.m_ItemList[j];
                    if (userItem != null && userItem.wIndex > 0
                        && string.Compare(M2Share.UserEngine?.GetStdItemName(userItem.wIndex) ?? string.Empty, sItemName, StringComparison.Ordinal) == 0)
                    {
                        nItemCount -= 1;
                        if (nItemCount <= 0)
                        {
                            break;
                        }
                    }
                }
            }

            if (nItemCount > 0)
            {
                if (!string.IsNullOrWhiteSpace(QuestConditionInfo.sParam3))
                {
                    if (!SetConditionScriptVariable(PlayObject, QuestConditionInfo.sParam3, nItemCount))
                    {
                        ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKBAGITEMINLIST);
                        return false;
                    }
                }

                result = false;
            }
            else
            {
                result = true;
            }

            return result;
        }

        private bool ConditionOfCheckItemNameColor(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var where = ResolveItemLocation(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            var colorIndex = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            if (where == int.MinValue || where < -1 || where >= PlayObject.m_UseItems.Length || colorIndex < 0 || !TryGetItemNameColorRgb(colorIndex, out var expectedRgb))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKITEMNAMECOLOR);
                return false;
            }

            var userItem = where == -1 ? GetSelectedDlgItem(PlayObject) : PlayObject.m_UseItems[where];
            if (userItem == null || userItem.wIndex <= 0)
            {
                return false;
            }

            return GetUserItemNameColorRgb(userItem) == expectedRgb;
        }

        private bool ConditionOfCheckItemDura(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var where = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam2);
            var compareDura = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, int.MinValue);
            var mode = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam4, 0);
            if (where < 0 || where > 12 || where >= PlayObject.m_UseItems.Length || string.IsNullOrWhiteSpace(method)
                || !IsCompareOperator(method) || compareDura < 0 || compareDura > 65000 || mode < 0 || mode > 1)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKITEMDURA);
                return false;
            }

            var userItem = PlayObject.m_UseItems[where];
            if (userItem == null || userItem.wIndex <= 0)
            {
                return false;
            }

            var currentDura = mode == 1 ? userItem.DuraMax : userItem.Dura;
            return CompareScriptValue(currentDura, method, compareDura);
        }

        private bool ConditionOfCheckRefineWeapon(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var weapon = GetEquippedItem(PlayObject, Grobal2.U_WEAPON);
            if (weapon == null || weapon.wIndex <= 0 || weapon.btValue == null || weapon.btValue.Length <= 5)
            {
                return false;
            }

            var dc = weapon.btValue[0];
            var mc = weapon.btValue[1];
            var sc = weapon.btValue[2];
            var hit = weapon.btValue[5];
            var total = dc + mc + sc + hit;

            var arg0 = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            var arg1 = QuestConditionInfo.sParam2;
            var arg2 = QuestConditionInfo.sParam3;
            var arg3 = QuestConditionInfo.sParam4;

            if (string.IsNullOrWhiteSpace(arg0))
            {
                return total > 0;
            }

            if (IsCompareOperator(arg0))
            {
                var compareTotal = ResolveConditionInt(PlayObject, arg1, int.MinValue);
                if (compareTotal == int.MinValue)
                {
                    ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKREFINEWEAPON);
                    return false;
                }

                return CompareScriptValue(total, arg0, compareTotal);
            }

            var allowNumericSelector = IsCompareOperator(arg1) || string.IsNullOrWhiteSpace(arg2);
            if (TryGetRefineWeaponAttrValue(weapon, arg0, allowNumericSelector, out var attrValue))
            {
                if (string.IsNullOrWhiteSpace(arg1))
                {
                    return attrValue > 0;
                }

                var compareMethod = IsCompareOperator(arg1) ? arg1 : "=";
                var compareArg = IsCompareOperator(arg1) ? arg2 : arg1;
                var compareValue = ResolveConditionInt(PlayObject, compareArg, int.MinValue);
                if (compareValue == int.MinValue)
                {
                    ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKREFINEWEAPON);
                    return false;
                }

                return CompareScriptValue(attrValue, compareMethod, compareValue);
            }

            var expectedDc = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            var expectedMc = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            var expectedSc = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, int.MinValue);
            var expectedHit = string.IsNullOrWhiteSpace(QuestConditionInfo.sParam4)
                ? 0
                : ResolveConditionInt(PlayObject, QuestConditionInfo.sParam4, int.MinValue);
            if (expectedDc == int.MinValue || expectedMc == int.MinValue || expectedSc == int.MinValue || expectedHit == int.MinValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKREFINEWEAPON);
                return false;
            }

            return dc == expectedDc && mc == expectedMc && sc == expectedSc && hit == expectedHit;
        }

        private bool ConditionOfCheckWeaponLevel(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var weapon = GetEquippedItem(PlayObject, Grobal2.U_WEAPON);
            if (weapon == null || weapon.btValue == null || weapon.btValue.Length <= 10)
            {
                return false;
            }

            var dc = weapon.btValue[0];
            var mc = weapon.btValue[1];
            var sc = weapon.btValue[2];
            var pendingStatus = weapon.btValue[10];
            var total = dc + mc + sc;

            var arg0 = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            var arg1 = QuestConditionInfo.sParam2;
            var arg2 = QuestConditionInfo.sParam3;

            if (string.IsNullOrWhiteSpace(arg0))
            {
                return total > 0 || pendingStatus > 0;
            }

            if (IsCompareOperator(arg0))
            {
                var compareTotal = ResolveConditionInt(PlayObject, arg1, int.MinValue);
                if (compareTotal == int.MinValue)
                {
                    ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKWEAPONLEVEL);
                    return false;
                }

                return CompareScriptValue(total, arg0, compareTotal);
            }

            var allowNumericSelector = IsCompareOperator(arg1) || string.IsNullOrWhiteSpace(arg2);
            if (TryGetWeaponLevelAttrValue(weapon, arg0, allowNumericSelector, out var attrValue))
            {
                if (string.IsNullOrWhiteSpace(arg1))
                {
                    return attrValue > 0;
                }

                var compareMethod = IsCompareOperator(arg1) ? arg1 : "=";
                var compareArg = IsCompareOperator(arg1) ? arg2 : arg1;
                var compareValue = ResolveConditionInt(PlayObject, compareArg, int.MinValue);
                if (compareValue == int.MinValue)
                {
                    ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKWEAPONLEVEL);
                    return false;
                }

                return CompareScriptValue(attrValue, compareMethod, compareValue);
            }

            var expectedDc = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            var expectedMc = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            var expectedSc = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, int.MinValue);
            var expectedPendingStatus = string.IsNullOrWhiteSpace(QuestConditionInfo.sParam4)
                ? pendingStatus
                : ResolveConditionInt(PlayObject, QuestConditionInfo.sParam4, int.MinValue);
            if (expectedDc == int.MinValue || expectedMc == int.MinValue || expectedSc == int.MinValue || expectedPendingStatus == int.MinValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKWEAPONLEVEL);
                return false;
            }

            return dc == expectedDc && mc == expectedMc && sc == expectedSc && pendingStatus == expectedPendingStatus;
        }

        private bool ConditionOfCheckAccessory(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var arg0 = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            var arg1 = QuestConditionInfo.sParam2;
            var arg2 = QuestConditionInfo.sParam3;
            var accessoryCount = CountEquippedAccessoryItems(PlayObject);

            if (string.IsNullOrWhiteSpace(arg0))
            {
                return accessoryCount > 0;
            }

            if (IsCompareOperator(arg0))
            {
                var compareCount = ResolveConditionInt(PlayObject, arg1, int.MinValue);
                if (compareCount == int.MinValue)
                {
                    ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKACCESSORY);
                    return false;
                }

                return CompareScriptValue(accessoryCount, arg0, compareCount);
            }

            var matchCount = CountEquippedAccessoryItems(PlayObject, arg0);
            if (string.IsNullOrWhiteSpace(arg1))
            {
                return matchCount > 0;
            }

            var compareMethod = IsCompareOperator(arg1) ? arg1 : "=";
            var compareArg = IsCompareOperator(arg1) ? arg2 : arg1;
            var compareValue = ResolveConditionInt(PlayObject, compareArg, int.MinValue);
            if (compareValue == int.MinValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKACCESSORY);
                return false;
            }

            return CompareScriptValue(matchCount, compareMethod, compareValue);
        }

        private bool ConditionOfCheckArmor(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var dressItem = GetEquippedItem(PlayObject, Grobal2.U_DRESS);
            if (dressItem == null)
            {
                return false;
            }

            var arg0 = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            var arg1 = QuestConditionInfo.sParam2;
            var arg2 = QuestConditionInfo.sParam3;

            if (string.IsNullOrWhiteSpace(arg0))
            {
                return true;
            }

            if (IsCompareOperator(arg0))
            {
                var compareCount = ResolveConditionInt(PlayObject, arg1, int.MinValue);
                if (compareCount == int.MinValue)
                {
                    ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKARMOR);
                    return false;
                }

                return CompareScriptValue(1, arg0, compareCount);
            }

            var dressName = M2Share.UserEngine?.GetStdItemName(dressItem.wIndex) ?? string.Empty;
            if (!string.Equals(dressName, arg0, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(arg1))
            {
                return true;
            }

            var compareMethod = IsCompareOperator(arg1) ? arg1 : "=";
            var compareArg = IsCompareOperator(arg1) ? arg2 : arg1;
            var compareValue = ResolveConditionInt(PlayObject, compareArg, int.MinValue);
            if (compareValue == int.MinValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKARMOR);
                return false;
            }

            return CompareScriptValue(1, compareMethod, compareValue);
        }

        private bool ConditionOfCheckTakeOnItem(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, string sC)
        {
            if (string.IsNullOrWhiteSpace(sC) && PlayObject?.m_boTakeOnItemScriptContext == true)
            {
                sC = PlayObject.m_sScriptTakeOnItemName;
            }

            return CheckTakeTriggerItem(PlayObject, QuestConditionInfo, sC);
        }

        private bool ConditionOfCheckTakeOffItem(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, string sC)
        {
            if (string.IsNullOrWhiteSpace(sC) && PlayObject?.m_boTakeOffItemScriptContext == true)
            {
                sC = PlayObject.m_sScriptTakeOffItemName;
            }

            return CheckTakeTriggerItem(PlayObject, QuestConditionInfo, sC);
        }

        private bool CheckTakeTriggerItem(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, string currentItemName)
        {
            if (string.IsNullOrWhiteSpace(currentItemName))
            {
                return false;
            }

            var expectedName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            if (string.IsNullOrWhiteSpace(expectedName))
            {
                return false;
            }

            return string.Compare(currentItemName, expectedName, StringComparison.OrdinalIgnoreCase) == 0;
        }

        private bool TryGetBagUpgradeCountItem(TPlayObject PlayObject, string selector, out TUserItem userItem)
        {
            userItem = null;
            if (string.IsNullOrWhiteSpace(selector) || PlayObject?.m_ItemList == null)
            {
                return false;
            }

            if (string.Equals(selector, "OK", StringComparison.OrdinalIgnoreCase)
                || string.Equals(selector, "DLG", StringComparison.OrdinalIgnoreCase)
                || string.Equals(selector, "SELECTED", StringComparison.OrdinalIgnoreCase)
                || string.Equals(selector, "-1", StringComparison.OrdinalIgnoreCase))
            {
                userItem = GetSelectedDlgItem(PlayObject);
                return userItem != null && userItem.wIndex > 0;
            }

            var selectorIndex = ResolveConditionInt(PlayObject, selector, int.MinValue);
            if (selectorIndex == int.MinValue)
            {
                for (var i = 0; i < PlayObject.m_ItemList.Count; i++)
                {
                    var bagItem = PlayObject.m_ItemList[i];
                    if (bagItem != null
                        && bagItem.wIndex > 0
                        && string.Equals(M2Share.UserEngine?.GetStdItemName(bagItem.wIndex) ?? string.Empty, selector, StringComparison.OrdinalIgnoreCase))
                    {
                        userItem = bagItem;
                        return true;
                    }
                }

                return false;
            }

            if (selectorIndex >= 0 && selectorIndex < PlayObject.m_ItemList.Count)
            {
                userItem = PlayObject.m_ItemList[selectorIndex];
                return userItem != null && userItem.wIndex > 0;
            }

            for (var i = 0; i < PlayObject.m_ItemList.Count; i++)
            {
                var bagItem = PlayObject.m_ItemList[i];
                if (bagItem != null && bagItem.wIndex > 0 && bagItem.MakeIndex == selectorIndex)
                {
                    userItem = bagItem;
                    return true;
                }
            }

            return false;
        }

        private static TUserItem GetEquippedItem(TPlayObject PlayObject, int location)
        {
            if (PlayObject?.m_UseItems == null || location < 0 || location >= PlayObject.m_UseItems.Length)
            {
                return null;
            }

            var userItem = PlayObject.m_UseItems[location];
            return userItem != null && userItem.wIndex > 0 ? userItem : null;
        }

        private static int CountEquippedAccessoryItems(TPlayObject PlayObject)
        {
            return CountEquippedAccessoryItems(PlayObject, string.Empty);
        }

        private static int CountEquippedAccessoryItems(TPlayObject PlayObject, string itemName)
        {
            if (PlayObject?.m_UseItems == null)
            {
                return 0;
            }

            var count = 0;
            for (var i = 0; i < AccessoryEquipLocations.Length; i++)
            {
                var userItem = GetEquippedItem(PlayObject, AccessoryEquipLocations[i]);
                if (userItem == null)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(itemName))
                {
                    var currentName = M2Share.UserEngine?.GetStdItemName(userItem.wIndex) ?? string.Empty;
                    if (!string.Equals(currentName, itemName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                }

                count++;
            }

            return count;
        }

        private static bool TryGetRefineWeaponAttrValue(TUserItem weapon, string selector, bool allowNumericSelector, out int value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(selector))
            {
                return false;
            }

            var attrIndex = selector.Trim().ToUpperInvariant() switch
            {
                "DC" => 0,
                "MC" => 1,
                "SC" => 2,
                "HIT" or "ACCURATE" or "ACCURACY" => 5,
                _ => -1
            };

            if (attrIndex < 0 && allowNumericSelector)
            {
                var numericSelector = HUtil32.Str_ToInt(selector, -1);
                attrIndex = numericSelector is 0 or 1 or 2 or 5 ? numericSelector : -1;
            }

            if (attrIndex < 0 || weapon?.btValue == null || attrIndex >= weapon.btValue.Length)
            {
                return false;
            }

            value = weapon.btValue[attrIndex];
            return true;
        }

        private static bool TryGetWeaponLevelAttrValue(TUserItem weapon, string selector, bool allowNumericSelector, out int value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(selector))
            {
                return false;
            }

            var attrIndex = selector.Trim().ToUpperInvariant() switch
            {
                "DC" => 0,
                "MC" => 1,
                "SC" => 2,
                "UPGRADE" or "STATUS" or "PENDING" => 10,
                _ => -1
            };

            if (attrIndex < 0 && allowNumericSelector)
            {
                var numericSelector = HUtil32.Str_ToInt(selector, -1);
                attrIndex = numericSelector is 0 or 1 or 2 or 10 ? numericSelector : -1;
            }

            if (attrIndex < 0 || weapon?.btValue == null || attrIndex >= weapon.btValue.Length)
            {
                return false;
            }

            value = weapon.btValue[attrIndex];
            return true;
        }

        private static readonly int[] AccessoryEquipLocations =
        {
            Grobal2.U_RIGHTHAND,
            Grobal2.U_NECKLACE,
            Grobal2.U_HELMET,
            Grobal2.U_ARMRINGL,
            Grobal2.U_ARMRINGR,
            Grobal2.U_RINGL,
            Grobal2.U_RINGR,
            Grobal2.U_BUJUK,
            Grobal2.U_BELT,
            Grobal2.U_BOOTS,
            Grobal2.U_CHARM
        };

        private static bool HasItemBindRecord(TUserItem userItem)
        {
            return ContainsItemBind(M2Share.g_ItemBindAccount, userItem)
                || ContainsItemBind(M2Share.g_ItemBindIPaddr, userItem)
                || ContainsItemBind(M2Share.g_ItemBindCharName, userItem);
        }

        private static bool ContainsItemBind(IList<TItemBind> itemBindList, TUserItem userItem)
        {
            if (itemBindList == null || userItem == null)
            {
                return false;
            }

            for (var i = 0; i < itemBindList.Count; i++)
            {
                var itemBind = itemBindList[i];
                if (itemBind.nMakeIdex == userItem.MakeIndex && itemBind.nItemIdx == userItem.wIndex)
                {
                    return true;
                }
            }

            return false;
        }

        private int ResolveItemLocation(TPlayObject PlayObject, string value, int defaultValue)
        {
            var resolved = ResolveConditionText(PlayObject, value);
            if (string.IsNullOrWhiteSpace(resolved))
            {
                return defaultValue;
            }

            if (string.Equals(resolved, "OK", StringComparison.OrdinalIgnoreCase)
                || string.Equals(resolved, "DLG", StringComparison.OrdinalIgnoreCase)
                || string.Equals(resolved, "SELECTED", StringComparison.OrdinalIgnoreCase)
                || IsBoxItemSelector(resolved))
            {
                return -1;
            }

            var location = HUtil32.Str_ToInt(resolved, int.MinValue);
            return location != int.MinValue ? location : defaultValue;
        }

        private static bool IsBoxItemSelector(string value)
        {
            if (string.IsNullOrWhiteSpace(value)
                || !value.StartsWith("BOXITEM", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var suffix = value["BOXITEM".Length..].Trim();
            return int.TryParse(suffix, out var boxIndex) && boxIndex >= 0 && boxIndex <= 7;
        }

        private bool TryGetScriptValueItem(TPlayObject PlayObject, string selector, out TUserItem userItem)
        {
            userItem = null;
            if (PlayObject == null)
            {
                return false;
            }

            var where = ResolveItemLocation(PlayObject, selector, int.MinValue);
            if (where == -1)
            {
                userItem = GetSelectedDlgItem(PlayObject);
                return userItem != null && userItem.wIndex > 0;
            }

            if (where >= 0 && where < PlayObject.m_UseItems.Length)
            {
                userItem = PlayObject.m_UseItems[where];
                return userItem != null && userItem.wIndex > 0;
            }

            return false;
        }

        private static bool TryGetUserItemScriptValue(TUserItem userItem, int nValType, out int value)
        {
            value = 0;
            if (userItem == null || userItem.wIndex <= 0 || nValType < 0)
            {
                return false;
            }

            if (nValType == 14)
            {
                value = userItem.DuraMax / 1000;
                return true;
            }

            if (userItem.btValue == null || nValType >= userItem.btValue.Length)
            {
                return false;
            }

            value = userItem.btValue[nValType];
            return true;
        }

        private static int GetUserItemScriptValueCount(TUserItem userItem)
        {
            if (userItem?.btValue == null)
            {
                return 0;
            }

            var count = 0;
            for (var i = 0; i < userItem.btValue.Length; i++)
            {
                count += userItem.btValue[i];
            }

            return count;
        }

        private int ResolveConditionInt(TPlayObject PlayObject, string value, int defaultValue)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return defaultValue;
            }

            if (int.TryParse(value.Trim(), out var directValue))
            {
                return directValue;
            }

            if (int.TryParse(GetLineVariableText(PlayObject, value), out var resolved))
            {
                return resolved;
            }

            if (GetValValue(PlayObject, value, ref resolved))
            {
                return resolved;
            }

            return defaultValue;
        }

        private long ResolveConditionLong(TPlayObject PlayObject, string value, long defaultValue)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return defaultValue;
            }

            if (long.TryParse(value.Trim(), out var directValue))
            {
                return directValue;
            }

            if (long.TryParse(GetLineVariableText(PlayObject, value), out var resolved))
            {
                return resolved;
            }

            var resolvedInt = 0;
            if (GetValValue(PlayObject, value, ref resolvedInt))
            {
                return resolvedInt;
            }

            return defaultValue;
        }

        private string ResolveConditionText(TPlayObject PlayObject, string value)
        {
            var result = GetLineVariableText(PlayObject, value ?? string.Empty);
            if (string.IsNullOrWhiteSpace(result))
            {
                result = value ?? string.Empty;
            }
            var resolved = string.Empty;
            if (GetValValue(PlayObject, result, ref resolved))
            {
                result = resolved;
            }
            return ResolveFoundryArgument(PlayObject, result)?.Trim() ?? string.Empty;
        }

        private string ResolveConditionMapName(TPlayObject PlayObject, string value)
        {
            var raw = value?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return string.Empty;
            }

            if (M2Share.MapManager?.FindMap(raw) != null)
            {
                return raw;
            }

            var normalized = NormalizeConditionVariableName(raw);
            if (!string.Equals(normalized, raw, StringComparison.Ordinal)
                && TryResolveFixedStringConditionVariable(PlayObject, normalized, out var fixedStringMapName)
                && !string.IsNullOrWhiteSpace(fixedStringMapName))
            {
                return fixedStringMapName.Trim();
            }

            var expanded = GetLineVariableText(PlayObject, raw)?.Trim() ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(expanded) && M2Share.MapManager?.FindMap(expanded) != null)
            {
                return expanded;
            }

            var resolved = string.Empty;
            if (GetValValue(PlayObject, raw, ref resolved) && !string.IsNullOrWhiteSpace(resolved))
            {
                return resolved.Trim();
            }

            if (!string.Equals(normalized, raw, StringComparison.Ordinal)
                && ((TryResolveFixedStringConditionVariable(PlayObject, normalized, out resolved)
                        && !string.IsNullOrWhiteSpace(resolved))
                    || (GetValValue(PlayObject, normalized, ref resolved)
                        && !string.IsNullOrWhiteSpace(resolved))))
            {
                return resolved.Trim();
            }

            return expanded;
        }

        private string ResolveConditionOperator(TPlayObject PlayObject, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var method = value.Trim();
            if (IsCompareOperator(method))
            {
                return method;
            }

            if (method.StartsWith("<", StringComparison.Ordinal) && method.Contains('>'))
            {
                method = ResolveConditionText(PlayObject, method).Trim();
                if (IsCompareOperator(method))
                {
                    return method;
                }
            }

            var resolved = string.Empty;
            if (GetValValue(PlayObject, value, ref resolved))
            {
                return (resolved ?? string.Empty).Trim();
            }

            return method;
        }

        private bool TryCompareConditionInt(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, int currentValue, string methodArg, string valueArg, int minValue, string commandName, out bool result)
        {
            result = false;
            var method = ResolveConditionOperator(PlayObject, methodArg);
            var compareValue = ResolveConditionInt(PlayObject, valueArg, int.MinValue);
            if (!IsCompareOperator(method) || compareValue < minValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, commandName);
                return false;
            }

            result = CompareScriptValue(currentValue, method, compareValue);
            return true;
        }

        private bool TryCompareConditionLong(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, long currentValue, string methodArg, string valueArg, long minValue, string commandName, out bool result)
        {
            result = false;
            var method = ResolveConditionOperator(PlayObject, methodArg);
            var compareValue = ResolveConditionLong(PlayObject, valueArg, long.MinValue);
            if (!IsCompareOperator(method) || compareValue < minValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, commandName);
                return false;
            }

            result = CompareScriptValue(currentValue, method, compareValue);
            return true;
        }

        private bool TryResolveRangeConditionArgs(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, string commandName, out string minMethod, out int minValue, out string maxMethod, out int maxValue)
        {
            minMethod = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam1);
            minValue = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            maxMethod = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam3);
            maxValue = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam4, int.MinValue);
            if (string.IsNullOrWhiteSpace(minMethod) || string.IsNullOrWhiteSpace(maxMethod) || minValue < 0 || maxValue < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, commandName);
                return false;
            }

            return true;
        }

        private static bool TryResolveConditionBool(string value, out bool result)
        {
            result = false;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            value = value.Trim();
            if (string.Equals(value, "ON", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "TRUE", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "YES", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "OPEN", StringComparison.OrdinalIgnoreCase))
            {
                result = true;
                return true;
            }

            if (string.Equals(value, "OFF", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "FALSE", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "NO", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "CLOSE", StringComparison.OrdinalIgnoreCase))
            {
                result = false;
                return true;
            }

            var number = HUtil32.Str_ToInt(value, int.MinValue);
            if (number != int.MinValue)
            {
                result = number != 0;
                return true;
            }

            return false;
        }

        private bool TryResolveConditionBool(TPlayObject PlayObject, string value, out bool result)
        {
            var resolvedValue = GetLineVariableText(PlayObject, value ?? string.Empty);
            if (TryResolveConditionBool(resolvedValue, out result))
            {
                return true;
            }

            var number = int.MinValue;
            if (GetValValue(PlayObject, value, ref number))
            {
                result = number != 0;
                return true;
            }

            result = false;
            return false;
        }

        private static int GetUserItemStarsLevel(TUserItem userItem)
        {
            return userItem?.btValue != null && userItem.btValue.Length > 9 ? userItem.btValue[9] : 0;
        }

        private bool TryGetUpgradeCountItemByMode(TPlayObject PlayObject, TLimitedHeroData heroSnapshot, int mode, int nWhere, out TUserItem userItem)
        {
            userItem = null;
            if (mode == 0)
            {
                userItem = PlayObject?.GetSelectedDlgItem();
                return userItem != null && userItem.wIndex > 0;
            }

            if (mode == 1)
            {
                return TryGetUpgradeCountItemByPosition(PlayObject, heroSnapshot, nWhere, out userItem);
            }

            return false;
        }

        private static bool IsValidUpgradeCountItemPosition(TPlayObject PlayObject, TLimitedHeroData heroSnapshot, int where)
        {
            if (where == -1)
            {
                return true;
            }

            var useItems = heroSnapshot?.HumItems ?? PlayObject?.m_UseItems;
            return where >= 0 && useItems != null && where < useItems.Length;
        }

        private bool TryGetUpgradeCountItemByPosition(TPlayObject PlayObject, TLimitedHeroData heroSnapshot, int where, out TUserItem userItem)
        {
            userItem = null;
            if (where == -1)
            {
                userItem = GetSelectedDlgItem(PlayObject);
                return userItem != null && userItem.wIndex > 0;
            }

            var useItems = heroSnapshot?.HumItems ?? PlayObject?.m_UseItems;
            if (useItems == null || where < 0 || where >= useItems.Length)
            {
                return false;
            }

            userItem = useItems[where];
            return userItem != null && userItem.wIndex > 0;
        }

        private static bool CompareScriptValue(int currentValue, string method, int compareValue)
        {
            switch (method)
            {
                case "=":
                case "==":
                    return currentValue == compareValue;
                case ">":
                    return currentValue > compareValue;
                case "<":
                    return currentValue < compareValue;
                case ">=":
                case "=>":
                    return currentValue >= compareValue;
                case "<=":
                case "=<":
                    return currentValue <= compareValue;
                case "!":
                case "!=":
                case "<>":
                    return currentValue != compareValue;
                default:
                    return currentValue >= compareValue;
            }
        }

        private static bool CompareScriptValue(long currentValue, string method, long compareValue)
        {
            switch (method)
            {
                case "=":
                case "==":
                    return currentValue == compareValue;
                case ">":
                    return currentValue > compareValue;
                case "<":
                    return currentValue < compareValue;
                case ">=":
                case "=>":
                    return currentValue >= compareValue;
                case "<=":
                case "=<":
                    return currentValue <= compareValue;
                case "!":
                case "!=":
                case "<>":
                    return currentValue != compareValue;
                default:
                    return currentValue >= compareValue;
            }
        }

        private static bool IsCompareOperator(string value)
        {
            return value is "=" or "==" or ">" or "<" or ">=" or "=>" or "<=" or "=<" or "!" or "!=" or "<>";
        }

        private string ResolveEnvirConditionFilePath(TPlayObject PlayObject, string fileName)
        {
            return ResolveEnvirNpcFilePath(PlayObject, fileName);
        }

        private string ResolveCheckTextListFilePath(TPlayObject PlayObject, string rawFileName, bool useAbsolutePath)
        {
            rawFileName = (rawFileName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(rawFileName))
            {
                return string.Empty;
            }

            if (!useAbsolutePath)
            {
                return ResolveEnvirConditionFilePath(PlayObject, rawFileName);
            }

            var normalized = rawFileName.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
            if (IsFullyQualifiedActionFilePath(normalized))
            {
                return Path.GetFullPath(normalized);
            }

            var resolvedName = GetLineVariableText(PlayObject, rawFileName);
            normalized = (resolvedName ?? string.Empty).Trim().Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
            return string.IsNullOrWhiteSpace(normalized) ? string.Empty : Path.GetFullPath(normalized);
        }

        private string ResolveCheckTextListText(TPlayObject PlayObject, string value)
        {
            if (IsCheckTextListEmptyLiteral(value))
            {
                return string.Empty;
            }

            var resolved = GetLineVariableText(PlayObject, value ?? string.Empty);
            return string.IsNullOrWhiteSpace(resolved) ? (value ?? string.Empty).Trim() : resolved.Trim();
        }

        private static bool IsCheckTextListEmptyLiteral(string value)
        {
            value = (value ?? string.Empty).Trim();
            return string.Equals(value, "''", StringComparison.Ordinal)
                || string.Equals(value, "\"\"", StringComparison.Ordinal);
        }

        private bool ConditionOfCheckTextListFile(string sText, string sListFileName)
        {
            return ConditionOfCheckTextListFile(sText, string.Empty, false, sListFileName, false);
        }

        private bool ConditionOfCheckTextListFile(
            string sText,
            string secondText,
            bool hasSecondText,
            string sListFileName,
            bool caseSensitive)
        {
            var result = false;
            var comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            if (File.Exists(sListFileName))
            {
                var loadList = new StringList();
                try
                {
                    loadList.LoadFromFile(sListFileName);
                }
                catch
                {
                    M2Share.MainOutMessage("loading fail.... => " + sListFileName);
                }

                for (var i = 0; i < loadList.Count; i++)
                {
                    var line = loadList[i].Trim();
                    if (!hasSecondText && string.Compare(line, sText, comparison) == 0)
                    {
                        result = true;
                        break;
                    }

                    if (!hasSecondText)
                    {
                        continue;
                    }

                    var parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2
                        && string.Compare(parts[0], sText, comparison) == 0
                        && string.Compare(parts[1], secondText, comparison) == 0)
                    {
                        result = true;
                        break;
                    }
                }
            }
            else
            {
                M2Share.MainOutMessage("file not found => " + sListFileName);
            }

            return result;
        }

        private bool GotoLable_CheckAnsiContainsTextList(string sTest, string sListFileName, bool testContainsListText)
        {
            var result = false;
            if (File.Exists(sListFileName))
            {
                var loadList = new StringList();
                try
                {
                    loadList.LoadFromFile(sListFileName);
                }
                catch
                {
                    M2Share.MainOutMessage("loading fail.... => " + sListFileName);
                }

                for (var i = 0; i < loadList.Count; i++)
                {
                    var listText = loadList[i].Trim();
                    if (string.IsNullOrEmpty(listText))
                    {
                        continue;
                    }

                    var contains = testContainsListText
                        ? sTest.IndexOf(listText, StringComparison.OrdinalIgnoreCase) >= 0
                        : listText.IndexOf(sTest, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (contains)
                    {
                        result = true;
                        break;
                    }
                }
            }
            else
            {
                M2Share.MainOutMessage("file not found => " + sListFileName);
            }

            return result;
        }

        private bool ConditionOfCheckPoseDir(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            var PoseHuman = PlayObject.GetPoseCreate();
            if ((PoseHuman != null) && (PoseHuman.GetPoseCreate() == PlayObject) && (PoseHuman.m_btRaceServer == Grobal2.RC_PLAYOBJECT))
            {
                switch (ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, QuestConditionInfo.nParam1))
                {
                    case 1:// 要求相同性别
                        if (PoseHuman.m_btGender == PlayObject.m_btGender)
                        {
                            result = true;
                        }
                        break;
                    case 2:// 要求不同性别
                        if (PoseHuman.m_btGender != PlayObject.m_btGender)
                        {
                            result = true;
                        }
                        break;
                    default:// 无参数时不判别性别
                        result = true;
                        break;
                }
            }
            return result;
        }

        private bool ConditionOfCheckPoseGender(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            byte btSex = 0;
            var genderArg = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            if (string.Compare(genderArg, "MAN", StringComparison.OrdinalIgnoreCase) == 0)
            {
                btSex = 0;
            }
            else if (string.Compare(genderArg, "男", StringComparison.Ordinal) == 0)
            {
                btSex = 0;
            }
            else if (string.Compare(genderArg, "WOMAN", StringComparison.OrdinalIgnoreCase) == 0)
            {
                btSex = 1;
            }
            else if (string.Compare(genderArg, "女", StringComparison.Ordinal) == 0)
            {
                btSex = 1;
            }
            var PoseHuman = PlayObject.GetPoseCreate();
            if ((PoseHuman != null) && (PoseHuman.m_btRaceServer == Grobal2.RC_PLAYOBJECT))
            {
                if (PoseHuman.m_btGender == Enum.Parse<PlayGender>(btSex.ToString()))
                {
                    result = true;
                }
            }
            return result;
        }

        private bool ConditionOfCheckPoseActor(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var actorType = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            if (actorType < 0 || actorType > 3)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKPOSEACTOR);
                return false;
            }

            var poseActor = PlayObject.GetPoseCreate();
            if (poseActor == null || poseActor.m_boDeath || poseActor.m_boGhost)
            {
                return false;
            }

            return IsPoseActorType(poseActor, actorType);
        }

        private static bool IsPoseActorType(TBaseObject poseActor, int actorType)
        {
            var isHero = IsAttachedHeroPoseActor(poseActor);
            var isClone = poseActor is TPlayCloneObject || poseActor.m_btRaceServer == Grobal2.RC_PLAYCLONE;

            return actorType switch
            {
                0 => poseActor.m_btRaceServer == Grobal2.RC_PLAYOBJECT && !isHero,
                1 => isHero,
                2 => isClone,
                3 => !isHero && !isClone && (poseActor.m_btRaceServer >= Grobal2.RC_ANIMAL || poseActor.m_Master != null),
                _ => false
            };
        }

        private static bool IsAttachedHeroPoseActor(TBaseObject poseActor)
        {
            return poseActor?.m_Master is TPlayObject owner
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(owner, poseActor, out _);
        }

        private bool ConditionOfCheckPoseIsMaster(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            var PoseHuman = PlayObject.GetPoseCreate();
            if ((PoseHuman != null) && (PoseHuman.m_btRaceServer == Grobal2.RC_PLAYOBJECT))
            {
                if ((((TPlayObject)PoseHuman).m_sMasterName != "") && ((TPlayObject)PoseHuman).m_boMaster)
                {
                    result = true;
                }
            }
            return result;
        }

        private bool ConditionOfCheckPoseLevel(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var PoseHuman = PlayObject.GetPoseCreate();
            if ((PoseHuman == null) || (PoseHuman.m_btRaceServer != Grobal2.RC_PLAYOBJECT))
            {
                return false;
            }

            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam1);
            var level = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            if (string.IsNullOrWhiteSpace(method) || level < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKPOSELEVEL);
                return false;
            }

            return CompareScriptValue(PoseHuman.m_Abil.Level, method, level);
        }

        private bool ConditionOfCheckPoseMarry(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            bool result = false;
            TBaseObject PoseHuman = PlayObject.GetPoseCreate();
            if ((PoseHuman != null) && (PoseHuman.m_btRaceServer == Grobal2.RC_PLAYOBJECT))
            {
                if (((TPlayObject)PoseHuman).m_sDearName != "")
                {
                    result = true;
                }
            }
            return result;
        }

        private bool ConditionOfCheckPoseMaster(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            bool result = false;
            TBaseObject PoseHuman = PlayObject.GetPoseCreate();
            if ((PoseHuman != null) && (PoseHuman.m_btRaceServer == Grobal2.RC_PLAYOBJECT))
            {
                if ((((TPlayObject)PoseHuman).m_sMasterName != "") && !((TPlayObject)PoseHuman).m_boMaster)
                {
                    result = true;
                }
            }
            return result;
        }

        private bool ConditionOfCheckServerName(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return QuestConditionInfo.sParam1 == M2Share.g_Config.sServerName;
        }

        private bool ConditionOfRandomEx(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var child = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            var mother = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            if (child < 0 || mother <= 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_RANDOMEX);
                return false;
            }

            return child >= mother || M2Share.RandomNumber.Random(mother) < child;
        }

        private bool ConditionOfCheckSlaveCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, PlayObject.m_SlaveList.Count, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKSLAVECOUNT, out var result)
                && result;
        }

        private bool ConditionOfCheckMap(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return QuestConditionInfo.sParam1 == PlayObject.m_sMapName;
        }

        private bool ConditionOfCheckMapName(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var mapName = ResolveConditionMapName(PlayObject, QuestConditionInfo.sParam1);
            return string.Equals(PlayObject.m_sMapName, mapName, StringComparison.Ordinal);
        }

        private bool ConditionOfCheckDeath(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return PlayObject != null && PlayObject.m_boDeath;
        }

        private static bool ConditionOfKillByHum(TPlayObject PlayObject)
        {
            return PlayObject?.m_LastHiter?.m_btRaceServer == Grobal2.RC_PLAYOBJECT;
        }

        private static bool ConditionOfCheckKillByHum(TPlayObject PlayObject)
        {
            return IsPlayerOrPlayerOwnedObject(PlayObject?.m_LastHiter);
        }

        private static bool IsPlayerOrPlayerOwnedObject(TBaseObject baseObject)
        {
            var current = baseObject;
            for (var depth = 0; current != null && depth < 8; depth++)
            {
                if (current.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                {
                    return true;
                }

                current = current.m_Master;
            }

            return false;
        }

        private bool ConditionOfCheckKillMonName(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject == null || string.IsNullOrWhiteSpace(PlayObject.LastKillMonName))
            {
                return false;
            }

            var monName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            var result = string.IsNullOrWhiteSpace(monName)
                || string.Equals(PlayObject.LastKillMonName, monName, StringComparison.OrdinalIgnoreCase);

            if (result && ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, 0) == 1)
            {
                PlayObject.LastKillMonName = string.Empty;
                PlayObject.LastKillMonX = 0;
                PlayObject.LastKillMonY = 0;
            }

            return result;
        }

        private bool ConditionOfCheckKillSlaveName(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject == null || string.IsNullOrWhiteSpace(PlayObject.LastKillSlaveName))
            {
                return false;
            }

            var slaveName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            var result = string.IsNullOrWhiteSpace(slaveName)
                || string.Equals(PlayObject.LastKillSlaveName, slaveName, StringComparison.OrdinalIgnoreCase);

            if (result && ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, 0) == 1)
            {
                PlayObject.LastKillSlaveName = string.Empty;
            }

            return result;
        }

        private bool ConditionOfCheckStationTime(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var method = QuestConditionInfo.sParam1;
            var compareMinutes = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, -1);
            if (PlayObject == null || string.IsNullOrWhiteSpace(method) || compareMinutes < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKSTATIONTIME);
                return false;
            }

            var stationTick = PlayObject.m_dwMoveTick > 0
                ? PlayObject.m_dwMoveTick
                : PlayObject.m_dwLogonTick;
            var stationMinutes = (HUtil32.GetTickCount() - stationTick) / 60000;
            return CompareScriptValue(stationMinutes, method, compareMinutes);
        }

        private bool ConditionOfCheckRangeRoupCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var groupOwner = PlayObject?.m_GroupOwner as TPlayObject;
            if (PlayObject == null || groupOwner?.m_GroupMembers == null)
            {
                return false;
            }

            var nRange = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, -1);
            var method = QuestConditionInfo.sParam2;
            var nCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, -1);
            if (nRange < 0 || nCount < 0 || string.IsNullOrWhiteSpace(method))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKRANGEROUPCOUNT);
                return false;
            }

            var mapRangeCount = 0;
            for (var i = 0; i < groupOwner.m_GroupMembers.Count; i++)
            {
                var groupHuman = groupOwner.m_GroupMembers[i];
                if (groupHuman != null
                    && groupHuman.m_PEnvir == PlayObject.m_PEnvir
                    && Math.Abs(PlayObject.m_nCurrX - groupHuman.m_nCurrX) <= nRange
                    && Math.Abs(PlayObject.m_nCurrY - groupHuman.m_nCurrY) <= nRange)
                {
                    mapRangeCount++;
                }
            }

            return CompareScriptValue(mapRangeCount, method, nCount);
        }

        private bool ConditionOfCheckSlaveRangeEx(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject?.m_SlaveList == null)
            {
                return false;
            }

            var slaveName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            var method = QuestConditionInfo.sParam2;
            var range = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, -1);
            if (string.IsNullOrWhiteSpace(slaveName) || string.IsNullOrWhiteSpace(method) || range < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKSLAVERANGE);
                return false;
            }

            if (TryGetCurrentSlaveDistance(PlayObject, slaveName, out var slaveRange))
            {
                return CompareScriptValue(slaveRange, method, range);
            }

            return false;
        }

        private static bool TryGetCurrentSlaveDistance(TPlayObject PlayObject, string slaveName, out int slaveRange)
        {
            slaveRange = 0;
            if (PlayObject?.m_SlaveList == null || string.IsNullOrWhiteSpace(slaveName))
            {
                return false;
            }

            for (var i = 0; i < PlayObject.m_SlaveList.Count; i++)
            {
                var slave = PlayObject.m_SlaveList[i];
                if (slave == null || !string.Equals(slaveName, slave.m_sCharName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                slaveRange = Math.Abs(slave.m_nCurrX - PlayObject.m_nCurrX) + Math.Abs(slave.m_nCurrY - PlayObject.m_nCurrY);
                return true;
            }

            return false;
        }

        private bool ConditionOfCheckRecall(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var chrName = ResolveRecallPlayerName(PlayObject, QuestConditionInfo.sParam1);
            var targetPlayer = string.IsNullOrWhiteSpace(chrName) || string.Equals(chrName, "SELF", StringComparison.OrdinalIgnoreCase)
                ? PlayObject
                : M2Share.UserEngine?.GetPlayObject(chrName);
            if (targetPlayer?.m_PEnvir == null)
            {
                return false;
            }

            var flags = targetPlayer.m_PEnvir.Flag;
            return flags.boNORECALL
                || flags.boNOGUILDRECALL
                || flags.boNODEARRECALL
                || flags.boNOMASTERRECALL;
        }

        private string ResolveRecallPlayerName(TPlayObject PlayObject, string value)
        {
            var raw = value?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return string.Empty;
            }

            var normalized = NormalizeConditionVariableName(raw);
            var looksLikeVariable = !string.Equals(normalized, raw, StringComparison.Ordinal)
                || IsFixedScriptVariableToken(normalized)
                || TryResolveNamedScriptVariable(normalized, out _, out _);
            if (looksLikeVariable)
            {
                if (TryResolveFixedStringConditionVariable(PlayObject, normalized, out var fixedStringValue))
                {
                    return (fixedStringValue ?? string.Empty).Trim();
                }

                var resolved = string.Empty;
                if (GetValValue(PlayObject, raw, ref resolved)
                    || (!string.Equals(normalized, raw, StringComparison.Ordinal) && GetValValue(PlayObject, normalized, ref resolved)))
                {
                    return (resolved ?? string.Empty).Trim();
                }
            }

            var expanded = GetLineVariableText(PlayObject, raw)?.Trim() ?? string.Empty;
            return string.IsNullOrWhiteSpace(expanded) ? raw : expanded;
        }

        private bool ConditionOfCheckCurrTargetRace(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam1);
            var race = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            var target = PlayObject?.m_LastHiter ?? PlayObject?.m_TargetCret;
            if (target == null || string.IsNullOrWhiteSpace(method) || race == int.MinValue)
            {
                return false;
            }

            return CompareScriptValue(target.m_btRaceServer, method, race);
        }

        private bool ConditionOfCheckHitMonName(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var target = ResolveHitMonsterTarget(PlayObject);
            if (target == null)
            {
                return false;
            }

            var monName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            return !string.IsNullOrWhiteSpace(monName)
                && string.Equals(target.m_sCharName, monName, StringComparison.OrdinalIgnoreCase);
        }

        private static TBaseObject ResolveHitMonsterTarget(TPlayObject PlayObject)
        {
            if (IsHitMonsterTarget(PlayObject?.m_TargetCret))
            {
                return PlayObject.m_TargetCret;
            }

            if (IsHitMonsterTarget(PlayObject?.m_LastHiter))
            {
                return PlayObject.m_LastHiter;
            }

            return null;
        }

        private static bool IsHitMonsterTarget(TBaseObject target)
        {
            return target != null
                && !target.m_boDeath
                && !target.m_boGhost
                && target.m_Master == null
                && target.m_btRaceServer >= Grobal2.RC_ANIMAL
                && target.m_btRaceServer != Grobal2.RC_NPC
                && target.m_btRaceServer != Grobal2.RC_PEACENPC
                && target.m_btRaceServer != Grobal2.RC_ARCHERGUARD;
        }

        private static bool ConditionOfCheckCurrTargetSlave(TPlayObject PlayObject)
        {
            var target = PlayObject?.m_TargetCret;
            return target != null && target.m_Master != null;
        }

        private bool ConditionOfCheckPkPointEx(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam1);
            var compareValue = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            if (string.IsNullOrWhiteSpace(method) || compareValue == int.MinValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKPKPOINTEX);
                return false;
            }

            return CompareScriptValue(PlayObject.PKLevel(), method, compareValue);
        }

        private bool ConditionOfCheckSignMap(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (!PlayObject.m_boSignMap || string.IsNullOrWhiteSpace(PlayObject.m_sSignMap))
            {
                return false;
            }

            var mapName = GetLineVariableText(PlayObject, QuestConditionInfo.sParam1);
            if (string.IsNullOrWhiteSpace(mapName))
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(mapName) && M2Share.MapManager.FindMap(mapName) == null)
            {
                GetValValue(PlayObject, QuestConditionInfo.sParam1, ref mapName);
            }

            return string.Equals(PlayObject.m_sSignMap, mapName, StringComparison.Ordinal);
        }

        private bool ConditionOfCheckMasked(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (string.IsNullOrWhiteSpace(QuestConditionInfo.sParam1))
            {
                return PlayObject.m_boObMode;
            }

            if (!TryResolveConditionBool(PlayObject, QuestConditionInfo.sParam1, out var expected))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKMASKED);
                return false;
            }

            return PlayObject.m_boObMode == expected;
        }

        private bool ConditionOfCheckMapMove(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var mapName = ResolveConditionMapName(PlayObject, QuestConditionInfo.sParam1);
            var nX = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            var nY = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, int.MinValue);
            if (string.IsNullOrWhiteSpace(mapName) || nX < 0 || nY < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKMAPMOVE);
                return false;
            }

            var envir = M2Share.MapManager.FindMap(mapName);
            if (envir == null)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKMAPMOVE);
                return false;
            }

            return envir.CanWalk(nX, nY, true);
        }

        private bool ConditionOfInCastleWarArea(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var castleName = GetLineVariableText(PlayObject, QuestConditionInfo.sParam1);
            if (!string.IsNullOrWhiteSpace(castleName))
            {
                var resolvedCastleName = castleName;
                if (GetValValue(PlayObject, QuestConditionInfo.sParam1, ref resolvedCastleName)
                    && !string.IsNullOrWhiteSpace(resolvedCastleName))
                {
                    castleName = resolvedCastleName;
                }
                var userCastle = M2Share.CastleManager.Find(castleName);
                return userCastle != null && userCastle.InCastleWarArea(PlayObject.m_PEnvir, PlayObject.m_nCurrX, PlayObject.m_nCurrY);
            }

            return M2Share.CastleManager.InCastleWarArea(PlayObject.m_PEnvir, PlayObject.m_nCurrX, PlayObject.m_nCurrY) != null;
        }

        private bool ConditionOfIsUnderWar(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var userCastle = ResolveConditionCastle(PlayObject, QuestConditionInfo.sParam1);

            return userCastle != null && userCastle.IsUnderWar;
        }

        private bool ConditionOfCanProposeCastleWar(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var userCastle = ResolveConditionCastle(PlayObject, QuestConditionInfo.sParam1);
            if (userCastle == null || PlayObject?.m_MyGuild == null || !PlayObject.IsGuildMaster())
            {
                return false;
            }

            return !userCastle.IsUnderWar
                && !userCastle.IsMasterGuild(PlayObject.m_MyGuild)
                && !userCastle.HasPendingAttackWar(PlayObject.m_MyGuild);
        }

        private bool ConditionOfIsOnCastleWar(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var userCastle = ResolveConditionCastle(PlayObject, QuestConditionInfo.sParam1);
            return userCastle != null && userCastle.IsUnderWar;
        }

        private bool ConditionOfIsOnReadyCastleWar(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var userCastle = ResolveConditionCastle(PlayObject, QuestConditionInfo.sParam1);
            return userCastle != null && !userCastle.IsUnderWar && userCastle.HasPendingAttackWar();
        }

        private TUserCastle ResolveConditionCastle(TPlayObject PlayObject, string castleArg)
        {
            var castleName = ResolveConditionText(PlayObject, castleArg);
            if (!string.IsNullOrWhiteSpace(castleName))
            {
                return int.TryParse(castleName, out var castleIndex)
                    ? M2Share.CastleManager.GetCastle(castleIndex)
                    : M2Share.CastleManager.Find(castleName);
            }

            return m_Castle ?? PlayObject?.m_Castle ?? (PlayObject != null ? M2Share.CastleManager.InCastleWarArea(PlayObject) : null);
        }

        private bool ConditionOfCheckGuildMemberMaxLimit(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var guildArg = QuestConditionInfo.sParam1;
            var argOffset = 0;
            if (!IsCompareOperator(guildArg))
            {
                argOffset = 1;
            }

            var method = ResolveConditionOperator(PlayObject, argOffset == 0 ? QuestConditionInfo.sParam1 : QuestConditionInfo.sParam2);
            var countArg = argOffset == 0 ? QuestConditionInfo.sParam2 : QuestConditionInfo.sParam3;
            var compareCount = ResolveConditionInt(PlayObject, countArg, int.MinValue);
            if (string.IsNullOrWhiteSpace(method) || compareCount == int.MinValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKGUILDMEMBERMAXLIMIT);
                return false;
            }

            if (argOffset == 1)
            {
                var resolvedGuildArg = GetLineVariableText(PlayObject, guildArg)?.Trim();
                if (string.IsNullOrWhiteSpace(resolvedGuildArg))
                {
                    resolvedGuildArg = guildArg?.Trim() ?? string.Empty;
                }

                var variableGuildArg = string.Empty;
                if (GetValValue(PlayObject, resolvedGuildArg, ref variableGuildArg) && !string.IsNullOrWhiteSpace(variableGuildArg))
                {
                    resolvedGuildArg = variableGuildArg.Trim();
                }

                guildArg = resolvedGuildArg;
                if (string.Equals(guildArg, "SELF", StringComparison.OrdinalIgnoreCase))
                {
                    if (PlayObject.m_MyGuild == null)
                    {
                        return false;
                    }
                }
                else if (string.IsNullOrWhiteSpace(guildArg) || M2Share.GuildManager.FindGuild(guildArg) == null)
                {
                    return false;
                }
            }

            return CompareScriptValue(M2Share.g_Config.nGuildMemberMaxLimit, method, compareCount);
        }

        private bool ConditionOfCheckGuildMemberCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject.m_MyGuild == null)
            {
                return false;
            }

            return TryCompareConditionInt(PlayObject, QuestConditionInfo, PlayObject.m_MyGuild.Count, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKGUILDMEMBERCOUNT, out var result)
                && result;
        }

        private bool ConditionOfGetGuildMemberCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var hasGuildNameArg = !string.IsNullOrWhiteSpace(QuestConditionInfo.sParam2);
            var guildArg = hasGuildNameArg ? QuestConditionInfo.sParam1 : "SELF";
            var resultVar = hasGuildNameArg ? QuestConditionInfo.sParam2 : QuestConditionInfo.sParam1;
            var countModeArg = hasGuildNameArg ? QuestConditionInfo.sParam3 : string.Empty;
            var normalizedResultVar = NormalizeConditionVariableName(resultVar);
            if (string.IsNullOrWhiteSpace(normalizedResultVar))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_GETGUILDMEMBERCOUNT);
                return false;
            }

            var guild = ResolveGetGuildMemberCountGuild(PlayObject, guildArg);
            var onlineOnly = ResolveConditionInt(PlayObject, countModeArg, 0) == 1;
            var memberCount = guild == null
                ? 0
                : onlineOnly
                    ? CountOnlineGuildMembers(guild)
                    : CountGuildMembers(guild);

            if (!SetConditionScriptVariable(PlayObject, normalizedResultVar, memberCount))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_GETGUILDMEMBERCOUNT);
                return false;
            }

            return guild != null;
        }

        private Association ResolveGetGuildMemberCountGuild(TPlayObject PlayObject, string guildArg)
        {
            var guildName = ResolveConditionText(PlayObject, guildArg);
            if (string.Equals(guildName, "SELF", StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrWhiteSpace(guildName))
            {
                return PlayObject?.m_MyGuild;
            }

            if (PlayObject?.m_MyGuild != null
                && string.Equals(PlayObject.m_MyGuild.sGuildName, guildName, StringComparison.OrdinalIgnoreCase))
            {
                return PlayObject.m_MyGuild;
            }

            return M2Share.GuildManager?.FindGuild(guildName);
        }

        private static int CountGuildMembers(Association guild)
        {
            return guild?.GetRosterSnapshot().MemberCount ?? 0;
        }

        private static int CountOnlineGuildMembers(Association guild)
        {
            if (guild == null)
            {
                return 0;
            }

            GuildRosterSnapshot roster = guild.GetRosterSnapshot();
            var count = 0;
            for (var i = 0; i < roster.Ranks.Count; i++)
            {
                IReadOnlyList<GuildRosterMemberSnapshot> members = roster.Ranks[i].Members;
                for (var j = 0; j < members.Count; j++)
                {
                    GuildRosterMemberSnapshot member = members[j];
                    var playObject = member.PlayObject;
                    if (playObject == null && !string.IsNullOrWhiteSpace(member.MemberName))
                    {
                        playObject = M2Share.UserEngine?.GetPlayObject(member.MemberName);
                    }

                    if (playObject != null && !playObject.m_boOffLineFlag)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private bool ConditionOfCheckGuildMember(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject.m_MyGuild == null)
            {
                return false;
            }

            var memberName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            if (string.IsNullOrWhiteSpace(memberName))
            {
                return false;
            }

            return PlayObject.m_MyGuild.IsMember(memberName);
        }

        private bool ConditionOfCheckGuildNameDateList(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            if (PlayObject.m_MyGuild == null)
            {
                return result;
            }

            var nDayCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, -1);
            if (nDayCount < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKGUILDNAMEDATELIST);
                return result;
            }

            var boDeleteExprie = string.Compare(QuestConditionInfo.sParam6, "清理", StringComparison.Ordinal) == 0;
            var boNoCompareHumanName = string.Compare(QuestConditionInfo.sParam6, "1", StringComparison.Ordinal) == 0;
            var sListFileName = ResolveEnvirConditionFilePath(PlayObject, QuestConditionInfo.sParam1);
            if (string.IsNullOrWhiteSpace(sListFileName) || !File.Exists(sListFileName))
            {
                M2Share.MainOutMessage("file not found => " + sListFileName);
                return result;
            }

            using var loadList = new StringList();
            try
            {
                loadList.LoadFromFile(sListFileName);
            }
            catch
            {
                M2Share.MainOutMessage("loading fail.... => " + sListFileName);
                return result;
            }

            var sHumName = string.Empty;
            var sDate = string.Empty;
            var nDay = 0;
            for (var i = 0; i < loadList.Count; i++)
            {
                var sLineText = loadList[i].Trim();
                sLineText = HUtil32.GetValidStr3(sLineText, ref sHumName, new[] { " ", "\t" });
                sLineText = HUtil32.GetValidStr3(sLineText, ref sDate, new[] { " ", "\t" });
                if (!string.Equals(sHumName, PlayObject.m_MyGuild.sGuildName, StringComparison.Ordinal) && !boNoCompareHumanName)
                {
                    continue;
                }

                nDay = GetDateListDayCount(sDate);
                result = CompareScriptValue(nDay, QuestConditionInfo.sParam2, nDayCount);
                if (!string.IsNullOrWhiteSpace(QuestConditionInfo.sParam4)
                    && !SetConditionGuildDateListVariable(PlayObject, QuestConditionInfo, QuestConditionInfo.sParam4, nDay))
                {
                    return false;
                }

                if (!string.IsNullOrWhiteSpace(QuestConditionInfo.sParam5)
                    && !SetConditionGuildDateListVariable(PlayObject, QuestConditionInfo, QuestConditionInfo.sParam5, nDayCount - nDay))
                {
                    return false;
                }

                if (!result && boDeleteExprie)
                {
                    loadList.RemoveAt(i);
                    try
                    {
                        loadList.SaveToFile(sListFileName);
                    }
                    catch
                    {
                        M2Share.MainOutMessage("Save fail.... => " + sListFileName);
                    }
                }

                break;
            }

            return result;
        }

        private static int GetDateListDayCount(string dateText)
        {
            if (string.IsNullOrWhiteSpace(dateText))
            {
                return int.MaxValue;
            }

            var normalized = dateText.Trim().Trim('"');
            return DateTime.TryParse(normalized, out var oldDate)
                ? HUtil32.GetDayCount(DateTime.Now, oldDate)
                : int.MaxValue;
        }

        private bool SetConditionGuildDateListVariable(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, string varName, int value)
        {
            if (string.IsNullOrWhiteSpace(varName))
            {
                return true;
            }

            if (SetConditionScriptVariable(PlayObject, varName, value))
            {
                return true;
            }

            ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKGUILDNAMEDATELIST);
            return false;
        }

        private bool SetConditionDateListVariable(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, string varName, int value, string commandName = null)
        {
            if (string.IsNullOrWhiteSpace(varName))
            {
                return true;
            }

            if (SetConditionScriptVariable(PlayObject, varName, value))
            {
                return true;
            }

            ScriptConditionError(PlayObject, QuestConditionInfo, commandName ?? M2Share.sSC_CHECKNAMEDATELIST);
            return false;
        }

        private bool ConditionOfCheckInCurrRect(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var nX = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, -1);
            var nY = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, -1);
            var nRange = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, -1);
            if (nX < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, "CHECKINCURRRECT");
                return false;
            }
            if (nY < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, "CHECKINCURRRECT");
                return false;
            }
            if (nRange < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, "CHECKINCURRRECT");
                return false;
            }

            var nLeft = HUtil32._MAX(nX - nRange, 0);
            var nRight = HUtil32._MIN(nX + nRange, PlayObject.m_PEnvir.wWidth - 1);
            var nTop = HUtil32._MAX(nY - nRange, 0);
            var nBottom = HUtil32._MIN(nY + nRange, PlayObject.m_PEnvir.wHeight - 1);
            return PlayObject.m_nCurrX >= nLeft
                && PlayObject.m_nCurrY >= nTop
                && PlayObject.m_nCurrX <= nRight
                && PlayObject.m_nCurrY <= nBottom;
        }

        private bool ConditionOfCheckPos(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            bool result;
            int nX = QuestConditionInfo.nParam2;
            int nY = QuestConditionInfo.nParam3;
            if ((QuestConditionInfo.sParam1 == PlayObject.m_sMapName) && (nX == PlayObject.m_nCurrX) && (nY == PlayObject.m_nCurrY))
            {
                result = true;
            }
            else
            {
                result = false;
            }
            return result;
        }

        private bool ConditionOfReviveSlave(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            bool result = false;
            int resultc = -1;
            string s18;
            FileInfo myFile;
            StringList LoadList;
            string SLineText = string.Empty;
            string Petname = string.Empty;
            string lvl = string.Empty;
            string lvlexp = string.Empty;
            string sFileName = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "PetData", PlayObject.m_sCharName + ".txt");
            if (File.Exists(sFileName))
            {
                LoadList = new StringList();
                LoadList.LoadFromFile(sFileName);
                for (var i = 0; i < LoadList.Count; i++)
                {
                    s18 = LoadList[i].Trim();
                    if ((s18 != "") && (s18[1] != ';'))
                    {
                        s18 = HUtil32.GetValidStr3(s18, ref Petname, HUtil32.Backslash);
                        s18 = HUtil32.GetValidStr3(s18, ref lvl, HUtil32.Backslash);
                        s18 = HUtil32.GetValidStr3(s18, ref lvlexp, HUtil32.Backslash);
                        // PlayObject.ReviveSlave(PetName,str_ToInt(lvl,0),str_ToInt(lvlexp,0),nslavecount,10 * 24 * 60 * 60);
                        resultc = i;
                    }
                }
                if (LoadList.Count > 0)
                {
                    result = true;
                    myFile = new FileInfo(sFileName);
                    StreamWriter _W_0 = myFile.CreateText();
                    _W_0.Close();
                }
            }
            return result;
        }

        private bool ConditionOfCheckMagicLvl(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var skillName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            var skillLevel = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, QuestConditionInfo.nParam2);
            if (string.IsNullOrWhiteSpace(skillName) || skillLevel < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHKMAGICLEVEL);
                return false;
            }

            var userMagic = FindUserMagic(PlayObject, skillName);
            return userMagic != null && userMagic.btLevel == skillLevel;
        }

        private bool ConditionOfCheckMagic(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var skillName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            if (string.IsNullOrWhiteSpace(skillName))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKMAGIC);
                return false;
            }

            return FindUserMagic(PlayObject, skillName) != null;
        }

        private bool ConditionOfCheckMonRecall(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject?.m_SlaveList == null)
            {
                return false;
            }

            var arg0 = QuestConditionInfo.sParam1;
            var arg1 = QuestConditionInfo.sParam2;
            var arg2 = QuestConditionInfo.sParam3;
            var slaveCount = PlayObject.m_SlaveList.Count;
            if (string.IsNullOrWhiteSpace(arg0))
            {
                return slaveCount > 0;
            }

            if (IsCompareOperator(arg0))
            {
                var compareCount = ResolveConditionInt(PlayObject, arg1, int.MinValue);
                if (compareCount == int.MinValue)
                {
                    ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKMONRECALL);
                    return false;
                }

                return CompareScriptValue(slaveCount, arg0, compareCount);
            }

            var expectedCount = ResolveConditionInt(PlayObject, arg0, int.MinValue);
            if (expectedCount != int.MinValue)
            {
                return slaveCount >= expectedCount;
            }

            var monName = ResolveConditionText(PlayObject, arg0);
            if (string.IsNullOrWhiteSpace(monName))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKMONRECALL);
                return false;
            }

            var namedCount = CountRecalledMonster(PlayObject, monName);
            if (string.IsNullOrWhiteSpace(arg1))
            {
                return namedCount > 0;
            }

            var compareMethod = IsCompareOperator(arg1) ? arg1 : "=";
            var compareArg = IsCompareOperator(arg1) ? arg2 : arg1;
            var compareValue = ResolveConditionInt(PlayObject, compareArg, int.MinValue);
            if (compareValue == int.MinValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKMONRECALL);
                return false;
            }

            return CompareScriptValue(namedCount, compareMethod, compareValue);
        }

        private static int CountRecalledMonster(TPlayObject PlayObject, string monName)
        {
            var result = 0;
            for (var i = 0; i < PlayObject.m_SlaveList.Count; i++)
            {
                var slave = PlayObject.m_SlaveList[i];
                if (slave != null
                    && !slave.m_boDeath
                    && !slave.m_boGhost
                    && string.Equals(slave.m_sCharName, monName, StringComparison.OrdinalIgnoreCase))
                {
                    result++;
                }
            }

            return result;
        }

        private bool ConditionOfCheckHorse(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var compareText = QuestConditionInfo.sParam1;
            if (string.IsNullOrWhiteSpace(compareText))
            {
                return PlayObject != null && PlayObject.m_btHorseType > 0;
            }

            var method = "=";
            var compareSource = compareText;
            if (!string.IsNullOrWhiteSpace(QuestConditionInfo.sParam2))
            {
                method = compareText;
                compareSource = QuestConditionInfo.sParam2;
            }

            var compareValue = ResolveConditionInt(PlayObject, compareSource, -1);
            if (compareValue < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKHORSE);
                return false;
            }

            return CompareScriptValue(PlayObject.m_btHorseType, method, compareValue);
        }

        private bool ConditionOfCheckRiding(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return PlayObject != null && PlayObject.m_boOnHorse;
        }

        private TUserMagic FindUserMagic(TPlayObject PlayObject, string skillName)
        {
            if (PlayObject?.m_MagicList == null || string.IsNullOrWhiteSpace(skillName))
            {
                return null;
            }

            TMagic magic = null;
            if (int.TryParse(skillName, out var magicId))
            {
                magic = M2Share.UserEngine?.FindMagic(magicId);
            }
            if (magic == null)
            {
                magic = M2Share.UserEngine?.FindMagic(skillName);
            }

            if (magic != null)
            {
                for (var i = 0; i < PlayObject.m_MagicList.Count; i++)
                {
                    var currentMagic = PlayObject.m_MagicList[i];
                    if (currentMagic?.MagicInfo?.wMagicID == magic.wMagicID)
                    {
                        return currentMagic;
                    }
                }
            }

            for (var i = 0; i < PlayObject.m_MagicList.Count; i++)
            {
                var currentMagic = PlayObject.m_MagicList[i];
                if (currentMagic?.MagicInfo == null)
                {
                    continue;
                }

                if (string.Compare(currentMagic.MagicInfo.sMagicName, skillName, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    return currentMagic;
                }
            }

            return null;
        }

        private bool TryFindUserMagicTranPoint(TPlayObject PlayObject, string skillName, out int tranPoint)
        {
            tranPoint = 0;
            var userMagic = FindUserMagic(PlayObject, skillName);
            if (userMagic == null)
            {
                return false;
            }

            tranPoint = userMagic.nTranPoint;
            return true;
        }

        private bool TryResolveHeroTranPoint(TPlayObject PlayObject, string skillName, out int tranPoint)
        {
            tranPoint = 0;
            if (PlayObject == null)
            {
                return false;
            }

            if (PlayObject.m_Master is TPlayObject owner
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(owner, PlayObject, out _))
            {
                return TryFindUserMagicTranPoint(PlayObject, skillName, out tranPoint);
            }

            if (TryGetScriptAttachedHero(PlayObject, out var hero)
                && TryFindUserMagicTranPoint(hero, skillName, out tranPoint))
            {
                return true;
            }

            var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(PlayObject);
            return TryFindLimitedHeroSnapshotTranPoint(snapshot, skillName, out tranPoint);
        }

        private static bool TryFindLimitedHeroSnapshotTranPoint(TLimitedHeroData snapshot, string skillName, out int tranPoint)
        {
            tranPoint = 0;
            if (snapshot?.Magic == null || string.IsNullOrWhiteSpace(skillName))
            {
                return false;
            }

            var hasMagicId = int.TryParse(skillName, out var magicId) && magicId > 0;
            TMagic magicInfo = null;
            if (hasMagicId)
            {
                magicInfo = M2Share.UserEngine?.FindMagic(magicId);
            }

            magicInfo ??= M2Share.UserEngine?.FindMagic(skillName);
            if (magicInfo != null)
            {
                magicId = magicInfo.wMagicID;
                hasMagicId = true;
            }

            if (!hasMagicId)
            {
                return false;
            }

            foreach (var magic in snapshot.Magic)
            {
                if (magic == null || magic.wMagIdx <= 0)
                {
                    continue;
                }

                if (magic.wMagIdx == magicId)
                {
                    tranPoint = magic.nTranPoint;
                    return true;
                }
            }

            return false;
        }

        private static bool IsHeroConditionPrefix(TQuestConditionInfo QuestConditionInfo)
        {
            return string.Equals(QuestConditionInfo?.sOpName, "H", StringComparison.OrdinalIgnoreCase);
        }

        private bool ConditionOfCheckSkill(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var skillName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam2);
            var skillLevel = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, int.MinValue);
            var strengthenLevel = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam4, 0);
            if (string.IsNullOrWhiteSpace(skillName) || !IsCompareOperator(method) || skillLevel == int.MinValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKSKILL);
                return false;
            }

            var userMagic = FindUserMagic(PlayObject, skillName);
            if (userMagic == null)
            {
                return false;
            }

            var currentLevel = strengthenLevel == 0 ? userMagic.btLevel : userMagic.btStrengthenLevel;
            return CompareScriptValue(currentLevel, method, skillLevel);
        }

        private bool ConditionOfCheckTranPoint(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var skillName = ResolveActionTextOrLiteral(PlayObject, QuestConditionInfo.sParam1);
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam2);
            var tranPoint = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, int.MinValue);
            if (string.IsNullOrWhiteSpace(skillName) || !IsCompareOperator(method) || tranPoint == int.MinValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKTRANPOINT);
                return false;
            }

            var currentTranPoint = 0;
            var foundTranPoint = IsHeroConditionPrefix(QuestConditionInfo)
                ? TryResolveHeroTranPoint(PlayObject, skillName, out currentTranPoint)
                : TryFindUserMagicTranPoint(PlayObject, skillName, out currentTranPoint);
            if (!foundTranPoint)
            {
                return false;
            }

            return CompareScriptValue(currentTranPoint, method, tranPoint);
        }

        private static bool ConditionOfCheckOpenLastSkill(TPlayObject PlayObject)
        {
            return PlayObject?.IsOpenLastSkill() == true;
        }

        private static bool ConditionOfCheckReadSkillNg(TPlayObject PlayObject)
        {
            return PlayObject?.IsReadSkillNg() == true;
        }

        private bool ConditionOfCheckShowGodBless(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var fashion = ResolveOptionalGodBlessFashionConditionArg(PlayObject, QuestConditionInfo?.sParam1);
            if (PlayObject == null || fashion < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKSHOWGODBLESS);
                return false;
            }

            return PlayObject.IsScriptGodBlessVisible(fashion == 1);
        }

        private bool ConditionOfCheckOpenGodBless(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var slot = ResolveConditionInt(PlayObject, QuestConditionInfo?.sParam1, int.MinValue);
            var fashion = ResolveOptionalGodBlessFashionConditionArg(PlayObject, QuestConditionInfo?.sParam2);
            if (PlayObject == null
                || slot < 0
                || slot >= PlayerScriptCommandState.GodBlessSlotCount
                || fashion < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKOPENGODBLESS);
                return false;
            }

            return PlayObject.IsScriptGodBlessSlotOpen(fashion == 1, slot);
        }

        private int ResolveOptionalGodBlessFashionConditionArg(TPlayObject PlayObject, string arg)
        {
            var fashion = string.IsNullOrWhiteSpace(arg)
                ? 0
                : ResolveConditionInt(PlayObject, arg, int.MinValue);
            return fashion is 0 or 1 ? fashion : -1;
        }

        private bool ConditionOfCheckNumOfKick(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var count = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            if (PlayObject == null || count < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKNUMOFKICK);
                return false;
            }

            return PlayObject.GetKickOfflineCount() >= count;
        }

        private bool ConditionOfCheckJob(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var jobName = GetLineVariableText(PlayObject, QuestConditionInfo.sParam1 ?? string.Empty);
            if (string.IsNullOrWhiteSpace(jobName))
            {
                jobName = QuestConditionInfo.sParam1 ?? string.Empty;
            }

            if (!TryResolvePlayerJob(jobName, out var job))
            {
                var resolvedJobName = string.Empty;
                if (!GetValValue(PlayObject, jobName, ref resolvedJobName)
                    || !TryResolvePlayerJob(resolvedJobName, out job))
                {
                    ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sCHECKJOB);
                    return false;
                }
            }

            return PlayObject.m_btJob == job;
        }

        private bool ConditionOfCheckGroupClass(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var nCount = 0;
            var nJob = -1;
            TPlayObject PlayObjectEx;
            if (HUtil32.CompareLStr(QuestConditionInfo.sParam1, M2Share.sWarrior, M2Share.sWarrior.Length))
            {
                nJob = M2Share.jWarr;
            }
            if (HUtil32.CompareLStr(QuestConditionInfo.sParam1, M2Share.sWizard, M2Share.sWizard.Length))
            {
                nJob = M2Share.jWizard;
            }
            if (HUtil32.CompareLStr(QuestConditionInfo.sParam1, M2Share.sTaos, M2Share.sTaos.Length))
            {
                nJob = M2Share.jTaos;
            }
            if (nJob < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKGROUPCLASS);
                return false;
            }
            if (PlayObject.m_GroupOwner != null)
            {
                for (var i = 0; i < PlayObject.m_GroupMembers.Count; i++)
                {
                    PlayObjectEx = PlayObject.m_GroupMembers[i];
                    if (PlayObjectEx.m_btJob == nJob)
                    {
                        nCount++;
                    }
                }
            }

            return TryCompareConditionInt(PlayObject, QuestConditionInfo, nCount, QuestConditionInfo.sParam2, QuestConditionInfo.sParam3, 0, M2Share.sSC_CHECKGROUPCLASS, out var result)
                && result;
        }

        private bool ConditionOfCheckRangeMonCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var hasMonsterName = !string.IsNullOrWhiteSpace(QuestConditionInfo.sParam7);
            var sMapName = ResolveConditionMapName(PlayObject, QuestConditionInfo.sParam1);
            var monName = hasMonsterName ? ResolveConditionText(PlayObject, QuestConditionInfo.sParam2) : string.Empty;
            var nX = ResolveConditionInt(PlayObject, hasMonsterName ? QuestConditionInfo.sParam3 : QuestConditionInfo.sParam2, -1);
            var nY = ResolveConditionInt(PlayObject, hasMonsterName ? QuestConditionInfo.sParam4 : QuestConditionInfo.sParam3, -1);
            var nRange = ResolveConditionInt(PlayObject, hasMonsterName ? QuestConditionInfo.sParam5 : QuestConditionInfo.sParam4, -1);
            var method = ResolveConditionOperator(PlayObject, hasMonsterName ? QuestConditionInfo.sParam6 : QuestConditionInfo.sParam5);
            var nCount = ResolveConditionInt(PlayObject, hasMonsterName ? QuestConditionInfo.sParam7 : QuestConditionInfo.sParam6, -1);
            var includeSlave = hasMonsterName && ResolveConditionInt(PlayObject, QuestConditionInfo.sParam8, 0) != 0;
            var Envir = string.IsNullOrWhiteSpace(sMapName) ? null : M2Share.MapManager.FindMap(sMapName);
            if (Envir == null || nX < 0 || nY < 0 || nRange < 0 || nCount < 0 || string.IsNullOrWhiteSpace(method))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKRANGEMONCOUNT);
                return false;
            }

            if (hasMonsterName && string.IsNullOrWhiteSpace(monName))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKRANGEMONCOUNT);
                return false;
            }

            IList<TBaseObject> MonList = new List<TBaseObject>();
            Envir.GetRangeBaseObject(nX, nY, nRange, true, MonList);
            for (var i = MonList.Count - 1; i >= 0; i--)
            {
                var BaseObject = MonList[i];
                if (BaseObject == null
                    || BaseObject.m_boDeath
                    || BaseObject.m_boGhost
                    || BaseObject.m_btRaceServer < Grobal2.RC_ANIMAL
                    || BaseObject.m_btRaceServer == Grobal2.RC_ARCHERGUARD
                    || BaseObject.m_btRaceServer == Grobal2.RC_NPC
                    || BaseObject.m_btRaceServer == Grobal2.RC_PEACENPC
                    || (!includeSlave && BaseObject.m_Master != null)
                    || (!string.IsNullOrWhiteSpace(monName) && !string.Equals(BaseObject.m_sCharName, monName, StringComparison.OrdinalIgnoreCase)))
                {
                    MonList.RemoveAt(i);
                }
            }
            return CompareScriptValue(MonList.Count, method, nCount);
        }

        private bool ConditionOfCheckStopM2MakeMon(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return M2Share.g_boStopM2MakeMon;
        }

        private bool ConditionOfCheckVarInList(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var listArg = QuestConditionInfo.sParam1;
            var valueArg = QuestConditionInfo.sParam2;
            if (PlayObject == null
                || string.IsNullOrWhiteSpace(listArg)
                || string.IsNullOrEmpty(valueArg)
                || !TryResolveScriptListVariable(listArg, out var listKey, out var itemIndex)
                || itemIndex.HasValue
                || PlayObject.m_ScriptListVars == null
                || !PlayObject.m_ScriptListVars.TryGetValue(listKey, out var list)
                || list == null)
            {
                return false;
            }

            var value = ResolveActionTextOrLiteral(PlayObject, valueArg) ?? string.Empty;
            for (var i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i] ?? string.Empty, value, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private bool ConditionOfCheckListAllDigit(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var listArg = QuestConditionInfo.sParam1;
            if (PlayObject == null
                || string.IsNullOrWhiteSpace(listArg)
                || !TryResolveScriptListVariable(listArg, out var listKey, out var itemIndex)
                || itemIndex.HasValue
                || PlayObject.m_ScriptListVars == null
                || !PlayObject.m_ScriptListVars.TryGetValue(listKey, out var list)
                || list == null
                || list.Count == 0)
            {
                return false;
            }

            for (var i = 0; i < list.Count; i++)
            {
                var value = (list[i] ?? string.Empty).Trim();
                if (value.Length == 0 || !HUtil32.IsStringNumber(value))
                {
                    return false;
                }
            }

            return true;
        }

        private bool ConditionOfCheckShopStallStatus(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return PlayObject != null && PlayObject.SellOffInTime(0);
        }

        private bool ConditionOfCheckMyShop(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return PlayObject?.bo_YBDEAL == true;
        }

        private bool ConditionOfCanMoveEctype(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var ectypeName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1).Trim();
            return PlayObject != null
                && !string.IsNullOrWhiteSpace(ectypeName)
                && M2Share.RuntimeServices.Ectypes != null
                && M2Share.RuntimeServices.Ectypes.HasMovable(PlayObject, ectypeName);
        }

        private bool ConditionOfCheckShopName(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var shopName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            if (string.IsNullOrWhiteSpace(shopName))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKSHOPNAME);
                return false;
            }

            return M2Share.IsShopNameInUse(shopName);
        }

        private bool ConditionOfCheckSelfRankNo(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var method = (QuestConditionInfo.sParam1 ?? string.Empty).Trim();
            var rankType = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, int.MinValue);
            var compareRankNo = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, int.MinValue);
            if (PlayObject == null
                || !IsCompareOperator(method)
                || !ScriptRankingService.IsSupportedRankType(rankType)
                || compareRankNo <= 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKSELFRANKNO);
                return false;
            }

            if (!ScriptRankingService.TryGetRankNo(PlayObject.m_sCharName, rankType, out var selfRankNo, out _))
            {
                return false;
            }

            return CompareScriptValue(selfRankNo, method, compareRankNo);
        }

        private bool ConditionOfCheckDictAllDigit(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var dictArg = QuestConditionInfo.sParam1;
            if (PlayObject == null
                || string.IsNullOrWhiteSpace(dictArg)
                || !TryResolveScriptDictVariable(dictArg, out var dictKey)
                || PlayObject.m_ScriptDictVars == null
                || !PlayObject.m_ScriptDictVars.TryGetValue(dictKey, out var dict)
                || dict == null
                || dict.Count == 0)
            {
                return false;
            }

            foreach (var value in dict.Values)
            {
                var text = (value ?? string.Empty).Trim();
                if (text.Length == 0 || !HUtil32.IsStringNumber(text))
                {
                    return false;
                }
            }

            return true;
        }

        private bool ConditionOfCheckInDict(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var dictArg = QuestConditionInfo.sParam1;
            var searchText = ResolveConditionDictSearchText(PlayObject, QuestConditionInfo.sParam2);
            var modeText = ResolveConditionDictSearchText(PlayObject, QuestConditionInfo.sParam3);
            if (PlayObject == null
                || string.IsNullOrWhiteSpace(dictArg)
                || !TryResolveScriptDictVariable(dictArg, out var dictKey)
                || string.IsNullOrWhiteSpace(searchText)
                || !TryParseCheckInDictMode(modeText, out var mode))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKINDICT);
                return false;
            }

            if (PlayObject.m_ScriptDictVars == null
                || !PlayObject.m_ScriptDictVars.TryGetValue(dictKey, out var dict)
                || dict == null
                || dict.Count == 0)
            {
                return false;
            }

            return mode switch
            {
                0 => ContainsDictKey(dict, searchText),
                1 => ContainsDictValue(dict, searchText),
                _ => ContainsDictKey(dict, searchText) || ContainsDictValue(dict, searchText)
            };
        }

        private bool ConditionOfCheckFengHao(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject == null || string.IsNullOrWhiteSpace(QuestConditionInfo.sParam1))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKFENGHAO);
                return false;
            }

            var titleName = NormalizeFengHaoTitleName(ResolveConditionText(PlayObject, QuestConditionInfo.sParam1));
            if (string.IsNullOrWhiteSpace(titleName))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKFENGHAO);
                return false;
            }

            if (PlayObject.m_ScriptFengHaoRemainingMinutes != null
                && PlayObject.m_ScriptFengHaoRemainingMinutes.TryGetValue(titleName, out var remainingMinutes)
                && remainingMinutes != 0)
            {
                return true;
            }

            var currentRankTitle = NormalizeFengHaoTitleName(PlayObject.m_sRankLevelName);
            return string.Equals(currentRankTitle, titleName, StringComparison.OrdinalIgnoreCase);
        }

        private bool ConditionOfCheckScriptParam(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject == null)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKSCRIPTPARAM);
                return false;
            }

            var expectedValues = ResolveExpectedScriptParameters(PlayObject, QuestConditionInfo);
            if (expectedValues.Length == 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKSCRIPTPARAM);
                return false;
            }

            var actualValues = SplitScriptParameterText(GetScriptParameterText(PlayObject));
            if (actualValues.Length != expectedValues.Length)
            {
                return false;
            }

            for (var i = 0; i < actualValues.Length; i++)
            {
                if (!string.Equals(actualValues[i], expectedValues[i], StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        private string[] ResolveExpectedScriptParameters(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var values = new List<string>();
            foreach (var arg in GetCheckScriptParamArgs(QuestConditionInfo))
            {
                var resolved = ResolveConditionText(PlayObject, arg);
                values.AddRange(SplitScriptParameterText(resolved));
            }

            return values.ToArray();
        }

        private static IEnumerable<string> GetCheckScriptParamArgs(TQuestConditionInfo QuestConditionInfo)
        {
            if (QuestConditionInfo == null)
            {
                yield break;
            }

            foreach (var arg in new[]
            {
                QuestConditionInfo.sParam1,
                QuestConditionInfo.sParam2,
                QuestConditionInfo.sParam3,
                QuestConditionInfo.sParam4,
                QuestConditionInfo.sParam5,
                QuestConditionInfo.sParam6,
                QuestConditionInfo.sParam7,
                QuestConditionInfo.sParam8
            })
            {
                if (!string.IsNullOrWhiteSpace(arg))
                {
                    yield return arg;
                }
            }
        }

        private static string NormalizeFengHaoTitleName(string titleName)
        {
            var result = (titleName ?? string.Empty)
                .Replace("%s", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace("{0}", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Trim();
            return result.Trim('\\', '/', ' ', '\t');
        }

        private bool ConditionOfCheckRangeMapMagicEventCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var mapName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            var x = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, -1);
            var y = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, -1);
            var range = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam4, -1);
            var method = QuestConditionInfo.sParam5;
            var compareCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam6, -1);
            var envir = string.IsNullOrWhiteSpace(mapName) ? null : M2Share.MapManager?.FindMap(mapName);
            if (envir == null || x < 0 || y < 0 || range < 0 || compareCount < 0 || string.IsNullOrWhiteSpace(method))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKRANGEMAPMAGICEVENTCOUNT);
                return false;
            }

            var eventCount = 0;
            var eventList = M2Share.EventManager?.GetEventsSnapshot();
            if (eventList != null)
            {
                for (var i = eventList.Count - 1; i >= 0; i--)
                {
                    if (eventList[i] is not ScriptMapMagicEvent mapMagicEvent
                        || mapMagicEvent.m_Envir != envir
                        || mapMagicEvent.m_boClosed)
                    {
                        continue;
                    }

                    if (Math.Abs(mapMagicEvent.m_nX - x) <= range && Math.Abs(mapMagicEvent.m_nY - y) <= range)
                    {
                        eventCount++;
                    }
                }
            }

            return CompareScriptValue(eventCount, method, compareCount);
        }

        private bool ConditionOfCheckReNewLevel(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam1);
            var nLevel = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, -1);
            if (string.IsNullOrWhiteSpace(method) || nLevel < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKRENEWLEVEL);
                return false;
            }

            return CompareScriptValue(PlayObject.m_btReLevel, method, nLevel);
        }

        private bool ConditionOfCheckSlaveLevel(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam1);
            var nLevel = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, -1);
            if (string.IsNullOrWhiteSpace(method) || nLevel < 0 || nLevel > 7)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKSLAVELEVEL);
                return false;
            }

            for (var i = 0; i < PlayObject.m_SlaveList.Count; i++)
            {
                var BaseObject = PlayObject.m_SlaveList[i];
                if (BaseObject?.m_Abil != null && CompareScriptValue(BaseObject.m_Abil.Level, method, nLevel))
                {
                    return true;
                }
            }

            return false;
        }

        private bool ConditionOfCheckUseItem(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            bool result = false;
            int nWhere = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, -1);
            if (nWhere < 0 || nWhere > 18)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKUSEITEM);
                return result;
            }
            if (nWhere > PlayObject.m_UseItems.GetUpperBound(0))
            {
                return result;
            }
            if (PlayObject.m_UseItems[nWhere]?.wIndex > 0)
            {
                result = true;
            }
            return result;
        }

        private bool ConditionOfCheckVar(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            string sName = string.Empty;
            TDynamicVar DynamicVar;
            var result = false;
            var sType = GetLineVariableText(PlayObject, QuestConditionInfo.sParam1 ?? string.Empty).Trim();
            var sVarName = GetLineVariableText(PlayObject, QuestConditionInfo.sParam2 ?? string.Empty).Trim();
            var sMethod = GetLineVariableText(PlayObject, QuestConditionInfo.sParam3 ?? string.Empty).Trim();
            var sRawVarValue = GetLineVariableText(PlayObject, QuestConditionInfo.sParam4 ?? string.Empty);
            var sVarValue = sRawVarValue;
            if (!GetValValue(PlayObject, sRawVarValue, ref sVarValue))
            {
                sVarValue = sRawVarValue;
            }
            var nVarValue = 0;
            if (!GetValValue(PlayObject, sRawVarValue, ref nVarValue)
                && !int.TryParse(sVarValue, out nVarValue))
            {
                nVarValue = 0;
            }
            if ((sType == "") || (sVarName == "") || (sMethod == ""))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKVAR);
                return result;
            }
            var DynamicVarList = GetDynamicVarList(PlayObject, sType, ref sName);
            if (DynamicVarList == null)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKVAR);
                return result;
            }
            var boFoundVar = false;
            if (DynamicVarList.TryGetValue(sVarName, out DynamicVar))
            {
                switch (DynamicVar.VarType)
                {
                    case VarType.Integer:
                        switch (sMethod)
                        {
                            case "=":
                            case "==":
                                if (DynamicVar.nInternet == nVarValue)
                                {
                                    result = true;
                                }
                                break;
                            case ">":
                                if (DynamicVar.nInternet > nVarValue)
                                {
                                    result = true;
                                }
                                break;
                            case ">=":
                            case "=>":
                                if (DynamicVar.nInternet >= nVarValue)
                                {
                                    result = true;
                                }
                                break;
                            case "<":
                                if (DynamicVar.nInternet < nVarValue)
                                {
                                    result = true;
                                }
                                break;
                            case "<=":
                            case "=<":
                                if (DynamicVar.nInternet <= nVarValue)
                                {
                                    result = true;
                                }
                                break;
                            case "!":
                            case "!=":
                            case "<>":
                                if (DynamicVar.nInternet != nVarValue)
                                {
                                    result = true;
                                }
                                break;
                            default:
                                if (DynamicVar.nInternet >= nVarValue)
                                {
                                    result = true;
                                }
                                break;
                        }
                        break;
                    case VarType.String:
                        switch (sMethod)
                        {
                            case "=":
                            case "==":
                                result = string.Equals(DynamicVar.sString, sVarValue, StringComparison.Ordinal);
                                break;
                            case "!":
                            case "!=":
                            case "<>":
                                result = !string.Equals(DynamicVar.sString, sVarValue, StringComparison.Ordinal);
                                break;
                        }
                        break;
                }
                boFoundVar = true;
            }
            if (!boFoundVar)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKVAR);
            }
            return result;
        }

        private bool ConditionOfHaveMaster(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return !string.IsNullOrEmpty(PlayObject.m_sMasterName);
        }

        private bool ConditionOfPoseHaveMaster(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            var PoseHuman = PlayObject.GetPoseCreate();
            if ((PoseHuman != null) && (PoseHuman.m_btRaceServer == Grobal2.RC_PLAYOBJECT))
            {
                if (((TPlayObject)PoseHuman).m_sMasterName != "")
                {
                    result = true;
                }
            }
            return result;
        }

        private bool ConditionOfCheckCastleGold(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (this.m_Castle == null)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKCASTLEGOLD);
                return false;
            }

            return TryCompareConditionInt(PlayObject, QuestConditionInfo, this.m_Castle.TotalGold, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKCASTLEGOLD, out var result)
                && result;
        }

        private bool ConditionOfCheckContribution(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, PlayObject.m_wContribution, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKCONTRIBUTION, out var result)
                && result;
        }

        private bool ConditionOfCheckCreditPoint(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, PlayObject.m_btCreditPoint, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKCREDITPOINT, out var result)
                && result;
        }

        private bool ConditionOfCheckFame(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var famePoint = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, -1);
            if (famePoint < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKFAME);
                return false;
            }

            return CompareScriptValue(PlayObject.m_btCreditPoint, QuestConditionInfo.sParam1, famePoint);
        }

        private bool ConditionOfCheckOfGuild(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            var guildName = GetLineVariableText(PlayObject, QuestConditionInfo.sParam1 ?? string.Empty)?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(guildName))
            {
                guildName = QuestConditionInfo.sParam1?.Trim() ?? string.Empty;
            }

            var resolvedGuildName = guildName;
            if (GetValValue(PlayObject, guildName, ref resolvedGuildName) && !string.IsNullOrWhiteSpace(resolvedGuildName))
            {
                guildName = resolvedGuildName.Trim();
            }

            if (string.IsNullOrWhiteSpace(guildName))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKOFGUILD);
                return result;
            }
            if (PlayObject.m_MyGuild != null)
            {
                if (string.Compare(PlayObject.m_MyGuild.sGuildName, guildName, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    result = true;
                }
            }
            return result;
        }

        private bool ConditionOfCheckOnlineLongMin(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var nOnlineTime = (HUtil32.GetTickCount() - PlayObject.m_dwLogonTick) / 60000;
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, nOnlineTime, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_ONLINELONGMIN, out var result)
                && result;
        }

        private bool ConditionOfCheckOnline(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var userName = QuestConditionInfo.sParam1;
            if (string.IsNullOrWhiteSpace(userName))
            {
                if (IsHeroPrefixCheckOnline(QuestConditionInfo))
                {
                    return ConditionOfCheckHeroOnline(PlayObject, QuestConditionInfo);
                }

                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKONLINE);
                return false;
            }

            if (userName.StartsWith("<$", StringComparison.OrdinalIgnoreCase))
            {
                userName = GetLineVariableText(PlayObject, userName);
            }
            else
            {
                GetValValue(PlayObject, QuestConditionInfo.sParam1, ref userName);
            }

            return !string.IsNullOrWhiteSpace(userName) && M2Share.UserEngine.GetPlayObject(userName.Trim()) != null;
        }

        private static bool IsHeroPrefixCheckOnline(TQuestConditionInfo questConditionInfo)
        {
            return questConditionInfo != null
                && string.Equals(questConditionInfo.sOpName, "H", StringComparison.OrdinalIgnoreCase)
                && string.Equals(questConditionInfo.sOpHName, "H", StringComparison.OrdinalIgnoreCase);
        }

        private bool ConditionOfCheckOnlinePlayCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var nOnlineCount = M2Share.UserEngine.PlayObjectCount;
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, nOnlineCount, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKONLINEPLAYCOUNT, out var result)
                && result;
        }

        private bool ConditionOfCheckDlgItemName(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var userItem = GetSelectedDlgItem(PlayObject);
            if (userItem == null || userItem.wIndex <= 0)
            {
                return false;
            }

            var checkName = QuestConditionInfo.sParam1;
            if (string.IsNullOrWhiteSpace(checkName))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKDLGITEMNAME);
                return false;
            }

            checkName = GetLineVariableText(PlayObject, checkName);
            GetValValue(PlayObject, QuestConditionInfo.sParam1, ref checkName);
            var itemName = ItmUnit.GetItemName(userItem);
            return string.Compare(itemName, checkName, StringComparison.OrdinalIgnoreCase) == 0;
        }

        private bool ConditionOfCheckDlgItemAddValue(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var userItem = GetSelectedDlgItem(PlayObject);
            if (userItem == null || userItem.btValue == null)
            {
                return false;
            }

            var attrIndex = ResolveDlgConditionInt(PlayObject, QuestConditionInfo.sParam1, QuestConditionInfo.nParam1, -1);
            var compareValue = ResolveDlgConditionInt(PlayObject, QuestConditionInfo.sParam3, QuestConditionInfo.nParam3, -1);
            if (attrIndex < 0 || attrIndex >= userItem.btValue.Length || compareValue < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKDLGITEMADDVALUE);
                return false;
            }

            return CompareDlgConditionValue(userItem.btValue[attrIndex], QuestConditionInfo.sParam2, compareValue);
        }

        private bool ConditionOfIsDupMode(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject?.m_PEnvir == null)
            {
                return false;
            }

            var mode = ResolveDlgConditionInt(PlayObject, QuestConditionInfo.sParam1, QuestConditionInfo.nParam1, 0);
            if (mode == 1)
            {
                IList<TBaseObject> baseObjects = new List<TBaseObject>();
                PlayObject.m_PEnvir.GetBaseObjects(PlayObject.m_nCurrX, PlayObject.m_nCurrY, true, baseObjects);
                var playObjectCount = 0;
                for (var i = 0; i < baseObjects.Count; i++)
                {
                    if (baseObjects[i] is TPlayObject)
                    {
                        playObjectCount++;
                    }
                }

                return playObjectCount > 1;
            }

            return PlayObject.m_PEnvir.GetXYObjCount(PlayObject.m_nCurrX, PlayObject.m_nCurrY) > 1;
        }

        private bool ConditionOfIsGroupMaster(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return PlayObject?.m_GroupOwner != null && ReferenceEquals(PlayObject.m_GroupOwner, PlayObject);
        }

        private bool ConditionOfMapHumIsSameGuild(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject?.m_MyGuild == null
                || string.IsNullOrWhiteSpace(PlayObject.m_sMapName)
                || M2Share.UserEngine?.PlayObjects == null)
            {
                return false;
            }

            var ignoreNoGuild = false;
            if (!string.IsNullOrWhiteSpace(QuestConditionInfo.sParam1))
            {
                var ignoreFlag = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
                if (ignoreFlag < 0 || ignoreFlag > 1)
                {
                    ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_MAPHUMISSAMEGUILD);
                    return false;
                }

                ignoreNoGuild = ignoreFlag != 0;
            }

            var foundGuildHuman = false;
            var playerGuildName = PlayObject.m_MyGuild.sGuildName;
            foreach (var human in M2Share.UserEngine.PlayObjects)
            {
                if (human == null
                    || !string.Equals(human.m_sMapName, PlayObject.m_sMapName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (human.m_MyGuild == null)
                {
                    if (ignoreNoGuild)
                    {
                        continue;
                    }

                    return false;
                }

                foundGuildHuman = true;
                if (!string.Equals(human.m_MyGuild.sGuildName, playerGuildName, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return foundGuildHuman;
        }

        private bool ConditionOfIsSameGuildOnMap(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject?.m_MyGuild == null)
            {
                return false;
            }

            var mapName = GetLineVariableText(PlayObject, QuestConditionInfo.sParam1);
            if (string.IsNullOrWhiteSpace(mapName))
            {
                mapName = PlayObject.m_sMapName;
            }

            if (string.IsNullOrWhiteSpace(mapName) || M2Share.UserEngine?.PlayObjects == null)
            {
                return false;
            }

            var foundHuman = false;
            var playerGuildName = PlayObject.m_MyGuild.sGuildName;
            foreach (var human in M2Share.UserEngine.PlayObjects)
            {
                if (human == null || !string.Equals(human.m_sMapName, mapName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                foundHuman = true;
                if (human.m_MyGuild == null
                    || !string.Equals(human.m_MyGuild.sGuildName, playerGuildName, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return foundHuman;
        }

        private bool ConditionOfMonthOfYear(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return CheckDatePartInRange(PlayObject, QuestConditionInfo, DateTime.Now.Month, 1, 12, M2Share.sSC_MONTHOFYEAR);
        }

        private bool ConditionOfDayOfMonth(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return CheckDatePartInRange(PlayObject, QuestConditionInfo, DateTime.Now.Day, 1, 31, M2Share.sSC_DAYOFMONTH);
        }

        private static bool ConditionOfIsDummy(TPlayObject PlayObject)
        {
            return PlayObject is RobotPlayObject || PlayObject?.m_boAI == true;
        }

        private static bool ConditionOfIsOfflineMode(TPlayObject PlayObject)
        {
            return PlayObject?.m_boOffLineFlag == true;
        }

        private bool ConditionOfCheckAttackMode(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var mode = ResolveDatePartConditionInt(PlayObject, QuestConditionInfo.sParam1, QuestConditionInfo.nParam1, int.MinValue);
            if (mode < M2Share.HAM_ALL || mode > M2Share.HAM_PKATTACK)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKATTACKMODE);
                return false;
            }

            return PlayObject != null && PlayObject.m_btAttatckMode == mode;
        }

        private bool CheckDatePartInRange(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, int currentValue, int minValue, int maxValue, string commandName)
        {
            var startValue = ResolveDatePartConditionInt(PlayObject, QuestConditionInfo.sParam1, QuestConditionInfo.nParam1, int.MinValue);
            var endValue = string.IsNullOrWhiteSpace(QuestConditionInfo.sParam2)
                ? startValue
                : ResolveDatePartConditionInt(PlayObject, QuestConditionInfo.sParam2, QuestConditionInfo.nParam2, int.MinValue);

            if (startValue < minValue || startValue > maxValue || endValue < minValue || endValue > maxValue)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, commandName);
                return false;
            }

            if (startValue <= endValue)
            {
                return currentValue >= startValue && currentValue <= endValue;
            }

            return currentValue >= startValue || currentValue <= endValue;
        }

        private int ResolveDatePartConditionInt(TPlayObject PlayObject, string value, int parsedValue, int defaultValue)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                var resolved = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, value), int.MinValue);
                if (resolved != int.MinValue)
                {
                    return resolved;
                }
                if (GetValValue(PlayObject, value, ref resolved))
                {
                    return resolved;
                }
            }

            return parsedValue != 0 ? parsedValue : defaultValue;
        }

        private int ResolveDlgConditionInt(TPlayObject PlayObject, string value, int parsedValue, int defaultValue)
        {
            if (!string.IsNullOrEmpty(value))
            {
                var resolved = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, value), int.MinValue);
                if (resolved != int.MinValue)
                {
                    return resolved;
                }
                if (GetValValue(PlayObject, value, ref resolved))
                {
                    return resolved;
                }
            }

            return parsedValue != 0 ? parsedValue : defaultValue;
        }

        private static bool CompareDlgConditionValue(int currentValue, string method, int compareValue)
        {
            var cMethod = string.IsNullOrEmpty(method) ? '\0' : method[0];
            switch (cMethod)
            {
                case '=':
                    return currentValue == compareValue;
                case '>':
                    return currentValue > compareValue;
                case '<':
                    return currentValue < compareValue;
                default:
                    return currentValue >= compareValue;
            }
        }

        private bool ConditionOfCheckPasswordErrorCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, PlayObject.m_btPwdFailCount, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_PASSWORDERRORCOUNT, out var result)
                && result;
        }

        private bool ConditionOfIsLockPassword(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return PlayObject.m_boPasswordLocked;
        }

        private bool ConditionOfIsLockStorage(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            return !PlayObject.m_boCanGetBackItem;
        }

        private bool ConditionOfCheckPayMent(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            var nPayMent = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, -1);
            if (nPayMent < 1)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKPAYMENT);
                return result;
            }
            if (PlayObject.m_nPayMent == nPayMent)
            {
                result = true;
            }
            return result;
        }

        private bool ConditionOfCheckSlaveName(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            TBaseObject BaseObject;
            var result = false;
            var sSlaveName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            if (string.IsNullOrWhiteSpace(sSlaveName))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKSLAVENAME);
                return result;
            }
            for (var i = 0; i < PlayObject.m_SlaveList.Count; i++)
            {
                BaseObject = PlayObject.m_SlaveList[i];
                if (string.Compare(sSlaveName, BaseObject.m_sCharName, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    result = true;
                    break;
                }
            }
            return result;
        }

        private bool ConditionOfCheckNameDateList(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            var nDayCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, -1);
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam2);
            var boDeleteExprie = string.Compare(QuestConditionInfo.sParam6, "清理", StringComparison.Ordinal) == 0;
            var boNoCompareHumanName = string.Compare(QuestConditionInfo.sParam6, "1", StringComparison.Ordinal) == 0;
            if (nDayCount < 0 || !IsCompareOperator(method))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKNAMEDATELIST);
                return result;
            }

            var sListFileName = ResolveEnvirConditionFilePath(PlayObject, QuestConditionInfo.sParam1);
            if (string.IsNullOrWhiteSpace(sListFileName) || !File.Exists(sListFileName))
            {
                M2Share.MainOutMessage("file not found => " + sListFileName);
                return result;
            }

            using var LoadList = new StringList();
            try
            {
                LoadList.LoadFromFile(sListFileName);
            }
            catch
            {
                M2Share.MainOutMessage("loading fail.... => " + sListFileName);
                return result;
            }

            for (var i = 0; i < LoadList.Count; i++)
            {
                var sHumName = string.Empty;
                var sDate = string.Empty;
                var sLineText = LoadList[i].Trim();
                sLineText = HUtil32.GetValidStr3(sLineText, ref sHumName, new[] { " ", "\t" });
                HUtil32.GetValidStr3(sLineText, ref sDate, new[] { " ", "\t" });
                if (!string.Equals(sHumName, PlayObject.m_sCharName, StringComparison.OrdinalIgnoreCase) && !boNoCompareHumanName)
                {
                    continue;
                }

                var nDay = GetDateListDayCount(sDate);
                result = CompareScriptValue(nDay, method, nDayCount);
                if (!string.IsNullOrWhiteSpace(QuestConditionInfo.sParam4)
                    && !SetConditionDateListVariable(PlayObject, QuestConditionInfo, QuestConditionInfo.sParam4, nDay))
                {
                    return false;
                }

                if (!string.IsNullOrWhiteSpace(QuestConditionInfo.sParam5)
                    && !SetConditionDateListVariable(PlayObject, QuestConditionInfo, QuestConditionInfo.sParam5, nDayCount - nDay))
                {
                    return false;
                }

                if (!result && boDeleteExprie)
                {
                    LoadList.RemoveAt(i);
                    try
                    {
                        LoadList.SaveToFile(sListFileName);
                    }
                    catch
                    {
                        M2Share.MainOutMessage("Save fail.... => " + sListFileName);
                    }
                }
                break;
            }
            return result;
        }

        private bool ConditionOfCheckUserDate(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            var nDayCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, -1);
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam2);
            if (nDayCount < 0 || !IsCompareOperator(method))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sCHECKUSERDATE);
                return result;
            }

            var listFileName = ResolveEnvirConditionFilePath(PlayObject, QuestConditionInfo.sParam1);
            if (string.IsNullOrWhiteSpace(listFileName) || !File.Exists(listFileName))
            {
                M2Share.MainOutMessage("file not found => " + listFileName);
                return result;
            }

            using var loadList = new StringList();
            try
            {
                loadList.LoadFromFile(listFileName);
            }
            catch
            {
                M2Share.MainOutMessage("loading fail.... => " + listFileName);
                return result;
            }

            var ignoreHumanName = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam6, 0) == 1;
            for (var i = 0; i < loadList.Count; i++)
            {
                var humName = string.Empty;
                var dateText = string.Empty;
                var lineText = loadList[i].Trim();
                lineText = HUtil32.GetValidStr3(lineText, ref humName, new[] { " ", "\t" });
                HUtil32.GetValidStr3(lineText, ref dateText, new[] { " ", "\t" });
                if (!ignoreHumanName && !string.Equals(humName, PlayObject.m_sCharName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var usedDays = GetDateListDayCount(dateText);
                var remainingDays = usedDays == int.MaxValue ? 0 : Math.Max(0, nDayCount - usedDays);
                result = CompareScriptValue(usedDays, method, nDayCount);
                if (!string.IsNullOrWhiteSpace(QuestConditionInfo.sParam4)
                    && !SetConditionDateListVariable(PlayObject, QuestConditionInfo, QuestConditionInfo.sParam4, usedDays, M2Share.sCHECKUSERDATE))
                {
                    return false;
                }

                if (!string.IsNullOrWhiteSpace(QuestConditionInfo.sParam5)
                    && !SetConditionDateListVariable(PlayObject, QuestConditionInfo, QuestConditionInfo.sParam5, remainingDays, M2Share.sCHECKUSERDATE))
                {
                    return false;
                }

                break;
            }

            return result;
        }

        private bool ConditionOfCheckNameDateTimeList(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            var listFileName = ResolveEnvirConditionFilePath(PlayObject, QuestConditionInfo.sParam1);
            if (string.IsNullOrWhiteSpace(listFileName) || !File.Exists(listFileName))
            {
                M2Share.MainOutMessage("file not found => " + listFileName);
                return result;
            }

            var deleteArg = ResolveConditionText(PlayObject, QuestConditionInfo.sParam2);
            var deleteExpiredValue = HUtil32.Str_ToInt(deleteArg, int.MinValue);
            if (deleteExpiredValue == int.MinValue)
            {
                GetValValue(PlayObject, deleteArg, ref deleteExpiredValue);
            }

            var deleteExpired = deleteExpiredValue != 0 || string.Compare(deleteArg, "清理", StringComparison.OrdinalIgnoreCase) == 0;
            using var loadList = new StringList();
            try
            {
                loadList.LoadFromFile(listFileName);
            }
            catch
            {
                M2Share.MainOutMessage("loading fail.... => " + listFileName);
                return false;
            }

            var now = DateTime.Now;
            var removeCurrent = false;
            var removeIndex = -1;
            for (var i = 0; i < loadList.Count; i++)
            {
                var humName = string.Empty;
                var dateText = HUtil32.GetValidStr3(loadList[i].Trim(), ref humName, new[] { " ", "\t" }).Trim();
                if (!string.Equals(humName, PlayObject.m_sCharName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!TryParseDateTimeListExpiry(dateText, out var expiryTime))
                {
                    removeCurrent = deleteExpired;
                    removeIndex = i;
                    break;
                }

                var remainingTime = expiryTime - now;
                result = remainingTime > TimeSpan.Zero;
                var displayTime = result ? remainingTime : TimeSpan.Zero;
                if (!SetConditionDateTimeVariable(PlayObject, QuestConditionInfo, QuestConditionInfo.sParam3, expiryTime.ToString("yyyy-MM-dd HH:mm:ss"))
                    || !SetConditionDateTimeVariable(PlayObject, QuestConditionInfo, QuestConditionInfo.sParam4, displayTime.Days)
                    || !SetConditionDateTimeVariable(PlayObject, QuestConditionInfo, QuestConditionInfo.sParam5, displayTime.Hours)
                    || !SetConditionDateTimeVariable(PlayObject, QuestConditionInfo, QuestConditionInfo.sParam6, displayTime.Minutes))
                {
                    return false;
                }

                removeCurrent = deleteExpired && !result;
                removeIndex = i;
                break;
            }

            if (removeCurrent && removeIndex >= 0)
            {
                loadList.RemoveAt(removeIndex);
                try
                {
                    loadList.SaveToFile(listFileName);
                }
                catch
                {
                    M2Share.MainOutMessage("Save fail.... => " + listFileName);
                }
            }

            return result;
        }

        private bool ConditionOfIndexOf(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var listFileName = ResolveEnvirConditionFilePath(PlayObject, QuestConditionInfo.sParam1);
            var searchText = ResolveConditionText(PlayObject, QuestConditionInfo.sParam2);
            if (string.IsNullOrWhiteSpace(listFileName) || !File.Exists(listFileName))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_INDEXOF);
                return false;
            }

            using var loadList = new StringList();
            try
            {
                loadList.LoadFromFile(listFileName);
            }
            catch
            {
                M2Share.MainOutMessage("loading fail.... => " + listFileName);
                return false;
            }

            var position = loadList.IndexOf(searchText);
            if (string.IsNullOrWhiteSpace(QuestConditionInfo.sParam3) || !SetConditionScriptVariable(PlayObject, QuestConditionInfo.sParam3, position))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_INDEXOF);
                return false;
            }

            return position >= 0;
        }

        private bool SetConditionDateTimeVariable(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, string varName, string value)
        {
            if (string.IsNullOrWhiteSpace(varName))
            {
                return true;
            }

            if (SetConditionScriptVariable(PlayObject, varName, value ?? string.Empty))
            {
                return true;
            }

            ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKNAMEDATETIMELIST);
            return false;
        }

        private bool SetConditionDateTimeVariable(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, string varName, int value)
        {
            if (string.IsNullOrWhiteSpace(varName))
            {
                return true;
            }

            if (SetConditionScriptVariable(PlayObject, varName, value))
            {
                return true;
            }

            ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKNAMEDATETIMELIST);
            return false;
        }

        private bool SetConditionScriptVariable(TPlayObject PlayObject, string varName, string value)
        {
            var normalizedVarName = NormalizeConditionVariableName(varName);
            if (string.IsNullOrWhiteSpace(normalizedVarName))
            {
                return false;
            }

            if (TrySetNamedConditionVariable(PlayObject, normalizedVarName, value ?? string.Empty))
            {
                return true;
            }

            if (normalizedVarName.StartsWith("$", StringComparison.Ordinal))
            {
                return false;
            }

            string currentText = string.Empty;
            int currentValue = 0;
            int dataType = -1;
            if (!GetMovDataValNameValue(PlayObject, normalizedVarName, ref currentText, ref currentValue, ref dataType))
            {
                return false;
            }

            if (dataType == 0)
            {
                return SetMovDataValNameValue(PlayObject, normalizedVarName, value ?? string.Empty, currentValue, 0);
            }

            var numberValue = HUtil32.Str_ToInt(value, 0);
            return SetMovDataValNameValue(PlayObject, normalizedVarName, value ?? string.Empty, numberValue, 1);
        }

        private bool SetConditionScriptVariable(TPlayObject PlayObject, string varName, int value)
        {
            var normalizedVarName = NormalizeConditionVariableName(varName);
            if (string.IsNullOrWhiteSpace(normalizedVarName))
            {
                return false;
            }

            if (TrySetNamedConditionVariable(PlayObject, normalizedVarName, value.ToString()))
            {
                return true;
            }

            if (normalizedVarName.StartsWith("$", StringComparison.Ordinal))
            {
                return false;
            }

            string currentText = string.Empty;
            int currentValue = 0;
            int dataType = -1;
            if (!GetMovDataValNameValue(PlayObject, normalizedVarName, ref currentText, ref currentValue, ref dataType))
            {
                return false;
            }

            if (dataType == 0)
            {
                return SetMovDataValNameValue(PlayObject, normalizedVarName, value.ToString(), currentValue, 0);
            }

            return SetMovDataValNameValue(PlayObject, normalizedVarName, value.ToString(), value, 1);
        }

        private bool TrySetNamedConditionVariable(TPlayObject PlayObject, string varName, string value)
        {
            var normalizedVarName = NormalizeConditionVariableName(varName);
            if (string.IsNullOrWhiteSpace(normalizedVarName))
            {
                return false;
            }

            if (!TryResolveNamedConditionVariable(PlayObject, normalizedVarName, out var typeName, out var dynamicName))
            {
                return false;
            }

            int numericValue = HUtil32.Str_ToInt(value, 0);
            return SetMovDataDynamicVarValue(PlayObject, typeName, dynamicName, value, numericValue, HUtil32.IsStringNumber(value) ? 1 : 0);
        }

        private bool TrySetNamedConditionVariable(TPlayObject PlayObject, string varName, int value)
        {
            var normalizedVarName = NormalizeConditionVariableName(varName);
            if (string.IsNullOrWhiteSpace(normalizedVarName))
            {
                return false;
            }

            if (!TryResolveNamedConditionVariable(PlayObject, normalizedVarName, out var typeName, out var dynamicName))
            {
                return false;
            }

            return SetMovDataDynamicVarValue(PlayObject, typeName, dynamicName, value.ToString(), value, 1);
        }

        private static bool TryResolveNamedConditionVariable(TPlayObject PlayObject, string varName, out string typeName, out string dynamicName)
        {
            typeName = string.Empty;
            dynamicName = string.Empty;
            if (string.IsNullOrWhiteSpace(varName))
            {
                return false;
            }

            var resolved = varName.Trim();
            if (!resolved.StartsWith("$", StringComparison.Ordinal) || resolved.IndexOf('(') < 0 || !resolved.EndsWith(")", StringComparison.Ordinal))
            {
                return false;
            }

            var leftParen = resolved.IndexOf('(');
            var rightParen = resolved.LastIndexOf(')');
            if (leftParen <= 1 || rightParen <= leftParen)
            {
                return false;
            }

            typeName = resolved.Substring(1, leftParen - 1).Trim();
            dynamicName = resolved.Substring(leftParen + 1, rightParen - leftParen - 1).Trim();
            if (string.IsNullOrWhiteSpace(typeName) || string.IsNullOrWhiteSpace(dynamicName))
            {
                return false;
            }

            switch (typeName.ToUpperInvariant())
            {
                case "HUMAN":
                case "GUILD":
                case "GLOBAL":
                case "ACCOUNT":
                    return true;
                default:
                    return false;
            }
        }

        private static string NormalizeConditionVariableName(string value)
        {
            var name = (value ?? string.Empty).Trim();
            if (name.StartsWith("<", StringComparison.Ordinal) && name.EndsWith(">", StringComparison.Ordinal))
            {
                name = name[1..^1].Trim();
            }

            if (name.StartsWith("$STR(", StringComparison.OrdinalIgnoreCase) && name.EndsWith(")", StringComparison.Ordinal))
            {
                return name[5..^1].Trim();
            }

            if (name.StartsWith("$", StringComparison.Ordinal)
                && !name.StartsWith("$HUMAN(", StringComparison.OrdinalIgnoreCase)
                && !name.StartsWith("$GUILD(", StringComparison.OrdinalIgnoreCase)
                && !name.StartsWith("$GLOBAL(", StringComparison.OrdinalIgnoreCase)
                && !name.StartsWith("$ACCOUNT(", StringComparison.OrdinalIgnoreCase))
            {
                name = name[1..].Trim();
            }

            return name;
        }

        private static bool TryResolveFixedStringConditionVariable(TPlayObject PlayObject, string value, out string result)
        {
            result = string.Empty;
            var name = (value ?? string.Empty).Trim();
            if (PlayObject?.m_sString == null
                || name.Length < 2
                || char.ToUpperInvariant(name[0]) != 'S'
                || !int.TryParse(name[1..], out var index)
                || index < 0
                || index >= PlayObject.m_sString.Length)
            {
                return false;
            }

            result = PlayObject.m_sString[index] ?? string.Empty;
            return true;
        }

        // CHECKMAPHUMANCOUNT MAP = COUNT
        private bool ConditionOfCheckMapHumanCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam2);
            var nCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, -1);
            var mapName = ResolveConditionMapName(PlayObject, QuestConditionInfo.sParam1);
            var envir = string.IsNullOrWhiteSpace(mapName) ? null : M2Share.MapManager.FindMap(mapName);

            if (envir == null || nCount < 0 || !IsCompareOperator(method))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKMAPHUMANCOUNT);
                return false;
            }

            var nHumanCount = M2Share.UserEngine.GetMapHuman(envir.sMapName);
            return CompareScriptValue(nHumanCount, method, nCount);
        }

        private bool ConditionOfCheckRangeHumCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var mapName = ResolveConditionMapName(PlayObject, QuestConditionInfo.sParam1);
            var nX = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, -1);
            var nY = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, -1);
            var nRange = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam4, -1);
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam5);
            var nCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam6, -1);
            var envir = string.IsNullOrWhiteSpace(mapName) ? null : M2Share.MapManager.FindMap(mapName);

            if (envir == null || nX < 0 || nY < 0 || nRange < 0 || nCount < 0 || !IsCompareOperator(method))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKRANGEHUMCOUNT);
                return false;
            }

            var humanList = new List<TBaseObject>();
            var nHumanCount = M2Share.UserEngine.GetMapRageHuman(envir, nX, nY, nRange, humanList);
            return CompareScriptValue(nHumanCount, method, nCount);
        }

        private bool ConditionOfCheckBattleStatus(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject == null)
            {
                return false;
            }

            return PlayObject.IsScriptBattleStatusActive();
        }

        private bool ConditionOfCheckSelfStatus(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var statusType = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            if (PlayObject?.m_wStatusTimeArr == null
                || !TryMapCheckSelfStatusType(statusType, out var statusIndex)
                || statusIndex < PlayObject.m_wStatusTimeArr.GetLowerBound(0)
                || statusIndex > PlayObject.m_wStatusTimeArr.GetUpperBound(0))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKSELFSTATUS);
                return false;
            }

            return PlayObject.m_wStatusTimeArr[statusIndex] > 0;
        }

        private static bool TryMapCheckSelfStatusType(int statusType, out int statusIndex)
        {
            switch (statusType)
            {
                case 1:
                    statusIndex = Grobal2.POISON_STONE;
                    return true;
                case 2:
                    statusIndex = 7;
                    return true;
                case 3:
                    statusIndex = Grobal2.STATE_LOCKRUN;
                    return true;
                case 4:
                    statusIndex = Grobal2.POISON_DAMAGEARMOR;
                    return true;
                case 5:
                    statusIndex = Grobal2.POISON_DECHEALTH;
                    return true;
                case 6:
                    statusIndex = Grobal2.POISON_DONTMOVE;
                    return true;
                case 7:
                    statusIndex = 6;
                    return true;
                case 8:
                    statusIndex = Grobal2.POISON_LOCKSPELL;
                    return true;
                default:
                    statusIndex = -1;
                    return false;
            }
        }

        private bool ConditionOfCheckShieldStateOpen(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var shieldType = string.IsNullOrWhiteSpace(QuestConditionInfo.sParam1)
                ? 1
                : ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            if (PlayObject?.m_wStatusTimeArr == null
                || !TryMapCheckShieldStateOpenType(shieldType, out var statusIndex)
                || statusIndex < PlayObject.m_wStatusTimeArr.GetLowerBound(0)
                || statusIndex > PlayObject.m_wStatusTimeArr.GetUpperBound(0))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKSHIELDSTATEOPEN);
                return false;
            }

            return PlayObject.m_wStatusTimeArr[statusIndex] > 0;
        }

        private static bool TryMapCheckShieldStateOpenType(int shieldType, out int statusIndex)
        {
            switch (shieldType)
            {
                case 0:
                    statusIndex = Grobal2.STATE_DEFENCEUP;
                    return true;
                case 1:
                    statusIndex = Grobal2.STATE_BUBBLEDEFENCEUP;
                    return true;
                case 2:
                    statusIndex = Grobal2.STATE_MAGDEFENCEUP;
                    return true;
                default:
                    statusIndex = -1;
                    return false;
            }
        }

        private bool ConditionOfCheckSlaveInRange(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject?.m_SlaveList == null)
            {
                return false;
            }

            var slaveName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            var range = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, -1);
            if (string.IsNullOrWhiteSpace(slaveName) || range < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKSLAVEINRANGE);
                return false;
            }

            return TryGetCurrentSlaveDistance(PlayObject, slaveName, out var slaveRange)
                && slaveRange <= range;
        }

        private bool ConditionOfCheckStateValue(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject == null)
            {
                return false;
            }

            var expectedValue = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            if (expectedValue < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKSTATEVALUE);
                return false;
            }

            var currentStatus = PlayObject.GetCharStatus();
            if (expectedValue == 0)
            {
                return currentStatus == 0 && !HasActiveStatusSlot(PlayObject);
            }

            return (currentStatus & expectedValue) == expectedValue
                || IsStatusSlotActive(PlayObject, expectedValue);
        }

        private static bool IsStatusSlotActive(TBaseObject BaseObject, int statusIndex)
        {
            return BaseObject?.m_wStatusTimeArr != null
                && statusIndex >= BaseObject.m_wStatusTimeArr.GetLowerBound(0)
                && statusIndex <= BaseObject.m_wStatusTimeArr.GetUpperBound(0)
                && BaseObject.m_wStatusTimeArr[statusIndex] > 0;
        }

        private static bool HasActiveStatusSlot(TBaseObject BaseObject)
        {
            if (BaseObject?.m_wStatusTimeArr == null)
            {
                return false;
            }

            for (var i = BaseObject.m_wStatusTimeArr.GetLowerBound(0); i <= BaseObject.m_wStatusTimeArr.GetUpperBound(0); i++)
            {
                if (BaseObject.m_wStatusTimeArr[i] > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private bool ConditionOfCheckSuckDamage(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject == null)
            {
                return false;
            }

            var suckDamage = Math.Max(0, PlayObject.m_nScriptSuckDamage);
            return TryCompareConditionInt(PlayObject, QuestConditionInfo, suckDamage, QuestConditionInfo.sParam1, QuestConditionInfo.sParam2, 0, M2Share.sSC_CHECKSUCKDAMAGE, out var result)
                && result;
        }

        private bool ConditionOfCheckUpgradeItemName(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var position = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            var expectedName = ResolveActionTextOrLiteral(PlayObject, QuestConditionInfo.sParam2).Trim();
            if (PlayObject == null || (position != -1 && position != 0 && position != 1) || string.IsNullOrWhiteSpace(expectedName))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKUPGRADEITEMNAME);
                return false;
            }

            if (!TryGetStoneUpgradeItemByPosition(PlayObject, position, out var userItem))
            {
                return false;
            }

            var itemName = ItmUnit.GetItemName(userItem);
            return string.Equals(itemName, expectedName.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private TUserItem GetValidDlgBoxItem(TPlayObject PlayObject, int boxIndex)
        {
            var userItem = PlayObject?.GetDlgBoxItem(boxIndex);
            return userItem != null && userItem.wIndex > 0 ? userItem : null;
        }

        private bool TryGetStoneUpgradeItemByPosition(TPlayObject PlayObject, int position, out TUserItem userItem)
        {
            userItem = null;
            if (PlayObject == null)
            {
                return false;
            }

            if (position <= 0)
            {
                userItem = GetSelectedDlgItem(PlayObject);
                if (userItem != null && userItem.wIndex > 0)
                {
                    return true;
                }

                if (position == -1)
                {
                    return false;
                }
            }

            userItem = GetValidDlgBoxItem(PlayObject, position);
            return userItem != null;
        }

        private bool ConditionOfCheckMapMonCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var mapName = ResolveConditionMapName(PlayObject, QuestConditionInfo.sParam1);
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam2);
            var nCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, -1);
            var Envir = string.IsNullOrWhiteSpace(mapName) ? null : M2Share.MapManager.FindMap(mapName);
            if (nCount < 0 || Envir == null || !IsCompareOperator(method))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKMAPMONCOUNT);
                return false;
            }

            var excludeSlave = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam4, 0) == 1;
            var nMonCount = CountMapMonsters(Envir, excludeSlave);

            return CompareScriptValue(nMonCount, method, nCount);
        }

        private bool ConditionOfCheckMapSameMonCount(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var mapName = ResolveConditionMapName(PlayObject, QuestConditionInfo.sParam1);
            var monName = ResolveConditionText(PlayObject, QuestConditionInfo.sParam2);
            var method = ResolveConditionOperator(PlayObject, QuestConditionInfo.sParam3);
            var nCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam4, -1);
            var ignoreTrailingDigits = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam5, 0) == 1;
            var Envir = string.IsNullOrWhiteSpace(mapName) ? null : M2Share.MapManager.FindMap(mapName);
            if (Envir == null || string.IsNullOrWhiteSpace(monName) || nCount < 0 || !IsCompareOperator(method))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKMAPSAMEMONCOUNT);
                return false;
            }

            var targetMonName = NormalizeMapSameMonsterName(monName, ignoreTrailingDigits);
            var monList = new List<TBaseObject>();
            M2Share.UserEngine.GetMapMonster(Envir, monList);
            var sameMonCount = 0;
            for (var i = 0; i < monList.Count; i++)
            {
                var monster = monList[i];
                if (!IsMapSameMonsterCountTarget(monster))
                {
                    continue;
                }

                var currentMonName = NormalizeMapSameMonsterName(monster.m_sCharName, ignoreTrailingDigits);
                if (string.Equals(currentMonName, targetMonName, StringComparison.OrdinalIgnoreCase))
                {
                    sameMonCount++;
                }
            }

            return CompareScriptValue(sameMonCount, method, nCount);
        }

        private bool ConditionOfFindMonPoint(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var mapName = ResolveConditionMapName(PlayObject, QuestConditionInfo.sParam1);
            var monName = ResolveActionTextOrLiteral(PlayObject, QuestConditionInfo.sParam2).Trim();
            var xVar = NormalizeConditionVariableName(QuestConditionInfo.sParam3);
            var yVar = NormalizeConditionVariableName(QuestConditionInfo.sParam4);
            var envir = string.IsNullOrWhiteSpace(mapName) ? null : M2Share.MapManager?.FindMap(mapName);
            if (M2Share.UserEngine == null
                || envir == null
                || string.IsNullOrWhiteSpace(monName)
                || string.IsNullOrWhiteSpace(xVar)
                || string.IsNullOrWhiteSpace(yVar))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_FINDMONPOINT);
                return false;
            }

            var found = TryFindNearestScriptMapMonster(PlayObject, envir, monName, out var monster);
            var x = found ? monster.m_nCurrX : 0;
            var y = found ? monster.m_nCurrY : 0;
            if (!SetConditionScriptVariable(PlayObject, xVar, x)
                || !SetConditionScriptVariable(PlayObject, yVar, y))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_FINDMONPOINT);
                return false;
            }

            return found;
        }

        private static bool TryFindNearestScriptMapMonster(TPlayObject PlayObject, Envirnoment envir, string monName, out TBaseObject monster)
        {
            monster = null;
            if (M2Share.UserEngine == null || envir == null || string.IsNullOrWhiteSpace(monName))
            {
                return false;
            }

            IList<TBaseObject> monList = new List<TBaseObject>();
            M2Share.UserEngine.GetMapMonster(envir, monList);

            var bestDistance = int.MaxValue;
            var hasAnchor = PlayObject != null && ReferenceEquals(PlayObject.m_PEnvir, envir);
            for (var i = 0; i < monList.Count; i++)
            {
                var current = monList[i];
                if (current == null
                    || current.m_btRaceServer < Grobal2.RC_ANIMAL
                    || current.m_btRaceServer == Grobal2.RC_ARCHERGUARD
                    || current.m_btRaceServer == Grobal2.RC_NPC
                    || current.m_btRaceServer == Grobal2.RC_PEACENPC
                    || !string.Equals(current.m_sCharName, monName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var distance = hasAnchor
                    ? Math.Abs(current.m_nCurrX - PlayObject.m_nCurrX) + Math.Abs(current.m_nCurrY - PlayObject.m_nCurrY)
                    : i;
                if (monster != null && distance >= bestDistance)
                {
                    continue;
                }

                monster = current;
                bestDistance = distance;
            }

            return monster != null;
        }

        private bool ConditionOfCheckMonMap(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var mapName = ResolveConditionMapName(PlayObject, QuestConditionInfo.sParam1);
            var nCount = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, -1);
            var Envir = string.IsNullOrWhiteSpace(mapName) ? null : M2Share.MapManager.FindMap(mapName);
            if (nCount < 0 || Envir == null)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sCHECKMONMAP);
                return false;
            }

            var excludeSlave = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam3, 0) == 1;
            var nMonCount = CountMapMonsters(Envir, excludeSlave);
            return nMonCount >= nCount;
        }

        private static int CountMapMonsters(Envirnoment Envir, bool excludeSlave)
        {
            if (!excludeSlave)
            {
                return M2Share.UserEngine.GetMapMonster(Envir, null);
            }

            var monList = new List<TBaseObject>();
            M2Share.UserEngine.GetMapMonster(Envir, monList);
            var nMonCount = 0;
            for (var i = 0; i < monList.Count; i++)
            {
                if (monList[i]?.m_Master == null)
                {
                    nMonCount++;
                }
            }

            return nMonCount;
        }

        private static bool IsMapSameMonsterCountTarget(TBaseObject BaseObject)
        {
            return BaseObject != null
                && !BaseObject.m_boDeath
                && !BaseObject.m_boGhost
                && BaseObject.m_btRaceServer >= Grobal2.RC_ANIMAL
                && BaseObject.m_btRaceServer != Grobal2.RC_ARCHERGUARD
                && BaseObject.m_btRaceServer != Grobal2.RC_NPC
                && BaseObject.m_btRaceServer != Grobal2.RC_PEACENPC
                && BaseObject.m_Master == null;
        }

        private static string NormalizeMapSameMonsterName(string monName, bool ignoreTrailingDigits)
        {
            var normalized = monName?.Trim() ?? string.Empty;
            if (!ignoreTrailingDigits)
            {
                return normalized;
            }

            var digitStart = normalized.Length;
            while (digitStart > 0 && char.IsDigit(normalized[digitStart - 1]))
            {
                digitStart--;
            }

            return normalized[..digitStart];
        }

        private bool ConditionOfCheckIsOnMap(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            if (PlayObject == null)
            {
                return false;
            }

            var mapName = QuestConditionInfo.sParam1 ?? string.Empty;
            if (IsCurrentPlayerMap(PlayObject, mapName))
            {
                return true;
            }

            var resolvedMapName = GetLineVariableText(PlayObject, mapName);
            if (IsCurrentPlayerMap(PlayObject, resolvedMapName))
            {
                return true;
            }

            return GetValValue(PlayObject, mapName, ref resolvedMapName)
                && IsCurrentPlayerMap(PlayObject, resolvedMapName);
        }

        private static bool IsCurrentPlayerMap(TPlayObject PlayObject, string mapName)
        {
            if (string.IsNullOrWhiteSpace(mapName))
            {
                return false;
            }

            var normalizedMapName = mapName.Trim();
            return string.Equals(PlayObject.m_sMapFileName, normalizedMapName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(PlayObject.m_sMapName, normalizedMapName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(PlayObject.m_PEnvir?.m_sMapFileName, normalizedMapName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(PlayObject.m_PEnvir?.sMapName, normalizedMapName, StringComparison.OrdinalIgnoreCase);
        }

        private bool LargeData(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            int n14 = 0;
            int n18 = 0;
            if (CheckVarNameNo(PlayObject, QuestConditionInfo, ref n14, ref n18))
            {
                result = n14 > n18;
            }
            else
            {
                if (!GetValValue(PlayObject, QuestConditionInfo.sParam1, ref n14))
                {
                    n14 = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, QuestConditionInfo.sParam1), -1);
                }
                if (!GetValValue(PlayObject, QuestConditionInfo.sParam2, ref n18))
                {
                    n18 = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, QuestConditionInfo.sParam2), -1);
                }
                result = n14 > n18;
            }
            return result;
        }

        private bool Smalldata(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            int n14 = 0;
            int n18 = 0;
            if (CheckVarNameNo(PlayObject, QuestConditionInfo, ref n14, ref n18))
            {
                result = n14 < n18;
            }
            else
            {
                if (!GetValValue(PlayObject, QuestConditionInfo.sParam1, ref n14))
                {
                    n14 = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, QuestConditionInfo.sParam1), -1);
                }
                if (!GetValValue(PlayObject, QuestConditionInfo.sParam2, ref n18))
                {
                    n18 = HUtil32.Str_ToInt(GetLineVariableText(PlayObject, QuestConditionInfo.sParam2), -1);
                }
                result = n14 < n18;
            }
            return result;
        }

        private bool EqualData(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            int n14 = 0;
            int n18 = 0;
            var s01 = string.Empty;
            var s02 = string.Empty;
            if (CheckVarNameNo(PlayObject, QuestConditionInfo, ref n14, ref n18))// 比较数值
            {
                result = n14 == n18;
            }
            else
            {
                s01 = ResolveEqualDataText(PlayObject, QuestConditionInfo.sParam1);
                s02 = ResolveEqualDataText(PlayObject, QuestConditionInfo.sParam2);
                result = string.Compare(s01, s02, StringComparison.OrdinalIgnoreCase) == 0;
            }
            return result;
        }

        private string ResolveEqualDataText(TPlayObject PlayObject, string value)
        {
            var raw = value ?? string.Empty;
            var varName = raw;
            if (HUtil32.CompareLStr(varName, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(varName, "(", ")", ref varName);
            }

            var textValue = string.Empty;
            var numberValue = 0;
            var dataType = -1;
            if (TryResolveEqualDataVariableText(PlayObject, varName, ref textValue, ref numberValue, ref dataType))
            {
                return dataType == 1 ? numberValue.ToString() : textValue;
            }

            var expanded = GetLineVariableText(PlayObject, raw);
            if (!string.Equals(expanded, raw, StringComparison.Ordinal))
            {
                var expandedVarName = expanded;
                if (TryResolveEqualDataVariableText(PlayObject, expandedVarName, ref textValue, ref numberValue, ref dataType))
                {
                    return dataType == 1 ? numberValue.ToString() : textValue;
                }

                return expanded;
            }

            return raw;
        }

        private bool TryResolveEqualDataVariableText(TPlayObject PlayObject, string value, ref string textValue, ref int numberValue, ref int dataType)
        {
            if (!IsFixedScriptVariableToken(value) && !TryResolveNamedScriptVariable(value, out _, out _))
            {
                return false;
            }

            return GetMovDataValNameValue(PlayObject, value, ref textValue, ref numberValue, ref dataType);
        }

        private bool CheckVarNameNo(TPlayObject PlayObject, TQuestConditionInfo CheckQuestConditionInfo, ref int n140, ref int n180)
        {
            bool result = false;
            string sParam1 = string.Empty;
            string sParam2 = string.Empty;
            string sParam3 = string.Empty;
            n140 = -1;
            n180 = -1;
            if (HUtil32.CompareLStr(CheckQuestConditionInfo.sParam1, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(CheckQuestConditionInfo.sParam1, "(", ")", ref sParam1);
            }
            else
            {
                sParam1 = CheckQuestConditionInfo.sParam1;
            }
            if (HUtil32.CompareLStr(CheckQuestConditionInfo.sParam2, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(CheckQuestConditionInfo.sParam2, "(", ")", ref sParam2);
            }
            else
            {
                sParam2 = CheckQuestConditionInfo.sParam2;
            }
            if (HUtil32.CompareLStr(CheckQuestConditionInfo.sParam3, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(CheckQuestConditionInfo.sParam3, "(", ")", ref sParam3);
            }
            else
            {
                sParam3 = CheckQuestConditionInfo.sParam3;
            }
            switch (GotoLable_CheckVarNameNo_GetDataType(CheckQuestConditionInfo))
            {
                case 0:
                    if (GotoLable_CheckVarNameNo_GetDynamicVarValue(PlayObject, sParam1, sParam2, ref n140) && GotoLable_CheckVarNameNo_GetValValue(PlayObject, CheckQuestConditionInfo, 3, sParam3, ref n180))
                    {
                        result = true;
                    }
                    break;
                case 1:
                    n180 = CheckQuestConditionInfo.nParam3;
                    if (GotoLable_CheckVarNameNo_GetDynamicVarValue(PlayObject, sParam1, sParam2, ref n140))
                    {
                        result = true;
                    }
                    break;
                case 2:
                    if (GotoLable_CheckVarNameNo_GetValValue(PlayObject, CheckQuestConditionInfo, 1, sParam1, ref n140) && GotoLable_CheckVarNameNo_GetValValue(PlayObject, CheckQuestConditionInfo, 2, sParam2, ref n180))
                    {
                        result = true;
                    }
                    break;
                case 3:
                    if (GotoLable_CheckVarNameNo_GetValValue(PlayObject, CheckQuestConditionInfo, 1, sParam1, ref n140) && GotoLable_CheckVarNameNo_GetDynamicVarValue(PlayObject, sParam2, sParam3, ref n180))
                    {
                        result = true;
                    }
                    break;
                case 4:
                    n180 = CheckQuestConditionInfo.nParam2;
                    if (GotoLable_CheckVarNameNo_GetValValue(PlayObject, CheckQuestConditionInfo, 1, sParam1, ref n140))
                    {
                        result = true;
                    }
                    break;
                case 5:
                    break;
            }
            return result;
        }

        private static bool IsFixedScriptVariableToken(TQuestConditionInfo conditionInfo, int parameterIndex, string value)
        {
            return ScriptVariableAccess.TryResolvePrepared(conditionInfo, parameterIndex, value, out _)
                || IsFixedScriptVariableToken(value);
        }

        private int GotoLable_CheckVarNameNo_GetDataType(TQuestConditionInfo CheckQuestConditionInfo)
        {
            int result;
            string sParam1 = string.Empty;
            string sParam2 = string.Empty;
            string sParam3 = string.Empty;
            result = -1;
            if (HUtil32.CompareLStr(CheckQuestConditionInfo.sParam1, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(CheckQuestConditionInfo.sParam1, "(", ")", ref sParam1);
            }
            else
            {
                sParam1 = CheckQuestConditionInfo.sParam1;
            }
            if (HUtil32.CompareLStr(CheckQuestConditionInfo.sParam2, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(CheckQuestConditionInfo.sParam2, "(", ")", ref sParam2);
            }
            else
            {
                sParam2 = CheckQuestConditionInfo.sParam2;
            }
            if (HUtil32.CompareLStr(CheckQuestConditionInfo.sParam3, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(CheckQuestConditionInfo.sParam3, "(", ")", ref sParam3);
            }
            else
            {
                sParam3 = CheckQuestConditionInfo.sParam3;
            }
            if (HUtil32.IsVarNumber(sParam1))
            {
                if ((sParam3 != "") && HUtil32.IsStringNumber(sParam3))
                {
                    result = 1;
                }
                else if ((sParam3 != "") && IsFixedScriptVariableToken(CheckQuestConditionInfo, 3, sParam3))
                {
                    result = 0;
                }
                return result;
            }
            if (IsFixedScriptVariableToken(CheckQuestConditionInfo, 1, sParam1))
            {
                if ((sParam2 != "") && HUtil32.IsStringNumber(sParam2))
                {
                    result = 4;
                }
                else if ((sParam2 != "") && IsFixedScriptVariableToken(CheckQuestConditionInfo, 2, sParam2))
                {
                    result = 2;
                }
                else if ((sParam2 != "") && HUtil32.IsVarNumber(sParam2) && (sParam3 != ""))
                {
                    result = 3;
                }
            }
            return result;
        }

        private bool GotoLable_CheckVarNameNo_GetDynamicVarValue(TPlayObject PlayObject, string sVarType, string sValName, ref int nValue)
        {
            bool result = false;
            TDynamicVar DynamicVar;
            string sName = string.Empty;
            Dictionary<string, TDynamicVar> DynamicVarList = GetDynamicVarList(PlayObject, sVarType, ref sName);
            if (DynamicVarList == null)
            {
                return result;
            }
            else
            {
                if (DynamicVarList.TryGetValue(sValName, out DynamicVar))
                {
                    switch (DynamicVar.VarType)
                    {
                        case VarType.Integer:
                            nValue = DynamicVar.nInternet;
                            result = true;
                            break;
                        case VarType.String:
                            break;
                    }
                }
            }
            return result;
        }

        private bool GotoLable_CheckVarNameNo_GetValValue(TPlayObject PlayObject, TQuestConditionInfo conditionInfo, int parameterIndex, string sValName, ref int nValue)
        {
            nValue = 0;
            bool result = false;
            int n100 = ScriptVariableAccess.Resolve(conditionInfo, parameterIndex, sValName);
            if (n100 >= 0)
            {
                if (M2Share.IsPlayerPValNo(n100))
                {
                    nValue = PlayObject.m_nVal[M2Share.GetPlayerPValIndex(n100)];
                    result = true;
                }
                else if (HUtil32.RangeInDefined(n100, 100, 199))
                {
                    nValue = M2Share.g_Config.GlobalVal[n100 - 100];
                    result = true;
                }
                else if (M2Share.IsPlayerDValNo(n100))
                {
                    nValue = PlayObject.m_DyVal[M2Share.GetPlayerDValIndex(n100)];
                    result = true;
                }
                else if (M2Share.IsPlayerMValNo(n100))
                {
                    nValue = PlayObject.m_nMval[M2Share.GetPlayerMValIndex(n100)];
                    result = true;
                }
                else if (M2Share.IsGlobalIValNo(n100))
                {
                    nValue = M2Share.g_Config.GlobaDyMval[M2Share.GetGlobalIValIndex(n100)];
                    result = true;
                }
                else if (M2Share.IsPlayerNValNo(n100))
                {
                    nValue = PlayObject.m_nInteger[M2Share.GetPlayerNValIndex(n100)];
                    result = true;
                }
                else if (M2Share.IsPlayerSValNo(n100))
                {
                    if (HUtil32.IsStringNumber(PlayObject.m_sString[M2Share.GetPlayerSValIndex(n100)]))
                    {
                        nValue = HUtil32.Str_ToInt(PlayObject.m_sString[M2Share.GetPlayerSValIndex(n100)], 0);
                        result = true;
                    }
                }
                else if (M2Share.IsPlayerTValNo(n100))
                {
                    var value = PlayObject.GetScriptPersistentStringVariable(M2Share.GetPlayerTValIndex(n100));
                    if (HUtil32.IsStringNumber(value))
                    {
                        nValue = HUtil32.Str_ToInt(value, 0);
                        result = true;
                    }
                }
                else if (M2Share.IsPlayerUValNo(n100))
                {
                    nValue = PlayObject.GetScriptPersistentIntegerVariable(M2Share.GetPlayerUValIndex(n100));
                    result = true;
                }
                else if (M2Share.IsPlayerJValNo(n100))
                {
                    nValue = PlayObject.GetScriptDailyPersistentIntegerVariable(M2Share.GetPlayerJValIndex(n100));
                    result = true;
                }
                else if (M2Share.IsPlayerZValNo(n100))
                {
                    var value = PlayObject.GetScriptDailyPersistentStringVariable(M2Share.GetPlayerZValIndex(n100));
                    if (HUtil32.IsStringNumber(value))
                    {
                        nValue = HUtil32.Str_ToInt(value, 0);
                        result = true;
                    }
                }
                else if (HUtil32.RangeInDefined(n100, 700, 799))
                {
                    if (HUtil32.IsStringNumber(M2Share.g_Config.GlobalAVal[n100 - 700]))
                    {
                        nValue = HUtil32.Str_ToInt(M2Share.g_Config.GlobalAVal[n100 - 700], 0);
                        result = true;
                    }
                }
                else if (M2Share.IsHighGlobalGValNo(n100))//G变量
                {
                    nValue = M2Share.g_Config.GlobalVal[M2Share.GetHighGlobalGValIndex(n100)];
                    result = true;
                }
                else if (M2Share.IsHighGlobalAValNo(n100))//A变量
                {
                    if (HUtil32.IsStringNumber(M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n100)]))
                    {
                        nValue = HUtil32.Str_ToInt(M2Share.g_Config.GlobalAVal[M2Share.GetHighGlobalAValIndex(n100)], 0);
                        result = true;
                    }
                }
                else if (HUtil32.RangeInDefined(n100, 1600, 1699))//G变量
                {
                    if (HUtil32.IsStringNumber(PlayObject.m_ServerStrVal[n100 - 1600]))
                    {
                        nValue = HUtil32.Str_ToInt(PlayObject.m_ServerStrVal[n100 - 1600], 0);
                        result = true;
                    }
                }
                else if (HUtil32.RangeInDefined(n100, 1700, 1799))//G变量
                {
                    nValue = PlayObject.m_ServerIntVal[n100 - 1700];
                    result = true;
                }
            }
            return result;
        }
    }
}
