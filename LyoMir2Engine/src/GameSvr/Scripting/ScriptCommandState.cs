using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace GameSvr
{
    public sealed class PlayerScriptCommandState
    {
        public const int PermanentHumAbilityCount = 29;
        public const int GodBlessSlotCount = 12;
        private const int GodBlessVisibleMaskLimit = 0x3;
        private const int JewelryCasketOpenMaskLimit = 0x3;
        private const int GodBlessSlotMaskLimit = (1 << GodBlessSlotCount) - 1;
        public const int PersistentIntegerVariableCount = 600;
        public const int PersistentStringVariableCount = 600;
        public const int DailyPersistentIntegerVariableCount = 500;
        public const int DailyPersistentStringVariableCount = 500;

        public List<string> DisabledLabels { get; set; } = new();
        public bool OpenLastSkill { get; set; }
        public bool ReadSkillNg { get; set; }
        public bool KillMonExpRateSaveRemainingTime { get; set; }
        public int SavedKillMonExpRate { get; set; }
        public int SavedKillMonExpRateTime { get; set; }
        public bool HighLevelKillMonFixExpSaveRemainingTime { get; set; }
        public int SavedHighLevelKillMonFixExpTime { get; set; }
        public bool PowerRateSaveRemainingTime { get; set; }
        public int SavedPowerRate { get; set; }
        public int SavedPowerRateTime { get; set; }
        public bool AttackMonPowerRateSaveRemainingTime { get; set; }
        public int SavedAttackMonPowerRate { get; set; }
        public int SavedAttackMonPowerRateTime { get; set; }
        public int[] PermanentHumAbilityValues { get; set; } = Array.Empty<int>();
        public int NoDropUseItemCount { get; set; }
        public bool NoDropUseItemSaveOnLogout { get; set; }
        public int NationId { get; set; }
        public Dictionary<int, int> SkillCooldownReductions { get; set; } = new();
        public Dictionary<int, PlayerScriptSkillPowerState> SkillPowerStates { get; set; } = new();
        public int Skill58AttackCount { get; set; }
        public Dictionary<int, int> SkillEffectOverrides { get; set; } = new();
        public int GodBlessVisibleMask { get; set; }
        public int JewelryCasketOpenMask { get; set; }
        public int GodBlessOpenSlotMask { get; set; }
        public int FashionGodBlessOpenSlotMask { get; set; }
        public int KickOfflineCount { get; set; }
        public bool HeroAssessed { get; set; }
        public bool HeroAutoPracticeActive { get; set; }
        public long HeroAutoPracticeStartUtcTicks { get; set; }
        public int HeroAutoPracticeLastSeconds { get; set; }
        public int[] PersistentIntegerVariables { get; set; } = Array.Empty<int>();
        public string[] PersistentStringVariables { get; set; } = Array.Empty<string>();
        public int[] DailyPersistentIntegerVariables { get; set; } = Array.Empty<int>();
        public string[] DailyPersistentStringVariables { get; set; } = Array.Empty<string>();
        public string DailyPersistentVariableResetDate { get; set; } = string.Empty;
        public Scripting.ScriptEscortRuntimeState Escort { get; set; } = new();

        public void Normalize()
        {
            DisabledLabels ??= new List<string>();
            DisabledLabels = DisabledLabels
                .Select(NormalizeLabel)
                .Where(label => !string.IsNullOrEmpty(label))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            PermanentHumAbilityValues = NormalizePermanentHumAbilityValues(PermanentHumAbilityValues);
            SkillCooldownReductions = NormalizeSkillCooldownReductions(SkillCooldownReductions);
            PersistentIntegerVariables = NormalizeIntegerVariables(PersistentIntegerVariables, PersistentIntegerVariableCount);
            PersistentStringVariables = NormalizePersistentStringVariables(PersistentStringVariables);
            DailyPersistentIntegerVariables = NormalizeIntegerVariables(DailyPersistentIntegerVariables, DailyPersistentIntegerVariableCount);
            DailyPersistentStringVariables = NormalizeStringVariables(DailyPersistentStringVariables, DailyPersistentStringVariableCount);
            DailyPersistentVariableResetDate ??= string.Empty;
            Escort ??= new Scripting.ScriptEscortRuntimeState();
            Escort.Normalize();
            if (NoDropUseItemCount < 0)
            {
                NoDropUseItemCount = 0;
            }
            NationId = Math.Clamp(NationId, 0, GameSvr.Scripting.NationRuntimeService.MaxNationId);
            Skill58AttackCount = Skill58AttackCount <= 0 ? 0 : Math.Clamp(Skill58AttackCount, 1, 5);
            KickOfflineCount = Math.Max(0, KickOfflineCount);
            HeroAutoPracticeLastSeconds = Math.Max(0, HeroAutoPracticeLastSeconds);
            if (HeroAutoPracticeStartUtcTicks < 0)
            {
                HeroAutoPracticeStartUtcTicks = 0;
            }
            if (!HeroAutoPracticeActive || HeroAutoPracticeStartUtcTicks == 0)
            {
                HeroAutoPracticeActive = false;
                HeroAutoPracticeStartUtcTicks = 0;
            }
            SkillEffectOverrides = NormalizeSkillEffectOverrides(SkillEffectOverrides);
            SkillPowerStates = NormalizeSkillPowerStates(SkillPowerStates);
            GodBlessVisibleMask &= GodBlessVisibleMaskLimit;
            JewelryCasketOpenMask &= JewelryCasketOpenMaskLimit;
            GodBlessOpenSlotMask &= GodBlessSlotMaskLimit;
            FashionGodBlessOpenSlotMask &= GodBlessSlotMaskLimit;

            if (!KillMonExpRateSaveRemainingTime || SavedKillMonExpRateTime < 0)
            {
                KillMonExpRateSaveRemainingTime = false;
                SavedKillMonExpRate = 0;
                SavedKillMonExpRateTime = 0;
            }
            else if (SavedKillMonExpRate < 0)
            {
                SavedKillMonExpRate = 0;
            }

            if (!HighLevelKillMonFixExpSaveRemainingTime || SavedHighLevelKillMonFixExpTime < 0)
            {
                HighLevelKillMonFixExpSaveRemainingTime = false;
                SavedHighLevelKillMonFixExpTime = 0;
            }

            if (!PowerRateSaveRemainingTime || SavedPowerRateTime < 0)
            {
                PowerRateSaveRemainingTime = false;
                SavedPowerRate = 0;
                SavedPowerRateTime = 0;
            }
            else if (SavedPowerRate < 0)
            {
                SavedPowerRate = 0;
            }

            if (!AttackMonPowerRateSaveRemainingTime || SavedAttackMonPowerRateTime < 0)
            {
                AttackMonPowerRateSaveRemainingTime = false;
                SavedAttackMonPowerRate = 0;
                SavedAttackMonPowerRateTime = 0;
            }
            else if (SavedAttackMonPowerRate < 0)
            {
                SavedAttackMonPowerRate = 0;
            }
        }

        public void ResetDailyPersistentVariables(DateTime now)
        {
            var today = now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            Normalize();
            if (string.Equals(DailyPersistentVariableResetDate, today, StringComparison.Ordinal))
            {
                return;
            }

            DailyPersistentIntegerVariables = Array.Empty<int>();
            DailyPersistentStringVariables = Array.Empty<string>();
            DailyPersistentVariableResetDate = today;
        }

        private static int[] NormalizePermanentHumAbilityValues(int[] values)
        {
            if (values == null || values.Length == 0)
            {
                return Array.Empty<int>();
            }

            var normalized = new int[PermanentHumAbilityCount];
            var hasValue = false;
            var count = Math.Min(values.Length, normalized.Length);
            for (var i = 0; i < count; i++)
            {
                normalized[i] = Math.Clamp(values[i], -ushort.MaxValue, ushort.MaxValue);
                hasValue |= normalized[i] != 0;
            }

            return hasValue ? normalized : Array.Empty<int>();
        }

        private static Dictionary<int, int> NormalizeSkillCooldownReductions(Dictionary<int, int> values)
        {
            if (values == null || values.Count == 0)
            {
                return new Dictionary<int, int>();
            }

            var normalized = new Dictionary<int, int>();
            foreach (var item in values)
            {
                if (item.Key <= 0 || item.Value <= 0)
                {
                    continue;
                }

                normalized[item.Key] = item.Value;
            }

            return normalized;
        }

        private static Dictionary<int, PlayerScriptSkillPowerState> NormalizeSkillPowerStates(Dictionary<int, PlayerScriptSkillPowerState> values)
        {
            if (values == null || values.Count == 0)
            {
                return new Dictionary<int, PlayerScriptSkillPowerState>();
            }

            var normalized = new Dictionary<int, PlayerScriptSkillPowerState>();
            foreach (var item in values)
            {
                if (item.Key <= 0 || item.Value == null)
                {
                    continue;
                }

                var state = item.Value.Clone();
                state.Normalize();
                if (!state.HasEffect)
                {
                    continue;
                }

                normalized[item.Key] = state;
            }

            return normalized;
        }

        private static Dictionary<int, int> NormalizeSkillEffectOverrides(Dictionary<int, int> values)
        {
            if (values == null || values.Count == 0)
            {
                return new Dictionary<int, int>();
            }

            var normalized = new Dictionary<int, int>();
            foreach (var item in values)
            {
                if (item.Key <= 0 || item.Value <= 0 || item.Value > ushort.MaxValue)
                {
                    continue;
                }

                normalized[item.Key] = item.Value;
            }

            return normalized;
        }

        private static int[] NormalizeIntegerVariables(int[] values, int countLimit)
        {
            if (values == null || values.Length == 0)
            {
                return Array.Empty<int>();
            }

            var normalized = new int[countLimit];
            var hasValue = false;
            var count = Math.Min(values.Length, normalized.Length);
            for (var i = 0; i < count; i++)
            {
                normalized[i] = values[i];
                hasValue |= normalized[i] != 0;
            }

            return hasValue ? normalized : Array.Empty<int>();
        }

        private static string[] NormalizePersistentStringVariables(string[] values)
        {
            return NormalizeStringVariables(values, PersistentStringVariableCount);
        }

        private static string[] NormalizeStringVariables(string[] values, int countLimit)
        {
            if (values == null || values.Length == 0)
            {
                return Array.Empty<string>();
            }

            var normalized = new string[countLimit];
            var hasValue = false;
            var count = Math.Min(values.Length, normalized.Length);
            for (var i = 0; i < count; i++)
            {
                normalized[i] = values[i] ?? string.Empty;
                hasValue |= normalized[i].Length > 0;
            }

            return hasValue ? normalized : Array.Empty<string>();
        }

        public PlayerScriptCommandState CreatePersistenceSnapshot()
        {
            Normalize();
            var snapshot = new PlayerScriptCommandState
            {
                DisabledLabels = DisabledLabels.ToList(),
                OpenLastSkill = OpenLastSkill,
                ReadSkillNg = ReadSkillNg,
                KillMonExpRateSaveRemainingTime = KillMonExpRateSaveRemainingTime,
                SavedKillMonExpRate = SavedKillMonExpRate,
                SavedKillMonExpRateTime = SavedKillMonExpRateTime,
                HighLevelKillMonFixExpSaveRemainingTime = HighLevelKillMonFixExpSaveRemainingTime,
                SavedHighLevelKillMonFixExpTime = SavedHighLevelKillMonFixExpTime,
                PowerRateSaveRemainingTime = PowerRateSaveRemainingTime,
                SavedPowerRate = SavedPowerRate,
                SavedPowerRateTime = SavedPowerRateTime,
                AttackMonPowerRateSaveRemainingTime = AttackMonPowerRateSaveRemainingTime,
                SavedAttackMonPowerRate = SavedAttackMonPowerRate,
                SavedAttackMonPowerRateTime = SavedAttackMonPowerRateTime,
                PermanentHumAbilityValues = PermanentHumAbilityValues.ToArray(),
                NoDropUseItemCount = NoDropUseItemSaveOnLogout ? NoDropUseItemCount : 0,
                NoDropUseItemSaveOnLogout = NoDropUseItemSaveOnLogout,
                NationId = NationId,
                SkillCooldownReductions = new Dictionary<int, int>(),
                SkillPowerStates = SkillPowerStates
                    .Where(item => item.Value != null && item.Value.SaveOnLogout)
                    .ToDictionary(item => item.Key, item => item.Value.Clone()),
                Skill58AttackCount = Skill58AttackCount,
                SkillEffectOverrides = SkillEffectOverrides.ToDictionary(item => item.Key, item => item.Value),
                GodBlessVisibleMask = GodBlessVisibleMask,
                JewelryCasketOpenMask = JewelryCasketOpenMask,
                GodBlessOpenSlotMask = GodBlessOpenSlotMask,
                FashionGodBlessOpenSlotMask = FashionGodBlessOpenSlotMask,
                KickOfflineCount = KickOfflineCount,
                HeroAssessed = HeroAssessed,
                HeroAutoPracticeActive = HeroAutoPracticeActive,
                HeroAutoPracticeStartUtcTicks = HeroAutoPracticeStartUtcTicks,
                HeroAutoPracticeLastSeconds = HeroAutoPracticeLastSeconds,
                PersistentIntegerVariables = PersistentIntegerVariables.ToArray(),
                PersistentStringVariables = PersistentStringVariables.ToArray(),
                DailyPersistentIntegerVariables = DailyPersistentIntegerVariables.ToArray(),
                DailyPersistentStringVariables = DailyPersistentStringVariables.ToArray(),
                DailyPersistentVariableResetDate = DailyPersistentVariableResetDate,
                Escort = Escort.Clone()
            };
            if (!snapshot.NoDropUseItemSaveOnLogout)
            {
                snapshot.NoDropUseItemSaveOnLogout = false;
            }
            snapshot.Normalize();
            return snapshot;
        }

        public bool IsEnabled(string label)
        {
            Normalize();
            var normalized = NormalizeLabel(label);
            if (string.IsNullOrEmpty(normalized))
            {
                return true;
            }

            return !DisabledLabels.Contains("*", StringComparer.OrdinalIgnoreCase)
                && !DisabledLabels.Contains(normalized, StringComparer.OrdinalIgnoreCase);
        }

        public void SetEnabled(string label, bool enabled)
        {
            Normalize();
            var normalized = NormalizeLabel(label);
            if (string.IsNullOrEmpty(normalized))
            {
                return;
            }

            if (normalized == "*" && enabled)
            {
                DisabledLabels.Clear();
                return;
            }

            DisabledLabels.RemoveAll(item => string.Equals(item, normalized, StringComparison.OrdinalIgnoreCase));
            if (!enabled)
            {
                DisabledLabels.Add(normalized);
            }
        }

        public static string NormalizeLabel(string label)
        {
            var normalized = (label ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(normalized))
            {
                return string.Empty;
            }

            if (normalized == "*" || string.Equals(normalized, "ALL", StringComparison.OrdinalIgnoreCase))
            {
                return "*";
            }

            if (normalized[0] != '@')
            {
                normalized = "@" + normalized;
            }

            return normalized.ToUpperInvariant();
        }
    }

    public sealed class PlayerScriptSkillPowerState
    {
        public int HumanDamageRate { get; set; }
        public int HumanDamageValue { get; set; }
        public int MonsterDamageRate { get; set; }
        public int MonsterDamageValue { get; set; }
        public int DefenceRate { get; set; }
        public int DefenceValue { get; set; }
        public int RemainingSeconds { get; set; }
        public bool SaveOnLogout { get; set; }

        public bool HasEffect =>
            HumanDamageRate != 0
            || HumanDamageValue != 0
            || MonsterDamageRate != 0
            || MonsterDamageValue != 0
            || DefenceRate != 0
            || DefenceValue != 0
            || RemainingSeconds > 0;

        public PlayerScriptSkillPowerState Clone()
        {
            return new PlayerScriptSkillPowerState
            {
                HumanDamageRate = HumanDamageRate,
                HumanDamageValue = HumanDamageValue,
                MonsterDamageRate = MonsterDamageRate,
                MonsterDamageValue = MonsterDamageValue,
                DefenceRate = DefenceRate,
                DefenceValue = DefenceValue,
                RemainingSeconds = RemainingSeconds,
                SaveOnLogout = SaveOnLogout
            };
        }

        public void Normalize()
        {
            HumanDamageRate = Math.Clamp(HumanDamageRate, short.MinValue, short.MaxValue);
            HumanDamageValue = Math.Clamp(HumanDamageValue, short.MinValue, short.MaxValue);
            MonsterDamageRate = Math.Clamp(MonsterDamageRate, short.MinValue, short.MaxValue);
            MonsterDamageValue = Math.Clamp(MonsterDamageValue, short.MinValue, short.MaxValue);
            DefenceRate = Math.Clamp(DefenceRate, short.MinValue, short.MaxValue);
            DefenceValue = Math.Clamp(DefenceValue, short.MinValue, short.MaxValue);
            if (RemainingSeconds < 0)
            {
                RemainingSeconds = 0;
            }
        }
    }

    public sealed class ScriptCommandEnterContext
    {
        public int NpcId { get; private set; }
        public string NpcName { get; private set; } = string.Empty;
        public string Label { get; private set; } = string.Empty;
        public string Message { get; private set; } = string.Empty;
        public bool Accepted { get; private set; }
        public long Timestamp { get; private set; }

        public void Set(NormNpc npc, string label, string message, bool accepted)
        {
            NpcId = npc?.ObjectId ?? 0;
            NpcName = npc?.m_sCharName ?? string.Empty;
            Label = PlayerScriptCommandState.NormalizeLabel(label);
            Message = message ?? string.Empty;
            Accepted = accepted;
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
    }

    public static class ScriptCommandStateCodec
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions();

        public static PlayerScriptCommandState Decode(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new PlayerScriptCommandState();
            }

            try
            {
                var state = JsonSerializer.Deserialize<PlayerScriptCommandState>(json, JsonOptions) ?? new PlayerScriptCommandState();
                state.Normalize();
                return state;
            }
            catch
            {
                return new PlayerScriptCommandState();
            }
        }

        public static string Encode(PlayerScriptCommandState state)
        {
            if (state == null)
            {
                return string.Empty;
            }

            state.Normalize();
            return JsonSerializer.Serialize(state.CreatePersistenceSnapshot(), JsonOptions);
        }
    }
}
