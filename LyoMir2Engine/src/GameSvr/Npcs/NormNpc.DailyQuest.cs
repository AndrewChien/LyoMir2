using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SystemModule;

namespace GameSvr
{
    public partial class NormNpc
    {
        private const int DailyQuestDefaultSlot = 0;
        private const int DailyQuestMaxRangeSize = 2048;

        private void ActionOfRandSetDailyQuest(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var argCount = GetActionArgCount(QuestActionInfo);
            if (argCount <= 0)
            {
                ScriptActionError(PlayObject, "每日任务池为空", QuestActionInfo, M2Share.sSC_RANDSETDAILYQUEST);
                return;
            }

            var slot = DailyQuestDefaultSlot;
            var poolStartIndex = 0;
            if (argCount > 1)
            {
                slot = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 0), QuestActionInfo.nParam1, int.MinValue);
                poolStartIndex = 1;
            }

            if (slot < 0)
            {
                ScriptActionError(PlayObject, "每日任务槽位无效", QuestActionInfo, M2Share.sSC_RANDSETDAILYQUEST);
                return;
            }

            var candidates = ResolveDailyQuestPool(PlayObject, QuestActionInfo, poolStartIndex);
            if (candidates.Count == 0)
            {
                ScriptActionError(PlayObject, "每日任务池为空", QuestActionInfo, M2Share.sSC_RANDSETDAILYQUEST);
                return;
            }

            EnsureDailyQuestState(PlayObject);
            var questId = candidates[M2Share.RandomNumber.Random(candidates.Count)];
            var record = PlayObject.m_DailyQuestState.Upsert(slot);
            if (record.QuestId > 0 && record.QuestId != questId)
            {
                PlayObject.SetQuestUnitOpenStatus(record.QuestId, 0);
                PlayObject.SetQuestUnitStatus(record.QuestId, 0);
            }

            record.QuestId = questId;
            record.Status = (int)DailyQuestStatus.Assigned;
            record.Pool = string.Join(",", candidates);
            record.AssignedAt = DailyQuestUnixNow();
            record.StartedAt = 0;
            record.CompletedAt = 0;
            PlayObject.SetQuestUnitOpenStatus(questId, 0);
            PlayObject.SetQuestUnitStatus(questId, 0);
        }

        private bool ConditionOfStartDailyQuest(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            EnsureDailyQuestState(PlayObject);
            if (!TryResolveDailyQuestConditionRecord(PlayObject, QuestConditionInfo, out var record, out var expectedQuestId))
            {
                return false;
            }

            if (record == null || record.QuestId <= 0)
            {
                return false;
            }

            SyncDailyQuestRecordFromQuestFlags(PlayObject, record);
            if (expectedQuestId > 0 && record.QuestId != expectedQuestId)
            {
                return false;
            }

            if (record.Status == (int)DailyQuestStatus.Completed)
            {
                return false;
            }

            record.Status = (int)DailyQuestStatus.Started;
            if (record.StartedAt <= 0)
            {
                record.StartedAt = DailyQuestUnixNow();
            }

            PlayObject.SetQuestUnitOpenStatus(record.QuestId, 1);
            PlayObject.SetQuestUnitStatus(record.QuestId, 0);
            return true;
        }

        private bool ConditionOfCheckDailyQuest(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo)
        {
            EnsureDailyQuestState(PlayObject);
            if (!TryResolveDailyQuestConditionRecord(PlayObject, QuestConditionInfo, out var record, out var expectedQuestId))
            {
                return false;
            }

            if (!TryResolveDailyQuestExpectedStatus(PlayObject, QuestConditionInfo, out var expectedStatus))
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, M2Share.sSC_CHECKDAILYQUEST);
                return false;
            }

            if (record == null)
            {
                return expectedStatus == DailyQuestStatus.None;
            }

            SyncDailyQuestRecordFromQuestFlags(PlayObject, record);
            if (expectedQuestId > 0 && record.QuestId != expectedQuestId)
            {
                return false;
            }

            return expectedStatus == null
                ? record.Status != (int)DailyQuestStatus.None
                : record.Status == (int)expectedStatus.Value;
        }

        private void EnsureDailyQuestState(TPlayObject PlayObject)
        {
            PlayObject.m_DailyQuestState ??= new PlayerDailyQuestState();
            PlayObject.m_DailyQuestState.EnsureToday(DateTime.Now);
        }

        private List<int> ResolveDailyQuestPool(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo, int startIndex)
        {
            var values = new List<int>();
            var rawValues = new List<int>();
            for (var i = startIndex; i < 9; i++)
            {
                var arg = GetActionArg(QuestActionInfo, i);
                if (string.IsNullOrWhiteSpace(arg))
                {
                    continue;
                }

                var resolved = ResolveActionText(PlayObject, arg);
                foreach (var token in SplitDailyQuestPoolToken(resolved))
                {
                    AddDailyQuestPoolToken(values, token);
                }

                var numeric = ResolveActionInt(PlayObject, arg, i == 0 ? QuestActionInfo.nParam1 : 0, int.MinValue);
                if (numeric > 0)
                {
                    rawValues.Add(numeric);
                }
            }

            if (values.Count == 0 && rawValues.Count > 0)
            {
                values.AddRange(rawValues);
            }

            return values.Where(value => value > 0).Distinct().ToList();
        }

        private static IEnumerable<string> SplitDailyQuestPoolToken(string value)
        {
            return (value ?? string.Empty)
                .Split(new[] { ',', ';', '|', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(token => token.Trim());
        }

        private static void AddDailyQuestPoolToken(List<int> values, string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return;
            }

            var rangeSeparator = token.IndexOf('-');
            if (rangeSeparator > 0 && rangeSeparator < token.Length - 1)
            {
                var min = HUtil32.Str_ToInt(token.Substring(0, rangeSeparator), int.MinValue);
                var max = HUtil32.Str_ToInt(token.Substring(rangeSeparator + 1), int.MinValue);
                if (min > 0 && max >= min && max - min <= DailyQuestMaxRangeSize)
                {
                    for (var questId = min; questId <= max; questId++)
                    {
                        values.Add(questId);
                    }
                }

                return;
            }

            var value = HUtil32.Str_ToInt(token, int.MinValue);
            if (value > 0)
            {
                values.Add(value);
            }
        }

        private bool TryResolveDailyQuestConditionRecord(
            TPlayObject PlayObject,
            TQuestConditionInfo QuestConditionInfo,
            out DailyQuestRecord record,
            out int expectedQuestId)
        {
            record = null;
            expectedQuestId = 0;
            var firstArg = ResolveConditionText(PlayObject, QuestConditionInfo.sParam1);
            var slot = string.IsNullOrWhiteSpace(firstArg)
                ? DailyQuestDefaultSlot
                : ResolveConditionInt(PlayObject, QuestConditionInfo.sParam1, int.MinValue);
            if (slot < 0)
            {
                ScriptConditionError(PlayObject, QuestConditionInfo, QuestConditionInfo.CommandName);
                return false;
            }

            record = PlayObject.m_DailyQuestState.Find(slot);
            var secondArg = ResolveConditionText(PlayObject, QuestConditionInfo.sParam2);
            var thirdArg = ResolveConditionText(PlayObject, QuestConditionInfo.sParam3);
            if (!string.IsNullOrWhiteSpace(thirdArg))
            {
                expectedQuestId = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, 0);
            }
            else if (!string.IsNullOrWhiteSpace(secondArg)
                && !TryParseDailyQuestStatus(secondArg, out _))
            {
                expectedQuestId = ResolveConditionInt(PlayObject, QuestConditionInfo.sParam2, 0);
            }
            else if (record == null && slot > 0)
            {
                var defaultRecord = PlayObject.m_DailyQuestState.Find(DailyQuestDefaultSlot);
                if (defaultRecord != null && defaultRecord.QuestId == slot)
                {
                    expectedQuestId = slot;
                    record = defaultRecord;
                }
            }

            return true;
        }

        private bool TryResolveDailyQuestExpectedStatus(TPlayObject PlayObject, TQuestConditionInfo QuestConditionInfo, out DailyQuestStatus? status)
        {
            status = null;
            var statusArg = string.IsNullOrWhiteSpace(QuestConditionInfo.sParam3)
                ? ResolveConditionText(PlayObject, QuestConditionInfo.sParam2)
                : ResolveConditionText(PlayObject, QuestConditionInfo.sParam3);
            if (string.IsNullOrWhiteSpace(statusArg))
            {
                return true;
            }

            if (TryParseDailyQuestStatus(statusArg, out var parsed))
            {
                status = parsed;
                return true;
            }

            var numeric = HUtil32.Str_ToInt(statusArg, int.MinValue);
            if (numeric >= (int)DailyQuestStatus.None && numeric <= (int)DailyQuestStatus.Completed)
            {
                status = (DailyQuestStatus)numeric;
                return true;
            }

            return false;
        }

        private static bool TryParseDailyQuestStatus(string value, out DailyQuestStatus status)
        {
            status = DailyQuestStatus.None;
            var normalized = (value ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(normalized))
            {
                return false;
            }

            if (int.TryParse(normalized, NumberStyles.Integer, CultureInfo.InvariantCulture, out var numeric)
                && numeric >= (int)DailyQuestStatus.None
                && numeric <= (int)DailyQuestStatus.Completed)
            {
                status = (DailyQuestStatus)numeric;
                return true;
            }

            switch (normalized.ToUpperInvariant())
            {
                case "NONE":
                case "NO":
                case "EMPTY":
                    status = DailyQuestStatus.None;
                    return true;
                case "ASSIGNED":
                case "READY":
                case "RAND":
                case "SELECTED":
                    status = DailyQuestStatus.Assigned;
                    return true;
                case "START":
                case "STARTED":
                case "OPEN":
                case "RUNNING":
                    status = DailyQuestStatus.Started;
                    return true;
                case "COMPLETE":
                case "COMPLETED":
                case "DONE":
                case "FINISH":
                case "FINISHED":
                    status = DailyQuestStatus.Completed;
                    return true;
                default:
                    return false;
            }
        }

        private void SyncDailyQuestRecordFromQuestFlags(TPlayObject PlayObject, DailyQuestRecord record)
        {
            if (record == null || record.QuestId <= 0)
            {
                return;
            }

            if (PlayObject.GetQuestUnitStatus(record.QuestId) != 0)
            {
                if (record.Status != (int)DailyQuestStatus.Completed)
                {
                    record.CompletedAt = DailyQuestUnixNow();
                }

                record.Status = (int)DailyQuestStatus.Completed;
            }
            else if (PlayObject.GetQuestUnitOpenStatus(record.QuestId) != 0 && record.Status < (int)DailyQuestStatus.Started)
            {
                record.Status = (int)DailyQuestStatus.Started;
            }
            else if (record.Status < (int)DailyQuestStatus.Assigned)
            {
                record.Status = (int)DailyQuestStatus.Assigned;
            }
        }

        private static long DailyQuestUnixNow()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
    }
}
