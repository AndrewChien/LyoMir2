using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace GameSvr
{
    public enum DailyQuestStatus
    {
        None = 0,
        Assigned = 1,
        Started = 2,
        Completed = 3
    }

    public sealed class DailyQuestRecord
    {
        public int Slot { get; set; }
        public int QuestId { get; set; }
        public int Status { get; set; }
        public string Pool { get; set; } = string.Empty;
        public long AssignedAt { get; set; }
        public long StartedAt { get; set; }
        public long CompletedAt { get; set; }
    }

    public sealed class PlayerDailyQuestState
    {
        public string ResetDate { get; set; } = string.Empty;
        public List<DailyQuestRecord> Records { get; set; } = new();

        public void EnsureToday(DateTime now)
        {
            var today = now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            Normalize();
            if (!string.Equals(ResetDate, today, StringComparison.Ordinal))
            {
                ResetDate = today;
                Records.Clear();
            }
        }

        public DailyQuestRecord Find(int slot)
        {
            Normalize();
            return Records.FirstOrDefault(record => record.Slot == slot);
        }

        public DailyQuestRecord Upsert(int slot)
        {
            Normalize();
            var record = Find(slot);
            if (record == null)
            {
                record = new DailyQuestRecord { Slot = slot };
                Records.Add(record);
            }

            return record;
        }

        public void Normalize()
        {
            Records ??= new List<DailyQuestRecord>();
            for (var i = Records.Count - 1; i >= 0; i--)
            {
                var record = Records[i];
                if (record == null || record.Slot < 0)
                {
                    Records.RemoveAt(i);
                    continue;
                }

                record.Pool ??= string.Empty;
                if (record.Status < (int)DailyQuestStatus.None || record.Status > (int)DailyQuestStatus.Completed)
                {
                    record.Status = (int)DailyQuestStatus.None;
                }
            }
        }
    }

    public static class DailyQuestStateCodec
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions();

        public static PlayerDailyQuestState Decode(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new PlayerDailyQuestState();
            }

            try
            {
                var state = JsonSerializer.Deserialize<PlayerDailyQuestState>(json, JsonOptions) ?? new PlayerDailyQuestState();
                state.Normalize();
                return state;
            }
            catch
            {
                return new PlayerDailyQuestState();
            }
        }

        public static string Encode(PlayerDailyQuestState state)
        {
            if (state == null)
            {
                return string.Empty;
            }

            state.Normalize();
            return JsonSerializer.Serialize(state, JsonOptions);
        }
    }
}
