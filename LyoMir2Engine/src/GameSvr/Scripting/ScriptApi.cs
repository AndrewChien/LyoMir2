using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using SystemModule;

namespace GameSvr.Scripting
{
    public enum ChatType
    {
        System,
        Hint,
        Shout,
        Announcement,
        Say
    }

    public enum MarketPanelType
    {
        Market,
        Consign,
        Auction,
        GameShop
    }

    public enum EconomyCurrency
    {
        Gold,
        GameGold,
        GamePoint,
        GameGird,
        GameDiamond,
        Credit
    }

    public enum ScriptLogLevel
    {
        Trace,
        Debug,
        Info,
        Warning,
        Error,
        Diagnostic
    }

    public enum ItemType
    {
        杂物,
        武器,
        盔甲,
        头盔,
        项链,
        手镯,
        戒指,
        护身符,
        腰带,
        靴子,
        守护石,
        照明物,
        药水,
        矿石,
        肉,
        工艺材料,
        卷轴,
        宝玉神珠,
        坐骑,
        技能书,
        特殊消耗品,
        缰绳,
        铃铛,
        马鞍,
        蝴蝶结,
        面甲,
        坐骑食物,
        鱼钩,
        鱼漂,
        鱼饵,
        探鱼器,
        摇轮,
        鱼,
        任务物品,
        觉醒物品,
        灵物,
        外形物品,
        装饰,
        镶嵌宝石
    }

    public enum ItemBindKind
    {
        Account,
        Character,
        IpAddress
    }

    public enum BuffType
    {
        摩鲁的赤色药剂,
        摩鲁的青色药剂,
        摩鲁的黄色药剂,
        暗影侵袭,
        古代宗师祝福,
        黄金宗师祝福,
        华丽雨光,
        安息之气,
        远古气息,
        内尔族的灵药,
        天灵水,
        玉清水,
        物品掉落提升,
        获取经验提升,
        变形效果
    }

    public enum Stat
    {
        MinDC,
        MaxDC,
        MinMC,
        MaxMC,
        MinSC,
        MaxSC,
        MinAC,
        MaxAC,
        MinMAC,
        MaxMAC,
        HP,
        MP,
        生命值数率,
        法力值数率,
        经验增长数率,
        物品掉落数率,
        幸运,
        敏捷,
        准确,
        中毒恢复,
        神圣
    }

    public sealed class Stats : Dictionary<Stat, int>
    {
        public Dictionary<string, int> Extra { get; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    }

    public sealed class BagItemSnapshot
    {
        public BagItemSnapshot(int makeIndex, ushort itemIndex, string itemName, ushort dura, ushort duraMax)
        {
            MakeIndex = makeIndex;
            ItemIndex = itemIndex;
            ItemName = itemName ?? string.Empty;
            Dura = dura;
            DuraMax = duraMax;
        }

        public int MakeIndex { get; }
        public ushort ItemIndex { get; }
        public string ItemName { get; }
        public ushort Dura { get; }
        public ushort DuraMax { get; }
    }

    public sealed class EquippedItemSnapshot
    {
        public EquippedItemSnapshot(int slot, int makeIndex, ushort itemIndex, string itemName, ushort dura, ushort duraMax)
        {
            Slot = slot;
            MakeIndex = makeIndex;
            ItemIndex = itemIndex;
            ItemName = itemName ?? string.Empty;
            Dura = dura;
            DuraMax = duraMax;
        }

        public int Slot { get; }
        public int MakeIndex { get; }
        public ushort ItemIndex { get; }
        public string ItemName { get; }
        public ushort Dura { get; }
        public ushort DuraMax { get; }
    }

    public sealed class EconomyCostSnapshot
    {
        public EconomyCostSnapshot(EconomyCurrency currency, int baseCost, int discountPercent, int finalCost, string reason)
        {
            Currency = currency;
            CurrencyName = currency.ToString();
            BaseCost = Math.Max(0, baseCost);
            DiscountPercent = Math.Clamp(discountPercent, 0, 100);
            FinalCost = Math.Max(0, finalCost);
            Reason = reason ?? string.Empty;
        }

        public EconomyCurrency Currency { get; }
        public string CurrencyName { get; }
        public int BaseCost { get; }
        public int DiscountPercent { get; }
        public int FinalCost { get; }
        public string Reason { get; }
        public bool IsFree => FinalCost == 0;
    }

    public sealed class EconomyBalanceSnapshot
    {
        public EconomyBalanceSnapshot(
            uint gold,
            int gameGold,
            int gamePoint,
            int gameGird,
            int gameDiamond,
            uint credit,
            int level,
            int exp,
            int maxExp,
            int expRatePercent,
            int expRateRemainingSeconds,
            int dropRatePercent,
            int dropRateRemainingSeconds)
        {
            Gold = gold;
            GameGold = Math.Max(0, gameGold);
            GamePoint = Math.Max(0, gamePoint);
            GameGird = Math.Max(0, gameGird);
            GameDiamond = Math.Max(0, gameDiamond);
            Credit = credit;
            Level = Math.Max(0, level);
            Exp = Math.Max(0, exp);
            MaxExp = Math.Max(0, maxExp);
            ExpRatePercent = Math.Max(0, expRatePercent);
            ExpRateRemainingSeconds = Math.Max(0, expRateRemainingSeconds);
            DropRatePercent = Math.Max(0, dropRatePercent);
            DropRateRemainingSeconds = Math.Max(0, dropRateRemainingSeconds);
        }

        public uint Gold { get; }
        public int GameGold { get; }
        public int GamePoint { get; }
        public int GameGird { get; }
        public int GameDiamond { get; }
        public uint Credit { get; }
        public int Level { get; }
        public int Exp { get; }
        public int MaxExp { get; }
        public int ExpRatePercent { get; }
        public int ExpRateRemainingSeconds { get; }
        public int DropRatePercent { get; }
        public int DropRateRemainingSeconds { get; }
    }

    public sealed class ScriptTraceSnapshot
    {
        public ScriptTraceSnapshot(bool enabled, DateTime startedUtc, int maxEntries, IReadOnlyList<string> entries)
        {
            Enabled = enabled;
            StartedUtc = startedUtc;
            MaxEntries = Math.Max(0, maxEntries);
            Entries = entries?.ToArray() ?? Array.Empty<string>();
        }

        public bool Enabled { get; }
        public DateTime StartedUtc { get; }
        public int MaxEntries { get; }
        public IReadOnlyList<string> Entries { get; }
        public int EntryCount => Entries.Count;
    }

    public sealed class ScriptDiagnosticsSnapshot
    {
        public ScriptDiagnosticsSnapshot(
            bool enabled,
            long version,
            DateTime? lastSuccessUtc,
            DateTime? lastFailureUtc,
            string lastError,
            int scriptFileCount,
            int registeredHandlerCount,
            IReadOnlyList<ScriptDiagnostic> diagnostics)
        {
            Enabled = enabled;
            Version = version;
            LastSuccessUtc = lastSuccessUtc;
            LastFailureUtc = lastFailureUtc;
            LastError = lastError ?? string.Empty;
            ScriptFileCount = Math.Max(0, scriptFileCount);
            RegisteredHandlerCount = Math.Max(0, registeredHandlerCount);
            Diagnostics = diagnostics?.ToArray() ?? Array.Empty<ScriptDiagnostic>();
        }

        public bool Enabled { get; }
        public long Version { get; }
        public DateTime? LastSuccessUtc { get; }
        public DateTime? LastFailureUtc { get; }
        public string LastError { get; }
        public int ScriptFileCount { get; }
        public int RegisteredHandlerCount { get; }
        public IReadOnlyList<ScriptDiagnostic> Diagnostics { get; }
        public int DiagnosticCount => Diagnostics.Count;
    }

    public sealed class ScriptErrorThrottleSnapshot
    {
        public ScriptErrorThrottleSnapshot(
            string key,
            DateTime windowStartedUtc,
            int windowSeconds,
            int maxCount,
            int attemptCount,
            int loggedCount,
            int suppressedCount)
        {
            Key = key ?? string.Empty;
            WindowStartedUtc = windowStartedUtc;
            WindowSeconds = Math.Max(0, windowSeconds);
            MaxCount = Math.Max(0, maxCount);
            AttemptCount = Math.Max(0, attemptCount);
            LoggedCount = Math.Max(0, loggedCount);
            SuppressedCount = Math.Max(0, suppressedCount);
        }

        public string Key { get; }
        public DateTime WindowStartedUtc { get; }
        public int WindowSeconds { get; }
        public int MaxCount { get; }
        public int AttemptCount { get; }
        public int LoggedCount { get; }
        public int SuppressedCount { get; }
        public int RemainingSeconds => WindowSeconds <= 0
            ? 0
            : Math.Max(0, (int)Math.Ceiling((WindowStartedUtc.AddSeconds(WindowSeconds) - DateTime.UtcNow).TotalSeconds));
        public bool IsThrottled => SuppressedCount > 0 || (MaxCount > 0 && LoggedCount >= MaxCount);
    }

    public sealed class QuestObjectiveProgressSnapshot
    {
        public QuestObjectiveProgressSnapshot(string kind, string key, string name, int current, int target, string message)
        {
            Kind = kind ?? string.Empty;
            Key = key ?? string.Empty;
            Name = name ?? string.Empty;
            Current = Math.Max(0, current);
            Target = Math.Max(0, target);
            Message = message ?? string.Empty;
        }

        public string Kind { get; }
        public string Key { get; }
        public string Name { get; }
        public int Current { get; }
        public int Target { get; }
        public string Message { get; }
        public bool Completed => Target <= 0 || Current >= Target;
    }

    public sealed class QuestRewardSnapshot
    {
        public QuestRewardSnapshot(
            uint gold,
            uint exp,
            uint credit,
            IReadOnlyList<QuestItemRewardDefinition> fixedRewards,
            IReadOnlyList<QuestItemRewardDefinition> selectRewards)
        {
            Gold = gold;
            Exp = exp;
            Credit = credit;
            FixedRewards = fixedRewards?.ToArray() ?? Array.Empty<QuestItemRewardDefinition>();
            SelectRewards = selectRewards?.ToArray() ?? Array.Empty<QuestItemRewardDefinition>();
        }

        public uint Gold { get; }
        public uint Exp { get; }
        public uint Credit { get; }
        public IReadOnlyList<QuestItemRewardDefinition> FixedRewards { get; }
        public IReadOnlyList<QuestItemRewardDefinition> SelectRewards { get; }
        public bool HasRewards => Gold > 0 || Exp > 0 || Credit > 0 || FixedRewards.Count > 0 || SelectRewards.Count > 0;
    }

    public sealed class QuestStatusSnapshot
    {
        public QuestStatusSnapshot(
            int questIndex,
            string key,
            bool definitionFound,
            bool active,
            bool completed,
            int progress,
            int targetProgress,
            IReadOnlyList<QuestObjectiveProgressSnapshot> objectives,
            QuestRewardSnapshot rewards,
            IReadOnlyList<string> description,
            IReadOnlyList<string> taskDescription,
            IReadOnlyList<string> returnDescription,
            IReadOnlyList<string> completionDescription)
        {
            QuestIndex = questIndex;
            Key = key ?? string.Empty;
            DefinitionFound = definitionFound;
            Active = active;
            Completed = completed;
            Progress = Math.Max(0, progress);
            TargetProgress = Math.Max(0, targetProgress);
            Objectives = objectives?.ToArray() ?? Array.Empty<QuestObjectiveProgressSnapshot>();
            Rewards = rewards ?? new QuestRewardSnapshot(0, 0, 0, null, null);
            Description = description?.ToArray() ?? Array.Empty<string>();
            TaskDescription = taskDescription?.ToArray() ?? Array.Empty<string>();
            ReturnDescription = returnDescription?.ToArray() ?? Array.Empty<string>();
            CompletionDescription = completionDescription?.ToArray() ?? Array.Empty<string>();
        }

        public int QuestIndex { get; }
        public string Key { get; }
        public bool DefinitionFound { get; }
        public bool Active { get; }
        public bool Completed { get; }
        public int Progress { get; }
        public int TargetProgress { get; }
        public IReadOnlyList<QuestObjectiveProgressSnapshot> Objectives { get; }
        public QuestRewardSnapshot Rewards { get; }
        public IReadOnlyList<string> Description { get; }
        public IReadOnlyList<string> TaskDescription { get; }
        public IReadOnlyList<string> ReturnDescription { get; }
        public IReadOnlyList<string> CompletionDescription { get; }
        public bool ReadyToFinish => Active && !Completed && (TargetProgress <= 0 || Progress >= TargetProgress);
    }

    public sealed class Buff
    {
        public Buff(string name, DateTime? expiresUtc, Stats stats)
        {
            Name = name ?? string.Empty;
            ExpiresUtc = expiresUtc;
            Stats = stats ?? new Stats();
        }

        public string Name { get; }
        public DateTime? ExpiresUtc { get; }
        public Stats Stats { get; }
    }

    public sealed class MonsterSnapshot
    {
        public MonsterSnapshot(TBaseObject monster)
        {
            ObjectId = monster?.ObjectId ?? 0;
            Name = monster?.m_sCharName ?? string.Empty;
            RaceServer = monster?.m_btRaceServer ?? 0;
            RaceImage = monster?.m_btRaceImg ?? 0;
            Level = monster?.m_Abil?.Level ?? 0;
            Hp = monster?.m_WAbil?.HP ?? monster?.m_Abil?.HP ?? 0;
            MaxHp = monster?.m_WAbil?.MaxHP ?? monster?.m_Abil?.MaxHP ?? 0;
            Mp = monster?.m_WAbil?.MP ?? monster?.m_Abil?.MP ?? 0;
            MaxMp = monster?.m_WAbil?.MaxMP ?? monster?.m_Abil?.MaxMP ?? 0;
            MapName = monster?.m_sMapName ?? monster?.m_PEnvir?.sMapName ?? string.Empty;
            X = monster?.m_nCurrX ?? 0;
            Y = monster?.m_nCurrY ?? 0;
            IsDead = monster?.m_boDeath ?? false;
            IsGhost = monster?.m_boGhost ?? false;
            IsPet = monster?.m_Master != null;
            MasterName = monster?.m_Master?.m_sCharName ?? string.Empty;
            TargetName = monster?.m_TargetCret?.m_sCharName ?? string.Empty;
            LastHitterName = monster?.m_LastHiter?.m_sCharName ?? string.Empty;
            ExpHitterName = monster?.m_ExpHitter?.m_sCharName ?? string.Empty;
            NoDropItem = monster?.m_boNoDropItem ?? false;
            NoDropUseItem = monster?.m_boNoDropUseItem ?? false;
            IsMission = monster?.m_boMission ?? false;
            MissionX = monster?.m_nMissionX ?? 0;
            MissionY = monster?.m_nMissionY ?? 0;
        }

        public int ObjectId { get; }
        public string Name { get; }
        public int RaceServer { get; }
        public int RaceImage { get; }
        public int Level { get; }
        public int Hp { get; }
        public int MaxHp { get; }
        public int Mp { get; }
        public int MaxMp { get; }
        public string MapName { get; }
        public int X { get; }
        public int Y { get; }
        public bool IsDead { get; }
        public bool IsGhost { get; }
        public bool IsPet { get; }
        public string MasterName { get; }
        public string TargetName { get; }
        public string LastHitterName { get; }
        public string ExpHitterName { get; }
        public bool NoDropItem { get; }
        public bool NoDropUseItem { get; }
        public bool IsMission { get; }
        public int MissionX { get; }
        public int MissionY { get; }
    }

    public sealed class MonsterDropContext
    {
        public MonsterDropContext(TBaseObject monster, TBaseObject dropOwner)
        {
            Monster = monster;
            DropOwner = dropOwner;
            OwnerPlayer = dropOwner as TPlayObject ?? dropOwner?.m_Master as TPlayObject ?? monster?.m_Master as TPlayObject;
            MonsterName = monster?.m_sCharName ?? string.Empty;
            DropOwnerName = dropOwner?.m_sCharName ?? string.Empty;
            OwnerPlayerName = OwnerPlayer?.m_sCharName ?? string.Empty;
            MapName = monster?.m_sMapName ?? monster?.m_PEnvir?.sMapName ?? string.Empty;
            X = monster?.m_nCurrX ?? 0;
            Y = monster?.m_nCurrY ?? 0;
        }

        public TBaseObject Monster { get; }
        public TBaseObject DropOwner { get; }
        public TPlayObject OwnerPlayer { get; }
        public string MonsterName { get; }
        public string DropOwnerName { get; }
        public string OwnerPlayerName { get; }
        public string MapName { get; }
        public int X { get; }
        public int Y { get; }
    }

    public sealed class ScriptApi
    {
        [ThreadStatic]
        private static List<TBaseObject> _mapMessageSpatialPlayers;

        [ThreadStatic]
        private static bool _mapMessageSpatialPlayersInUse;

        private static readonly ConcurrentDictionary<string, SystemModule.Common.BoundedSerialExecutor> FileExecutors = new ConcurrentDictionary<string, SystemModule.Common.BoundedSerialExecutor>(StringComparer.OrdinalIgnoreCase);
        private static readonly ConcurrentDictionary<string, byte> UnsupportedLogged = new ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase);
        private static readonly ConcurrentDictionary<string, DateTime> GlobalTimers = new ConcurrentDictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        private static readonly ConcurrentDictionary<string, ErrorThrottleState> ErrorThrottles = new ConcurrentDictionary<string, ErrorThrottleState>(StringComparer.OrdinalIgnoreCase);
        private static readonly object NameListGate = new object();
        private static readonly SystemModule.Common.BoundedSerialExecutor ValueTableExecutor = new SystemModule.Common.BoundedSerialExecutor(128);
        private const int MaxEconomyRatePercent = 1000000;
        private const string ExpRateExplicitVarKey = "__economy:exp-rate-explicit";
        private const string DropRatePercentVarKey = "__economy:drop-rate-percent";
        private const string DropRateExpiresVarKey = "__economy:drop-rate-expires";
        private const string StallLookVarKey = "__stall:look";
        private const string StallLookOriginalDressEffectVarKey = "__stall:original-dress-effect";

        private sealed class ErrorThrottleState
        {
            public DateTime WindowStartedUtc;
            public int WindowSeconds;
            public int MaxCount;
            public int AttemptCount;
            public int LoggedCount;
            public int SuppressedCount;
        }

        public bool Log(string message) => Log(message, ScriptLogLevel.Info);

        public bool Log(string message, ScriptLogLevel level, string key = null)
        {
            return Guard(nameof(Log), false, () => WriteScriptLog(level, null, key, message));
        }

        public bool Log(TPlayObject player, string message, ScriptLogLevel level = ScriptLogLevel.Info, string key = null)
        {
            return Guard(nameof(Log), false, () => WriteScriptLog(level, player, key, message));
        }

        public bool Debug(string message, string key = null) => Log(message, ScriptLogLevel.Debug, key);
        public bool Diagnostic(string message, string key = null) => Log(message, ScriptLogLevel.Diagnostic, key);
        public bool Warn(string message, string key = null) => Log(message, ScriptLogLevel.Warning, key);
        public bool Error(string message, string key = null) => Log(message, ScriptLogLevel.Error, key);

        public bool Debug(TPlayObject player, string message, string key = null) => Log(player, message, ScriptLogLevel.Debug, key);
        public bool Diagnostic(TPlayObject player, string message, string key = null) => Log(player, message, ScriptLogLevel.Diagnostic, key);
        public bool Warn(TPlayObject player, string message, string key = null) => Log(player, message, ScriptLogLevel.Warning, key);
        public bool Error(TPlayObject player, string message, string key = null) => Log(player, message, ScriptLogLevel.Error, key);

        public bool LogException(Exception exception, string key = null)
        {
            return LogException(null, exception, key);
        }

        public bool LogException(TPlayObject player, Exception exception, string key = null)
        {
            return Guard(nameof(LogException), false, () =>
            {
                if (exception == null)
                {
                    return false;
                }

                return WriteScriptLog(ScriptLogLevel.Error, player, key, exception.ToString());
            });
        }

        public bool StartScriptTrace(TPlayObject player, int maxEntries = 500)
        {
            return Guard(nameof(StartScriptTrace), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                ScriptTrace.Start(player, maxEntries);
                return ScriptTrace.IsEnabled(player);
            });
        }

        public bool IsScriptTraceEnabled(TPlayObject player) => ScriptTrace.IsEnabled(player);

        public bool TraceLog(TPlayObject player, string message)
        {
            return Guard(nameof(TraceLog), false, () => ScriptTrace.Record(player, "[Script] " + (message ?? string.Empty)));
        }

        public ScriptTraceSnapshot GetScriptTrace(TPlayObject player)
        {
            return Guard(nameof(GetScriptTrace), (ScriptTraceSnapshot)null, () => ScriptTrace.GetSnapshot(player));
        }

        public IReadOnlyList<string> GetScriptTraceEntries(TPlayObject player)
        {
            return GetScriptTrace(player)?.Entries ?? Array.Empty<string>();
        }

        public bool StopScriptTrace(TPlayObject player)
        {
            return Guard(nameof(StopScriptTrace), false, () => ScriptTrace.Stop(player, out _));
        }

        public bool StopAndDumpScriptTrace(TPlayObject player, out string filePath, out int entryCount, out string error)
        {
            return ScriptTrace.StopAndDump(player, out filePath, out entryCount, out error);
        }

        public ScriptDiagnosticsSnapshot GetScriptDiagnosticsSnapshot()
        {
            return Guard(nameof(GetScriptDiagnosticsSnapshot), (ScriptDiagnosticsSnapshot)null, () =>
            {
                var manager = M2Share.CSharpScriptManager;
                return new ScriptDiagnosticsSnapshot(
                    manager?.Enabled ?? false,
                    manager?.Version ?? 0,
                    manager?.LastSuccessUtc,
                    manager?.LastFailureUtc,
                    manager?.LastError ?? string.Empty,
                    manager?.LastScriptFileCount ?? 0,
                    manager?.LastRegisteredHandlerCount ?? 0,
                    manager?.LastDiagnostics ?? Array.Empty<ScriptDiagnostic>());
            });
        }

        public IReadOnlyList<ScriptDiagnostic> GetScriptDiagnostics()
        {
            return GetScriptDiagnosticsSnapshot()?.Diagnostics ?? Array.Empty<ScriptDiagnostic>();
        }

        public IReadOnlyList<ScriptDiagnostic> GetScriptDiagnostics(string severity)
        {
            return Guard(nameof(GetScriptDiagnostics), Array.Empty<ScriptDiagnostic>(), () =>
            {
                var diagnostics = GetScriptDiagnostics();
                if (string.IsNullOrWhiteSpace(severity))
                {
                    return diagnostics;
                }

                return diagnostics
                    .Where(diagnostic => string.Equals(diagnostic.Severity, severity.Trim(), StringComparison.OrdinalIgnoreCase))
                    .ToArray();
            });
        }

        public string GetScriptLastError()
        {
            return GetScriptDiagnosticsSnapshot()?.LastError ?? string.Empty;
        }

        public bool HasScriptDiagnostics(string severity = null)
        {
            return string.IsNullOrWhiteSpace(severity)
                ? GetScriptDiagnostics().Count > 0
                : GetScriptDiagnostics(severity).Count > 0;
        }

        public bool ShouldLogError(string key, int windowSeconds = 60, int maxCount = 1)
        {
            return Guard(nameof(ShouldLogError), false, () => TryConsumeErrorThrottle(key, windowSeconds, maxCount));
        }

        public bool LogThrottledError(string key, string message, int windowSeconds = 60, int maxCount = 1)
        {
            return LogThrottledError(null, key, message, windowSeconds, maxCount);
        }

        public bool LogThrottledError(TPlayObject player, string key, string message, int windowSeconds = 60, int maxCount = 1)
        {
            return Guard(nameof(LogThrottledError), false, () =>
            {
                if (!TryConsumeErrorThrottle(key, windowSeconds, maxCount))
                {
                    return false;
                }

                return WriteScriptLog(ScriptLogLevel.Error, player, key, message);
            });
        }

        public ScriptErrorThrottleSnapshot GetErrorThrottle(string key)
        {
            return Guard(nameof(GetErrorThrottle), (ScriptErrorThrottleSnapshot)null, () => GetErrorThrottleSnapshotCore(key));
        }

        public bool ResetErrorThrottle(string key)
        {
            return Guard(nameof(ResetErrorThrottle), false, () =>
            {
                var normalizedKey = NormalizeThrottleKey(key);
                return !string.IsNullOrWhiteSpace(normalizedKey) && ErrorThrottles.TryRemove(normalizedKey, out _);
            });
        }

        public int ClearErrorThrottles()
        {
            return Guard(nameof(ClearErrorThrottles), 0, () =>
            {
                var count = ErrorThrottles.Count;
                ErrorThrottles.Clear();
                return count;
            });
        }

        public bool LocalMessage(TBaseObject player, string message, ChatType type = ChatType.System)
        {
            return Guard(nameof(LocalMessage), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                if (string.IsNullOrWhiteSpace(message))
                {
                    return true;
                }

                player.SysMsg(message, ToMsgColor(type), ToMsgType(type));
                Trace(player as TPlayObject, "MESSAGE " + TruncForTrace(message));
                return true;
            });
        }

        public bool LocalMessage(TBaseObject player, string message, MsgType type)
        {
            return Guard(nameof(LocalMessage), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                if (string.IsNullOrWhiteSpace(message))
                {
                    return true;
                }

                player.SysMsg(message, MsgColor.Green, type);
                Trace(player as TPlayObject, "MESSAGE " + TruncForTrace(message));
                return true;
            });
        }

        public bool Hint(TBaseObject player, string message) => LocalMessage(player, message, ChatType.Hint);

        public bool MessageBox(TPlayObject player, string message)
        {
            return Guard(nameof(MessageBox), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                player.SendMsg(player.m_NPC ?? player, Grobal2.RM_MENU_OK, 0, player.ObjectId, 0, 0, message ?? string.Empty);
                Trace(player, "MESSAGEBOX " + TruncForTrace(message));
                return true;
            });
        }

        public bool LocalMessage(TBaseObject player, string message, MsgColor color, MsgType type = MsgType.Hint)
        {
            return Guard(nameof(LocalMessage), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                if (string.IsNullOrWhiteSpace(message))
                {
                    return true;
                }

                player.SysMsg(message, color, type);
                Trace(player as TPlayObject, "MESSAGE " + TruncForTrace(message));
                return true;
            });
        }

        public bool Kick(TPlayObject player)
        {
            return Guard(nameof(Kick), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                player.RecordKickOffline();
                player.m_boKickFlag = true;
                player.m_boEmergencyClose = true;
                Trace(player, "KICK");
                return true;
            });
        }

        public bool SetAutoGetExp(TPlayObject player, int seconds, int point, bool safeZoneOnly, string mapName = "")
        {
            return Guard(nameof(SetAutoGetExp), false, () =>
            {
                if (player == null || seconds <= 0 || point <= 0)
                {
                    return false;
                }

                Envirnoment envir = null;
                mapName = mapName?.Trim() ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(mapName) && mapName != "*")
                {
                    envir = M2Share.MapManager?.FindMap(mapName);
                    if (envir == null)
                    {
                        return false;
                    }
                }

                player.m_boAutoGetExpInSafeZone = safeZoneOnly;
                player.m_AutoGetExpEnvir = envir;
                player.m_nAutoGetExpTime = (int)Math.Min(int.MaxValue, (long)seconds * 1000L);
                player.m_nAutoGetExpPoint = point;
                player.m_boAutoGetExpToBead = false;
                player.m_nAutoGetExpBeadRemainder = 0;
                Trace(player, "SETAUTOGETEXP seconds=" + seconds + " point=" + point + " safeZoneOnly=" + safeZoneOnly + " map=" + (mapName ?? string.Empty));
                return true;
            });
        }

        public bool EnableOfflineAutoExp(TPlayObject player, int seconds = 5, int point = 500, int kickMinutes = 21600)
        {
            return Guard(nameof(EnableOfflineAutoExp), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                seconds = seconds <= 0 ? 5 : seconds;
                point = point <= 0 ? 500 : point;
                kickMinutes = kickMinutes <= 0 ? 21600 : kickMinutes;

                var message = "系统已经为你开启了脱机泡点功能，你现在可以下线了……";
                player.m_DefMsg = Grobal2.MakeDefaultMsg(
                    Grobal2.SM_SYSMESSAGE,
                    player.ObjectId,
                    HUtil32.MakeWord(M2Share.g_Config.btCustMsgFColor, M2Share.g_Config.btCustMsgBColor),
                    0,
                    1);
                player.SendSocket(player.m_DefMsg, EDcode.EncodeString(message));

                player.m_boAutoGetExpInSafeZone = true;
                player.m_AutoGetExpEnvir = player.m_PEnvir;
                player.m_nAutoGetExpTime = (int)Math.Min(int.MaxValue, (long)seconds * 1000L);
                player.m_nAutoGetExpPoint = point;
                player.m_boAutoGetExpToBead = false;
                player.m_nAutoGetExpBeadRemainder = 0;
                player.m_boOffLineFlag = true;

                var kickDelay = Math.Min(int.MaxValue, (long)kickMinutes * 60_000L);
                player.m_dwKickOffLineTick = HUtil32.GetTickCount() + (int)kickDelay;
                player.m_boSoftClose = false;
                player.m_boEmergencyClose = false;
                player.m_boKickFlag = false;

                IdSrvClient.Instance.SendHumanLogOutMsgA(player.m_sUserID, player.m_nSessionID);
                player.SendDefMessage(Grobal2.SM_OUTOFCONNECTION, 0, 0, 0, 0, string.Empty);
                Trace(player, "OFFLINE seconds=" + seconds + " point=" + point + " kickMinutes=" + kickMinutes);
                return true;
            });
        }

        public bool Kill(TPlayObject player, int mode = 0)
        {
            return Guard(nameof(Kill), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                switch (mode)
                {
                    case 1:
                        player.m_boNoItem = true;
                        player.Die();
                        break;
                    case 2:
                        player.SetLastHiter(player.m_NPC ?? player);
                        player.Die();
                        break;
                    case 3:
                        player.m_boNoItem = true;
                        player.SetLastHiter(player.m_NPC ?? player);
                        player.Die();
                        break;
                    default:
                        player.Die();
                        break;
                }

                Trace(player, "KILL " + mode);
                return true;
            });
        }

        public bool GlobalMessage(string message, ChatType type = ChatType.System)
        {
            return Guard(nameof(GlobalMessage), false, () =>
            {
                if (string.IsNullOrWhiteSpace(message))
                {
                    return true;
                }

                foreach (var player in M2Share.UserEngine?.PlayObjects ?? Enumerable.Empty<TPlayObject>())
                {
                    player?.SysMsg(message, ToMsgColor(type), ToMsgType(type));
                }

                return true;
            });
        }

        public bool ClearDisableSendMsg(TPlayObject player)
        {
            return Guard(nameof(ClearDisableSendMsg), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                player.m_boFilterSendMsg = false;
                M2Share.RemoveDisableSendMsgList(player.m_sCharName);
                return true;
            });
        }

        public int GetJob(TBaseObject player)
        {
            return Guard(nameof(GetJob), -1, () => player == null ? -1 : player.m_btJob);
        }

        public bool CheckJob(TBaseObject player, string jobName)
        {
            var job = ParseJob(jobName);
            return job >= 0 && GetJob(player) == job;
        }

        public PlayGender GetGender(TBaseObject player)
        {
            return Guard(nameof(GetGender), PlayGender.Man, () => player == null ? PlayGender.Man : player.m_btGender);
        }

        public string GetGenderName(TBaseObject player)
        {
            return GetGender(player) == PlayGender.WoMan ? "女" : "男";
        }

        public bool CheckGender(TBaseObject player, PlayGender gender)
        {
            return player != null && GetGender(player) == gender;
        }

        public bool CheckGender(TBaseObject player, string genderName)
        {
            return TryParseGender(genderName, out var gender) && CheckGender(player, gender);
        }

        public bool SetGender(TBaseObject player, PlayGender gender)
        {
            return Guard(nameof(SetGender), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                player.m_btGender = gender;
                NotifyFeatureChanged(player);
                return true;
            });
        }

        public bool GlobalMessage(string message, MsgColor color, MsgType type)
        {
            return Guard(nameof(GlobalMessage), false, () =>
            {
                if (string.IsNullOrWhiteSpace(message))
                {
                    return true;
                }

                foreach (var player in M2Share.UserEngine?.PlayObjects ?? Enumerable.Empty<TPlayObject>())
                {
                    player?.SysMsg(message, color, type);
                }

                return true;
            });
        }

        public bool SendScrollMessage(string message, int frontColor = 251, int backColor = 0)
        {
            return Guard(nameof(SendScrollMessage), false, () =>
            {
                if (string.IsNullOrWhiteSpace(message))
                {
                    return true;
                }

                foreach (var player in M2Share.UserEngine?.PlayObjects ?? Enumerable.Empty<TPlayObject>())
                {
                    player?.SendMsg(player, Grobal2.RM_MOVEMESSAGE, 0, frontColor, backColor, 0, message);
                }

                return true;
            });
        }

        public bool ScriptSendMessage(string message, int channel, int frontColor = 0, int backColor = 0)
        {
            return Guard(nameof(ScriptSendMessage), false, () =>
            {
                if (string.IsNullOrWhiteSpace(message))
                {
                    return true;
                }

                switch (channel)
                {
                    case 0:
                        M2Share.UserEngine?.SendBroadCastMsg(message, MsgType.System);
                        break;
                    case 1:
                        M2Share.UserEngine?.SendBroadCastMsg("(*) " + message, MsgType.System);
                        break;
                    default:
                        return false;
                }

                return true;
            });
        }

        public bool Announcement(string message) => GlobalMessage(message, ChatType.Announcement);

        public TPlayObject FindOnlinePlayer(string playerName)
        {
            return Guard(nameof(FindOnlinePlayer), (TPlayObject)null, () =>
            {
                if (string.IsNullOrWhiteSpace(playerName))
                {
                    return null;
                }

                var normalizedName = playerName.Trim();
                var playObject = M2Share.UserEngine?.GetPlayObject(normalizedName);
                if (playObject != null)
                {
                    return playObject;
                }

                return M2Share.UserEngine?.PlayObjects?.FirstOrDefault(player =>
                    player != null
                    && string.Equals(player.m_sCharName, normalizedName, StringComparison.OrdinalIgnoreCase));
            });
        }

        public bool IsOnlinePlayer(string playerName)
        {
            return FindOnlinePlayer(playerName) != null;
        }

        public bool IsAdmin(TPlayObject player, byte minPermission = 6)
        {
            return Guard(nameof(IsAdmin), false, () => player != null && player.m_btPermission >= minPermission);
        }

        public byte GetPermission(TPlayObject player)
        {
            return Guard(nameof(GetPermission), (byte)0, () => player == null ? (byte)0 : player.m_btPermission);
        }

        public bool CheckPermission(TPlayObject player, string op, byte permission)
        {
            return player != null && Compare(op, GetPermission(player), permission);
        }

        public string GetMapName(TBaseObject player)
        {
            return Guard(nameof(GetMapName), string.Empty, () => player?.m_sMapName ?? string.Empty);
        }

        public bool IsDupMode(TBaseObject player)
        {
            return Guard(nameof(IsDupMode), false, () =>
            {
                return player?.m_PEnvir != null
                    && player.m_PEnvir.GetXYObjCount(player.m_nCurrX, player.m_nCurrY) >= 2;
            });
        }

        public bool AddDenyCharName(string playerName, bool persistent)
        {
            return Guard(nameof(AddDenyCharName), false, () =>
            {
                return M2Share.AddDenyChrNameList(playerName, persistent);
            });
        }

        public bool RemoveDenyCharName(string playerName)
        {
            return Guard(nameof(RemoveDenyCharName), false, () =>
            {
                return M2Share.RemoveDenyChrNameList(playerName);
            });
        }

        public bool NpcSay(TPlayObject player, NpcPageCall call, string message)
        {
            return Guard(nameof(NpcSay), false, () =>
            {
                if (string.IsNullOrWhiteSpace(message))
                {
                    return true;
                }

                var npc = ResolveNpc(player, call);
                if (npc == null)
                {
                    return false;
                }

                npc.SendRefMsg(Grobal2.RM_HEAR, 0, npc.GetHearMsgFColor(), npc.GetHearMsgBColor(), 0, M2Share.FilterShowName(npc.m_sCharName) + ':' + message);
                return true;
            });
        }

        public bool OpenBrowser(TPlayObject player, string url)
        {
            return Guard(nameof(OpenBrowser), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                if (string.IsNullOrWhiteSpace(url))
                {
                    return true;
                }

                player.SendDefMessage(Grobal2.SM_OPENBROWSER, 0, 0, 0, 0, url);
                Trace(player, "OPENBROWSER " + TruncForTrace(url));
                return true;
            });
        }

        public int GetBagFreeSlotCount(TBaseObject player)
        {
            return Guard(nameof(GetBagFreeSlotCount), 0, () =>
            {
                if (player == null || player.m_ItemList == null)
                {
                    return 0;
                }

                return Math.Max(0, Grobal2.MAXBAGITEM - player.m_ItemList.Count);
            });
        }

        public bool CheckBagSpace(TBaseObject player, string itemName, int count = 1)
        {
            return Guard(nameof(CheckBagSpace), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                if (count <= 0)
                {
                    return true;
                }

                var stdItem = M2Share.UserEngine?.GetStdItem(itemName);
                if (stdItem == null)
                {
                    return false;
                }

                return GetBagFreeSlotCount(player) >= count
                    && (player as TPlayObject)?.IsAddWeightAvailable(stdItem.Weight * count) != false;
            });
        }

        public bool CheckBagSpace(TBaseObject player, int itemIndex, int count = 1)
        {
            return Guard(nameof(CheckBagSpace), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                if (count <= 0)
                {
                    return true;
                }

                var stdItem = M2Share.UserEngine?.GetStdItem(itemIndex);
                if (stdItem == null)
                {
                    return false;
                }

                return GetBagFreeSlotCount(player) >= count
                    && (player as TPlayObject)?.IsAddWeightAvailable(stdItem.Weight * count) != false;
            });
        }

        public bool GiveItem(TBaseObject player, string itemName, int count = 1)
        {
            return Guard(nameof(GiveItem), false, () =>
            {
                if (player == null || string.IsNullOrWhiteSpace(itemName))
                {
                    return false;
                }

                if (count <= 0)
                {
                    return true;
                }

                var stdItem = M2Share.UserEngine?.GetStdItem(itemName);
                if (stdItem == null)
                {
                    return false;
                }

                var given = 0;
                for (var i = 0; i < count; i++)
                {
                    TUserItem userItem = null;
                    if (M2Share.UserEngine?.CopyToUserItemFromName(itemName, ref userItem) != true || userItem == null)
                    {
                        break;
                    }

                    if (player.AddItemToBag(userItem))
                    {
                        SafeSendAddItem(player as TPlayObject, userItem);
                    }
                    else if (player is TPlayObject playObject)
                    {
                        if (!playObject.DropItemDown(userItem, 3, false, null, player))
                        {
                            break;
                        }
                    }
                    else
                    {
                        break;
                    }

                    given++;
                }

                Trace(player as TPlayObject, "GIVEITEM " + itemName + " x" + count + " -> " + given);
                return given == count;
            });
        }

        public bool GiveItem(TBaseObject player, int itemIndex, int count = 1)
        {
            return Guard(nameof(GiveItem), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                if (count <= 0)
                {
                    return true;
                }

                var stdItem = M2Share.UserEngine?.GetStdItem(itemIndex);
                if (stdItem == null)
                {
                    return false;
                }

                var given = 0;
                for (var i = 0; i < count; i++)
                {
                    var userItem = CreateUserItem(itemIndex, stdItem);
                    if (player.AddItemToBag(userItem))
                    {
                        SafeSendAddItem(player as TPlayObject, userItem);
                    }
                    else if (player is TPlayObject playObject)
                    {
                        if (!playObject.DropItemDown(userItem, 3, false, null, player))
                        {
                            break;
                        }
                    }
                    else
                    {
                        break;
                    }

                    given++;
                }

                Trace(player as TPlayObject, "GIVEITEM " + stdItem.Name + " x" + count + " -> " + given);
                return given == count;
            });
        }

        public bool TakeOnItem(TPlayObject player, string itemName, int slot)
        {
            return Guard(nameof(TakeOnItem), false, () =>
            {
                if (player == null || string.IsNullOrWhiteSpace(itemName))
                {
                    return false;
                }

                var handled = player.ScriptTakeOnItem(itemName, slot);
                Trace(player, "TAKEON " + itemName + " slot=" + slot + " -> " + handled);
                return handled;
            });
        }

        public bool HasItem(TBaseObject player, string itemName, int count = 1, ushort? minDura = null)
        {
            return Guard(nameof(HasItem), false, () =>
            {
                if (player == null || count < 0)
                {
                    return false;
                }

                if (count == 0)
                {
                    return true;
                }

                return CountItems(player, itemName, minDura) >= count;
            });
        }

        public bool HasItem(TBaseObject player, int itemIndex, int count = 1, ushort? minDura = null)
        {
            return Guard(nameof(HasItem), false, () =>
            {
                if (player == null || count < 0)
                {
                    return false;
                }

                if (count == 0)
                {
                    return true;
                }

                return CountItems(player, itemIndex, minDura) >= count;
            });
        }

        public bool HasBagItemStandardBindFlag(TBaseObject player, string itemName, int bindFlag, ushort? minDura = null)
        {
            return Guard(nameof(HasBagItemStandardBindFlag), false, () =>
            {
                if (player?.m_ItemList == null || string.IsNullOrWhiteSpace(itemName) || bindFlag == 0)
                {
                    return false;
                }

                foreach (var item in player.m_ItemList)
                {
                    if (ItemNameEquals(item, itemName)
                        && DuraMatches(item, minDura)
                        && TPlayObject.HasStandardItemBindFlag(item, bindFlag))
                    {
                        return true;
                    }
                }

                return false;
            });
        }

        public bool HasEquippedItemStandardBindFlag(TPlayObject player, int slot, int bindFlag)
        {
            return Guard(nameof(HasEquippedItemStandardBindFlag), false, () =>
            {
                var item = GetEquippedItem(player, slot);
                return item != null && TPlayObject.HasStandardItemBindFlag(item, bindFlag);
            });
        }

        public bool CheckItemDuraEvaluation(TBaseObject player, string itemName, int minEvaluation)
        {
            return Guard(nameof(CheckItemDuraEvaluation), false, () =>
            {
                if (player?.m_ItemList == null || string.IsNullOrWhiteSpace(itemName) || minEvaluation < 0)
                {
                    return false;
                }

                var count = 0;
                var totalDura = 0L;
                foreach (var item in player.m_ItemList)
                {
                    if (!ItemNameEquals(item, itemName))
                    {
                        continue;
                    }

                    count++;
                    totalDura += item.Dura;
                }

                return count > 0 && HUtil32.Round(totalDura / count / 1000) >= minEvaluation;
            });
        }

        public bool TakeItem(TBaseObject player, string itemName, int count = 1, ushort? minDura = null)
        {
            return Guard(nameof(TakeItem), false, () =>
            {
                if (!HasItem(player, itemName, count, minDura))
                {
                    return false;
                }

                return TakeItemsCore(player, item => ItemNameEquals(item, itemName) && DuraMatches(item, minDura), count, itemName);
            });
        }

        public bool TakeItem(TBaseObject player, int itemIndex, int count = 1, ushort? minDura = null)
        {
            return Guard(nameof(TakeItem), false, () =>
            {
                if (!HasItem(player, itemIndex, count, minDura))
                {
                    return false;
                }

                return TakeItemsCore(player, item => item != null && item.wIndex == itemIndex && DuraMatches(item, minDura), count, itemIndex.ToString());
            });
        }

        public int ClearBagItems(TPlayObject player)
        {
            return Guard(nameof(ClearBagItems), 0, () =>
            {
                if (player?.m_ItemList == null || player.m_ItemList.Count == 0)
                {
                    return 0;
                }

                var deleteItems = new List<TDeleteItem>();
                for (var i = player.m_ItemList.Count - 1; i >= 0; i--)
                {
                    var item = player.m_ItemList[i];
                    if (item == null)
                    {
                        player.m_ItemList.RemoveAt(i);
                        continue;
                    }

                    deleteItems.Add(new TDeleteItem
                    {
                        sItemName = M2Share.UserEngine?.GetStdItemName(item.wIndex) ?? string.Empty,
                        MakeIndex = item.MakeIndex
                    });
                    player.m_ItemList.RemoveAt(i);
                }

                var removed = deleteItems.Count;
                if (removed > 0)
                {
                    var objectId = HUtil32.Sequence();
                    M2Share.ObjectManager?.AddOhter(objectId, deleteItems);
                    player.SendMsg(player, Grobal2.RM_SENDDELITEMLIST, 0, objectId, 0, 0, string.Empty);
                    SafeRecalcAbilitys(player);
                    SafeSendUpdateWeight(player);
                }

                Trace(player, "CLEARBAG " + removed);
                return removed;
            });
        }

        public int TakeItemUpTo(TBaseObject player, string itemName, int count = 1, ushort? minDura = null)
        {
            return Guard(nameof(TakeItemUpTo), 0, () =>
            {
                if (player == null || string.IsNullOrWhiteSpace(itemName) || count <= 0)
                {
                    return 0;
                }

                return TakeItemsCoreCount(player, item => ItemNameEquals(item, itemName) && DuraMatches(item, minDura), count, itemName);
            });
        }

        public int TakeItemUpTo(TBaseObject player, int itemIndex, int count = 1, ushort? minDura = null)
        {
            return Guard(nameof(TakeItemUpTo), 0, () =>
            {
                if (player == null || count <= 0)
                {
                    return 0;
                }

                return TakeItemsCoreCount(player, item => item != null && item.wIndex == itemIndex && DuraMatches(item, minDura), count, itemIndex.ToString());
            });
        }

        public bool GiveCustomNamedItem(TBaseObject player, string itemName, int count = 1, string customName = null)
        {
            return GiveItemWithValue(player, itemName, count, -1, 0, customName);
        }

        public bool GiveItemWithValue(TBaseObject player, string itemName, int count, int valueIndex, int value, string customName = null)
        {
            return Guard(nameof(GiveItemWithValue), false, () =>
            {
                if (player == null || string.IsNullOrWhiteSpace(itemName))
                {
                    return false;
                }

                if (count <= 0)
                {
                    return true;
                }

                if (valueIndex >= byte.MaxValue)
                {
                    return false;
                }

                var given = 0;
                var customNameChanged = false;
                for (var i = 0; i < count; i++)
                {
                    TUserItem userItem = null;
                    if (M2Share.UserEngine?.CopyToUserItemFromName(itemName, ref userItem) != true || userItem == null)
                    {
                        break;
                    }

                    if (valueIndex >= 0)
                    {
                        if (userItem.btValue == null || valueIndex >= userItem.btValue.Length)
                        {
                            break;
                        }

                        userItem.btValue[valueIndex] = (byte)Math.Clamp(value, 0, byte.MaxValue);
                    }

                    if (!string.IsNullOrWhiteSpace(customName))
                    {
                        if (M2Share.ItemUnit == null || !M2Share.ItemUnit.AddCustomItemName(userItem.MakeIndex, userItem.wIndex, customName.Trim()))
                        {
                            break;
                        }

                        userItem.btValue[13] = 1;
                        customNameChanged = true;
                    }

                    if (DeliverUserItem(player, userItem))
                    {
                        given++;
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(customName))
                    {
                        M2Share.ItemUnit?.DelCustomItemName(userItem.MakeIndex, userItem.wIndex);
                        customNameChanged = true;
                    }

                    break;
                }

                if (customNameChanged)
                {
                    M2Share.ItemUnit?.SaveCustomItemName();
                }

                Trace(player as TPlayObject, "GIVEITEMEX " + itemName + " x" + count + " -> " + given);
                return given == count;
            });
        }

        public int GetBagItemValue(TPlayObject player, string itemName, int valueIndex)
        {
            return Guard(nameof(GetBagItemValue), 0, () =>
            {
                var item = FindBagItem(player, itemName);
                if (item == null || item.btValue == null || valueIndex < 0 || valueIndex >= item.btValue.Length)
                {
                    return 0;
                }

                return item.btValue[valueIndex];
            });
        }

        public bool SetBagItemValue(TPlayObject player, string itemName, int valueIndex, int value)
        {
            return Guard(nameof(SetBagItemValue), false, () =>
            {
                var item = FindBagItem(player, itemName);
                if (item == null || item.btValue == null || valueIndex < 0 || valueIndex >= item.btValue.Length)
                {
                    return false;
                }

                var nextValue = Math.Clamp(value, 0, byte.MaxValue);
                item.btValue[valueIndex] = (byte)nextValue;
                SafeRecalcAbilitys(player);
                SafeSendUpdateItem(player, item);
                Trace(player, "SETBAGITEMVALUE item=" + itemName + " valueIndex=" + valueIndex + " -> " + nextValue);
                return true;
            });
        }

        public int IncrementBagItemValue(TPlayObject player, string itemName, int valueIndex, int amount = 1, int maxValue = byte.MaxValue)
        {
            return Guard(nameof(IncrementBagItemValue), 0, () =>
            {
                var item = FindBagItem(player, itemName);
                if (item == null || item.btValue == null || valueIndex < 0 || valueIndex >= item.btValue.Length || amount == 0)
                {
                    return 0;
                }

                var clampedMax = Math.Max(0, Math.Min(byte.MaxValue, maxValue));
                var nextValue = Math.Clamp(item.btValue[valueIndex] + amount, 0, clampedMax);
                item.btValue[valueIndex] = (byte)nextValue;
                SafeRecalcAbilitys(player);
                SafeSendUpdateItem(player, item);
                Trace(player, "UPGRADEBAGITEM item=" + itemName + " valueIndex=" + valueIndex + " -> " + nextValue);
                return nextValue;
            });
        }

        public int GetBagItemValueByMakeIndex(TPlayObject player, int makeIndex, int valueIndex)
        {
            return Guard(nameof(GetBagItemValueByMakeIndex), 0, () =>
            {
                var item = FindBagItemByMakeIndex(player, makeIndex);
                if (item == null || item.btValue == null || valueIndex < 0 || valueIndex >= item.btValue.Length)
                {
                    return 0;
                }

                return item.btValue[valueIndex];
            });
        }

        public bool SetBagItemValueByMakeIndex(TPlayObject player, int makeIndex, int valueIndex, int value)
        {
            return Guard(nameof(SetBagItemValueByMakeIndex), false, () =>
            {
                var item = FindBagItemByMakeIndex(player, makeIndex);
                if (item == null || item.btValue == null || valueIndex < 0 || valueIndex >= item.btValue.Length)
                {
                    return false;
                }

                var nextValue = Math.Clamp(value, 0, byte.MaxValue);
                item.btValue[valueIndex] = (byte)nextValue;
                SafeRecalcAbilitys(player);
                SafeSendUpdateItem(player, item);
                Trace(player, "SETBAGITEMVALUE makeIndex=" + makeIndex + " valueIndex=" + valueIndex + " -> " + nextValue);
                return true;
            });
        }

        public int IncrementBagItemValueByMakeIndex(TPlayObject player, int makeIndex, int valueIndex, int amount = 1, int maxValue = byte.MaxValue)
        {
            return Guard(nameof(IncrementBagItemValueByMakeIndex), 0, () =>
            {
                var item = FindBagItemByMakeIndex(player, makeIndex);
                if (item == null || item.btValue == null || valueIndex < 0 || valueIndex >= item.btValue.Length || amount == 0)
                {
                    return 0;
                }

                var clampedMax = Math.Max(0, Math.Min(byte.MaxValue, maxValue));
                var nextValue = Math.Clamp(item.btValue[valueIndex] + amount, 0, clampedMax);
                item.btValue[valueIndex] = (byte)nextValue;
                SafeRecalcAbilitys(player);
                SafeSendUpdateItem(player, item);
                Trace(player, "UPGRADEBAGITEM makeIndex=" + makeIndex + " valueIndex=" + valueIndex + " -> " + nextValue);
                return nextValue;
            });
        }

        public IReadOnlyList<BagItemSnapshot> GetBagItems(TPlayObject player)
        {
            return Guard<IReadOnlyList<BagItemSnapshot>>(nameof(GetBagItems), Array.Empty<BagItemSnapshot>(), () =>
            {
                if (player?.m_ItemList == null || player.m_ItemList.Count == 0)
                {
                    return Array.Empty<BagItemSnapshot>();
                }

                var items = new List<BagItemSnapshot>();
                foreach (var item in player.m_ItemList)
                {
                    if (item == null || item.wIndex <= 0)
                    {
                        continue;
                    }

                    items.Add(new BagItemSnapshot(
                        item.MakeIndex,
                        item.wIndex,
                        GetUserItemDisplayName(item),
                        item.Dura,
                        item.DuraMax));
                }

                return items;
            });
        }

        public IReadOnlyList<EquippedItemSnapshot> GetEquippedItems(TPlayObject player)
        {
            return Guard<IReadOnlyList<EquippedItemSnapshot>>(nameof(GetEquippedItems), Array.Empty<EquippedItemSnapshot>(), () =>
            {
                if (player?.m_UseItems == null || player.m_UseItems.Length == 0)
                {
                    return Array.Empty<EquippedItemSnapshot>();
                }

                var items = new List<EquippedItemSnapshot>();
                for (var slot = 0; slot < player.m_UseItems.Length; slot++)
                {
                    var item = player.m_UseItems[slot];
                    if (item == null || item.wIndex <= 0)
                    {
                        continue;
                    }

                    items.Add(new EquippedItemSnapshot(
                        slot,
                        item.MakeIndex,
                        item.wIndex,
                        GetUserItemDisplayName(item),
                        item.Dura,
                        item.DuraMax));
                }

                return items;
            });
        }

        public bool IncreaseBagItemDuraMax(TPlayObject player, int makeIndex, int amount)
        {
            return Guard(nameof(IncreaseBagItemDuraMax), false, () =>
            {
                if (player == null || makeIndex <= 0 || amount <= 0)
                {
                    return false;
                }

                var item = FindBagItemByMakeIndex(player, makeIndex);
                if (item == null || item.wIndex <= 0)
                {
                    return false;
                }

                var add = Math.Min(amount, ushort.MaxValue - item.DuraMax);
                if (add <= 0)
                {
                    return false;
                }

                item.DuraMax = (ushort)(item.DuraMax + add);
                SafeRecalcAbilitys(player);
                SafeSendUpdateItem(player, item);
                Trace(player, "UPGRADEBAGDURA makeIndex=" + makeIndex + " +" + add + " -> " + item.DuraMax);
                return true;
            });
        }

        public bool HasEquippedItem(TPlayObject player, int slot)
        {
            return Guard(nameof(HasEquippedItem), false, () => GetEquippedItem(player, slot) != null);
        }

        public bool HasEquippedItem(TPlayObject player, int slot, string itemName)
        {
            return Guard(nameof(HasEquippedItem), false, () =>
            {
                var item = GetEquippedItem(player, slot);
                return item != null && EquippedItemNameEquals(item, itemName);
            });
        }

        public bool IsEquippedItem(TPlayObject player, int slot, string itemName) => HasEquippedItem(player, slot, itemName);

        public int RepairAllItems(TPlayObject player)
        {
            return Guard(nameof(RepairAllItems), 0, () =>
            {
                if (player?.m_UseItems == null)
                {
                    return 0;
                }

                var repaired = 0;
                for (var i = player.m_UseItems.GetLowerBound(0); i <= player.m_UseItems.GetUpperBound(0); i++)
                {
                    var item = player.m_UseItems[i];
                    if (item == null || item.wIndex <= 0)
                    {
                        continue;
                    }

                    if (i == Grobal2.U_CHARM)
                    {
                        var itemName = M2Share.UserEngine?.GetStdItemName(item.wIndex) ?? string.Empty;
                        player.SysMsg(itemName + " 禁止修理...", MsgColor.Red, MsgType.Hint);
                        continue;
                    }

                    item.Dura = item.DuraMax;
                    player.SendMsg(player.m_NPC ?? player, Grobal2.RM_DURACHANGE, (short)i, item.Dura, item.DuraMax, 0, string.Empty);
                    repaired++;
                }

                if (repaired > 0)
                {
                    player.SysMsg("您身上的的装备修复成功了...", MsgColor.Blue, MsgType.Hint);
                }

                Trace(player, "REPAIRALL " + repaired);
                return repaired;
            });
        }

        public int GetEquippedItemValue(TPlayObject player, int slot, int valueIndex)
        {
            return Guard(nameof(GetEquippedItemValue), 0, () =>
            {
                var item = GetEquippedItem(player, slot);
                if (item == null || item.btValue == null || valueIndex < 0 || valueIndex >= item.btValue.Length)
                {
                    return 0;
                }

                return item.btValue[valueIndex];
            });
        }

        public int IncrementEquippedItemValue(TPlayObject player, int slot, int valueIndex, int amount = 1, int maxValue = byte.MaxValue)
        {
            return Guard(nameof(IncrementEquippedItemValue), 0, () =>
            {
                var item = GetEquippedItem(player, slot);
                if (item == null || item.btValue == null || valueIndex < 0 || valueIndex >= item.btValue.Length || amount == 0)
                {
                    return 0;
                }

                var clampedMax = Math.Max(0, Math.Min(byte.MaxValue, maxValue));
                var nextValue = Math.Clamp(item.btValue[valueIndex] + amount, 0, clampedMax);
                item.btValue[valueIndex] = (byte)nextValue;
                SafeRecalcAbilitys(player);
                SafeSendUpdateItem(player, item);
                Trace(player, "UPGRADEITEMEX slot=" + slot + " valueIndex=" + valueIndex + " -> " + nextValue);
                return nextValue;
            });
        }

        public bool SetEquippedItemValue(TPlayObject player, int slot, int valueIndex, int value)
        {
            return Guard(nameof(SetEquippedItemValue), false, () =>
            {
                var item = GetEquippedItem(player, slot);
                if (item == null || item.btValue == null || valueIndex < 0 || valueIndex >= item.btValue.Length)
                {
                    return false;
                }

                var nextValue = Math.Clamp(value, 0, byte.MaxValue);
                item.btValue[valueIndex] = (byte)nextValue;
                SafeRecalcAbilitys(player);
                SafeSendUpdateItem(player, item);
                Trace(player, "SETITEMVALUE slot=" + slot + " valueIndex=" + valueIndex + " -> " + nextValue);
                return true;
            });
        }

        public bool TakeEquippedItem(TPlayObject player, int slot, string itemName = null)
        {
            return Guard(nameof(TakeEquippedItem), false, () =>
            {
                var item = GetEquippedItem(player, slot);
                if (item == null)
                {
                    return false;
                }

                if (!string.IsNullOrWhiteSpace(itemName) && !EquippedItemNameEquals(item, itemName))
                {
                    return false;
                }

                SafeSendDelItems(player, item);
                item.wIndex = 0;
                SafeRecalcAbilitys(player);
                SafeSendUpdateWeight(player);
                Trace(player, "TAKEW slot=" + slot + " item=" + (itemName ?? "*"));
                return true;
            });
        }

        public bool BindEquippedItem(TPlayObject player, int slot, ItemBindKind kind, string bindName = null, bool persistent = false)
        {
            return Guard(nameof(BindEquippedItem), false, () =>
            {
                var item = GetEquippedItem(player, slot);
                return BindUserItem(player, item, kind, bindName, persistent, "slot=" + slot);
            });
        }

        public bool BindEquippedItem(TPlayObject player, int slot, string kind, string bindName = null, bool persistent = false)
        {
            return TryParseItemBindKind(kind, out var parsedKind)
                && BindEquippedItem(player, slot, parsedKind, bindName, persistent);
        }

        public bool UnbindEquippedItem(TPlayObject player, int slot, ItemBindKind kind, string bindName = null, bool persistent = false)
        {
            return Guard(nameof(UnbindEquippedItem), false, () =>
            {
                var item = GetEquippedItem(player, slot);
                return UnbindUserItem(player, item, kind, bindName, persistent, "slot=" + slot);
            });
        }

        public bool UnbindEquippedItem(TPlayObject player, int slot, string kind, string bindName = null, bool persistent = false)
        {
            return TryParseItemBindKind(kind, out var parsedKind)
                && UnbindEquippedItem(player, slot, parsedKind, bindName, persistent);
        }

        public bool IsEquippedItemBound(TPlayObject player, int slot, ItemBindKind kind, string bindName = null)
        {
            return Guard(nameof(IsEquippedItemBound), false, () =>
            {
                var item = GetEquippedItem(player, slot);
                return IsUserItemBound(item, kind, bindName);
            });
        }

        public bool IsEquippedItemBound(TPlayObject player, int slot, string kind, string bindName = null)
        {
            return TryParseItemBindKind(kind, out var parsedKind)
                && IsEquippedItemBound(player, slot, parsedKind, bindName);
        }

        public bool BindBagItem(TPlayObject player, int makeIndex, ItemBindKind kind, string bindName = null, bool persistent = false)
        {
            return Guard(nameof(BindBagItem), false, () =>
            {
                var item = FindBagItemByMakeIndex(player, makeIndex);
                return BindUserItem(player, item, kind, bindName, persistent, "bagMakeIndex=" + makeIndex);
            });
        }

        public bool BindBagItem(TPlayObject player, int makeIndex, string kind, string bindName = null, bool persistent = false)
        {
            return TryParseItemBindKind(kind, out var parsedKind)
                && BindBagItem(player, makeIndex, parsedKind, bindName, persistent);
        }

        public bool UnbindBagItem(TPlayObject player, int makeIndex, ItemBindKind kind, string bindName = null, bool persistent = false)
        {
            return Guard(nameof(UnbindBagItem), false, () =>
            {
                var item = FindBagItemByMakeIndex(player, makeIndex);
                return UnbindUserItem(player, item, kind, bindName, persistent, "bagMakeIndex=" + makeIndex);
            });
        }

        public bool UnbindBagItem(TPlayObject player, int makeIndex, string kind, string bindName = null, bool persistent = false)
        {
            return TryParseItemBindKind(kind, out var parsedKind)
                && UnbindBagItem(player, makeIndex, parsedKind, bindName, persistent);
        }

        public bool IsBagItemBound(TPlayObject player, int makeIndex, ItemBindKind kind, string bindName = null)
        {
            return Guard(nameof(IsBagItemBound), false, () =>
            {
                var item = FindBagItemByMakeIndex(player, makeIndex);
                return IsUserItemBound(item, kind, bindName);
            });
        }

        public bool IsBagItemBound(TPlayObject player, int makeIndex, string kind, string bindName = null)
        {
            return TryParseItemBindKind(kind, out var parsedKind)
                && IsBagItemBound(player, makeIndex, parsedKind, bindName);
        }

        public bool BindItemByMakeIndex(TPlayObject player, int makeIndex, ItemBindKind kind, string bindName = null, bool persistent = false)
        {
            return Guard(nameof(BindItemByMakeIndex), false, () =>
            {
                var item = FindAnyItemByMakeIndex(player, makeIndex);
                return BindUserItem(player, item, kind, bindName, persistent, "makeIndex=" + makeIndex);
            });
        }

        public bool BindItemByMakeIndex(TPlayObject player, int makeIndex, string kind, string bindName = null, bool persistent = false)
        {
            return TryParseItemBindKind(kind, out var parsedKind)
                && BindItemByMakeIndex(player, makeIndex, parsedKind, bindName, persistent);
        }

        public bool UnbindItemByMakeIndex(TPlayObject player, int makeIndex, ItemBindKind kind, string bindName = null, bool persistent = false)
        {
            return Guard(nameof(UnbindItemByMakeIndex), false, () =>
            {
                var item = FindAnyItemByMakeIndex(player, makeIndex);
                return UnbindUserItem(player, item, kind, bindName, persistent, "makeIndex=" + makeIndex);
            });
        }

        public bool UnbindItemByMakeIndex(TPlayObject player, int makeIndex, string kind, string bindName = null, bool persistent = false)
        {
            return TryParseItemBindKind(kind, out var parsedKind)
                && UnbindItemByMakeIndex(player, makeIndex, parsedKind, bindName, persistent);
        }

        public bool IsItemBoundByMakeIndex(TPlayObject player, int makeIndex, ItemBindKind kind, string bindName = null)
        {
            return Guard(nameof(IsItemBoundByMakeIndex), false, () =>
            {
                var item = FindAnyItemByMakeIndex(player, makeIndex);
                return IsUserItemBound(item, kind, bindName);
            });
        }

        public bool IsItemBoundByMakeIndex(TPlayObject player, int makeIndex, string kind, string bindName = null)
        {
            return TryParseItemBindKind(kind, out var parsedKind)
                && IsItemBoundByMakeIndex(player, makeIndex, parsedKind, bindName);
        }

        public bool Compare<T>(string op, T left, T right) where T : IComparable<T>
        {
            return Guard(nameof(Compare), false, () =>
            {
                if (string.IsNullOrWhiteSpace(op))
                {
                    return false;
                }

                switch (op.Trim())
                {
                    case "<": return left.CompareTo(right) < 0;
                    case ">": return left.CompareTo(right) > 0;
                    case "<=": return left.CompareTo(right) <= 0;
                    case ">=": return left.CompareTo(right) >= 0;
                    case "==":
                    case "=": return EqualityComparer<T>.Default.Equals(left, right);
                    case "!=":
                    case "<>": return !EqualityComparer<T>.Default.Equals(left, right);
                    default: return false;
                }
            });
        }

        public bool RollChance(int successCount, int totalCount)
        {
            return Guard(nameof(RollChance), false, () =>
            {
                if (successCount <= 0 || totalCount <= 0)
                {
                    return false;
                }

                if (successCount >= totalCount)
                {
                    return true;
                }

                return RandomRange(0, totalCount) < successCount;
            });
        }

        private static TUserItem GetEquippedItem(TPlayObject player, int slot)
        {
            if (player?.m_UseItems == null || slot < 0 || slot >= player.m_UseItems.Length)
            {
                return null;
            }

            var item = player.m_UseItems[slot];
            return item != null && item.wIndex > 0 ? item : null;
        }

        private static bool EquippedItemNameEquals(TUserItem item, string itemName)
        {
            if (item == null || string.IsNullOrWhiteSpace(itemName))
            {
                return false;
            }

            var stdName = M2Share.UserEngine?.GetStdItemName(item.wIndex) ?? string.Empty;
            var displayName = GetUserItemDisplayName(item);
            return string.Equals(stdName, itemName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(displayName, itemName, StringComparison.OrdinalIgnoreCase);
        }

        private static TUserItem FindAnyItemByMakeIndex(TPlayObject player, int makeIndex)
        {
            var bagItem = FindBagItemByMakeIndex(player, makeIndex);
            if (bagItem != null)
            {
                return bagItem;
            }

            if (player?.m_UseItems == null || makeIndex <= 0)
            {
                return null;
            }

            foreach (var item in player.m_UseItems)
            {
                if (item != null && item.wIndex > 0 && item.MakeIndex == makeIndex)
                {
                    return item;
                }
            }

            return null;
        }

        private static bool BindUserItem(TPlayObject player, TUserItem item, ItemBindKind kind, string bindName, bool persistent, string traceTarget)
        {
            if (item == null || item.wIndex <= 0 || item.MakeIndex <= 0)
            {
                return false;
            }

            var resolvedBindName = ResolveItemBindName(player, kind, bindName);
            if (string.IsNullOrWhiteSpace(resolvedBindName))
            {
                return false;
            }

            var list = GetItemBindList(kind, create: true);
            for (var i = 0; i < list.Count; i++)
            {
                var current = list[i];
                if (current.nItemIdx != item.wIndex || current.nMakeIdex != item.MakeIndex)
                {
                    continue;
                }

                return string.Equals(current.sBindName, resolvedBindName, StringComparison.OrdinalIgnoreCase);
            }

            list.Insert(0, new TItemBind
            {
                nItemIdx = item.wIndex,
                nMakeIdex = item.MakeIndex,
                sBindName = resolvedBindName
            });

            NotifyItemBindChanged(player);
            Trace(player, "BINDITEM " + traceTarget + " kind=" + kind + " bindName=" + resolvedBindName);
            return !persistent || SaveItemBindList(kind);
        }

        private static bool UnbindUserItem(TPlayObject player, TUserItem item, ItemBindKind kind, string bindName, bool persistent, string traceTarget)
        {
            if (item == null || item.wIndex <= 0 || item.MakeIndex <= 0)
            {
                return false;
            }

            var expectedBindName = string.IsNullOrWhiteSpace(bindName) ? null : bindName.Trim();
            var list = GetItemBindList(kind, create: false);
            if (list == null || list.Count == 0)
            {
                return false;
            }

            var removed = 0;
            for (var i = list.Count - 1; i >= 0; i--)
            {
                var current = list[i];
                if (current.nItemIdx != item.wIndex || current.nMakeIdex != item.MakeIndex)
                {
                    continue;
                }

                if (expectedBindName != null && !string.Equals(current.sBindName, expectedBindName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                list.RemoveAt(i);
                removed++;
            }

            if (removed <= 0)
            {
                return false;
            }

            NotifyItemBindChanged(player);
            Trace(player, "UNBINDITEM " + traceTarget + " kind=" + kind + " removed=" + removed);
            return !persistent || SaveItemBindList(kind);
        }

        private static bool IsUserItemBound(TUserItem item, ItemBindKind kind, string bindName)
        {
            if (item == null || item.wIndex <= 0 || item.MakeIndex <= 0)
            {
                return false;
            }

            var expectedBindName = string.IsNullOrWhiteSpace(bindName) ? null : bindName.Trim();
            var list = GetItemBindList(kind, create: false);
            if (list == null || list.Count == 0)
            {
                return false;
            }

            foreach (var current in list)
            {
                if (current.nItemIdx != item.wIndex || current.nMakeIdex != item.MakeIndex)
                {
                    continue;
                }

                if (expectedBindName == null || string.Equals(current.sBindName, expectedBindName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string ResolveItemBindName(TPlayObject player, ItemBindKind kind, string bindName)
        {
            if (!string.IsNullOrWhiteSpace(bindName))
            {
                return bindName.Trim();
            }

            return kind switch
            {
                ItemBindKind.Account => player?.m_sUserID?.Trim(),
                ItemBindKind.Character => player?.m_sCharName?.Trim(),
                ItemBindKind.IpAddress => player?.m_sIPaddr?.Trim(),
                _ => string.Empty
            };
        }

        private static IList<TItemBind> GetItemBindList(ItemBindKind kind, bool create)
        {
            switch (kind)
            {
                case ItemBindKind.Account:
                    if (M2Share.g_ItemBindAccount == null && create)
                    {
                        M2Share.g_ItemBindAccount = new List<TItemBind>();
                    }

                    return M2Share.g_ItemBindAccount;
                case ItemBindKind.Character:
                    if (M2Share.g_ItemBindCharName == null && create)
                    {
                        M2Share.g_ItemBindCharName = new List<TItemBind>();
                    }

                    return M2Share.g_ItemBindCharName;
                case ItemBindKind.IpAddress:
                    if (M2Share.g_ItemBindIPaddr == null && create)
                    {
                        M2Share.g_ItemBindIPaddr = new List<TItemBind>();
                    }

                    return M2Share.g_ItemBindIPaddr;
                default:
                    return null;
            }
        }

        private static bool SaveItemBindList(ItemBindKind kind)
        {
            return kind switch
            {
                ItemBindKind.Account => M2Share.SaveItemBindAccount(),
                ItemBindKind.Character => M2Share.SaveItemBindCharName(),
                ItemBindKind.IpAddress => M2Share.SaveItemBindIPaddr(),
                _ => false
            };
        }

        private static bool TryParseItemBindKind(string value, out ItemBindKind kind)
        {
            kind = ItemBindKind.Account;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var normalized = value.Trim();
            if (Enum.TryParse(normalized, ignoreCase: true, out kind))
            {
                return true;
            }

            switch (normalized.ToUpperInvariant())
            {
                case "帐号":
                case "账号":
                case "ACCOUNT":
                case "USER":
                    kind = ItemBindKind.Account;
                    return true;
                case "人物":
                case "角色":
                case "CHAR":
                case "CHARACTER":
                case "PLAYER":
                    kind = ItemBindKind.Character;
                    return true;
                case "IP":
                case "IP地址":
                case "IPADDRESS":
                case "IPADDR":
                    kind = ItemBindKind.IpAddress;
                    return true;
                default:
                    return false;
            }
        }

        private static void NotifyItemBindChanged(TPlayObject player)
        {
            if (player == null || M2Share.ProcessMsgCriticalSection == null)
            {
                return;
            }

            try
            {
                player.SendMsg(player, Grobal2.RM_SENDUSEITEMS, 0, 0, 0, 0, string.Empty);
            }
            catch (Exception ex)
            {
                LogException(nameof(NotifyItemBindChanged), ex);
            }
        }

        private static void SafeRecalcAbilitys(TBaseObject player)
        {
            if (player == null || M2Share.UserEngine == null)
            {
                return;
            }

            try
            {
                player.RecalcAbilitys();
            }
            catch (Exception ex)
            {
                LogException(nameof(SafeRecalcAbilitys), ex);
            }
        }

        private static void SafeSendUpdateItem(TPlayObject player, TUserItem item)
        {
            if (player == null || item == null || M2Share.UserEngine == null || M2Share.GateManager == null)
            {
                return;
            }

            try
            {
                player.SendUpdateItem(item);
            }
            catch (Exception ex)
            {
                LogException(nameof(SafeSendUpdateItem), ex);
            }
        }

        private static void SafeSendAddItem(TPlayObject player, TUserItem item)
        {
            if (player == null || item == null || M2Share.UserEngine == null || M2Share.GateManager == null)
            {
                return;
            }

            try
            {
                player.SendAddItem(item);
            }
            catch (Exception ex)
            {
                LogException(nameof(SafeSendAddItem), ex);
            }
        }

        private static void SafeSendDelItems(TPlayObject player, TUserItem item)
        {
            if (player == null || item == null || M2Share.UserEngine == null || M2Share.GateManager == null)
            {
                return;
            }

            try
            {
                player.SendDelItems(item);
            }
            catch (Exception ex)
            {
                LogException(nameof(SafeSendDelItems), ex);
            }
        }

        private static void SafeSendUpdateWeight(TBaseObject player)
        {
            if (player == null || M2Share.ProcessMsgCriticalSection == null)
            {
                return;
            }

            try
            {
                player.SendUpdateMsg(player, Grobal2.RM_WEIGHTCHANGED, 0, 0, 0, 0, string.Empty);
            }
            catch (Exception ex)
            {
                LogException(nameof(SafeSendUpdateWeight), ex);
            }
        }

        public uint GetGold(TBaseObject player)
        {
            return Guard(nameof(GetGold), 0u, () => player == null ? 0u : (uint)Math.Max(0, player.m_nGold));
        }

        public bool CheckGold(TBaseObject player, string op, uint amount)
        {
            return player != null && Compare(op, GetGold(player), amount);
        }

        public bool CheckGold(TBaseObject player, string op, int amount)
        {
            return CheckGold(player, op, (uint)Math.Max(0, amount));
        }

        public uint GiveGold(TBaseObject player, uint amount)
        {
            return Guard(nameof(GiveGold), 0u, () =>
            {
                if (player == null || amount == 0)
                {
                    return 0u;
                }

                var maxGold = M2Share.g_Config?.nHumanMaxGold ?? int.MaxValue;
                var add = (int)Math.Min(amount, (uint)Math.Max(0, maxGold - player.m_nGold));
                if (add <= 0)
                {
                    return 0u;
                }

                player.m_nGold += add;
                player.GoldChanged();
                return (uint)add;
            });
        }

        public uint GiveGold(TBaseObject player, int amount) => GiveGold(player, (uint)Math.Max(0, amount));
        public uint GiveGold(TBaseObject player, long amount) => GiveGold(player, amount <= 0 ? 0u : (uint)Math.Min(uint.MaxValue, amount));

        public uint TakeGold(TBaseObject player, uint amount)
        {
            return Guard(nameof(TakeGold), 0u, () =>
            {
                if (player == null || amount == 0)
                {
                    return 0u;
                }

                var take = (int)Math.Min(amount, (uint)Math.Max(0, player.m_nGold));
                if (take <= 0)
                {
                    return 0u;
                }

                player.m_nGold -= take;
                player.GoldChanged();
                return (uint)take;
            });
        }

        public uint TakeGold(TBaseObject player, int amount) => TakeGold(player, (uint)Math.Max(0, amount));
        public uint TakeGold(TBaseObject player, long amount) => TakeGold(player, amount <= 0 ? 0u : (uint)Math.Min(uint.MaxValue, amount));

        public int GetGameDiamond(TPlayObject player)
        {
            return Guard(nameof(GetGameDiamond), 0, () => player == null ? 0 : Math.Max(0, player.m_nGold));
        }

        public bool CheckGameDiamond(TPlayObject player, string op, int amount)
        {
            return player != null && Compare(op, GetGameDiamond(player), amount);
        }

        public int GiveGameDiamond(TPlayObject player, int amount)
        {
            var given = GiveGold(player, amount);
            return given > int.MaxValue ? int.MaxValue : (int)given;
        }

        public int TakeGameDiamond(TPlayObject player, int amount)
        {
            var taken = TakeGold(player, amount);
            return taken > int.MaxValue ? int.MaxValue : (int)taken;
        }

        public int GetGameGird(TPlayObject player)
        {
            return Guard(nameof(GetGameGird), 0, () => player == null ? 0 : Math.Max(0, player.m_nPayMentPoint));
        }

        public bool CheckGameGird(TPlayObject player, string op, int amount)
        {
            return player != null && Compare(op, GetGameGird(player), amount);
        }

        public int GiveGameGird(TPlayObject player, int amount)
        {
            return Guard(nameof(GiveGameGird), 0, () =>
            {
                if (player == null || amount <= 0)
                {
                    return 0;
                }

                var add = Math.Min(amount, int.MaxValue - player.m_nPayMentPoint);
                player.m_nPayMentPoint += add;
                player.GameGoldChanged();
                return add;
            });
        }

        public int TakeGameGird(TPlayObject player, int amount)
        {
            return Guard(nameof(TakeGameGird), 0, () =>
            {
                if (player == null || amount <= 0)
                {
                    return 0;
                }

                var take = Math.Min(amount, Math.Max(0, player.m_nPayMentPoint));
                player.m_nPayMentPoint -= take;
                player.GameGoldChanged();
                return take;
            });
        }

        public uint GetCredit(TPlayObject player) => Guard(nameof(GetCredit), 0u, () => player == null ? 0u : player.m_btCreditPoint);
        public bool CheckCredit(TPlayObject player, string op, uint amount) => player != null && Compare(op, GetCredit(player), amount);

        public uint GiveCredit(TPlayObject player, uint amount)
        {
            return Guard(nameof(GiveCredit), 0u, () =>
            {
                if (player == null || amount == 0)
                {
                    return 0u;
                }

                var add = (byte)Math.Min(amount, (uint)(byte.MaxValue - player.m_btCreditPoint));
                player.m_btCreditPoint += add;
                return add;
            });
        }

        public uint TakeCredit(TPlayObject player, uint amount)
        {
            return Guard(nameof(TakeCredit), 0u, () =>
            {
                if (player == null || amount == 0)
                {
                    return 0u;
                }

                var take = (byte)Math.Min(amount, player.m_btCreditPoint);
                player.m_btCreditPoint -= take;
                return take;
            });
        }

        public bool AddAttributePoint(TPlayObject player, int amount)
        {
            return Guard(nameof(AddAttributePoint), false, () =>
            {
                if (player == null || amount <= 0)
                {
                    return player != null;
                }

                player.m_nBonusPoint = Math.Min(int.MaxValue, player.m_nBonusPoint + amount);
                player.SendMsg(player, Grobal2.RM_ADJUST_BONUS, 0, 0, 0, 0, string.Empty);
                Trace(player, "ADDATTRIBUTEPOINT " + amount);
                return true;
            });
        }

        public int GetGameGold(TPlayObject player) => Guard(nameof(GetGameGold), 0, () => player?.m_nGameGold ?? 0);
        public bool CheckGameGold(TPlayObject player, string op, int amount) => player != null && Compare(op, GetGameGold(player), amount);

        public int GiveGameGold(TPlayObject player, int amount)
        {
            return Guard(nameof(GiveGameGold), 0, () =>
            {
                if (player == null || amount <= 0)
                {
                    return 0;
                }

                var add = Math.Min(amount, int.MaxValue - player.m_nGameGold);
                player.m_nGameGold += add;
                player.GameGoldChanged();
                return add;
            });
        }

        public int TakeGameGold(TPlayObject player, int amount)
        {
            return Guard(nameof(TakeGameGold), 0, () =>
            {
                if (player == null || amount <= 0)
                {
                    return 0;
                }

                var take = Math.Min(amount, Math.Max(0, player.m_nGameGold));
                player.m_nGameGold -= take;
                player.GameGoldChanged();
                return take;
            });
        }

        public int GetGamePoint(TPlayObject player) => Guard(nameof(GetGamePoint), 0, () => player?.m_nGamePoint ?? 0);
        public bool CheckGamePoint(TPlayObject player, string op, int amount) => player != null && Compare(op, GetGamePoint(player), amount);

        public int GiveGamePoint(TPlayObject player, int amount)
        {
            return Guard(nameof(GiveGamePoint), 0, () =>
            {
                if (player == null || amount <= 0)
                {
                    return 0;
                }

                var add = Math.Min(amount, int.MaxValue - player.m_nGamePoint);
                player.m_nGamePoint += add;
                player.GameGoldChanged();
                return add;
            });
        }

        public int TakeGamePoint(TPlayObject player, int amount)
        {
            return Guard(nameof(TakeGamePoint), 0, () =>
            {
                if (player == null || amount <= 0)
                {
                    return 0;
                }

                var take = Math.Min(amount, Math.Max(0, player.m_nGamePoint));
                player.m_nGamePoint -= take;
                player.GameGoldChanged();
                return take;
            });
        }

        public EconomyBalanceSnapshot GetEconomyBalance(TPlayObject player)
        {
            return Guard(nameof(GetEconomyBalance), (EconomyBalanceSnapshot)null, () =>
            {
                if (player == null)
                {
                    return null;
                }

                return new EconomyBalanceSnapshot(
                    GetGold(player),
                    GetGameGold(player),
                    GetGamePoint(player),
                    GetGameGird(player),
                    GetGameDiamond(player),
                    GetCredit(player),
                    GetLevel(player),
                    GetExp(player),
                    GetMaxExp(player),
                    GetExpRatePercent(player),
                    GetExpRateRemainingSeconds(player),
                    GetDropRatePercent(player),
                    GetDropRateRemainingSeconds(player));
            });
        }

        public long GetCurrencyBalance(TPlayObject player, EconomyCurrency currency)
        {
            return Guard(nameof(GetCurrencyBalance), 0L, () =>
            {
                if (player == null)
                {
                    return 0L;
                }

                return currency switch
                {
                    EconomyCurrency.Gold => GetGold(player),
                    EconomyCurrency.GameGold => Math.Max(0, GetGameGold(player)),
                    EconomyCurrency.GamePoint => Math.Max(0, GetGamePoint(player)),
                    EconomyCurrency.GameGird => Math.Max(0, GetGameGird(player)),
                    EconomyCurrency.GameDiamond => Math.Max(0, GetGameDiamond(player)),
                    EconomyCurrency.Credit => GetCredit(player),
                    _ => 0L
                };
            });
        }

        public long GetCurrencyBalance(TPlayObject player, string currency)
        {
            return TryParseEconomyCurrency(currency, out var parsedCurrency)
                ? GetCurrencyBalance(player, parsedCurrency)
                : 0L;
        }

        public int CalculateDiscountedCost(int baseCost, int discountPercent)
        {
            return Guard(nameof(CalculateDiscountedCost), 0, () =>
            {
                var normalizedBaseCost = Math.Max(0, baseCost);
                var normalizedDiscount = Math.Clamp(discountPercent, 0, 100);
                var payablePercent = 100 - normalizedDiscount;
                if (normalizedBaseCost == 0 || payablePercent <= 0)
                {
                    return 0;
                }

                var finalCost = HUtil32.Round(normalizedBaseCost / 100.0 * payablePercent);
                return Math.Clamp(finalCost, 0, normalizedBaseCost);
            });
        }

        public EconomyCostSnapshot GetDiscountedCost(EconomyCurrency currency, int baseCost, int discountPercent, string reason = "")
        {
            return new EconomyCostSnapshot(currency, baseCost, discountPercent, CalculateDiscountedCost(baseCost, discountPercent), reason);
        }

        public EconomyCostSnapshot GetDiscountedCost(string currency, int baseCost, int discountPercent, string reason = "")
        {
            return TryParseEconomyCurrency(currency, out var parsedCurrency)
                ? GetDiscountedCost(parsedCurrency, baseCost, discountPercent, reason)
                : null;
        }

        public bool CanPayGold(TBaseObject player, uint amount)
        {
            return player != null && GetGold(player) >= amount;
        }

        public bool CanPayGold(TBaseObject player, int amount)
        {
            return amount <= 0 ? player != null : CanPayGold(player, (uint)amount);
        }

        public uint PayGold(TBaseObject player, uint amount)
        {
            return Guard(nameof(PayGold), 0u, () =>
            {
                if (!CanPayGold(player, amount))
                {
                    return 0u;
                }

                return TakeGold(player, amount);
            });
        }

        public int PayGold(TBaseObject player, int amount)
        {
            var paid = PayGold(player, (uint)Math.Max(0, amount));
            return paid > int.MaxValue ? int.MaxValue : (int)paid;
        }

        public int PayGoldWithDiscount(TBaseObject player, int baseCost, int discountPercent)
        {
            return PayGold(player, CalculateDiscountedCost(baseCost, discountPercent));
        }

        public bool CanPayGameGold(TPlayObject player, int amount)
        {
            return player != null && Math.Max(0, GetGameGold(player)) >= Math.Max(0, amount);
        }

        public int PayGameGold(TPlayObject player, int amount)
        {
            return Guard(nameof(PayGameGold), 0, () =>
            {
                var normalizedAmount = Math.Max(0, amount);
                if (!CanPayGameGold(player, normalizedAmount))
                {
                    return 0;
                }

                return TakeGameGold(player, normalizedAmount);
            });
        }

        public int PayGameGoldWithDiscount(TPlayObject player, int baseCost, int discountPercent)
        {
            return PayGameGold(player, CalculateDiscountedCost(baseCost, discountPercent));
        }

        public bool CanPayGamePoint(TPlayObject player, int amount)
        {
            return player != null && Math.Max(0, GetGamePoint(player)) >= Math.Max(0, amount);
        }

        public int PayGamePoint(TPlayObject player, int amount)
        {
            return Guard(nameof(PayGamePoint), 0, () =>
            {
                var normalizedAmount = Math.Max(0, amount);
                if (!CanPayGamePoint(player, normalizedAmount))
                {
                    return 0;
                }

                return TakeGamePoint(player, normalizedAmount);
            });
        }

        public int PayGamePointWithDiscount(TPlayObject player, int baseCost, int discountPercent)
        {
            return PayGamePoint(player, CalculateDiscountedCost(baseCost, discountPercent));
        }

        public bool CanPayGameGird(TPlayObject player, int amount)
        {
            return player != null && Math.Max(0, GetGameGird(player)) >= Math.Max(0, amount);
        }

        public int PayGameGird(TPlayObject player, int amount)
        {
            return Guard(nameof(PayGameGird), 0, () =>
            {
                var normalizedAmount = Math.Max(0, amount);
                if (!CanPayGameGird(player, normalizedAmount))
                {
                    return 0;
                }

                return TakeGameGird(player, normalizedAmount);
            });
        }

        public int PayGameGirdWithDiscount(TPlayObject player, int baseCost, int discountPercent)
        {
            return PayGameGird(player, CalculateDiscountedCost(baseCost, discountPercent));
        }

        public bool CanPayGameDiamond(TPlayObject player, int amount)
        {
            return player != null && Math.Max(0, GetGameDiamond(player)) >= Math.Max(0, amount);
        }

        public int PayGameDiamond(TPlayObject player, int amount)
        {
            return Guard(nameof(PayGameDiamond), 0, () =>
            {
                var normalizedAmount = Math.Max(0, amount);
                if (!CanPayGameDiamond(player, normalizedAmount))
                {
                    return 0;
                }

                return TakeGameDiamond(player, normalizedAmount);
            });
        }

        public int PayGameDiamondWithDiscount(TPlayObject player, int baseCost, int discountPercent)
        {
            return PayGameDiamond(player, CalculateDiscountedCost(baseCost, discountPercent));
        }

        public bool CanPayCredit(TPlayObject player, uint amount)
        {
            return player != null && GetCredit(player) >= amount;
        }

        public bool CanPayCredit(TPlayObject player, int amount)
        {
            return amount <= 0 ? player != null : CanPayCredit(player, (uint)amount);
        }

        public uint PayCredit(TPlayObject player, uint amount)
        {
            return Guard(nameof(PayCredit), 0u, () =>
            {
                if (!CanPayCredit(player, amount))
                {
                    return 0u;
                }

                return TakeCredit(player, amount);
            });
        }

        public int PayCredit(TPlayObject player, int amount)
        {
            var paid = PayCredit(player, (uint)Math.Max(0, amount));
            return paid > int.MaxValue ? int.MaxValue : (int)paid;
        }

        public int PayCreditWithDiscount(TPlayObject player, int baseCost, int discountPercent)
        {
            return PayCredit(player, CalculateDiscountedCost(baseCost, discountPercent));
        }

        public bool CanPay(TPlayObject player, EconomyCurrency currency, int amount)
        {
            return player != null && GetCurrencyBalance(player, currency) >= Math.Max(0, amount);
        }

        public bool CanPay(TPlayObject player, string currency, int amount)
        {
            return TryParseEconomyCurrency(currency, out var parsedCurrency) && CanPay(player, parsedCurrency, amount);
        }

        public int Pay(TPlayObject player, EconomyCurrency currency, int amount)
        {
            return Guard(nameof(Pay), 0, () =>
            {
                var normalizedAmount = Math.Max(0, amount);
                if (!CanPay(player, currency, normalizedAmount))
                {
                    return 0;
                }

                return currency switch
                {
                    EconomyCurrency.Gold => PayGold(player, normalizedAmount),
                    EconomyCurrency.GameGold => PayGameGold(player, normalizedAmount),
                    EconomyCurrency.GamePoint => PayGamePoint(player, normalizedAmount),
                    EconomyCurrency.GameGird => PayGameGird(player, normalizedAmount),
                    EconomyCurrency.GameDiamond => PayGameDiamond(player, normalizedAmount),
                    EconomyCurrency.Credit => PayCredit(player, normalizedAmount),
                    _ => 0
                };
            });
        }

        public int Pay(TPlayObject player, string currency, int amount)
        {
            return TryParseEconomyCurrency(currency, out var parsedCurrency)
                ? Pay(player, parsedCurrency, amount)
                : 0;
        }

        public bool CanPayDiscountedCost(TPlayObject player, EconomyCurrency currency, int baseCost, int discountPercent)
        {
            return CanPay(player, currency, CalculateDiscountedCost(baseCost, discountPercent));
        }

        public bool CanPayDiscountedCost(TPlayObject player, string currency, int baseCost, int discountPercent)
        {
            return TryParseEconomyCurrency(currency, out var parsedCurrency)
                && CanPayDiscountedCost(player, parsedCurrency, baseCost, discountPercent);
        }

        public int PayDiscountedCost(TPlayObject player, EconomyCurrency currency, int baseCost, int discountPercent)
        {
            return Pay(player, currency, CalculateDiscountedCost(baseCost, discountPercent));
        }

        public int PayDiscountedCost(TPlayObject player, string currency, int baseCost, int discountPercent)
        {
            return TryParseEconomyCurrency(currency, out var parsedCurrency)
                ? PayDiscountedCost(player, parsedCurrency, baseCost, discountPercent)
                : 0;
        }

        public int GetExpRatePercent(TPlayObject player)
        {
            return Guard(nameof(GetExpRatePercent), 100, () =>
            {
                if (player == null)
                {
                    return 100;
                }

                var vars = GetObjectVarList(player);
                if (player.m_nKillMonExpRate == 0 && !HasDynamicVar(vars, ExpRateExplicitVarKey))
                {
                    return 100;
                }

                return ClampEconomyRatePercent(player.m_nKillMonExpRate);
            });
        }

        public int GetExpRateRemainingSeconds(TPlayObject player)
        {
            return Guard(nameof(GetExpRateRemainingSeconds), 0, () => player == null ? 0 : Math.Max(0, player.m_dwKillMonExpRateTime));
        }

        public bool SetExpRatePercent(TPlayObject player, int percent, int seconds = 0)
        {
            return Guard(nameof(SetExpRatePercent), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                player.m_nKillMonExpRate = ClampEconomyRatePercent(percent);
                player.m_dwKillMonExpRateTime = Math.Max(0, seconds);
                SetDynamicVar(GetObjectVarList(player), ExpRateExplicitVarKey, "1");
                Trace(player, "SETEXPRATE " + player.m_nKillMonExpRate.ToString(CultureInfo.InvariantCulture));
                return true;
            });
        }

        public bool ClearExpRatePercent(TPlayObject player)
        {
            return Guard(nameof(ClearExpRatePercent), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                player.m_nKillMonExpRate = 100;
                player.m_dwKillMonExpRateTime = 0;
                ClearDynamicVar(GetObjectVarList(player), ExpRateExplicitVarKey);
                Trace(player, "CLEAREXPRATE");
                return true;
            });
        }

        public int ApplyExpRate(TPlayObject player, int baseExp)
        {
            return Guard(nameof(ApplyExpRate), 0, () => ApplyRate(baseExp, GetExpRatePercent(player), int.MaxValue));
        }

        public int CalculateExpReward(TPlayObject player, int baseExp) => ApplyExpRate(player, baseExp);

        public bool GiveExpWithRate(TPlayObject player, int baseExp)
        {
            return GiveExp(player, ApplyExpRate(player, baseExp));
        }

        public int GetDropRatePercent(TPlayObject player)
        {
            return Guard(nameof(GetDropRatePercent), 100, () =>
            {
                if (player == null)
                {
                    return 100;
                }

                var vars = GetObjectVarList(player);
                if (IsRateExpired(vars, DropRateExpiresVarKey))
                {
                    ClearDynamicVar(vars, DropRatePercentVarKey);
                    ClearDynamicVar(vars, DropRateExpiresVarKey);
                    return 100;
                }

                var raw = GetDynamicVar(vars, DropRatePercentVarKey, "100");
                return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                    ? ClampEconomyRatePercent(value)
                    : 100;
            });
        }

        public int GetDropRateRemainingSeconds(TPlayObject player)
        {
            return Guard(nameof(GetDropRateRemainingSeconds), 0, () =>
            {
                if (player == null)
                {
                    return 0;
                }

                var vars = GetObjectVarList(player);
                var raw = GetDynamicVar(vars, DropRateExpiresVarKey, string.Empty);
                if (!DateTime.TryParse(raw, null, DateTimeStyles.RoundtripKind, out var expiresUtc))
                {
                    return 0;
                }

                var remaining = RemainingSeconds(expiresUtc);
                if (remaining <= 0)
                {
                    ClearDynamicVar(vars, DropRatePercentVarKey);
                    ClearDynamicVar(vars, DropRateExpiresVarKey);
                }

                return remaining;
            });
        }

        public bool SetDropRatePercent(TPlayObject player, int percent, int seconds = 0)
        {
            return Guard(nameof(SetDropRatePercent), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                var vars = GetObjectVarList(player);
                SetDynamicVar(vars, DropRatePercentVarKey, ClampEconomyRatePercent(percent).ToString(CultureInfo.InvariantCulture));
                if (seconds > 0)
                {
                    SetDynamicVar(vars, DropRateExpiresVarKey, DateTime.UtcNow.AddSeconds(seconds).ToString("O", CultureInfo.InvariantCulture));
                }
                else
                {
                    ClearDynamicVar(vars, DropRateExpiresVarKey);
                }

                Trace(player, "SETDROPRATE " + ClampEconomyRatePercent(percent).ToString(CultureInfo.InvariantCulture));
                return true;
            });
        }

        public bool ClearDropRatePercent(TPlayObject player)
        {
            return Guard(nameof(ClearDropRatePercent), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                var vars = GetObjectVarList(player);
                ClearDynamicVar(vars, DropRatePercentVarKey);
                ClearDynamicVar(vars, DropRateExpiresVarKey);
                Trace(player, "CLEARDROPRATE");
                return true;
            });
        }

        public int ApplyDropRate(TPlayObject player, int baseChance)
        {
            return Guard(nameof(ApplyDropRate), 0, () => ApplyRate(baseChance, GetDropRatePercent(player), int.MaxValue));
        }

        public int CalculateDropChance(TPlayObject player, int baseChance) => ApplyDropRate(player, baseChance);

        public bool RollDropChance(TPlayObject player, int successCount, int totalCount)
        {
            return Guard(nameof(RollDropChance), false, () =>
            {
                if (totalCount <= 0)
                {
                    return false;
                }

                var adjustedSuccessCount = Math.Clamp(ApplyDropRate(player, successCount), 0, totalCount);
                return RollChance(adjustedSuccessCount, totalCount);
            });
        }

        public int GetLevel(TBaseObject player) => Guard(nameof(GetLevel), 0, () => player?.m_Abil?.Level ?? 0);
        public bool CheckLevel(TBaseObject player, string op, int level) => player != null && Compare(op, GetLevel(player), level);

        public int GetExp(TBaseObject player) => Guard(nameof(GetExp), 0, () => player?.m_Abil?.Exp ?? 0);
        public int GetMaxExp(TBaseObject player) => Guard(nameof(GetMaxExp), 0, () => player?.m_Abil?.MaxExp ?? 0);
        public bool CheckExp(TBaseObject player, string op, int amount) => player != null && Compare(op, GetExp(player), amount);

        public bool IsInRange(TBaseObject player, int x, int y, int range)
        {
            return Guard(nameof(IsInRange), false, () =>
            {
                if (player == null || range < 0)
                {
                    return false;
                }

                return Math.Abs(player.m_nCurrX - x) <= range && Math.Abs(player.m_nCurrY - y) <= range;
            });
        }

        public bool IsOnMap(TBaseObject player, string mapName, int instanceId = 0)
        {
            return Guard(nameof(IsOnMap), false, () =>
            {
                if (player == null || string.IsNullOrWhiteSpace(mapName))
                {
                    return false;
                }

                var normalizedMapName = mapName.Trim();
                return string.Equals(player.m_sMapName, normalizedMapName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(player.m_sMapFileName, normalizedMapName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(player.m_PEnvir?.sMapName, normalizedMapName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(player.m_PEnvir?.m_sMapFileName, normalizedMapName, StringComparison.OrdinalIgnoreCase);
            });
        }

        public ScriptHookResult SetMapTeleportTarget(
            PlayerMapTeleportRequest request,
            string mapName,
            int x,
            int y,
            ScriptHookResult decision = ScriptHookResult.Handled)
        {
            return Guard(nameof(SetMapTeleportTarget), ScriptHookResult.Continue, () =>
            {
                if (request == null || string.IsNullOrWhiteSpace(mapName))
                {
                    return ScriptHookResult.Continue;
                }

                request.TargetMapName = mapName.Trim();
                request.TargetX = x;
                request.TargetY = y;
                request.Decision = decision;
                return decision;
            });
        }

        public ScriptHookResult CancelMapTeleport(PlayerMapTeleportRequest request)
        {
            return Guard(nameof(CancelMapTeleport), ScriptHookResult.Continue, () =>
            {
                if (request == null)
                {
                    return ScriptHookResult.Continue;
                }

                request.Decision = ScriptHookResult.Cancel;
                return ScriptHookResult.Cancel;
            });
        }

        public bool Teleport(TBaseObject player, string mapName, int x, int y, int instanceId = 0)
        {
            return Guard(nameof(Teleport), false, () =>
            {
                if (player == null || string.IsNullOrWhiteSpace(mapName))
                {
                    return false;
                }

                var envir = M2Share.MapManager?.FindMap(mapName);
                if (envir == null)
                {
                    return false;
                }

                if (x > 0 && y > 0)
                {
                    player.SpaceMove(envir.sMapName, (short)x, (short)y, 0);
                }
                else
                {
                    player.MapRandomMove(envir.sMapName, 0);
                }

                Trace(player as TPlayObject, "TELEPORT " + envir.sMapName + " " + x + "," + y);
                return true;
            });
        }

        public bool RandomTeleport(TBaseObject player, string mapName)
        {
            return Guard(nameof(RandomTeleport), false, () =>
            {
                if (player == null || string.IsNullOrWhiteSpace(mapName))
                {
                    return false;
                }

                var envir = M2Share.MapManager?.FindMap(mapName);
                if (envir == null)
                {
                    return false;
                }

                player.SendRefMsg(Grobal2.RM_SPACEMOVE_FIRE, 0, 0, 0, 0, string.Empty);
                player.MapRandomMove(envir.sMapName, 0);
                Trace(player as TPlayObject, "RANDOMTELEPORT " + envir.sMapName);
                return true;
            });
        }

        public string GetCurrentMap(TBaseObject player)
        {
            return Guard(nameof(GetCurrentMap), string.Empty, () =>
            {
                if (player == null)
                {
                    return string.Empty;
                }

                return !string.IsNullOrWhiteSpace(player.m_sMapName)
                    ? player.m_sMapName
                    : player.m_sMapFileName ?? string.Empty;
            });
        }

        public int GetCurrentX(TBaseObject player) => Guard(nameof(GetCurrentX), 0, () => player?.m_nCurrX ?? 0);
        public int GetCurrentY(TBaseObject player) => Guard(nameof(GetCurrentY), 0, () => player?.m_nCurrY ?? 0);

        public bool MapMessage(TBaseObject source, string message, ChatType type = ChatType.System, int range = 0)
        {
            return Guard(nameof(MapMessage), false, () =>
            {
                if (source == null)
                {
                    return false;
                }

                var envir = ResolveMap(source);
                var mapName = envir?.sMapName ?? source.m_sMapName ?? source.m_sMapFileName;
                if (string.IsNullOrWhiteSpace(mapName))
                {
                    return false;
                }

                return MapMessageCore(envir, mapName, source.m_nCurrX, source.m_nCurrY, Math.Max(0, range), message, type, range > 0, source as TPlayObject);
            });
        }

        public bool MapMessage(string mapName, string message, ChatType type = ChatType.System, int instanceId = 0)
        {
            return Guard(nameof(MapMessage), false, () =>
            {
                var envir = ResolveMap(mapName);
                return MapMessageCore(envir, mapName, 0, 0, 0, message, type, false, null);
            });
        }

        public bool MapMessage(string mapName, int x, int y, int range, string message, ChatType type = ChatType.System, int instanceId = 0)
        {
            return Guard(nameof(MapMessage), false, () =>
            {
                var envir = ResolveMap(mapName);
                return MapMessageCore(envir, mapName, x, y, Math.Max(0, range), message, type, range > 0, null);
            });
        }

        public bool BroadcastMapMessage(TBaseObject source, string message, ChatType type = ChatType.System, int range = 0)
        {
            return MapMessage(source, message, type, range);
        }

        public bool BroadcastMapMessage(string mapName, string message, ChatType type = ChatType.System, int instanceId = 0)
        {
            return MapMessage(mapName, message, type, instanceId);
        }

        public bool BroadcastMapMessage(string mapName, int x, int y, int range, string message, ChatType type = ChatType.System, int instanceId = 0)
        {
            return MapMessage(mapName, x, y, range, message, type, instanceId);
        }

        public bool PlayEffect(TBaseObject player, int effect)
        {
            return Guard(nameof(PlayEffect), false, () =>
            {
                if (player == null || effect <= 0)
                {
                    return false;
                }

                Trace(player as TPlayObject, "SHOWEFFECT " + effect);
                return true;
            });
        }

        public bool MobFireBurn(TBaseObject owner, string mapName, int x, int y, int type, int seconds, int damage)
        {
            return Guard(nameof(MobFireBurn), false, () =>
            {
                if (owner == null
                    || string.IsNullOrWhiteSpace(mapName)
                    || x < 0
                    || y < 0
                    || type < 0
                    || seconds < 0
                    || damage < 0)
                {
                    return false;
                }

                var envir = M2Share.MapManager?.FindMap(mapName);
                if (envir == null)
                {
                    return false;
                }

                var oldEnvir = owner.m_PEnvir;
                owner.m_PEnvir = envir;
                try
                {
                    var fireBurnEvent = new FireBurnEvent(owner, x, y, type, seconds * 1000, damage);
                    M2Share.EventManager?.AddEvent(fireBurnEvent);
                    Trace(owner as TPlayObject, "MOBFIREBURN " + mapName + " " + x + "," + y + " type=" + type + " seconds=" + seconds + " damage=" + damage);
                    return true;
                }
                finally
                {
                    owner.m_PEnvir = oldEnvir;
                }
            });
        }

        public bool MonGen(string mapName, int x, int y, string monsterName, int count = 1, int instanceId = 0)
        {
            return Guard(nameof(MonGen), false, () =>
            {
                if (count <= 0)
                {
                    return true;
                }

                if (string.IsNullOrWhiteSpace(mapName) || string.IsNullOrWhiteSpace(monsterName))
                {
                    return false;
                }

                var envir = M2Share.MapManager?.FindMap(mapName);
                if (envir == null)
                {
                    return false;
                }

                var spawned = 0;
                for (var i = 0; i < count; i++)
                {
                    var mon = M2Share.UserEngine?.RegenMonsterByName(envir.sMapName, (short)x, (short)y, monsterName);
                    if (mon != null)
                    {
                        spawned++;
                    }
                }

                return spawned == count;
            });
        }

        public bool MonGenEx(string mapName, int x, int y, string monsterName, int range, int count = 1, int instanceId = 0)
        {
            return Guard(nameof(MonGenEx), false, () =>
            {
                if (count <= 0)
                {
                    return true;
                }

                if (string.IsNullOrWhiteSpace(mapName) || string.IsNullOrWhiteSpace(monsterName) || x <= 0 || y <= 0 || range <= 0)
                {
                    return false;
                }

                var envir = M2Share.MapManager?.FindMap(mapName);
                if (envir == null)
                {
                    return false;
                }

                var spawned = 0;
                for (var i = 0; i < count; i++)
                {
                    var rx = M2Share.RandomNumber.Random(range * 2 + 1) + (x - range);
                    var ry = M2Share.RandomNumber.Random(range * 2 + 1) + (y - range);
                    var mon = M2Share.UserEngine?.RegenMonsterByName(envir.sMapName, (short)rx, (short)ry, monsterName);
                    if (mon == null)
                    {
                        break;
                    }

                    spawned++;
                }

                return spawned == count;
            });
        }

        public bool MonGenMission(string mapName, int missionX, int missionY, int x, int y, string monsterName, int range, int count = 1, int instanceId = 0)
        {
            return Guard(nameof(MonGenMission), false, () =>
            {
                if (count <= 0)
                {
                    return true;
                }

                if (string.IsNullOrWhiteSpace(mapName) || string.IsNullOrWhiteSpace(monsterName) || x <= 0 || y <= 0 || range <= 0)
                {
                    return false;
                }

                var envir = M2Share.MapManager?.FindMap(mapName);
                if (envir == null)
                {
                    return false;
                }

                var spawned = 0;
                for (var i = 0; i < count; i++)
                {
                    var rx = M2Share.RandomNumber.Random(range * 2 + 1) + (x - range);
                    var ry = M2Share.RandomNumber.Random(range * 2 + 1) + (y - range);
                    var monster = M2Share.UserEngine?.RegenMonsterByName(envir.sMapName, (short)rx, (short)ry, monsterName);
                    if (monster == null)
                    {
                        break;
                    }

                    monster.m_boMission = true;
                    monster.m_nMissionX = (short)missionX;
                    monster.m_nMissionY = (short)missionY;
                    spawned++;
                }

                return spawned == count;
            });
        }

        public bool MonGen(string mapName, int x, int y, int monsterIndex, int count = 1, int instanceId = 0)
        {
            return Guard(nameof(MonGen), false, () =>
            {
                var monster = M2Share.UserEngine?.MonsterList?.FirstOrDefault(m => m.nIndex == monsterIndex);
                return monster is { } monsterInfo && !string.IsNullOrWhiteSpace(monsterInfo.sName)
                    && MonGen(mapName, x, y, monsterInfo.sName, count, instanceId);
            });
        }

        public int GetPlayerCountOnMap(string mapName, int instanceId = 0)
        {
            return Guard(nameof(GetPlayerCountOnMap), 0, () =>
            {
                if (string.IsNullOrWhiteSpace(mapName))
                {
                    return 0;
                }

                return M2Share.UserEngine?.GetMapHuman(mapName) ?? 0;
            });
        }

        public bool ClearMonsters(string mapName, int instanceId = 0) => MonClear(null, mapName, instanceId, string.Empty);

        public bool MonClear(TPlayObject player, string mapName, int instanceId = 1, string monsterName = "")
        {
            return Guard(nameof(MonClear), false, () =>
            {
                var envir = M2Share.MapManager?.FindMap(mapName);
                if (envir == null)
                {
                    return false;
                }

                var monsters = new List<TBaseObject>();
                M2Share.UserEngine?.GetMapMonster(envir, monsters);
                var killed = 0;
                foreach (var monster in monsters)
                {
                    if (monster == null || monster.m_boDeath || monster.m_boGhost)
                    {
                        continue;
                    }

                    if (monster.m_Master is TPlayObject)
                    {
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(monsterName)
                        && !string.Equals(monster.m_sCharName, monsterName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    monster.Die();
                    killed++;
                }

                Trace(player, "MONCLEAR " + mapName + " " + (string.IsNullOrWhiteSpace(monsterName) ? "*" : monsterName) + " -> " + killed);
                return true;
            });
        }

        public bool MonClear(string mapName, int instanceId = 1, string monsterName = "") => MonClear(null, mapName, instanceId, monsterName);

        public bool IsMonster(TBaseObject target)
        {
            return Guard(nameof(IsMonster), false, () => target != null && target.m_btRaceServer >= Grobal2.RC_ANIMAL);
        }

        public MonsterSnapshot GetMonsterInfo(TBaseObject monster)
        {
            return Guard(nameof(GetMonsterInfo), (MonsterSnapshot)null, () =>
                IsMonster(monster) ? new MonsterSnapshot(monster) : null);
        }

        public string GetMonsterName(TBaseObject monster)
        {
            return Guard(nameof(GetMonsterName), string.Empty, () => IsMonster(monster) ? monster.m_sCharName ?? string.Empty : string.Empty);
        }

        public int GetMonsterLevel(TBaseObject monster)
        {
            return Guard(nameof(GetMonsterLevel), 0, () => IsMonster(monster) ? monster.m_Abil?.Level ?? 0 : 0);
        }

        public int GetMonsterHp(TBaseObject monster)
        {
            return Guard(nameof(GetMonsterHp), 0, () => IsMonster(monster) ? monster.m_WAbil?.HP ?? monster.m_Abil?.HP ?? 0 : 0);
        }

        public int GetMonsterMaxHp(TBaseObject monster)
        {
            return Guard(nameof(GetMonsterMaxHp), 0, () => IsMonster(monster) ? monster.m_WAbil?.MaxHP ?? monster.m_Abil?.MaxHP ?? 0 : 0);
        }

        public bool IsMonsterAlive(TBaseObject monster)
        {
            return Guard(nameof(IsMonsterAlive), false, () => IsMonster(monster) && !monster.m_boDeath && !monster.m_boGhost);
        }

        public bool IsMonsterPet(TBaseObject monster)
        {
            return Guard(nameof(IsMonsterPet), false, () => IsMonster(monster) && monster.m_Master != null);
        }

        public TPlayObject GetMonsterOwnerPlayer(TBaseObject monster)
        {
            return Guard(nameof(GetMonsterOwnerPlayer), (TPlayObject)null, () => monster?.m_Master as TPlayObject ?? monster?.m_Master?.m_Master as TPlayObject);
        }

        public string GetMonsterOwnerName(TBaseObject monster)
        {
            return Guard(nameof(GetMonsterOwnerName), string.Empty, () => GetMonsterOwnerPlayer(monster)?.m_sCharName ?? monster?.m_Master?.m_sCharName ?? string.Empty);
        }

        public bool SetMonsterOwner(TBaseObject monster, TBaseObject owner)
        {
            return Guard(nameof(SetMonsterOwner), false, () =>
            {
                if (!IsMonster(monster))
                {
                    return false;
                }

                monster.m_Master = owner;
                if (owner?.m_SlaveList != null && !owner.m_SlaveList.Contains(monster))
                {
                    owner.m_SlaveList.Add(monster);
                }

                return true;
            });
        }

        public bool ClearMonsterOwner(TBaseObject monster)
        {
            return Guard(nameof(ClearMonsterOwner), false, () =>
            {
                if (!IsMonster(monster))
                {
                    return false;
                }

                var owner = monster.m_Master;
                if (owner?.m_SlaveList != null)
                {
                    owner.m_SlaveList.Remove(monster);
                }

                monster.m_Master = null;
                return true;
            });
        }

        public TBaseObject GetMonsterTarget(TBaseObject monster)
        {
            return Guard(nameof(GetMonsterTarget), (TBaseObject)null, () => IsMonster(monster) ? monster.m_TargetCret : null);
        }

        public bool SetMonsterTarget(TBaseObject monster, TBaseObject target)
        {
            return Guard(nameof(SetMonsterTarget), false, () =>
            {
                if (!IsMonster(monster))
                {
                    return false;
                }

                monster.SetTargetCreat(target);
                return true;
            });
        }

        public bool ClearMonsterTarget(TBaseObject monster)
        {
            return Guard(nameof(ClearMonsterTarget), false, () =>
            {
                if (!IsMonster(monster))
                {
                    return false;
                }

                monster.m_TargetCret = null;
                return true;
            });
        }

        public TBaseObject GetMonsterLastHitter(TBaseObject monster)
        {
            return Guard(nameof(GetMonsterLastHitter), (TBaseObject)null, () => IsMonster(monster) ? monster.m_LastHiter : null);
        }

        public TPlayObject GetMonsterLastHitterPlayer(TBaseObject monster)
        {
            return Guard(nameof(GetMonsterLastHitterPlayer), (TPlayObject)null, () => monster?.m_LastHiter as TPlayObject ?? monster?.m_LastHiter?.m_Master as TPlayObject);
        }

        public TBaseObject GetMonsterExpHitter(TBaseObject monster)
        {
            return Guard(nameof(GetMonsterExpHitter), (TBaseObject)null, () => IsMonster(monster) ? monster.m_ExpHitter : null);
        }

        public bool SetMonsterNoDrop(TBaseObject monster, bool noDropItem = true, bool noDropUseItem = true)
        {
            return Guard(nameof(SetMonsterNoDrop), false, () =>
            {
                if (!IsMonster(monster))
                {
                    return false;
                }

                monster.m_boNoDropItem = noDropItem;
                monster.m_boNoDropUseItem = noDropUseItem;
                return true;
            });
        }

        public bool AllowMonsterDrop(TBaseObject monster)
        {
            return SetMonsterNoDrop(monster, false, false);
        }

        public MonsterDropContext GetMonsterDropContext(TBaseObject monster, TBaseObject dropOwner)
        {
            return Guard(nameof(GetMonsterDropContext), (MonsterDropContext)null, () =>
                IsMonster(monster) ? new MonsterDropContext(monster, dropOwner) : null);
        }

        public TPlayObject GetMonsterDropOwnerPlayer(TBaseObject monster, TBaseObject dropOwner)
        {
            return Guard(nameof(GetMonsterDropOwnerPlayer), (TPlayObject)null, () => GetMonsterDropContext(monster, dropOwner)?.OwnerPlayer);
        }

        public ScriptHookResult SelectMonsterAiTarget(MonsterAiTargetSelectRequest request, TBaseObject target, ScriptHookResult decision = ScriptHookResult.Handled)
        {
            return Guard(nameof(SelectMonsterAiTarget), ScriptHookResult.Continue, () =>
            {
                if (request == null)
                {
                    return ScriptHookResult.Continue;
                }

                request.Target = target;
                request.Decision = decision;
                return decision;
            });
        }

        public ScriptHookResult CancelMonsterAiTarget(MonsterAiTargetSelectRequest request)
        {
            return SelectMonsterAiTarget(request, request?.CurrentTarget, ScriptHookResult.Cancel);
        }

        public ScriptHookResult SelectMonsterAiSkillTarget(MonsterAiSkillSelectRequest request, TBaseObject target, ScriptHookResult decision = ScriptHookResult.Handled)
        {
            return Guard(nameof(SelectMonsterAiSkillTarget), ScriptHookResult.Continue, () =>
            {
                if (request == null)
                {
                    return ScriptHookResult.Continue;
                }

                request.Target = target;
                request.Decision = decision;
                return decision;
            });
        }

        public ScriptHookResult CancelMonsterAiSkill(MonsterAiSkillSelectRequest request)
        {
            return SelectMonsterAiSkillTarget(request, request?.Target, ScriptHookResult.Cancel);
        }

        public ScriptHookResult SetMonsterAiMove(MonsterAiMoveRequest request, int x, int y, ScriptHookResult decision = ScriptHookResult.Handled)
        {
            return Guard(nameof(SetMonsterAiMove), ScriptHookResult.Continue, () =>
            {
                if (request == null)
                {
                    return ScriptHookResult.Continue;
                }

                request.LocationX = x;
                request.LocationY = y;
                request.Decision = decision;
                return decision;
            });
        }

        public ScriptHookResult CancelMonsterAiMove(MonsterAiMoveRequest request)
        {
            return SetMonsterAiMove(request, request?.RequestedX ?? 0, request?.RequestedY ?? 0, ScriptHookResult.Cancel);
        }

        public int GetPetCount(TBaseObject player)
        {
            return Guard(nameof(GetPetCount), 0, () => player?.m_SlaveList?.Count ?? 0);
        }

        public bool ClearPets(TBaseObject player)
        {
            return Guard(nameof(ClearPets), false, () =>
            {
                if (player?.m_SlaveList == null)
                {
                    return false;
                }

                for (var i = player.m_SlaveList.Count - 1; i >= 0; i--)
                {
                    player.m_SlaveList[i]?.Die();
                }

                player.m_SlaveList.Clear();
                return true;
            });
        }

        public bool GivePet(TBaseObject player, string monsterName, int petCount = 1, int petLevel = 0)
        {
            return Guard(nameof(GivePet), false, () =>
            {
                if (player == null || string.IsNullOrWhiteSpace(monsterName))
                {
                    return false;
                }

                if (petCount <= 0)
                {
                    return true;
                }

                var count = Math.Min(5, petCount);
                var made = 0;
                for (var i = 0; i < count; i++)
                {
                    if (player.MakeSlave(monsterName, petLevel, petLevel, 5, 0) != null)
                    {
                        made++;
                    }
                }

                return made == count;
            });
        }

        public bool GiveSkill(TPlayObject player, string spellNameOrId, int level = 0)
        {
            return Guard(nameof(GiveSkill), false, () =>
            {
                if (player == null || string.IsNullOrWhiteSpace(spellNameOrId))
                {
                    return false;
                }

                TMagic magic = null;
                if (int.TryParse(spellNameOrId, out var magicId))
                {
                    magic = M2Share.UserEngine?.FindMagic(magicId);
                }
                else
                {
                    magic = M2Share.UserEngine?.FindMagic(spellNameOrId);
                }

                if (magic == null)
                {
                    return false;
                }

                foreach (var existing in player.m_MagicList)
                {
                    if (existing?.wMagIdx == magic.wMagicID)
                    {
                        return true;
                    }
                }

                var userMagic = new TUserMagic
                {
                    MagicInfo = magic,
                    wMagIdx = magic.wMagicID,
                    btLevel = (byte)Math.Clamp(level, 0, 3),
                    btKey = 0,
                    nTranPoint = 0
                };
                player.m_MagicList.Add(userMagic);
                player.SendAddMagic(userMagic);
                player.RecalcAbilitys();
                return true;
            });
        }

        public bool RemoveSkill(TPlayObject player, string spellNameOrId)
        {
            return Guard(nameof(RemoveSkill), false, () =>
            {
                if (player == null || string.IsNullOrWhiteSpace(spellNameOrId))
                {
                    return false;
                }

                TMagic magic = null;
                if (int.TryParse(spellNameOrId, out var magicId))
                {
                    magic = M2Share.UserEngine?.FindMagic(magicId);
                }
                else
                {
                    magic = M2Share.UserEngine?.FindMagic(spellNameOrId);
                }

                if (magic == null)
                {
                    return false;
                }

                var removed = false;
                for (var i = player.m_MagicList.Count - 1; i >= 0; i--)
                {
                    if (player.m_MagicList[i]?.wMagIdx != magic.wMagicID)
                    {
                        continue;
                    }

                    var userMagic = player.m_MagicList[i];
                    player.m_MagicList.RemoveAt(i);
                    player.SendDelMagic(userMagic);
                    removed = true;
                }

                if (removed)
                {
                    player.RecalcAbilitys();
                }

                return removed;
            });
        }

        public bool ChangeLevel(TBaseObject player, int level)
        {
            return Guard(nameof(ChangeLevel), false, () =>
            {
                if (player?.m_Abil == null || level < 0 || level > ushort.MaxValue)
                {
                    return false;
                }

                var previous = player.m_Abil.Level;
                player.m_Abil.Level = (ushort)Math.Min(level, M2Share.MAXUPLEVEL);
                player.m_Abil.Exp = 0;
                player.HasLevelUp(previous);
                return true;
            });
        }

        public int GetRenewLevel(TPlayObject player)
        {
            return Guard(nameof(GetRenewLevel), 0, () => player?.m_btReLevel ?? 0);
        }

        public bool CheckRenewLevel(TPlayObject player, string op, int level)
        {
            return player != null && Compare(op, GetRenewLevel(player), level);
        }

        public bool RenewLevel(TPlayObject player, int renewLevel, int level = 0, int bonusPoint = 0)
        {
            return Guard(nameof(RenewLevel), false, () =>
            {
                if (player?.m_Abil == null || renewLevel < 0 || level < 0 || bonusPoint < 0)
                {
                    return false;
                }

                if (player.m_btReLevel + renewLevel > byte.MaxValue)
                {
                    return false;
                }

                player.m_btReLevel += (byte)renewLevel;
                if (level > 0)
                {
                    player.m_Abil.Level = (ushort)Math.Min(level, M2Share.MAXUPLEVEL);
                }

                if (M2Share.g_Config?.boReNewLevelClearExp == true)
                {
                    player.m_Abil.Exp = 0;
                }

                player.m_nBonusPoint += bonusPoint;
                player.SendMsg(player, Grobal2.RM_ADJUST_BONUS, 0, 0, 0, 0, string.Empty);
                player.HasLevelUp(0);
                player.RefShowName();
                return true;
            });
        }

        public bool ResetRenewLevel(TPlayObject player)
        {
            return Guard(nameof(ResetRenewLevel), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                player.m_btReLevel = 0;
                player.HasLevelUp(0);
                player.RefShowName();
                return true;
            });
        }

        public bool GiveExp(TBaseObject player, uint amount)
        {
            return Guard(nameof(GiveExp), false, () =>
            {
                if (player?.m_Abil == null || amount == 0)
                {
                    return player != null;
                }

                var gained = (int)Math.Min(amount, int.MaxValue);
                if (player is TPlayObject playObject)
                {
                    playObject.m_nLastGetExp = gained;
                }
                player.m_Abil.Exp = Math.Max(0, player.m_Abil.Exp + gained);
                player.SendMsg(player, Grobal2.RM_WINEXP, 0, gained, 0, 0, "");
                if (player is TPlayObject triggerPlayObject)
                {
                    triggerPlayObject.TriggerGetExpFunctionNpc();
                }

                while (player.m_Abil.MaxExp > 0 && player.m_Abil.Exp >= player.m_Abil.MaxExp && player.m_Abil.Level < M2Share.MAXUPLEVEL)
                {
                    var previous = player.m_Abil.Level;
                    player.m_Abil.Exp -= player.m_Abil.MaxExp;
                    player.m_Abil.Level++;
                    player.HasLevelUp(previous);
                }

                return true;
            });
        }

        public bool GiveExp(TBaseObject player, int amount) => GiveExp(player, (uint)Math.Max(0, amount));

        public bool ChangeExp(TBaseObject player, char operation, int amount)
        {
            return Guard(nameof(ChangeExp), false, () =>
            {
                if (player?.m_Abil == null || amount < 0)
                {
                    return false;
                }

                switch (operation)
                {
                    case '=':
                        player.m_Abil.Exp = amount;
                        break;
                    case '-':
                        player.m_Abil.Exp = Math.Max(0, player.m_Abil.Exp - amount);
                        break;
                    case '+':
                        return GiveExp(player, amount);
                    default:
                        return false;
                }

                Trace(player as TPlayObject, "CHANGEEXP " + operation + " " + amount);
                return true;
            });
        }

        public bool ChangeHp(TBaseObject player, char operation, int amount)
        {
            return ChangeHealthCore(player, operation, amount, isHp: true);
        }

        public bool ChangeMp(TBaseObject player, char operation, int amount)
        {
            return ChangeHealthCore(player, operation, amount, isHp: false);
        }

        private bool ChangeHealthCore(TBaseObject player, char operation, int amount, bool isHp)
        {
            return Guard(isHp ? nameof(ChangeHp) : nameof(ChangeMp), false, () =>
            {
                if (player?.m_WAbil == null || amount < 0)
                {
                    return false;
                }

                var current = isHp ? player.m_WAbil.HP : player.m_WAbil.MP;
                var max = isHp ? player.m_WAbil.MaxHP : player.m_WAbil.MaxMP;
                int next;
                switch (operation)
                {
                    case '=':
                        next = amount;
                        break;
                    case '-':
                        next = Math.Max(0, current - amount);
                        break;
                    case '+':
                        next = Math.Min(max, current + amount);
                        break;
                    default:
                        return false;
                }

                next = Math.Max(0, Math.Min(ushort.MaxValue, next));
                if (isHp)
                {
                    player.m_WAbil.HP = (ushort)next;
                }
                else
                {
                    player.m_WAbil.MP = (ushort)next;
                }

                player.SendRefMsg(Grobal2.RM_HEALTHSPELLCHANGED, 0, 0, 0, 0, string.Empty);
                Trace(player as TPlayObject, (isHp ? "HUMANHP " : "HUMANMP ") + operation + " " + amount);
                return true;
            });
        }

        public bool SetHair(TBaseObject player, byte hair)
        {
            return Guard(nameof(SetHair), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                player.m_btHair = hair;
                NotifyFeatureChanged(player);
                return true;
            });
        }

        public bool SetStallLook(TPlayObject player, int lookIndex)
        {
            return Guard(nameof(SetStallLook), false, () =>
            {
                if (player == null || lookIndex < 0 || lookIndex > 2)
                {
                    return false;
                }

                var vars = GetObjectVarList(player);
                if (!HasDynamicVar(vars, StallLookOriginalDressEffectVarKey))
                {
                    SetDynamicVar(
                        vars,
                        StallLookOriginalDressEffectVarKey,
                        player.m_btDressEffType.ToString(CultureInfo.InvariantCulture));
                }

                SetDynamicVar(vars, StallLookVarKey, lookIndex.ToString(CultureInfo.InvariantCulture));
                player.m_btDressEffType = (byte)lookIndex;
                NotifyFeatureChanged(player);
                Trace(player, "STALLLOOKS " + lookIndex.ToString(CultureInfo.InvariantCulture));
                return true;
            });
        }

        public int GetStallLook(TPlayObject player)
        {
            return Guard(nameof(GetStallLook), -1, () =>
            {
                if (player == null)
                {
                    return -1;
                }

                var raw = GetDynamicVar(GetObjectVarList(player), StallLookVarKey, string.Empty);
                return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                    ? value
                    : -1;
            });
        }

        public bool ClearStallLook(TPlayObject player)
        {
            return Guard(nameof(ClearStallLook), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                var vars = GetObjectVarList(player);
                var raw = GetDynamicVar(vars, StallLookOriginalDressEffectVarKey, string.Empty);
                if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var original))
                {
                    player.m_btDressEffType = (byte)Math.Clamp(original, byte.MinValue, byte.MaxValue);
                }

                ClearDynamicVar(vars, StallLookVarKey);
                ClearDynamicVar(vars, StallLookOriginalDressEffectVarKey);
                NotifyFeatureChanged(player);
                Trace(player, "STALLLOOKS CLEAR");
                return true;
            });
        }

        public bool SetChangeItemNameFlag(TPlayObject player, bool enabled)
        {
            return Guard(nameof(SetChangeItemNameFlag), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                player.m_boChangeItemNameFlag = enabled;
                Trace(player, "SETSCRIPTFLAG ChangeItemName=" + enabled);
                return true;
            });
        }

        public bool ToggleGender(TBaseObject player)
        {
            return Guard(nameof(ToggleGender), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                player.m_btGender = player.m_btGender == PlayGender.Man ? PlayGender.WoMan : PlayGender.Man;
                NotifyFeatureChanged(player);
                return true;
            });
        }

        public bool SetPKPoint(TBaseObject player, int value)
        {
            return Guard(nameof(SetPKPoint), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                player.m_nPkPoint = Math.Max(0, value);
                player.RefNameColor();
                return true;
            });
        }

        public bool SetAttackMode(TPlayObject player, int attackMode)
        {
            return Guard(nameof(SetAttackMode), false, () =>
            {
                if (player == null || attackMode < M2Share.HAM_ALL || attackMode > M2Share.HAM_PKATTACK)
                {
                    return false;
                }

                player.m_btAttatckMode = (byte)attackMode;
                player.SendDefMessage(Grobal2.SM_ATTACKMODE, player.m_btAttatckMode, 0, 0, 0, string.Empty);
                Trace(player, "ATTACKMODE " + attackMode);
                return true;
            });
        }

        public bool SetAdminMode(TPlayObject player, bool enabled)
        {
            return Guard(nameof(SetAdminMode), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                player.m_boAdminMode = enabled;
                Trace(player, "ADMINMODE " + enabled);
                return true;
            });
        }

        public bool SetSuperManMode(TPlayObject player, bool enabled)
        {
            return Guard(nameof(SetSuperManMode), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                player.m_boSuperMan = enabled;
                player.SysMsg(enabled ? M2Share.sSupermanMode : M2Share.sReleaseSupermanMode, MsgColor.Green, MsgType.Hint);
                Trace(player, "SUPERMANMODE " + enabled);
                return true;
            });
        }

        public bool SetObserverMode(TPlayObject player, bool enabled)
        {
            return Guard(nameof(SetObserverMode), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                player.m_boObMode = enabled;
                player.SysMsg(enabled ? M2Share.sObserverMode : M2Share.g_sReleaseObserverMode, MsgColor.Green, MsgType.Hint);
                Trace(player, "OBSERVERMODE " + enabled);
                return true;
            });
        }

        public bool SetDisableSendMsg(TPlayObject player, bool enabled)
        {
            return Guard(nameof(SetDisableSendMsg), false, () =>
            {
                if (player == null || string.IsNullOrWhiteSpace(player.m_sCharName))
                {
                    return false;
                }

                player.m_boFilterSendMsg = enabled;
                var saved = enabled ? M2Share.AddDisableSendMsgList(player.m_sCharName) : true;
                if (!enabled)
                {
                    M2Share.RemoveDisableSendMsgList(player.m_sCharName);
                }

                Trace(player, "DISABLESENDMSG " + enabled);
                return saved;
            });
        }

        public bool SetStatus(TBaseObject player, int statusType, int seconds)
        {
            return Guard(nameof(SetStatus), false, () =>
            {
                if (player == null
                    || statusType < player.m_wStatusTimeArr.GetLowerBound(0)
                    || statusType > player.m_wStatusTimeArr.GetUpperBound(0)
                    || seconds < 0)
                {
                    return false;
                }

                player.SetStatusTime(statusType, (ushort)Math.Min(ushort.MaxValue, seconds), false);
                player.m_dwStatusArrTick[statusType] = HUtil32.GetTickCount();
                player.m_nCharStatus = player.GetCharStatus();
                player.StatusChanged();
                Trace(player as TPlayObject, "SETSTATUS type=" + statusType + " seconds=" + seconds);
                return true;
            });
        }

        public bool IncreasePKPoint(TBaseObject player, int amount)
        {
            return Guard(nameof(IncreasePKPoint), false, () =>
            {
                if (player == null || amount <= 0)
                {
                    return player != null;
                }

                player.m_nPkPoint = Math.Max(0, player.m_nPkPoint + amount);
                player.RefNameColor();
                return true;
            });
        }

        public bool ReducePKPoint(TBaseObject player, int amount)
        {
            return Guard(nameof(ReducePKPoint), false, () =>
            {
                if (player == null || amount <= 0)
                {
                    return player != null;
                }

                player.m_nPkPoint = Math.Max(0, player.m_nPkPoint - amount);
                player.RefNameColor();
                return true;
            });
        }

        public bool GetFlag(TBaseObject player, int flagIndex, out bool value)
        {
            value = false;
            if (player == null || flagIndex <= 0)
            {
                return false;
            }

            var flagValue = false;
            var handled = Guard(nameof(GetFlag), false, () =>
            {
                flagValue = player.GetQuestFalgStatus(flagIndex) != 0;
                return true;
            });
            value = flagValue;
            return handled;
        }

        public bool GetFlag(TBaseObject player, int flagIndex)
        {
            return GetFlag(player, flagIndex, out var value) && value;
        }

        public bool SetFlag(TBaseObject player, int flagIndex, bool value)
        {
            return Guard(nameof(SetFlag), false, () =>
            {
                if (player == null || flagIndex <= 0)
                {
                    return false;
                }

                player.SetQuestFlagStatus(flagIndex, value ? 1 : 0);
                return true;
            });
        }

        public int GetMValue(TPlayObject player, int index)
        {
            return Guard(nameof(GetMValue), 0, () =>
            {
                if (player?.m_nMval == null || index < 0 || index >= player.m_nMval.Length)
                {
                    return 0;
                }

                return player.m_nMval[index];
            });
        }

        public bool SetMValue(TPlayObject player, int index, int value)
        {
            return Guard(nameof(SetMValue), false, () =>
            {
                if (player?.m_nMval == null || index < 0 || index >= player.m_nMval.Length)
                {
                    return false;
                }

                player.m_nMval[index] = value;
                Trace(player, "MOV M" + index + " " + value);
                return true;
            });
        }

        public int IncrementMValue(TPlayObject player, int index, int amount = 1)
        {
            return Guard(nameof(IncrementMValue), 0, () =>
            {
                if (player?.m_nMval == null || index < 0 || index >= player.m_nMval.Length)
                {
                    return 0;
                }

                player.m_nMval[index] += amount;
                Trace(player, "INC M" + index + " " + amount + " -> " + player.m_nMval[index]);
                return player.m_nMval[index];
            });
        }

        public int GetDValue(TPlayObject player, int index)
        {
            return Guard(nameof(GetDValue), 0, () =>
            {
                if (player?.m_DyVal == null || index < 0 || index >= player.m_DyVal.Length)
                {
                    return 0;
                }

                return player.m_DyVal[index];
            });
        }

        public bool SetDValue(TPlayObject player, int index, int value)
        {
            return Guard(nameof(SetDValue), false, () =>
            {
                if (player?.m_DyVal == null || index < 0 || index >= player.m_DyVal.Length)
                {
                    return false;
                }

                player.m_DyVal[index] = value;
                Trace(player, "MOV D" + index + " " + value);
                return true;
            });
        }

        public int RandomMValue(TPlayObject player, int index, int maxExclusive)
        {
            return RandomMValue(player, index, 0, maxExclusive);
        }

        public int RandomMValue(TPlayObject player, int index, int minInclusive, int maxExclusive)
        {
            return Guard(nameof(RandomMValue), 0, () =>
            {
                var value = RandomRange(minInclusive, maxExclusive);
                SetMValue(player, index, value);
                Trace(player, "MOVR M" + index + " " + minInclusive + ".." + maxExclusive + " -> " + value);
                return value;
            });
        }

        public int RandomDValue(TPlayObject player, int index, int maxExclusive)
        {
            return RandomDValue(player, index, 0, maxExclusive);
        }

        public int RandomDValue(TPlayObject player, int index, int minInclusive, int maxExclusive)
        {
            return Guard(nameof(RandomDValue), 0, () =>
            {
                var value = RandomRange(minInclusive, maxExclusive);
                SetDValue(player, index, value);
                Trace(player, "MOVR D" + index + " " + minInclusive + ".." + maxExclusive + " -> " + value);
                return value;
            });
        }

        public bool IsQuestActive(TBaseObject player, int questIndex)
        {
            return Guard(nameof(IsQuestActive), false, () => player != null && questIndex > 0 && player.GetQuestUnitOpenStatus(questIndex) != 0);
        }

        public bool IsQuestCompleted(TBaseObject player, int questIndex)
        {
            return Guard(nameof(IsQuestCompleted), false, () => player != null && questIndex > 0 && player.GetQuestUnitStatus(questIndex) != 0);
        }

        public QuestDefinition GetQuestDefinition(int questIndex)
        {
            return Guard(nameof(GetQuestDefinition), (QuestDefinition)null, () =>
                TryGetQuestDefinition(questIndex, out var definition) ? definition : null);
        }

        public QuestDefinition GetQuestDefinition(string questKey)
        {
            return Guard(nameof(GetQuestDefinition), (QuestDefinition)null, () =>
                TryGetQuestDefinition(questKey, out var definition) ? definition : null);
        }

        public bool TryGetQuestDefinition(int questIndex, out QuestDefinition definition)
        {
            definition = null;
            if (questIndex <= 0)
            {
                return false;
            }

            return TryGetQuestDefinition(BuildQuestDefinitionKey(questIndex), out definition);
        }

        public bool TryGetQuestDefinition(string questKey, out QuestDefinition definition)
        {
            definition = null;
            if (string.IsNullOrWhiteSpace(questKey))
            {
                return false;
            }

            QuestDefinition found = null;
            var handled = Guard(nameof(TryGetQuestDefinition), false, () =>
            {
                var registry = M2Share.CSharpScriptManager?.CurrentRegistry?.Quests;
                if (registry == null)
                {
                    return false;
                }

                if (registry.TryGet(questKey, out found))
                {
                    return true;
                }

                return int.TryParse(questKey.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var index)
                    && index > 0
                    && registry.TryGet(BuildQuestDefinitionKey(index), out found);
            });

            definition = found;
            return handled;
        }

        public RouteDefinition GetRouteDefinition(string routeKey)
        {
            return Guard(nameof(GetRouteDefinition), (RouteDefinition)null, () =>
                TryGetRouteDefinition(routeKey, out var definition) ? definition : null);
        }

        public bool TryGetRouteDefinition(string routeKey, out RouteDefinition definition)
        {
            definition = null;
            if (string.IsNullOrWhiteSpace(routeKey))
            {
                return false;
            }

            RouteDefinition found = null;
            var handled = Guard(nameof(TryGetRouteDefinition), false, () =>
            {
                var registry = M2Share.CSharpScriptManager?.CurrentRegistry?.Routes;
                if (registry != null && registry.Count > 0)
                {
                    var provider = new CSharpRouteProvider(registry.Definitions);
                    found = provider.GetByKey(routeKey);
                    if (found != null)
                    {
                        return true;
                    }
                }

                RecordRouteTxtModeBlockedIfPresent(routeKey);
                return false;
            });

            definition = found;
            return handled;
        }

        public IReadOnlyList<RouteStep> GetRouteSteps(string routeKey)
        {
            return Guard(nameof(GetRouteSteps), (IReadOnlyList<RouteStep>)Array.Empty<RouteStep>(), () =>
                TryGetRouteDefinition(routeKey, out var definition) && definition?.Route != null
                    ? definition.Route
                    : Array.Empty<RouteStep>());
        }

        public QuestStatusSnapshot GetQuestStatus(TBaseObject player, int questIndex)
        {
            return Guard(nameof(GetQuestStatus), (QuestStatusSnapshot)null, () =>
            {
                if (player == null || questIndex <= 0)
                {
                    return null;
                }

                TryGetQuestDefinition(questIndex, out var definition);
                return BuildQuestStatus(player, questIndex, definition);
            });
        }

        public QuestRewardSnapshot GetQuestRewards(int questIndex)
        {
            return Guard(nameof(GetQuestRewards), (QuestRewardSnapshot)null, () =>
            {
                return TryGetQuestDefinition(questIndex, out var definition)
                    ? BuildQuestRewardSnapshot(definition)
                    : null;
            });
        }

        public bool CanAcceptQuest(TBaseObject player, int questIndex)
        {
            return Guard(nameof(CanAcceptQuest), false, () =>
                player != null
                && questIndex > 0
                && !IsQuestActive(player, questIndex)
                && !IsQuestCompleted(player, questIndex));
        }

        public bool AcceptQuest(TBaseObject player, int questIndex)
        {
            return Guard(nameof(AcceptQuest), false, () =>
            {
                if (player == null || questIndex <= 0)
                {
                    return false;
                }

                player.SetQuestUnitOpenStatus(questIndex, 1);
                return true;
            });
        }

        public bool CanFinishQuest(TBaseObject player, int questIndex)
        {
            return Guard(nameof(CanFinishQuest), false, () =>
            {
                var status = GetQuestStatus(player, questIndex);
                return status != null && status.ReadyToFinish;
            });
        }

        public bool FinishQuest(TBaseObject player, int questIndex, int selectedItemIndex = -1)
        {
            return Guard(nameof(FinishQuest), false, () =>
            {
                if (player == null || questIndex <= 0)
                {
                    return false;
                }

                player.SetQuestUnitStatus(questIndex, 1);
                return true;
            });
        }

        public bool CompleteQuest(TBaseObject player, int questIndex, int selectedItemIndex = -1, bool consumeRequiredItems = true)
        {
            return Guard(nameof(CompleteQuest), false, () =>
            {
                if (player == null || questIndex <= 0 || !CanFinishQuest(player, questIndex))
                {
                    return false;
                }

                if (!TryGetQuestDefinition(questIndex, out var definition))
                {
                    return FinishQuest(player, questIndex, selectedItemIndex);
                }

                if (!CanGrantQuestRewardsCore(player, definition, selectedItemIndex, out _))
                {
                    return false;
                }

                if (consumeRequiredItems && !TakeQuestRequiredItems(player, questIndex))
                {
                    return false;
                }

                return GrantQuestRewards(player, questIndex, selectedItemIndex)
                    && FinishQuest(player, questIndex, selectedItemIndex);
            });
        }

        public bool AbandonQuest(TBaseObject player, int questIndex)
        {
            return Guard(nameof(AbandonQuest), false, () =>
            {
                if (player == null || questIndex <= 0)
                {
                    return false;
                }

                player.SetQuestUnitOpenStatus(questIndex, 0);
                ClearQuestProgress(player, questIndex);
                return true;
            });
        }

        public int GetQuestProgress(TBaseObject player, int questIndex)
        {
            return Guard(nameof(GetQuestProgress), 0, () =>
            {
                var status = GetQuestStatus(player, questIndex);
                return status?.Progress ?? 0;
            });
        }

        public int GetQuestProgress(TBaseObject player, int questIndex, string objectiveKey)
        {
            return Guard(nameof(GetQuestProgress), 0, () => GetStoredQuestProgress(player, questIndex, objectiveKey));
        }

        public bool SetQuestProgress(TBaseObject player, int questIndex, int value)
        {
            return SetQuestProgress(player, questIndex, "default", value);
        }

        public bool SetQuestProgress(TBaseObject player, int questIndex, string objectiveKey, int value)
        {
            return Guard(nameof(SetQuestProgress), false, () =>
            {
                if (player == null || questIndex <= 0)
                {
                    return false;
                }

                return SetDynamicVar(
                    GetObjectVarList(player),
                    BuildQuestProgressVarKey(questIndex, objectiveKey),
                    Math.Max(0, value).ToString(CultureInfo.InvariantCulture));
            });
        }

        public int IncrementQuestProgress(TBaseObject player, int questIndex, int amount = 1, int maxValue = int.MaxValue)
        {
            return IncrementQuestProgress(player, questIndex, "default", amount, maxValue);
        }

        public int IncrementQuestProgress(TBaseObject player, int questIndex, string objectiveKey, int amount = 1, int maxValue = int.MaxValue)
        {
            return Guard(nameof(IncrementQuestProgress), 0, () =>
            {
                if (player == null || questIndex <= 0)
                {
                    return 0;
                }

                var current = GetStoredQuestProgress(player, questIndex, objectiveKey);
                var boundedMax = Math.Max(0, maxValue);
                var next = Math.Clamp(current + amount, 0, boundedMax);
                SetQuestProgress(player, questIndex, objectiveKey, next);
                return next;
            });
        }

        public int GetQuestKillProgress(TBaseObject player, int questIndex, string monsterName)
        {
            return GetQuestProgress(player, questIndex, BuildQuestKillProgressKey(monsterName));
        }

        public bool SetQuestKillProgress(TBaseObject player, int questIndex, string monsterName, int value)
        {
            return SetQuestProgress(player, questIndex, BuildQuestKillProgressKey(monsterName), value);
        }

        public int IncrementQuestKillProgress(TBaseObject player, int questIndex, string monsterName, int amount = 1, int maxValue = int.MaxValue)
        {
            return IncrementQuestProgress(player, questIndex, BuildQuestKillProgressKey(monsterName), amount, maxValue);
        }

        public bool ClearQuestProgress(TBaseObject player, int questIndex)
        {
            return Guard(nameof(ClearQuestProgress), false, () =>
            {
                if (player == null || questIndex <= 0)
                {
                    return false;
                }

                var vars = GetObjectVarList(player);
                if (vars == null)
                {
                    return false;
                }

                var prefix = BuildQuestProgressVarPrefix(questIndex);
                var keys = vars.Keys
                    .Where(key => key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    .ToArray();
                foreach (var key in keys)
                {
                    vars.Remove(key);
                }

                return true;
            });
        }

        public bool GetQuestFlag(TBaseObject player, int flagIndex)
        {
            return GetFlag(player, flagIndex);
        }

        public bool SetQuestFlag(TBaseObject player, int flagIndex, bool value)
        {
            return SetFlag(player, flagIndex, value);
        }

        public bool ClearQuestFlag(TBaseObject player, int flagIndex)
        {
            return SetFlag(player, flagIndex, false);
        }

        public bool CanGrantQuestRewards(TBaseObject player, int questIndex, int selectedItemIndex = -1)
        {
            return Guard(nameof(CanGrantQuestRewards), false, () =>
            {
                return player != null
                    && questIndex > 0
                    && TryGetQuestDefinition(questIndex, out var definition)
                    && CanGrantQuestRewardsCore(player, definition, selectedItemIndex, out _);
            });
        }

        public bool GrantQuestRewards(TBaseObject player, int questIndex, int selectedItemIndex = -1)
        {
            return Guard(nameof(GrantQuestRewards), false, () =>
            {
                if (player == null
                    || questIndex <= 0
                    || !TryGetQuestDefinition(questIndex, out var definition)
                    || !CanGrantQuestRewardsCore(player, definition, selectedItemIndex, out var itemRewards))
                {
                    return false;
                }

                if (definition.GoldReward > 0 && GiveGold(player, definition.GoldReward) != definition.GoldReward)
                {
                    return false;
                }

                if (definition.ExpReward > 0 && !GiveExp(player, definition.ExpReward))
                {
                    return false;
                }

                if (definition.CreditReward > 0)
                {
                    if (player is not TPlayObject playObject || GiveCredit(playObject, definition.CreditReward) != definition.CreditReward)
                    {
                        return false;
                    }
                }

                foreach (var reward in itemRewards)
                {
                    if (reward.Count > 0 && !GiveItem(player, reward.ItemName, reward.Count))
                    {
                        return false;
                    }
                }

                Trace(player as TPlayObject, "QUESTREWARD " + definition.Key + " selected=" + selectedItemIndex);
                return true;
            });
        }

        public bool TakeQuestRequiredItems(TBaseObject player, int questIndex)
        {
            return Guard(nameof(TakeQuestRequiredItems), false, () =>
            {
                if (player == null || questIndex <= 0 || !TryGetQuestDefinition(questIndex, out var definition))
                {
                    return false;
                }

                var requiredItems = BuildRequiredQuestItems(definition);
                foreach (var kv in requiredItems)
                {
                    if (!HasItem(player, kv.Key, kv.Value))
                    {
                        return false;
                    }
                }

                foreach (var kv in requiredItems)
                {
                    if (!TakeItem(player, kv.Key, kv.Value))
                    {
                        return false;
                    }
                }

                return true;
            });
        }

        public bool SetVar(TPlayObject player, string key, string value) => SetDynamicVar(GetObjectVarList(player), key, value);
        public string GetVar(TPlayObject player, string key, string defaultValue = "") => GetDynamicVar(GetObjectVarList(player), key, defaultValue);
        public bool SetGlobalVar(string key, string value) => SetDynamicVar(EnsureGlobalVarList(), key, value);
        public string GetGlobalVar(string key, string defaultValue = "") => GetDynamicVar(EnsureGlobalVarList(), key, defaultValue);
        public bool SetMapVar(TBaseObject player, string key, string value) => SetDynamicVar(GetMapVarList(player), key, value);
        public string GetMapVar(TBaseObject player, string key, string defaultValue = "") => GetDynamicVar(GetMapVarList(player), key, defaultValue);
        public bool SetMapVar(string mapName, string key, string value) => SetDynamicVar(GetMapVarList(mapName), key, value);
        public string GetMapVar(string mapName, string key, string defaultValue = "") => GetDynamicVar(GetMapVarList(mapName), key, defaultValue);

        public bool HasMapVar(TBaseObject player, string key) => HasDynamicVar(GetMapVarList(player), key);
        public bool HasMapVar(string mapName, string key) => HasDynamicVar(GetMapVarList(mapName), key);
        public bool ClearMapVar(TBaseObject player, string key) => ClearDynamicVar(GetMapVarList(player), key);
        public bool ClearMapVar(string mapName, string key) => ClearDynamicVar(GetMapVarList(mapName), key);

        public int GetMapInt(TBaseObject player, string key, int defaultValue = 0)
        {
            return Guard(nameof(GetMapInt), defaultValue, () =>
                int.TryParse(GetMapVar(player, key, defaultValue.ToString()), out var value) ? value : defaultValue);
        }

        public int GetMapInt(string mapName, string key, int defaultValue = 0)
        {
            return Guard(nameof(GetMapInt), defaultValue, () =>
                int.TryParse(GetMapVar(mapName, key, defaultValue.ToString()), out var value) ? value : defaultValue);
        }

        public bool SetMapInt(TBaseObject player, string key, int value)
        {
            return SetMapVar(player, key, value.ToString());
        }

        public bool SetMapInt(string mapName, string key, int value)
        {
            return SetMapVar(mapName, key, value.ToString());
        }

        public int IncrementMapInt(TBaseObject player, string key, int amount = 1)
        {
            return Guard(nameof(IncrementMapInt), 0, () =>
            {
                var value = GetMapInt(player, key) + amount;
                SetMapInt(player, key, value);
                return value;
            });
        }

        public int IncrementMapInt(string mapName, string key, int amount = 1)
        {
            return Guard(nameof(IncrementMapInt), 0, () =>
            {
                var value = GetMapInt(mapName, key) + amount;
                SetMapInt(mapName, key, value);
                return value;
            });
        }

        public int GetGlobalInt(string key, int defaultValue = 0)
        {
            return Guard(nameof(GetGlobalInt), defaultValue, () =>
                int.TryParse(GetGlobalVar(key, defaultValue.ToString()), out var value) ? value : defaultValue);
        }

        public bool SetGlobalInt(string key, int value)
        {
            return SetGlobalVar(key, value.ToString());
        }

        public int IncrementGlobalInt(string key, int amount = 1)
        {
            return Guard(nameof(IncrementGlobalInt), 0, () =>
            {
                var value = GetGlobalInt(key) + amount;
                SetGlobalInt(key, value);
                return value;
            });
        }

        public bool SaveGlobalValue(string fileName, string key, string value)
        {
            return SaveValue(fileName, "GLOBAL", key, value);
        }

        public bool SaveGlobalInt(string fileName, string key, int value)
        {
            return SaveGlobalValue(fileName, key, value.ToString());
        }

        public bool SetTimer(TPlayObject player, int timerIndex, int seconds)
        {
            return Guard(nameof(SetTimer), false, () =>
            {
                if (player?.AutoTimerStatus == null || timerIndex < 0 || timerIndex >= player.AutoTimerStatus.Length)
                {
                    return false;
                }

                player.AutoTimerStatus[timerIndex] = Math.Max(0, seconds) * 1000;
                player.AutoTimerTick[timerIndex] = HUtil32.GetTickCount();
                if (player.AutoTimerRunCount != null && timerIndex < player.AutoTimerRunCount.Length)
                {
                    player.AutoTimerRunCount[timerIndex] = 0;
                }

                return true;
            });
        }

        public bool SetTimer(TPlayObject player, string key, int seconds, byte type = 0) => SetTimer(player, key, seconds, type, false);

        public bool SetTimer(TPlayObject player, string key, string secondsToken, byte type = 0)
        {
            return int.TryParse(secondsToken, out var seconds) && SetTimer(player, key, seconds, type, false);
        }

        public bool SetTimer(TPlayObject player, string key, int seconds, byte type, bool global)
        {
            return Guard(nameof(SetTimer), false, () =>
            {
                if (string.IsNullOrWhiteSpace(key))
                {
                    return false;
                }

                if (global)
                {
                    GlobalTimers[key.Trim()] = DateTime.UtcNow.AddSeconds(Math.Max(0, seconds));
                    return true;
                }

                if (int.TryParse(key, out var timerIndex))
                {
                    return SetTimer(player, timerIndex, seconds);
                }

                return SetDynamicVar(player?.m_DynamicVarList, "__timer:" + key.Trim(), DateTime.UtcNow.AddSeconds(Math.Max(0, seconds)).ToString("O"));
            });
        }

        public bool ExpireTimer(TPlayObject player, int timerIndex)
        {
            return Guard(nameof(ExpireTimer), false, () =>
            {
                if (player?.AutoTimerStatus == null || timerIndex < 0 || timerIndex >= player.AutoTimerStatus.Length)
                {
                    return false;
                }

                player.AutoTimerStatus[timerIndex] = 0;
                player.AutoTimerTick[timerIndex] = 0;
                if (player.AutoTimerRunCount != null && timerIndex < player.AutoTimerRunCount.Length)
                {
                    player.AutoTimerRunCount[timerIndex] = 0;
                }

                return true;
            });
        }

        public bool ExpireTimer(TPlayObject player, string key) => ExpireTimer(player, key, true);

        public bool ExpireTimer(TPlayObject player, string key, bool expireGlobal)
        {
            return Guard(nameof(ExpireTimer), false, () =>
            {
                if (string.IsNullOrWhiteSpace(key))
                {
                    return false;
                }

                if (expireGlobal)
                {
                    GlobalTimers.TryRemove(key.Trim(), out _);
                }

                if (int.TryParse(key, out var timerIndex))
                {
                    return ExpireTimer(player, timerIndex);
                }

                player?.m_DynamicVarList?.Remove("__timer:" + key.Trim());
                return true;
            });
        }

        public int GetTimerRemainingSeconds(TPlayObject player, string key, bool includeGlobal = true)
        {
            return Guard(nameof(GetTimerRemainingSeconds), 0, () =>
            {
                if (string.IsNullOrWhiteSpace(key))
                {
                    return 0;
                }

                var trimmed = key.Trim();
                if (includeGlobal && GlobalTimers.TryGetValue(trimmed, out var globalExpires))
                {
                    return RemainingSeconds(globalExpires);
                }

                if (int.TryParse(trimmed, out var timerIndex)
                    && player?.AutoTimerStatus != null
                    && timerIndex >= 0
                    && timerIndex < player.AutoTimerStatus.Length
                    && player.AutoTimerStatus[timerIndex] > 0)
                {
                    var elapsed = HUtil32.GetTickCount() - player.AutoTimerTick[timerIndex];
                    return Math.Max(0, (int)Math.Ceiling((player.AutoTimerStatus[timerIndex] - elapsed) / 1000.0));
                }

                var raw = GetDynamicVar(player?.m_DynamicVarList, "__timer:" + trimmed, string.Empty);
                return DateTime.TryParse(raw, null, System.Globalization.DateTimeStyles.RoundtripKind, out var expires)
                    ? RemainingSeconds(expires)
                    : 0;
            });
        }

        public bool CheckTimer(TPlayObject player, string key, string op, long seconds, bool includeGlobal = true)
        {
            return Compare(op, (long)GetTimerRemainingSeconds(player, key, includeGlobal), seconds);
        }

        public bool NameListContains(string listPath, string value)
        {
            return Guard(nameof(NameListContains), false, () =>
            {
                if (string.IsNullOrWhiteSpace(listPath) || string.IsNullOrWhiteSpace(value))
                {
                    return false;
                }

                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(NameListGate, 41, "GameSvr/Scripting/ScriptApi.cs :: NameListGate"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        if (TryGetCSharpNameList(listPath, createIfMissing: false, out var csharpList))
                        {
                            return csharpList.Contains(value);
                        }
                    }
                }

                var nameListKey = BuildNameListDefinitionKey(listPath);
                if (!ScriptModePolicy.CanRunTxtScript(nameListKey))
                {
                    RecordNameListTxtModeBlockedIfPresent(listPath, "ScriptApi." + nameof(NameListContains));
                    return false;
                }

                var path = ResolveEnvirPath(listPath);
                if (!File.Exists(path))
                {
                    return false;
                }

                return GetFileExecutor(path).Execute(() =>
                {
                    return File.ReadLines(path, Encoding.UTF8)
                        .Any(line => string.Equals(line.Trim(), value.Trim(), StringComparison.OrdinalIgnoreCase));
                });
            });
        }

        public bool CheckNameList(TPlayObject player, string listPath)
        {
            return NameListContains(listPath, player?.m_sCharName);
        }

        public bool AddNameToNameList(string listPath, string value)
        {
            return Guard(nameof(AddNameToNameList), false, () =>
            {
                if (string.IsNullOrWhiteSpace(listPath) || string.IsNullOrWhiteSpace(value))
                {
                    return false;
                }

                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(NameListGate, 41, "GameSvr/Scripting/ScriptApi.cs :: NameListGate"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        if (TryGetCSharpNameList(listPath, createIfMissing: true, out var csharpList))
                        {
                            csharpList.Add(value);
                            MarkRuntimeNameListState(csharpList);
                            SaveRuntimeScriptState();
                            return true;
                        }
                    }
                }

                var nameListKey = BuildNameListDefinitionKey(listPath);
                if (!ScriptModePolicy.CanRunTxtScript(nameListKey))
                {
                    RecordNameListTxtModeBlockedIfPresent(listPath, "ScriptApi." + nameof(AddNameToNameList));
                    return false;
                }

                var path = ResolveEnvirPath(listPath);
                Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
                return GetFileExecutor(path).Execute(() =>
                {
                    if (File.Exists(path)
                        && File.ReadLines(path, Encoding.UTF8).Any(line => string.Equals(line.Trim(), value.Trim(), StringComparison.OrdinalIgnoreCase)))
                    {
                        return true;
                    }

                    File.AppendAllText(path, value.Trim() + Environment.NewLine, Encoding.UTF8);
                    return true;
                });
            });
        }

        public bool AddNameList(TPlayObject player, string listPath)
        {
            return AddNameToNameList(listPath, player?.m_sCharName);
        }

        public bool AddUserDate(TPlayObject player, string listPath)
        {
            return AddUserDate(listPath, player?.m_sCharName);
        }

        public bool AddUserDate(string listPath, string value)
        {
            return Guard(nameof(AddUserDate), false, () =>
            {
                if (string.IsNullOrWhiteSpace(listPath) || string.IsNullOrWhiteSpace(value))
                {
                    return false;
                }

                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(NameListGate, 41, "GameSvr/Scripting/ScriptApi.cs :: NameListGate"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        if (TryGetCSharpNameList(listPath, createIfMissing: true, out var csharpList))
                        {
                            var trimmed = value.Trim();
                            if (FindNameListEntryByFirstToken(csharpList, trimmed) != null)
                            {
                                return true;
                            }

                            csharpList.Add(trimmed + "    " + DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                            MarkRuntimeNameListState(csharpList);
                            SaveRuntimeScriptState();
                            return true;
                        }
                    }
                }

                var nameListKey = BuildNameListDefinitionKey(listPath);
                if (!ScriptModePolicy.CanRunTxtScript(nameListKey))
                {
                    RecordNameListTxtModeBlockedIfPresent(listPath, "ScriptApi." + nameof(AddUserDate));
                    return false;
                }

                var path = ResolveEnvirPath(listPath);
                Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
                return GetFileExecutor(path).Execute(() =>
                {
                    var trimmed = value.Trim();
                    var lines = File.Exists(path)
                        ? File.ReadAllLines(path, Encoding.UTF8).ToList()
                        : new List<string>();

                    if (lines.Any(line => string.Equals(FirstToken(line), trimmed, StringComparison.OrdinalIgnoreCase)))
                    {
                        return true;
                    }

                    lines.Add(trimmed + "    " + DateTime.Today);
                    File.WriteAllLines(path, lines, Encoding.UTF8);
                    return true;
                });
            });
        }

        public bool RemoveNameFromNameList(string listPath, string value)
        {
            return Guard(nameof(RemoveNameFromNameList), false, () =>
            {
                if (string.IsNullOrWhiteSpace(listPath) || string.IsNullOrWhiteSpace(value))
                {
                    return false;
                }

                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(NameListGate, 41, "GameSvr/Scripting/ScriptApi.cs :: NameListGate"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        if (TryGetCSharpNameList(listPath, createIfMissing: true, out var csharpList))
                        {
                            csharpList.Remove(value);
                            MarkRuntimeNameListState(csharpList);
                            SaveRuntimeScriptState();
                            return true;
                        }
                    }
                }

                var nameListKey = BuildNameListDefinitionKey(listPath);
                if (!ScriptModePolicy.CanRunTxtScript(nameListKey))
                {
                    RecordNameListTxtModeBlockedIfPresent(listPath, "ScriptApi." + nameof(RemoveNameFromNameList));
                    return false;
                }

                var path = ResolveEnvirPath(listPath);
                if (!File.Exists(path))
                {
                    return true;
                }

                return GetFileExecutor(path).Execute(() =>
                {
                    var lines = File.ReadAllLines(path, Encoding.UTF8)
                        .Where(line => !string.Equals(line.Trim(), value.Trim(), StringComparison.OrdinalIgnoreCase))
                        .ToArray();
                    File.WriteAllLines(path, lines, Encoding.UTF8);
                    return true;
                });
            });
        }

        public bool DelNameList(TPlayObject player, string listPath)
        {
            return RemoveNameFromNameList(listPath, player?.m_sCharName);
        }

        public bool ClearNameList(string listPath)
        {
            return Guard(nameof(ClearNameList), false, () =>
            {
                if (string.IsNullOrWhiteSpace(listPath))
                {
                    return false;
                }

                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(NameListGate, 41, "GameSvr/Scripting/ScriptApi.cs :: NameListGate"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        if (TryGetCSharpNameList(listPath, createIfMissing: true, out var csharpList))
                        {
                            csharpList.Clear();
                            MarkRuntimeNameListState(csharpList);
                            SaveRuntimeScriptState();
                            return true;
                        }
                    }
                }

                var nameListKey = BuildNameListDefinitionKey(listPath);
                if (!ScriptModePolicy.CanRunTxtScript(nameListKey))
                {
                    RecordNameListTxtModeBlockedIfPresent(listPath, "ScriptApi." + nameof(ClearNameList));
                    return false;
                }

                var path = ResolveEnvirPath(listPath);
                Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
                return GetFileExecutor(path).Execute(() =>
                {
                    File.WriteAllText(path, string.Empty, Encoding.UTF8);
                    return true;
                });
            });
        }

        public bool DelUserDate(TPlayObject player, string listPath)
        {
            return DelUserDate(listPath, player?.m_sCharName);
        }

        public bool DelUserDate(string listPath, string value)
        {
            return Guard(nameof(DelUserDate), false, () =>
            {
                if (string.IsNullOrWhiteSpace(listPath) || string.IsNullOrWhiteSpace(value))
                {
                    return false;
                }

                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(NameListGate, 41, "GameSvr/Scripting/ScriptApi.cs :: NameListGate"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        if (TryGetCSharpNameList(listPath, createIfMissing: true, out var csharpList))
                        {
                            var trimmed = value.Trim();
                            var existing = FindNameListEntryByFirstToken(csharpList, trimmed);
                            if (existing != null)
                            {
                                csharpList.Remove(existing);
                                MarkRuntimeNameListState(csharpList);
                                SaveRuntimeScriptState();
                            }

                            return true;
                        }
                    }
                }

                var nameListKey = BuildNameListDefinitionKey(listPath);
                if (!ScriptModePolicy.CanRunTxtScript(nameListKey))
                {
                    RecordNameListTxtModeBlockedIfPresent(listPath, "ScriptApi." + nameof(DelUserDate));
                    return false;
                }

                var path = ResolveEnvirPath(listPath);
                if (!File.Exists(path))
                {
                    return true;
                }

                return GetFileExecutor(path).Execute(() =>
                {
                    var trimmed = value.Trim();
                    var lines = File.ReadAllLines(path, Encoding.UTF8)
                        .Where(line => !string.Equals(FirstToken(line), trimmed, StringComparison.OrdinalIgnoreCase))
                        .ToArray();
                    File.WriteAllLines(path, lines, Encoding.UTF8);
                    return true;
                });
            });
        }

        public string LoadValue(string fileName, string section, string key, string defaultValue = "")
        {
            return Guard(nameof(LoadValue), defaultValue ?? string.Empty, () =>
            {
                if (string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(key))
                {
                    return defaultValue ?? string.Empty;
                }

                var fallbackValue = defaultValue ?? string.Empty;
                var csharpResult = ValueTableExecutor.Execute(() =>
                {
                    if (!TryGetCSharpValueTable(fileName, createIfMissing: false, out var table))
                    {
                        return (Handled: false, Value: string.Empty);
                    }

                    if (table.TryGet(section, key, out var csharpValue))
                    {
                        return (Handled: true, Value: csharpValue);
                    }

                    table.Set(section, key, fallbackValue);
                    MarkRuntimeValueTableState(table);
                    ValueTableSourceFileSync.TryWriteValue(table, section, key, fallbackValue);
                    SaveRuntimeScriptState();
                    return (Handled: true, Value: fallbackValue);
                });
                if (csharpResult.Handled)
                {
                    return csharpResult.Value;
                }

                var valueTableKey = BuildValueTableDefinitionKey(fileName);
                if (!ScriptModePolicy.CanRunTxtScript(valueTableKey))
                {
                    TxtUsageTracker.RecordBlockedReadKey(BuildValueTableDiagnosticKey(fileName), "ScriptApi.LoadValue");
                    return fallbackValue;
                }

                var path = ResolveEnvirPath(fileName);
                return GetFileExecutor(path).Execute(() =>
                {
                    if (!File.Exists(path))
                    {
                        SaveValue(fileName, section, key, fallbackValue);
                        return fallbackValue;
                    }

                    var currentSection = string.Empty;
                    foreach (var rawLine in File.ReadLines(path, Encoding.UTF8))
                    {
                        var line = rawLine.Trim();
                        if (line.Length == 0 || line.StartsWith(";", StringComparison.Ordinal))
                        {
                            continue;
                        }

                        if (line.StartsWith("[", StringComparison.Ordinal) && line.EndsWith("]", StringComparison.Ordinal))
                        {
                            currentSection = line.Substring(1, line.Length - 2).Trim();
                            continue;
                        }

                        if (!string.Equals(currentSection, section ?? string.Empty, StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        var equalsIndex = line.IndexOf('=');
                        if (equalsIndex <= 0)
                        {
                            continue;
                        }

                        var lineKey = line.Substring(0, equalsIndex).Trim();
                        if (string.Equals(lineKey, key, StringComparison.OrdinalIgnoreCase))
                        {
                            return line.Substring(equalsIndex + 1);
                        }
                    }

                    SaveValue(fileName, section, key, fallbackValue);
                    return fallbackValue;
                });
            });
        }

        public string LoadValue(TPlayObject player, string fileName, string section, string key, string defaultValue = "")
        {
            var result = LoadValue(fileName, section, key, defaultValue);
            Trace(player, "LOADVALUE " + fileName + " [" + section + "] " + key + " -> " + TruncForTrace(result));
            return result;
        }

        public bool CheckUserDate(TPlayObject player, string listPath, int dayCount, out int usedDays, out int remainingDays)
        {
            usedDays = 0;
            remainingDays = Math.Max(0, dayCount);
            if (player == null || string.IsNullOrWhiteSpace(player.m_sCharName))
            {
                return false;
            }

            var result = false;
            var outUsedDays = 0;
            var outRemainingDays = Math.Max(0, dayCount);
            var handled = Guard(nameof(CheckUserDate), false, () =>
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(NameListGate, 41, "GameSvr/Scripting/ScriptApi.cs :: NameListGate"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        if (TryGetCSharpNameList(listPath, createIfMissing: false, out var csharpList))
                        {
                            foreach (var rawLine in csharpList.Values)
                            {
                                var line = (rawLine ?? string.Empty).Trim();
                                if (line.Length == 0)
                                {
                                    continue;
                                }

                                var name = FirstToken(line);
                                if (!string.Equals(name, player.m_sCharName, StringComparison.OrdinalIgnoreCase))
                                {
                                    continue;
                                }

                                var dateToken = line.Substring(name.Length).Trim();
                                if (!TryParseLegacyDate(dateToken, out var date))
                                {
                                    return true;
                                }

                                outUsedDays = Math.Max(0, (int)Math.Round((DateTime.Today - date.Date).TotalDays));
                                outRemainingDays = Math.Max(0, dayCount - outUsedDays);
                                result = outRemainingDays <= 0;
                                return true;
                            }

                            return true;
                        }
                    }
                }

                var nameListKey = BuildNameListDefinitionKey(listPath);
                if (!ScriptModePolicy.CanRunTxtScript(nameListKey))
                {
                    RecordNameListTxtModeBlockedIfPresent(listPath, "ScriptApi." + nameof(CheckUserDate));
                    return true;
                }

                var path = ResolveEnvirPath(listPath);
                if (!File.Exists(path))
                {
                    return true;
                }

                GetFileExecutor(path).Execute(() =>
                {
                    foreach (var rawLine in File.ReadAllLines(path, Encoding.UTF8))
                    {
                        var line = rawLine.Trim();
                        if (line.Length == 0)
                        {
                            continue;
                        }

                        var name = FirstToken(line);
                        if (!string.Equals(name, player.m_sCharName, StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        var dateToken = line.Substring(name.Length).Trim();
                        if (!TryParseLegacyDate(dateToken, out var date))
                        {
                            return;
                        }

                        outUsedDays = Math.Max(0, (int)Math.Round((DateTime.Today - date.Date).TotalDays));
                        outRemainingDays = Math.Max(0, dayCount - outUsedDays);
                        result = outRemainingDays <= 0;
                        return;
                    }
                });

                return true;
            });

            usedDays = outUsedDays;
            remainingDays = outRemainingDays;
            return handled && result;
        }

        public bool AppendLineToTextFile(string relativePath, string line, Encoding encoding = null)
        {
            return Guard(nameof(AppendLineToTextFile), false, () =>
            {
                if (string.IsNullOrWhiteSpace(relativePath))
                {
                    return false;
                }

                var path = ResolveEnvirPath(relativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
                return GetFileExecutor(path).Execute(() =>
                {
                    File.AppendAllText(path, (line ?? string.Empty) + Environment.NewLine, encoding ?? Encoding.UTF8);
                    return true;
                });
            });
        }

        public string ReadRandomLine(string relativePath, string defaultValue = "")
        {
            return Guard(nameof(ReadRandomLine), defaultValue ?? string.Empty, () =>
            {
                if (string.IsNullOrWhiteSpace(relativePath))
                {
                    return defaultValue ?? string.Empty;
                }

                var path = ResolveEnvirPath(relativePath);
                if (!File.Exists(path))
                {
                    return defaultValue ?? string.Empty;
                }

                return GetFileExecutor(path).Execute(() =>
                {
                    var lines = File.ReadAllLines(path, Encoding.UTF8)
                        .Select(line => line.Trim())
                        .Where(line => line.Length > 0 && !line.StartsWith(";", StringComparison.Ordinal))
                        .ToArray();
                    if (lines.Length == 0)
                    {
                        return defaultValue ?? string.Empty;
                    }

                    var index = M2Share.RandomNumber != null ? M2Share.RandomNumber.Random(lines.Length) : Random.Shared.Next(lines.Length);
                    return lines[index];
                });
            });
        }

        public int ReadRandomIntLine(string relativePath, int defaultValue = 0)
        {
            var line = ReadRandomLine(relativePath, defaultValue.ToString());
            return int.TryParse(line, out var value) ? value : defaultValue;
        }

        public bool SaveValue(string fileName, string section, string key, string value)
        {
            return Guard(nameof(SaveValue), false, () =>
            {
                if (string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(key))
                {
                    return false;
                }

                var handledByCSharp = ValueTableExecutor.Execute(() =>
                {
                    if (!TryGetCSharpValueTable(fileName, createIfMissing: true, out var table))
                    {
                        return false;
                    }

                    table.Set(section, key, value ?? string.Empty);
                    MarkRuntimeValueTableState(table);
                    ValueTableSourceFileSync.TryWriteValue(table, section, key, value ?? string.Empty);
                    SaveRuntimeScriptState();
                    return true;
                });
                if (handledByCSharp)
                {
                    return true;
                }

                if (!ScriptModePolicy.CanRunTxtScript(BuildValueTableDefinitionKey(fileName)))
                {
                    return false;
                }

                var path = ResolveEnvirPath(fileName);
                Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
                return GetFileExecutor(path).Execute(() =>
                {
                    var lines = File.Exists(path)
                        ? File.ReadAllLines(path, Encoding.UTF8).ToList()
                        : new List<string>();

                    UpsertIniValue(lines, section ?? string.Empty, key.Trim(), value ?? string.Empty);
                    File.WriteAllLines(path, lines, Encoding.UTF8);
                    return true;
                });
            });
        }

        public bool SaveValue(TPlayObject player, string fileName, string section, string key, string value)
        {
            var ok = SaveValue(fileName, section, key, value);
            Trace(player, "SAVEVALUE " + fileName + " [" + section + "] " + key + " = " + TruncForTrace(value));
            return ok;
        }

        public bool AddToGuild(TPlayObject player, string guildName)
        {
            return Guard(nameof(AddToGuild), false, () =>
            {
                if (player == null || string.IsNullOrWhiteSpace(guildName) || player.m_MyGuild != null)
                {
                    return false;
                }

                var guild = M2Share.GuildManager?.FindGuild(guildName.Trim());
                if (guild == null || guild.IsMember(player.m_sCharName))
                {
                    return false;
                }

                guild.AddMember(player);
                player.m_MyGuild = guild;
                player.m_sGuildRankName = guild.GetRankName(player, ref player.m_nGuildRankNo);
                player.RefShowName();
                player.SysMsg("你已加入行会: " + guild.sGuildName + " 当前封号为: " + player.m_sGuildRankName, MsgColor.Green, MsgType.Hint);
                return true;
            });
        }

        public bool TryRemoveFromGuild(TPlayObject player)
        {
            return Guard(nameof(TryRemoveFromGuild), false, () =>
            {
                if (player?.m_MyGuild == null)
                {
                    return false;
                }

                var guild = player.m_MyGuild;
                if (!GuildExitScriptService.TryRemoveGuildMember(
                    player,
                    guild,
                    player.m_sCharName,
                    guildMasterRemove: false,
                    triggerBefore: true,
                    triggerAfter: true,
                    notifyServerGroup: true,
                    out _))
                {
                    return false;
                }

                return true;
            });
        }

        public bool CreateGuild(TPlayObject player, string guildName)
        {
            return Guard(nameof(CreateGuild), false, () =>
            {
                if (player == null || string.IsNullOrWhiteSpace(guildName) || player.m_MyGuild != null)
                {
                    return false;
                }

                if (M2Share.GuildManager?.AddGuild(guildName.Trim(), player.m_sCharName) != true)
                {
                    return false;
                }

                var guild = M2Share.GuildManager.FindGuild(guildName.Trim());
                if (guild == null)
                {
                    return true;
                }

                player.m_MyGuild = guild;
                player.m_sGuildRankName = guild.GetRankName(player, ref player.m_nGuildRankNo);
                player.RefShowName();
                GuildCreationScriptService.TryRunCreateGuildFunctionLabel(player);
                return true;
            });
        }

        public bool HasGuild(TPlayObject player) => Guard(nameof(HasGuild), false, () => player?.m_MyGuild != null);

        public bool CreateGuild(TPlayObject player)
        {
            return Guard(nameof(CreateGuild), false, () =>
                SendLegacyNpcInputDialog(
                    player,
                    "请输入行会名称。",
                    "输入行会名称",
                    M2Share.sBUILDGUILDNOW,
                    "CREATEGUILD_INPUT"));
        }

        public bool RequestBuildGuild(TPlayObject player, string guildName)
        {
            return Guard(nameof(RequestBuildGuild), false, () =>
            {
                var result = 0;
                var guildNameFiltered = false;
                var normalizedGuildName = (guildName ?? string.Empty).Trim();
                if (player == null || normalizedGuildName.Length == 0)
                {
                    result = -4;
                }
                else if (player.m_MyGuild != null)
                {
                    result = -1;
                }
                else if (player.m_nGold < M2Share.g_Config.nBuildGuildPrice)
                {
                    result = -2;
                }
                else if (!HasItem(player, M2Share.g_Config.sWomaHorn, 1))
                {
                    result = -3;
                }
                else if (!M2Share.CheckGuildName(normalizedGuildName))
                {
                    result = -4;
                    guildNameFiltered = true;
                }
                else if (M2Share.GuildManager?.AddGuild(normalizedGuildName, player.m_sCharName) != true)
                {
                    result = -4;
                }

                if (result == 0)
                {
                    M2Share.UserEngine?.SendServerGroupMsg(Grobal2.SS_205, M2Share.nServerIndex, normalizedGuildName + "/" + player.m_sCharName);
                    TakeItem(player, M2Share.g_Config.sWomaHorn, 1);
                    TakeGold(player, M2Share.g_Config.nBuildGuildPrice);

                    player.m_MyGuild = M2Share.GuildManager?.MemberOfGuild(player.m_sCharName);
                    if (player.m_MyGuild != null)
                    {
                        player.m_sGuildRankName = player.m_MyGuild.GetRankName(player, ref player.m_nGuildRankNo);
                        player.RefShowName();
                    }

                    GuildCreationScriptService.TryRunCreateGuildFunctionLabel(player);

                    player.SendMsg(player.m_NPC ?? player, Grobal2.RM_BUILDGUILD_OK, 0, 0, 0, 0, string.Empty);
                    Trace(player, "BUILDGUILD " + normalizedGuildName);
                    return true;
                }

                if (guildNameFiltered && TryGotoCurrentNpcLabel(player, M2Share.sGUILDNAMEFILTER))
                {
                    Trace(player, "BUILDGUILD_FILTER " + normalizedGuildName);
                    return false;
                }

                player?.SendMsg(player.m_NPC ?? player, Grobal2.RM_BUILDGUILD_FAIL, 0, result, 0, 0, string.Empty);
                Trace(player, "BUILDGUILD_FAIL " + result.ToString(CultureInfo.InvariantCulture) + " " + normalizedGuildName);
                return false;
            });
        }

        public bool RequestGuildWar(TPlayObject player)
        {
            return Guard(nameof(RequestGuildWar), false, () =>
                SendLegacyNpcInputDialog(
                    player,
                    "请输入敌对行会名称。",
                    "输入敌对行会名称",
                    M2Share.sSCL_GUILDWAR,
                    "GUILDWAR_INPUT"));
        }

        public bool RequestGuildWar(TPlayObject player, string guildName)
        {
            return Guard(nameof(RequestGuildWar), false, () =>
            {
                var normalizedGuildName = (guildName ?? string.Empty).Trim();
                if (player == null || normalizedGuildName.Length == 0)
                {
                    return false;
                }

                if (M2Share.GuildManager?.FindGuild(normalizedGuildName) == null)
                {
                    player.SysMsg("行会 " + normalizedGuildName + " 不存在!!!", MsgColor.Red, MsgType.Hint);
                    return false;
                }

                if (player.m_nGold < M2Share.g_Config.nGuildWarPrice)
                {
                    player.SysMsg("你没有足够的金币!!!", MsgColor.Red, MsgType.Hint);
                    return false;
                }

                if (!player.IsGuildMaster())
                {
                    player.SysMsg("只有行会掌门人才能申请!!!", MsgColor.Red, MsgType.Hint);
                    return false;
                }

                TakeGold(player, M2Share.g_Config.nGuildWarPrice);
                player.ReQuestGuildWar(normalizedGuildName);
                Trace(player, "GUILDWAR " + normalizedGuildName);
                return true;
            });
        }

        private static bool SendLegacyNpcInputDialog(
            TPlayObject player,
            string prompt,
            string buttonText,
            string inputLabel,
            string tracePrefix)
        {
            if (player == null || string.IsNullOrWhiteSpace(inputLabel))
            {
                return false;
            }

            var npc = ResolveNpc(player);
            if (npc == null)
            {
                return false;
            }

            var dialog = new NpcDialog();
            dialog.Say(prompt ?? string.Empty);
            dialog.Button(buttonText ?? "输入", inputLabel);
            dialog.Close();

            player.m_NPC = npc;
            player.m_Script = null;
            npc.SendCSharpNpcDialog(player, dialog);
            Trace(player, tracePrefix + " " + NpcPageKeys.NormalizeLabel(inputLabel));
            return true;
        }

        public bool GiveGuildExp(TPlayObject player, uint amount)
        {
            return Guard(nameof(GiveGuildExp), false, () =>
            {
                if (player?.m_MyGuild == null)
                {
                    return false;
                }

                if (!player.m_MyGuild.GainExp(amount))
                {
                    return false;
                }

                Trace(player, "GIVEGUILDEXP " + player.m_MyGuild.sGuildName + " +" + amount + " -> " + player.m_MyGuild.Experience);
                return true;
            });
        }
        public bool ScheduleConquest(TPlayObject player, int conquestIndex)
        {
            return Guard(nameof(ScheduleConquest), false, () =>
            {
                if (player == null || conquestIndex < 0)
                {
                    return false;
                }

                var castle = ResolveCastle(conquestIndex);
                if (castle == null)
                {
                    player.SysMsg("你的请求被取消!!!", MsgColor.Red, MsgType.Hint);
                    return false;
                }

                if (!player.IsGuildMaster() || castle.IsMember(player))
                {
                    player.SysMsg("你的请求被取消!!!", MsgColor.Red, MsgType.Hint);
                    return false;
                }

                var itemName = M2Share.g_Config.sZumaPiece;
                if (!HasItem(player, itemName, 1))
                {
                    player.SysMsg("你没有" + itemName + "!!!", MsgColor.Red, MsgType.Hint);
                    return false;
                }

                if (!castle.AddAttackerInfo(player.m_MyGuild))
                {
                    player.SysMsg("你现在无法请求攻城!!!", MsgColor.Red, MsgType.Hint);
                    return false;
                }

                TakeItem(player, itemName, 1);
                Trace(player, "REQUESTCASTLEWAR " + conquestIndex.ToString(CultureInfo.InvariantCulture));
                return true;
            });
        }

        public bool TakeConquestGold(TPlayObject player, int conquestIndex, int amount)
        {
            return Guard(nameof(TakeConquestGold), false, () =>
            {
                var castle = ResolveCastle(conquestIndex);
                if (player == null || castle == null)
                {
                    return false;
                }

                var result = castle.WithDrawalGolds(player, amount);
                var message = result switch
                {
                    -4 => "输入的金币数不正确!!!",
                    -3 => "您无法携带更多的东西了。",
                    -2 => "该城内没有这么多金币.",
                    -1 => "只有行会 " + castle.OwnerGuildName + " 的掌门人才能使用!!!",
                    1 => string.Empty,
                    _ => "收回现金失败。"
                };

                if (result == 1)
                {
                    Trace(player, "CASTLE_WITHDRAW " + conquestIndex.ToString(CultureInfo.InvariantCulture) + " -" + amount.ToString(CultureInfo.InvariantCulture));
                    return true;
                }

                MessageBox(player, message);
                return false;
            });
        }

        public bool TakeConquestGold(TPlayObject player, int conquestIndex)
        {
            return Guard(nameof(TakeConquestGold), false, () =>
            {
                var castle = ResolveCastle(conquestIndex);
                if (player == null || castle == null)
                {
                    return false;
                }

                if (castle.TotalGold <= 0)
                {
                    MessageBox(player, "该城内没有这么多金币.");
                    return false;
                }

                return TakeConquestGold(player, conquestIndex, castle.TotalGold);
            });
        }

        public bool StoreConquestGold(TPlayObject player, int conquestIndex, int amount)
        {
            return Guard(nameof(StoreConquestGold), false, () =>
            {
                var castle = ResolveCastle(conquestIndex);
                if (player == null || castle == null)
                {
                    return false;
                }

                var result = castle.ReceiptGolds(player, amount);
                var message = result switch
                {
                    -4 => "输入的金币数不正确!!!",
                    -3 => "你已经达到在城内存放货物的限制了。",
                    -2 => "你没有那么多金币.",
                    -1 => "只有行会 " + castle.OwnerGuildName + " 的掌门人才能使用!!!",
                    1 => string.Empty,
                    _ => "贮藏现金失败。"
                };

                if (result == 1)
                {
                    Trace(player, "CASTLE_DEPOSIT " + conquestIndex.ToString(CultureInfo.InvariantCulture) + " +" + amount.ToString(CultureInfo.InvariantCulture));
                    return true;
                }

                MessageBox(player, message);
                return false;
            });
        }

        public bool SetConquestRate(TPlayObject player, int conquestIndex, int rate)
        {
            return Guard(nameof(SetConquestRate), false, () =>
            {
                var castle = ResolveCastle(conquestIndex);
                if (!CanUseCastleControl(player, castle))
                {
                    return false;
                }

                if (rate < 0 || rate > 100)
                {
                    player.SysMsg("税率设置不正确!!!", MsgColor.Red, MsgType.Hint);
                    return false;
                }

                M2Share.g_Config.nCastleTaxRate = rate;
                Trace(player, "CASTLE_RATE " + conquestIndex.ToString(CultureInfo.InvariantCulture) + " " + rate.ToString(CultureInfo.InvariantCulture));
                return true;
            });
        }
        public bool ConquestGuard(TPlayObject player, int conquestIndex, int archerIndex)
        {
            return Guard(nameof(ConquestGuard), false, () =>
            {
                var castle = ResolveCastle(conquestIndex);
                if (!CanUseCastleControl(player, castle))
                {
                    return false;
                }

                var index = archerIndex - 1;
                CastleDefenseHireStatus hireStatus = castle.GetArcherHireStatus(index);
                if (hireStatus == CastleDefenseHireStatus.InvalidIndex)
                {
                    player.SysMsg("指令错误!!!", MsgColor.Red, MsgType.Hint);
                    return false;
                }

                if (hireStatus == CastleDefenseHireStatus.AlreadyHired)
                {
                    player.SysMsg("早已雇佣!!!", MsgColor.Red, MsgType.Hint);
                    return false;
                }

                if (hireStatus == CastleDefenseHireStatus.UnderWar)
                {
                    player.SysMsg("现在无法雇佣!!!", MsgColor.Red, MsgType.Hint);
                    return false;
                }

                CastleTreasurySpendResult spendResult = castle.TrySpendGoldForSideEffect(
                    M2Share.g_Config.nHireArcherPrice,
                    () => M2Share.UserEngine != null
                          && castle.TryHireArcher(index, M2Share.UserEngine));
                if (spendResult == CastleTreasurySpendResult.InsufficientFunds)
                {
                    player.SysMsg("城内资金不足!!!", MsgColor.Red, MsgType.Hint);
                    return false;
                }
                if (spendResult == CastleTreasurySpendResult.SideEffectRejected)
                {
                    player.SysMsg("雇佣失败!!!", MsgColor.Red, MsgType.Hint);
                    return false;
                }
                castle.Save();

                player.SysMsg("雇佣成功.", MsgColor.Green, MsgType.Hint);
                Trace(player, "CASTLE_HIRE_ARCHER " + conquestIndex.ToString(CultureInfo.InvariantCulture) + " #" + archerIndex.ToString(CultureInfo.InvariantCulture));
                return true;
            });
        }

        public bool ConquestGate(TPlayObject player, int conquestIndex, int gateIndex)
        {
            return Guard(nameof(ConquestGate), false, () =>
            {
                var castle = ResolveCastle(conquestIndex);
                if (!CanUseCastleControl(player, castle))
                {
                    return false;
                }

                CastleTreasurySpendResult spendResult = castle.TrySpendGoldForSideEffect(
                    M2Share.g_Config.nRepairDoorPrice,
                    castle.RepairDoor);
                if (spendResult == CastleTreasurySpendResult.InsufficientFunds)
                {
                    player.SysMsg("城内资金不足!!!", MsgColor.Red, MsgType.Hint);
                    return false;
                }
                if (spendResult == CastleTreasurySpendResult.SideEffectRejected)
                {
                    player.SysMsg("城门不需要修理!!!", MsgColor.Green, MsgType.Hint);
                    return false;
                }
                castle.Save();
                player.SysMsg("修理成功。", MsgColor.Green, MsgType.Hint);
                Trace(player, "CASTLE_REPAIR_DOOR " + conquestIndex.ToString(CultureInfo.InvariantCulture));
                return true;
            });
        }

        public bool ConquestWall(TPlayObject player, int conquestIndex, int wallIndex)
        {
            return Guard(nameof(ConquestWall), false, () =>
            {
                var castle = ResolveCastle(conquestIndex);
                if (!CanUseCastleControl(player, castle))
                {
                    return false;
                }

                CastleTreasurySpendResult spendResult = castle.TrySpendGoldForSideEffect(
                    M2Share.g_Config.nRepairWallPrice,
                    () => castle.RepairWall(wallIndex));
                if (spendResult == CastleTreasurySpendResult.InsufficientFunds)
                {
                    player.SysMsg("城内资金不足!!!", MsgColor.Red, MsgType.Hint);
                    return false;
                }
                if (spendResult == CastleTreasurySpendResult.SideEffectRejected)
                {
                    player.SysMsg("城门不需要修理!!!", MsgColor.Green, MsgType.Hint);
                    return false;
                }
                castle.Save();
                player.SysMsg("修理成功。", MsgColor.Green, MsgType.Hint);
                Trace(player, "CASTLE_REPAIR_WALL " + conquestIndex.ToString(CultureInfo.InvariantCulture) + " #" + wallIndex.ToString(CultureInfo.InvariantCulture));
                return true;
            });
        }

        public bool ConquestSiege(TPlayObject player, int conquestIndex, int siegeIndex) => Unsupported(nameof(ConquestSiege), "攻城器械维修接口尚未迁移到 C# ScriptApi。");

        public bool SetConquestMainDoor(TPlayObject player, int conquestIndex, bool open)
        {
            return Guard(nameof(SetConquestMainDoor), false, () =>
            {
                var castle = ResolveCastle(conquestIndex);
                if (!CanUseCastleControl(player, castle))
                {
                    return false;
                }

                castle.MainDoorControl(!open);
                Trace(player, "CASTLE_MAIN_DOOR " + conquestIndex.ToString(CultureInfo.InvariantCulture) + " " + (open ? "OPEN" : "CLOSE"));
                return true;
            });
        }

        public bool SendConquestMessage(TPlayObject player, int conquestIndex, string message)
        {
            return Guard(nameof(SendConquestMessage), false, () =>
            {
                var castle = ResolveCastle(conquestIndex);
                if (!CanUseCastleControl(player, castle))
                {
                    return false;
                }

                if (string.IsNullOrWhiteSpace(message))
                {
                    return false;
                }

                if (!M2Share.g_Config.boSubkMasterSendMsg)
                {
                    player.SysMsg(M2Share.g_sSubkMasterMsgCanNotUseNowMsg, MsgColor.Red, MsgType.Hint);
                    return false;
                }

                M2Share.UserEngine?.SendBroadCastMsg(player.m_sCharName + ": " + message, MsgType.Castle);
                Trace(player, "CASTLE_MESSAGE " + TruncForTrace(message));
                return true;
            });
        }

        public bool IsCastleGuild(TPlayObject player, int castleIndex)
        {
            return Guard(nameof(IsCastleGuild), false, () =>
            {
                if (player?.m_MyGuild == null || castleIndex < 0)
                {
                    return false;
                }

                var castle = M2Share.CastleManager?.GetCastle(castleIndex);
                return castle?.IsMasterGuild(player.m_MyGuild) == true;
            });
        }

        private static TUserCastle ResolveCastle(int castleIndex)
        {
            return castleIndex < 0 ? null : M2Share.CastleManager?.GetCastle(castleIndex);
        }

        private bool CanUseCastleControl(TPlayObject player, TUserCastle castle)
        {
            if (player == null || castle == null)
            {
                return false;
            }

            if (castle.IsMasterGuild(player.m_MyGuild) && player.IsGuildMaster())
            {
                return true;
            }

            MessageBox(player, "只有行会 " + castle.OwnerGuildName + " 的掌门人才能使用!!!");
            return false;
        }

        public bool IsSameGuildOnMap(TPlayObject player, string mapName, int instanceId = 0)
        {
            return Guard(nameof(IsSameGuildOnMap), false, () =>
            {
                if (player?.m_MyGuild == null || string.IsNullOrWhiteSpace(mapName))
                {
                    return false;
                }

                var envir = M2Share.MapManager?.FindMap(mapName);
                if (envir == null)
                {
                    return false;
                }

                var count = 0;
                foreach (var human in M2Share.UserEngine?.PlayObjects ?? Enumerable.Empty<TPlayObject>())
                {
                    if (human == null || human.m_boDeath || human.m_boGhost || human.m_PEnvir != envir)
                    {
                        continue;
                    }

                    count++;
                    if (human.m_MyGuild != player.m_MyGuild)
                    {
                        return false;
                    }
                }

                return count > 0;
            });
        }

        public bool OpenGate(TPlayObject player, string mapName, int x, int y)
        {
            return Guard(nameof(OpenGate), false, () =>
            {
                var envir = M2Share.MapManager?.FindMap(mapName);
                return envir != null && M2Share.UserEngine?.OpenDoor(envir, x, y) == true;
            });
        }

        public bool CloseGate(TPlayObject player, string mapName, int x, int y)
        {
            return Guard(nameof(CloseGate), false, () =>
            {
                var envir = M2Share.MapManager?.FindMap(mapName);
                var door = envir?.GetDoor(x, y);
                if (door == null)
                {
                    return false;
                }

                envir.AssertMapShardWriteAccess();
                door.Status.boOpened = false;
                envir.RefreshDoorSpatialState(door.Status);
                return true;
            });
        }

        public bool OpenGate(TPlayObject player, int conquestIndex, int gateIndex)
        {
            return SetConquestGate(player, conquestIndex, gateIndex, open: true);
        }

        public bool CloseGate(TPlayObject player, int conquestIndex, int gateIndex)
        {
            return SetConquestGate(player, conquestIndex, gateIndex, open: false);
        }

        private bool SetConquestGate(TPlayObject player, int conquestIndex, int gateIndex, bool open)
        {
            return Guard(open ? nameof(OpenGate) : nameof(CloseGate), false, () =>
            {
                var castle = ResolveCastle(conquestIndex);
                if (!CanUseCastleControl(player, castle))
                {
                    return false;
                }

                if (!IsMainCastleGateIndex(gateIndex) || castle?.HasUsableMainDoor() != true)
                {
                    player.SysMsg("指令错误!!!", MsgColor.Red, MsgType.Hint);
                    return false;
                }

                castle.MainDoorControl(!open);
                Trace(player, "CASTLE_GATE " + conquestIndex.ToString(CultureInfo.InvariantCulture) + " #" + gateIndex.ToString(CultureInfo.InvariantCulture) + " " + (open ? "OPEN" : "CLOSE"));
                return true;
            });
        }

        private static bool IsMainCastleGateIndex(int gateIndex)
        {
            return gateIndex == 0 || gateIndex == 1;
        }

        public bool AddBuff(TBaseObject target, BuffType type, TBaseObject owner, int seconds, Stats stats = null, bool refreshStats = true, bool updateOnly = false, params int[] values)
        {
            return AddBuffCore(target, type.ToString(), seconds, stats) != null;
        }

        public Buff AddBuffFromSetBuffs(TBaseObject target, BuffType type, TBaseObject owner, int seconds, bool refreshStats = true, bool updateOnly = false, params int[] values)
        {
            return AddBuffCore(target, type.ToString(), seconds, LoadBuffStatsFromSetBuffs(type.ToString()));
        }

        public bool GiveBuff(TPlayObject player, string buffTypeName, int seconds, bool refreshStats = true, params string[] extraStatPairs)
        {
            return Guard(nameof(GiveBuff), false, () =>
            {
                if (player == null || string.IsNullOrWhiteSpace(buffTypeName))
                {
                    return false;
                }

                var stats = LoadBuffStatsFromSetBuffs(buffTypeName);
                foreach (var pair in extraStatPairs ?? Array.Empty<string>())
                {
                    AddStatPair(stats, pair);
                }

                return AddBuffCore(player, buffTypeName, seconds, stats) != null;
            });
        }

        public bool RemoveBuff(TBaseObject target, BuffType type) => RemoveBuff(target, type.ToString());

        public bool RemoveBuff(TBaseObject target, string buffTypeName)
        {
            return Guard(nameof(RemoveBuff), false, () =>
            {
                if (target == null || string.IsNullOrWhiteSpace(buffTypeName))
                {
                    return false;
                }

                var vars = GetObjectVarList(target);
                return vars != null && vars.Remove("__buff:" + buffTypeName.Trim());
            });
        }

        public bool HasBuff(TBaseObject target, BuffType type) => HasBuff(target, type.ToString());

        public bool HasBuff(TBaseObject target, string buffTypeName)
        {
            return Guard(nameof(HasBuff), false, () =>
            {
                if (target == null || string.IsNullOrWhiteSpace(buffTypeName))
                {
                    return false;
                }

                var raw = GetDynamicVar(GetObjectVarList(target), "__buff:" + buffTypeName.Trim(), string.Empty);
                if (string.IsNullOrWhiteSpace(raw))
                {
                    return false;
                }

                if (!DateTime.TryParse(raw, null, System.Globalization.DateTimeStyles.RoundtripKind, out var expiresUtc))
                {
                    return true;
                }

                if (expiresUtc == DateTime.MinValue || expiresUtc > DateTime.UtcNow)
                {
                    return true;
                }

                RemoveBuff(target, buffTypeName);
                return false;
            });
        }

        public bool CheckBuff(TPlayObject player, string buffTypeName) => HasBuff(player, buffTypeName);

        public Stats LoadBuffStatsFromSetBuffs(string buffKey)
        {
            return Guard(nameof(LoadBuffStatsFromSetBuffs), new Stats(), () =>
            {
                var stats = new Stats();
                if (string.IsNullOrWhiteSpace(buffKey))
                {
                    return stats;
                }

                var definition = M2Share.CSharpScriptManager?.CurrentRegistry?.RootConfigs?.SetBuffs;
                if (definition == null)
                {
                    return stats;
                }

                foreach (var line in definition.Lines)
                {
                    if (string.IsNullOrWhiteSpace(line))
                    {
                        continue;
                    }

                    var parts = line.Split(';', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length == 0 || !string.Equals(parts[0].Trim(), buffKey.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    for (var i = 1; i < parts.Length; i++)
                    {
                        AddStatPair(stats, parts[i]);
                    }

                    break;
                }

                return stats;
            });
        }

        public bool CreateHero(TPlayObject player)
        {
            return Guard(nameof(CreateHero), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                var existing = GetAttachedHero(player);
                if (existing != null)
                {
                    Trace(player, "CREATEHERO exists " + GetPlayerDisplayName(existing));
                    return true;
                }

                var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(player);
                var hero = CreateLimitedAttachedHero(player, snapshot);
                if (hero == null)
                {
                    return false;
                }

                LimitedHeroSnapshots.Upsert(player, LimitedHeroSnapshots.Capture(player, hero, sealedState: false));
                hero.TriggerHeroLoginFunctionNpc();
                Trace(player, "CREATEHERO " + GetPlayerDisplayName(hero));
                Hint(player, snapshot?.boSealed == true ? "英雄已召回。" : "英雄已召唤。");
                return true;
            });
        }

        public bool DeleteHero(TPlayObject player)
        {
            return Guard(nameof(DeleteHero), false, () =>
            {
                var removedOnline = RemoveAttachedHeroes(player, "DELETEHERO", seal: false);
                var removedSnapshots = LimitedHeroSnapshots.RemoveAll(player);
                if (removedOnline > 0)
                {
                    return true;
                }

                if (removedSnapshots > 0)
                {
                    Hint(player, "英雄已删除。");
                    Trace(player, "DELETEHERO snapshots=" + removedSnapshots.ToString(CultureInfo.InvariantCulture));
                    return true;
                }

                return false;
            });
        }

        public bool AssessHero(TPlayObject player)
        {
            return Guard(nameof(AssessHero), false, () =>
            {
                if (TryResolveScriptHeroOwnerAndRuntime(player, out var owner, out var hero))
                {
                    hero.m_ScriptCommandState ??= new PlayerScriptCommandState();
                    hero.m_ScriptCommandState.HeroAssessed = true;
                    hero.m_ScriptCommandState.Normalize();
                    LimitedHeroSnapshots.Upsert(owner, LimitedHeroSnapshots.Capture(owner, hero, sealedState: false));
                    Trace(owner, "ASSESSMENTHERO " + GetPlayerDisplayName(hero));
                    return true;
                }

                var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(player);
                if (snapshot == null)
                {
                    return false;
                }

                var state = ScriptCommandStateCodec.Decode(snapshot.sScriptCommandState);
                state.HeroAssessed = true;
                snapshot.sScriptCommandState = ScriptCommandStateCodec.Encode(state);
                snapshot.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
                LimitedHeroSnapshots.Upsert(player, snapshot);
                Trace(player, "ASSESSMENTHERO snapshot");
                return true;
            });
        }

        public bool CheckHeroAssessed(TPlayObject player)
        {
            return Guard(nameof(CheckHeroAssessed), false, () =>
            {
                if (TryResolveScriptHeroOwnerAndRuntime(player, out _, out var hero))
                {
                    hero.m_ScriptCommandState ??= new PlayerScriptCommandState();
                    hero.m_ScriptCommandState.Normalize();
                    return hero.m_ScriptCommandState.HeroAssessed;
                }

                var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(player);
                if (snapshot == null)
                {
                    return false;
                }

                return ScriptCommandStateCodec.Decode(snapshot.sScriptCommandState).HeroAssessed;
            });
        }

        public bool CheckDeputyHero(TPlayObject player)
        {
            return Guard(nameof(CheckDeputyHero), false, () =>
            {
                if (TryResolveScriptHeroOwnerAndRuntime(player, out _, out _))
                {
                    return true;
                }

                return LimitedHeroSnapshots.GetRecallSnapshot(player) != null;
            });
        }

        public bool OpenHeroAutoPractice(TPlayObject player)
        {
            return Guard(nameof(OpenHeroAutoPractice), false, () =>
            {
                var now = DateTime.UtcNow;
                if (TryResolveScriptHeroOwnerAndRuntime(player, out var owner, out var hero))
                {
                    var state = EnsureScriptCommandState(hero);
                    StartHeroAutoPractice(state, now);
                    if (RemoveAttachedHeroes(owner, M2Share.sSC_OPENHEROAUTOPRACTICE, seal: true, sealHint: "Hero auto practice started.") > 0)
                    {
                        return true;
                    }

                    LimitedHeroSnapshots.Upsert(owner, LimitedHeroSnapshots.Capture(owner, hero, sealedState: true));
                    Trace(owner, M2Share.sSC_OPENHEROAUTOPRACTICE + " " + GetPlayerDisplayName(hero));
                    return true;
                }

                var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(player);
                if (snapshot == null)
                {
                    return false;
                }

                var snapshotState = ScriptCommandStateCodec.Decode(snapshot.sScriptCommandState);
                StartHeroAutoPractice(snapshotState, now);
                snapshot.sScriptCommandState = ScriptCommandStateCodec.Encode(snapshotState);
                snapshot.boSealed = true;
                snapshot.UpdatedUtcTicks = now.Ticks;
                LimitedHeroSnapshots.Upsert(player, snapshot);
                Trace(player, M2Share.sSC_OPENHEROAUTOPRACTICE + " snapshot");
                return true;
            });
        }

        public bool StopHeroAutoPractice(TPlayObject player, out int practiceSeconds)
        {
            practiceSeconds = 0;
            var seconds = 0;
            var result = Guard(nameof(StopHeroAutoPractice), false, () =>
            {
                var now = DateTime.UtcNow;
                if (TryResolveScriptHeroOwnerAndRuntime(player, out var owner, out var hero))
                {
                    var state = EnsureScriptCommandState(hero);
                    if (!StopHeroAutoPracticeState(state, now, out seconds))
                    {
                        return false;
                    }

                    LimitedHeroSnapshots.Upsert(owner, LimitedHeroSnapshots.Capture(owner, hero, sealedState: false));
                    Trace(owner, M2Share.sSC_STOPHEROAUTOPRACTICE + " seconds=" + seconds.ToString(CultureInfo.InvariantCulture));
                    return true;
                }

                var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(player);
                if (snapshot == null)
                {
                    return false;
                }

                var snapshotState = ScriptCommandStateCodec.Decode(snapshot.sScriptCommandState);
                if (!StopHeroAutoPracticeState(snapshotState, now, out seconds))
                {
                    return false;
                }

                snapshot.sScriptCommandState = ScriptCommandStateCodec.Encode(snapshotState);
                snapshot.UpdatedUtcTicks = now.Ticks;
                LimitedHeroSnapshots.Upsert(player, snapshot);
                Trace(player, M2Share.sSC_STOPHEROAUTOPRACTICE + " snapshot seconds=" + seconds.ToString(CultureInfo.InvariantCulture));
                return true;
            });

            practiceSeconds = seconds;
            return result;
        }

        public bool CheckHeroAutoPractice(TPlayObject player)
        {
            return Guard(nameof(CheckHeroAutoPractice), false, () =>
            {
                if (TryResolveScriptHeroOwnerAndRuntime(player, out _, out var hero))
                {
                    var state = EnsureScriptCommandState(hero);
                    return state.HeroAutoPracticeActive;
                }

                var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(player);
                return ScriptCommandStateCodec.Decode(snapshot?.sScriptCommandState).HeroAutoPracticeActive;
            });
        }

        public int GetHeroAutoPracticeSeconds(TPlayObject player)
        {
            return Guard(nameof(GetHeroAutoPracticeSeconds), 0, () =>
            {
                var now = DateTime.UtcNow;
                if (TryResolveScriptHeroOwnerAndRuntime(player, out _, out var hero))
                {
                    return GetHeroAutoPracticeSeconds(EnsureScriptCommandState(hero), now);
                }

                var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(player);
                return GetHeroAutoPracticeSeconds(ScriptCommandStateCodec.Decode(snapshot?.sScriptCommandState), now);
            });
        }

        public bool GetHero(TPlayObject player)
        {
            return Guard(nameof(GetHero), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                var existing = GetAttachedHero(player);
                if (existing != null)
                {
                    Trace(player, "GETHERO exists " + GetPlayerDisplayName(existing));
                    return true;
                }

                var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(player);
                if (snapshot == null)
                {
                    return false;
                }

                var hero = CreateLimitedAttachedHero(player, snapshot);
                if (hero == null)
                {
                    return false;
                }

                LimitedHeroSnapshots.Upsert(player, LimitedHeroSnapshots.Capture(player, hero, sealedState: false));
                hero.TriggerHeroLoginFunctionNpc();
                Trace(player, "GETHERO " + GetPlayerDisplayName(hero));
                Hint(player, "英雄已领回。");
                return true;
            });
        }

        public bool SealHero(TPlayObject player)
        {
            return SaveHeroSnapshot(player, nameof(SealHero), "SEALHERO", "英雄已封印。");
        }

        public bool SaveHero(TPlayObject player)
        {
            return SaveHeroSnapshot(player, nameof(SaveHero), "SAVEHERO", "英雄已寄存。");
        }

        private bool SaveHeroSnapshot(TPlayObject player, string apiName, string traceName, string hint)
        {
            return Guard(apiName, false, () =>
            {
                var removedOnline = RemoveAttachedHeroes(player, traceName, seal: true, sealHint: hint);
                if (removedOnline > 0)
                {
                    return true;
                }

                var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(player);
                if (snapshot == null)
                {
                    return false;
                }

                snapshot.boSealed = true;
                snapshot.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
                LimitedHeroSnapshots.Upsert(player, snapshot);
                SetDynamicVar(GetObjectVarList(player), "__hero:sealed", DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
                Hint(player, hint);
                Trace(player, traceName + " snapshots=1");
                return true;
            });
        }

        public TPlayObject GetAttachedHero(TPlayObject player)
        {
            return Guard(nameof(GetAttachedHero), (TPlayObject)null, () =>
            {
                if (player?.m_SlaveList == null)
                {
                    return null;
                }

                for (var i = 0; i < player.m_SlaveList.Count; i++)
                {
                    if (TryGetAttachedPlayerHero(player, player.m_SlaveList[i], out var hero))
                    {
                        return hero;
                    }
                }

                return null;
            });
        }

        public bool TryGetAttachedHero(TPlayObject player, out TPlayObject hero)
        {
            hero = GetAttachedHero(player);
            return hero != null;
        }

        public bool HasAttachedHero(TPlayObject player) => GetAttachedHero(player) != null;

        private bool TryResolveScriptHeroOwnerAndRuntime(TPlayObject player, out TPlayObject owner, out TPlayObject hero)
        {
            owner = null;
            hero = null;
            if (player == null)
            {
                return false;
            }

            if (player.m_Master is TPlayObject heroOwner
                && TryGetAttachedPlayerHero(heroOwner, player, out hero))
            {
                owner = heroOwner;
                return true;
            }

            hero = GetAttachedHero(player);
            if (hero == null)
            {
                return false;
            }

            owner = player;
            return true;
        }

        private static PlayerScriptCommandState EnsureScriptCommandState(TPlayObject player)
        {
            player.m_ScriptCommandState ??= new PlayerScriptCommandState();
            player.m_ScriptCommandState.Normalize();
            return player.m_ScriptCommandState;
        }

        private static void StartHeroAutoPractice(PlayerScriptCommandState state, DateTime utcNow)
        {
            state ??= new PlayerScriptCommandState();
            state.HeroAutoPracticeActive = true;
            state.HeroAutoPracticeStartUtcTicks = utcNow.Ticks;
            state.HeroAutoPracticeLastSeconds = 0;
            state.Normalize();
        }

        private static bool StopHeroAutoPracticeState(PlayerScriptCommandState state, DateTime utcNow, out int practiceSeconds)
        {
            practiceSeconds = 0;
            state ??= new PlayerScriptCommandState();
            state.Normalize();
            if (!state.HeroAutoPracticeActive)
            {
                return false;
            }

            practiceSeconds = GetHeroAutoPracticeSeconds(state, utcNow);
            state.HeroAutoPracticeActive = false;
            state.HeroAutoPracticeStartUtcTicks = 0;
            state.HeroAutoPracticeLastSeconds = practiceSeconds;
            state.Normalize();
            return true;
        }

        private static int GetHeroAutoPracticeSeconds(PlayerScriptCommandState state, DateTime utcNow)
        {
            state ??= new PlayerScriptCommandState();
            state.Normalize();
            if (!state.HeroAutoPracticeActive)
            {
                return state.HeroAutoPracticeLastSeconds;
            }

            var elapsedTicks = Math.Max(0, utcNow.Ticks - state.HeroAutoPracticeStartUtcTicks);
            var elapsedSeconds = elapsedTicks / TimeSpan.TicksPerSecond;
            var totalSeconds = (long)state.HeroAutoPracticeLastSeconds + elapsedSeconds;
            return totalSeconds > int.MaxValue ? int.MaxValue : (int)totalSeconds;
        }

        public bool CheckHeroJob(TPlayObject player, string jobName)
        {
            var hero = GetAttachedHero(player);
            return hero != null && CheckJob(hero, jobName);
        }

        public bool ChangeHeroLevel(TPlayObject player, int level)
        {
            return Guard(nameof(ChangeHeroLevel), false, () =>
            {
                var hero = GetAttachedHero(player);
                return hero != null && ChangeLevel(hero, level);
            });
        }

        public bool AddAbilityRange(TBaseObject player, int abilityIndex, int minValue, int maxValue)
        {
            return Guard(nameof(AddAbilityRange), false, () => AddAbilityRangeCore(player, abilityIndex, minValue, maxValue, player as TPlayObject, "ABILITYADD"));
        }

        public bool AddHeroAbilityRange(TPlayObject player, int abilityIndex, int minValue, int maxValue)
        {
            return Guard(nameof(AddHeroAbilityRange), false, () =>
            {
                var hero = GetAttachedHero(player);
                return hero != null && AddAbilityRangeCore(hero, abilityIndex, minValue, maxValue, player, "H.ABILITYADD");
            });
        }

        public bool GiveHeroItem(TPlayObject player, string itemName, int count = 1)
        {
            return Guard(nameof(GiveHeroItem), false, () =>
            {
                var hero = GetAttachedHero(player);
                if (hero == null)
                {
                    return false;
                }

                var handled = GiveItem(hero, itemName, count);
                if (handled)
                {
                    Trace(player, "H.GIVE " + itemName + " x" + count.ToString(CultureInfo.InvariantCulture) + " -> " + GetPlayerDisplayName(hero));
                }

                return handled;
            });
        }

        public bool HasHeroItem(TPlayObject player, string itemName, int count = 1, bool includeEquipped = true)
        {
            return Guard(nameof(HasHeroItem), false, () =>
            {
                if (count < 0)
                {
                    return false;
                }

                if (count == 0)
                {
                    return true;
                }

                var hero = GetAttachedHero(player);
                if (hero == null)
                {
                    return false;
                }

                var found = CountItems(hero, itemName, null);
                if (includeEquipped)
                {
                    found += CountEquippedItems(hero, itemName);
                }

                return found >= count;
            });
        }

        public bool TakeOnHeroItem(TPlayObject player, string itemName, int slot)
        {
            return Guard(nameof(TakeOnHeroItem), false, () =>
            {
                var hero = GetAttachedHero(player);
                if (hero == null)
                {
                    return false;
                }

                if (HasEquippedItem(hero, slot, itemName))
                {
                    return true;
                }

                var handled = TakeOnItem(hero, itemName, slot);
                if (handled)
                {
                    Trace(player, "H.TAKEON " + itemName + " slot=" + slot.ToString(CultureInfo.InvariantCulture) + " -> " + GetPlayerDisplayName(hero));
                }

                return handled;
            });
        }

        public bool GiveHeroSkill(TPlayObject player, string spellNameOrId, int level = 0)
        {
            return Guard(nameof(GiveHeroSkill), false, () =>
            {
                var hero = GetAttachedHero(player);
                if (hero == null || string.IsNullOrWhiteSpace(spellNameOrId))
                {
                    return false;
                }

                var handled = GiveSkill(hero, spellNameOrId, level);
                if (!handled)
                {
                    var normalized = NormalizeHeroSkillName(spellNameOrId);
                    if (!string.Equals(normalized, spellNameOrId, StringComparison.Ordinal))
                    {
                        handled = GiveSkill(hero, normalized, level);
                    }
                }

                if (handled)
                {
                    Trace(player, "H.ADDSKILL " + spellNameOrId.Trim() + " level=" + Math.Clamp(level, 0, 3).ToString(CultureInfo.InvariantCulture) + " -> " + GetPlayerDisplayName(hero));
                }

                return handled;
            });
        }

        public bool ReviveHero(TPlayObject player)
        {
            return Guard(nameof(ReviveHero), false, () =>
            {
                if (player?.m_SlaveList == null)
                {
                    return false;
                }

                var matched = 0;
                for (var i = 0; i < player.m_SlaveList.Count; i++)
                {
                    if (!TryGetAttachedPlayerHero(player, player.m_SlaveList[i], out var hero))
                    {
                        continue;
                    }

                    matched++;
                    ReviveAttachedHero(player, hero);
                }

                if (matched == 0)
                {
                    return false;
                }

                Trace(player, "REVIVEHERO count=" + matched.ToString(CultureInfo.InvariantCulture));
                return true;
            });
        }

        public bool OpenLimitedHeroPanel(TPlayObject player)
        {
            return Guard(nameof(OpenLimitedHeroPanel), false, () => player != null && player.ClientOpenLimitedHeroPanel());
        }

        public bool ManageHeroes(TPlayObject player)
        {
            return Guard(nameof(ManageHeroes), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                var opened = player.ClientOpenLimitedHeroPanel();
                Trace(player, "MANAGEHERO panel");
                return opened;
            });
        }

        public bool RevivePlayerFull(TPlayObject player)
        {
            return Guard(nameof(RevivePlayerFull), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                if (player.m_boDeath)
                {
                    player.ReAlive();
                }

                if (player.m_Abil != null)
                {
                    player.m_Abil.HP = player.m_Abil.MaxHP;
                    player.m_Abil.MP = player.m_Abil.MaxMP;
                }

                if (player.m_WAbil != null)
                {
                    player.m_WAbil.HP = player.m_WAbil.MaxHP;
                    player.m_WAbil.MP = player.m_WAbil.MaxMP;
                }

                player.SendMsg(player, Grobal2.RM_ABILITY, 0, 0, 0, 0, string.Empty);
                Trace(player, "REVIVEFULL");
                return true;
            });
        }

        private static bool TryGetAttachedPlayerHero(TPlayObject owner, TBaseObject candidate, out TPlayObject hero)
        {
            return LimitedHeroSnapshots.TryGetAttachedPlayerHero(owner, candidate, out hero);
        }

        private static TPlayObject CreateLimitedAttachedHero(TPlayObject owner, TLimitedHeroData snapshot = null)
        {
            if (owner?.m_PEnvir == null || owner.m_SlaveList == null)
            {
                return null;
            }

            short x = owner.m_nCurrX;
            short y = owner.m_nCurrY;
            owner.GetBackPosition(ref x, ref y);
            if (!owner.m_PEnvir.CanWalk(x, y, true))
            {
                x = owner.m_nCurrX;
                y = owner.m_nCurrY;
            }

            var hero = new TPlayObject
            {
                m_sCharName = BuildLimitedHeroName(owner),
                m_sUserID = owner.m_sUserID,
                m_sIPaddr = owner.m_sIPaddr,
                m_sIPLocal = owner.m_sIPLocal,
                m_PEnvir = owner.m_PEnvir,
                m_sMapName = owner.m_sMapName,
                m_sMapFileName = owner.m_sMapFileName,
                m_nCurrX = x,
                m_nCurrY = y,
                m_btDirection = owner.m_btDirection,
                m_btGender = owner.m_btGender,
                m_btJob = NormalizeHeroJob(owner.m_btJob),
                m_btPermission = owner.m_btPermission,
                m_boReadyRun = true,
                m_nSoftVersionDate = owner.m_nSoftVersionDate,
                m_nSoftVersionDateEx = owner.m_nSoftVersionDateEx,
                m_Master = owner
            };

            if (snapshot != null)
            {
                LimitedHeroSnapshots.ApplyToHero(owner, hero, snapshot);
                hero.m_PEnvir = owner.m_PEnvir;
                hero.m_sMapName = owner.m_sMapName;
                hero.m_sMapFileName = owner.m_sMapFileName;
                hero.m_nCurrX = x;
                hero.m_nCurrY = y;
                hero.m_btDirection = owner.m_btDirection;
                hero.m_Master = owner;
            }
            else
            {
                CopyAbility(owner, hero);
            }
            owner.m_SlaveList.Add(hero);
            owner.m_PEnvir.AddToMap(hero.m_nCurrX, hero.m_nCurrY, CellType.OS_MOVINGOBJECT, hero);
            hero.SendRefMsg(Grobal2.RM_TURN, hero.m_btDirection, hero.m_nCurrX, hero.m_nCurrY, 0, string.Empty);
            return hero;
        }

        private int RemoveAttachedHeroes(TPlayObject owner, string traceName, bool seal, string sealHint = "英雄已封印。")
        {
            if (owner?.m_SlaveList == null)
            {
                return 0;
            }

            var matched = 0;
            for (var i = owner.m_SlaveList.Count - 1; i >= 0; i--)
            {
                if (!TryGetAttachedPlayerHero(owner, owner.m_SlaveList[i], out var hero))
                {
                    continue;
                }

                matched++;
                if (seal)
                {
                    LimitedHeroSnapshots.Upsert(owner, LimitedHeroSnapshots.Capture(owner, hero, sealedState: true));
                }
                DetachAttachedHero(owner, hero);
            }

            if (matched == 0)
            {
                return 0;
            }

            if (seal)
            {
                SetDynamicVar(GetObjectVarList(owner), "__hero:sealed", DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
                Hint(owner, sealHint);
            }
            else
            {
                Hint(owner, "英雄已删除。");
            }

            Trace(owner, traceName + " count=" + matched.ToString(CultureInfo.InvariantCulture));
            return matched;
        }

        private static void DetachAttachedHero(TPlayObject owner, TPlayObject hero)
        {
            if (owner?.m_SlaveList != null)
            {
                owner.m_SlaveList.Remove(hero);
            }

            if (hero == null)
            {
                return;
            }

            try
            {
                if (hero.m_PEnvir != null && hero.m_boAddToMaped)
                {
                    hero.m_PEnvir.DeleteFromMap(hero.m_nCurrX, hero.m_nCurrY, CellType.OS_MOVINGOBJECT, hero);
                }
            }
            catch (Exception ex)
            {
                LogException(nameof(DetachAttachedHero), ex);
            }

            hero.m_Master = null;
            hero.m_boDeath = true;
            hero.m_boGhost = true;
            hero.m_boReadyRun = false;
        }

        private static string BuildLimitedHeroName(TPlayObject owner)
        {
            var dummyHeroName = owner is RobotPlayObject robot
                ? (robot.m_sDummyHeroName ?? string.Empty).Trim()
                : string.Empty;
            if (dummyHeroName.Length == 0)
            {
                dummyHeroName = (M2Share.g_DummyHeroName ?? string.Empty).Trim();
            }

            if (dummyHeroName.Length > 0)
            {
                return dummyHeroName.Length <= 14 ? dummyHeroName : dummyHeroName.Substring(0, 14);
            }

            var ownerName = string.IsNullOrWhiteSpace(owner?.m_sCharName) ? "玩家" : owner.m_sCharName.Trim();
            var name = ownerName + "英雄";
            return name.Length <= 14 ? name : name.Substring(0, 14);
        }

        private static byte NormalizeHeroJob(byte ownerJob)
        {
            return ownerJob == M2Share.jWizard || ownerJob == M2Share.jTaos || ownerJob == M2Share.jWarr
                ? ownerJob
                : (byte)M2Share.jWarr;
        }

        private static void CopyAbility(TPlayObject owner, TPlayObject hero)
        {
            var source = owner?.m_Abil;
            var level = source?.Level ?? (ushort)1;
            var maxHp = source?.MaxHP > 0 ? source.MaxHP : (ushort)100;
            var maxMp = source?.MaxMP > 0 ? source.MaxMP : (ushort)100;

            hero.m_Abil = new TAbility
            {
                Level = level,
                AC = source?.AC ?? 0,
                MAC = source?.MAC ?? 0,
                DC = source?.DC ?? 0,
                MC = source?.MC ?? 0,
                SC = source?.SC ?? 0,
                MaxHP = maxHp,
                MaxMP = maxMp,
                HP = maxHp,
                MP = maxMp,
                Exp = 0,
                MaxExp = source?.MaxExp > 0 ? source.MaxExp : 100000,
                MaxWeight = source?.MaxWeight ?? 0,
                MaxWearWeight = source?.MaxWearWeight ?? 0,
                MaxHandWeight = source?.MaxHandWeight ?? 0
            };

            hero.m_WAbil = new TAbility
            {
                Level = hero.m_Abil.Level,
                AC = hero.m_Abil.AC,
                MAC = hero.m_Abil.MAC,
                DC = hero.m_Abil.DC,
                MC = hero.m_Abil.MC,
                SC = hero.m_Abil.SC,
                MaxHP = hero.m_Abil.MaxHP,
                MaxMP = hero.m_Abil.MaxMP,
                HP = hero.m_Abil.HP,
                MP = hero.m_Abil.MP,
                Exp = 0,
                MaxExp = hero.m_Abil.MaxExp,
                MaxWeight = hero.m_Abil.MaxWeight,
                MaxWearWeight = hero.m_Abil.MaxWearWeight,
                MaxHandWeight = hero.m_Abil.MaxHandWeight
            };
        }

        private static void ReviveAttachedHero(TPlayObject owner, TPlayObject hero)
        {
            hero.m_boDeath = false;
            hero.m_dwDeathTick = 0;
            hero.m_boGhost = false;
            hero.m_dwGhostTick = 0;

            if (hero.m_Abil != null)
            {
                hero.m_Abil.HP = hero.m_Abil.MaxHP;
                hero.m_Abil.MP = hero.m_Abil.MaxMP;
            }

            if (hero.m_WAbil != null)
            {
                hero.m_WAbil.HP = hero.m_WAbil.MaxHP;
                hero.m_WAbil.MP = hero.m_WAbil.MaxMP;
            }

            hero.SendRefMsg(Grobal2.RM_ALIVE, hero.m_btDirection, hero.m_nCurrX, hero.m_nCurrY, 0, string.Empty);
            hero.SendMsg(hero, Grobal2.RM_ABILITY, 0, 0, 0, 0, string.Empty);
            Trace(owner, "REVIVEHERO " + GetPlayerDisplayName(hero));
        }

        private static bool AddAbilityRangeCore(TBaseObject player, int abilityIndex, int minValue, int maxValue, TPlayObject tracePlayer, string traceName)
        {
            if (player?.m_Abil == null || minValue < 0 || maxValue < 0)
            {
                return false;
            }

            if (maxValue < minValue)
            {
                (minValue, maxValue) = (maxValue, minValue);
            }

            var statName = string.Empty;
            switch (abilityIndex)
            {
                case 2:
                    player.m_Abil.AC = AddPackedAbility(player.m_Abil.AC, minValue, maxValue);
                    statName = "AC";
                    break;
                case 3:
                    player.m_Abil.MAC = AddPackedAbility(player.m_Abil.MAC, minValue, maxValue);
                    statName = "MAC";
                    break;
                case 4:
                    player.m_Abil.DC = AddPackedAbility(player.m_Abil.DC, minValue, maxValue);
                    statName = "DC";
                    break;
                case 5:
                    player.m_Abil.MC = AddPackedAbility(player.m_Abil.MC, minValue, maxValue);
                    statName = "MC";
                    break;
                case 6:
                    player.m_Abil.SC = AddPackedAbility(player.m_Abil.SC, minValue, maxValue);
                    statName = "SC";
                    break;
                case 7:
                    player.m_Abil.MaxHP = (ushort)Math.Clamp(player.m_Abil.MaxHP + maxValue, 0, ushort.MaxValue);
                    player.m_Abil.HP = player.m_Abil.MaxHP;
                    statName = "HP";
                    break;
                case 8:
                    player.m_Abil.MaxMP = (ushort)Math.Clamp(player.m_Abil.MaxMP + maxValue, 0, ushort.MaxValue);
                    player.m_Abil.MP = player.m_Abil.MaxMP;
                    statName = "MP";
                    break;
                default:
                    return false;
            }

            SafeRecalcAbilitys(player);
            if (player.m_WAbil != null)
            {
                if (abilityIndex == 7)
                {
                    player.m_WAbil.HP = player.m_WAbil.MaxHP;
                }
                else if (abilityIndex == 8)
                {
                    player.m_WAbil.MP = player.m_WAbil.MaxMP;
                }
            }

            player.SendMsg(player, Grobal2.RM_ABILITY, 0, 0, 0, 0, string.Empty);
            Trace(tracePlayer, traceName + " " + statName + " +" + minValue.ToString(CultureInfo.InvariantCulture) + "/" + maxValue.ToString(CultureInfo.InvariantCulture));
            return true;
        }

        private static int AddPackedAbility(int current, int minValue, int maxValue)
        {
            var low = Math.Clamp(HUtil32.LoWord(current) + minValue, 0, ushort.MaxValue);
            var high = Math.Clamp(HUtil32.HiWord(current) + maxValue, low, ushort.MaxValue);
            return HUtil32.MakeLong(low, high);
        }

        private static string NormalizeHeroSkillName(string skillName)
        {
            var trimmed = skillName?.Trim() ?? string.Empty;
            if (!trimmed.StartsWith("英雄", StringComparison.Ordinal))
            {
                return trimmed;
            }

            var unprefixed = trimmed.Substring("英雄".Length);
            return unprefixed switch
            {
                "精神战法" => "精神力战法",
                "集体隐身" => "集体隐身术",
                "神圣战甲" => "神圣战甲术",
                "群疗术" => "群体治疗术",
                _ => unprefixed
            };
        }

        public bool OpenDefaultNpcPage(TPlayObject player, string pageKey)
        {
            return OpenDefaultNpcPage(player, string.Empty, pageKey);
        }

        public bool OpenNpcPage(TPlayObject player, NpcPageCall call, string npcFileName, string pageKey)
        {
            return Guard(nameof(OpenNpcPage), false, () =>
            {
                var npc = ResolveNpc(player, call);
                if (player == null || npc == null || string.IsNullOrWhiteSpace(npcFileName) || string.IsNullOrWhiteSpace(pageKey))
                {
                    return false;
                }

                var label = NpcPageKeys.NormalizeLabel(pageKey);
                if (string.IsNullOrWhiteSpace(label))
                {
                    return false;
                }

                if (TryOpenCSharpNpcPage(player, npc, npcFileName, label))
                {
                    Trace(player, "OPENNPCPAGE " + npcFileName + " " + label);
                    return true;
                }

                return false;
            });
        }

        public bool OpenDefaultNpcPage(TPlayObject player, string npcFileName, string pageKey)
        {
            return Guard(nameof(OpenDefaultNpcPage), false, () =>
            {
                if (player == null || string.IsNullOrWhiteSpace(pageKey))
                {
                    return false;
                }

                var npc = ResolveDefaultNpc(player);
                if (npc == null)
                {
                    return false;
                }

                var label = NpcPageKeys.NormalizeLabel(pageKey);
                if (string.IsNullOrWhiteSpace(label))
                {
                    return false;
                }

                if (!string.IsNullOrWhiteSpace(npcFileName)
                    && TryOpenCSharpNpcPage(player, npc, npcFileName, label))
                {
                    Trace(player, "OPENDEFAULTNPCPAGE " + npcFileName + " " + label);
                    return true;
                }

                Trace(player, "OPENDEFAULTNPCPAGE " + label);
                npc.GotoLable(player, label, false);
                return true;
            });
        }

        private static bool TryOpenCSharpNpcPage(TPlayObject player, NormNpc npc, string npcFileName, string label)
        {
            if (player == null
                || npc == null
                || string.IsNullOrWhiteSpace(npcFileName)
                || string.IsNullOrWhiteSpace(label)
                || M2Share.CSharpScriptManager == null
                || !M2Share.CSharpScriptManager.Enabled)
            {
                return false;
            }

            var currentLabel = label;
            for (var i = 0; i < M2Share.g_Config.nScriptGotoCountLimit; i++)
            {
                if (!M2Share.CSharpScriptManager.TryHandleNpcPage(
                    player,
                    npcFileName,
                    npc.ObjectId,
                    currentLabel,
                    string.Empty,
                    out _,
                    out var dialog))
                {
                    return i > 0;
                }

                player.m_NPC = npc;
                player.m_Script = null;

                if (dialog == null)
                {
                    return true;
                }

                dialog.ImportAllowedKeysFromLines();
                npc.ApplyCSharpNpcAllowedLabels(player, dialog);
                if (string.IsNullOrWhiteSpace(dialog.RedirectToPageKey))
                {
                    if (dialog.Lines.Count > 0)
                    {
                        npc.SendCSharpNpcDialog(player, dialog);
                    }

                    return true;
                }

                currentLabel = dialog.RedirectToPageKey;
            }

            M2Share.MainOutMessage("[CSharpScripts] 默认NPC页面跳转超过限制 NPC:" + npc.m_sCharName + " key:" + npcFileName + " label:" + label);
            return true;
        }

        public bool RollYut(TPlayObject player, string returnPageLabel, bool autoRoll = false)
        {
            return Guard(nameof(RollYut), false, () =>
            {
                if (player == null || string.IsNullOrWhiteSpace(returnPageLabel))
                {
                    return false;
                }

                var npc = ResolveNpc(player);
                if (npc == null)
                {
                    return false;
                }

                var label = NpcPageKeys.NormalizeLabel(returnPageLabel);
                if (string.IsNullOrWhiteSpace(label))
                {
                    return false;
                }

                var result = M2Share.RandomNumber != null ? M2Share.RandomNumber.Random(6) + 1 : new Random().Next(1, 7);
                if (player.m_DyVal != null && player.m_DyVal.Length > 0)
                {
                    player.m_DyVal[0] = result;
                }

                player.m_sPlayDiceLabel = label;
                player.SendMsg(
                    npc,
                    Grobal2.RM_PLAYDICE,
                    1,
                    HUtil32.MakeLong(HUtil32.MakeWord(player.m_DyVal[0], player.m_DyVal[1]), HUtil32.MakeWord(player.m_DyVal[2], player.m_DyVal[3])),
                    HUtil32.MakeLong(HUtil32.MakeWord(player.m_DyVal[4], player.m_DyVal[5]), HUtil32.MakeWord(player.m_DyVal[6], player.m_DyVal[7])),
                    HUtil32.MakeLong(HUtil32.MakeWord(player.m_DyVal[8], player.m_DyVal[9]), 0),
                    label);

                Trace(player, "ROLLYUT " + label + (autoRoll ? " auto" : string.Empty) + " => " + result);
                return true;
            });
        }

        public bool TimeRecall(TPlayObject player, NpcPageCall call, long seconds, string pageKey = "") => TimeRecall(player, seconds);
        public bool TimeRecall(TPlayObject player, long seconds)
        {
            return Guard(nameof(TimeRecall), false, () =>
            {
                if (player?.m_PEnvir == null)
                {
                    return false;
                }

                player.m_boTimeRecall = true;
                player.m_dwTimeRecallTick = HUtil32.GetTickCount() + (int)Math.Min(int.MaxValue, Math.Max(0, seconds) * 1000L);
                player.m_sMoveMap = player.m_PEnvir.sMapName;
                player.m_nMoveX = player.m_nCurrX;
                player.m_nMoveY = player.m_nCurrY;
                return true;
            });
        }

        public bool TimeRecallMinutes(TPlayObject player, long minutes) => TimeRecall(player, Math.Max(0L, minutes) * 60L);

        public bool BreakTimeRecall(TPlayObject player)
        {
            return Guard(nameof(BreakTimeRecall), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                player.m_boTimeRecall = false;
                return true;
            });
        }

        public bool SetOfflinePlay(TPlayObject player, bool enabled)
        {
            return Guard(nameof(SetOfflinePlay), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                player.m_boOffLineFlag = enabled;
                if (!enabled)
                {
                    player.m_dwKickOffLineTick = 0;
                }

                Trace(player, "SETOFFLINEPLAY " + enabled);
                return true;
            });
        }

        public NpcDialog CreateNpcDialog()
        {
            return new NpcDialog();
        }

        public bool Say(NpcDialog dialog, string line)
        {
            return Guard(nameof(Say), false, () =>
            {
                if (dialog == null)
                {
                    return false;
                }

                dialog.Say(line);
                return true;
            });
        }

        public bool Say(NpcDialog dialog, params string[] lines)
        {
            return Guard(nameof(Say), false, () =>
            {
                if (dialog == null)
                {
                    return false;
                }

                dialog.Say(lines);
                return true;
            });
        }

        public bool Button(NpcDialog dialog, string text, string gotoPageKey)
        {
            return Guard(nameof(Button), false, () =>
            {
                if (dialog == null)
                {
                    return false;
                }

                dialog.Button(text, gotoPageKey);
                return true;
            });
        }

        public bool Close(NpcDialog dialog, string text = "关闭")
        {
            return Guard(nameof(Close), false, () =>
            {
                if (dialog == null)
                {
                    return false;
                }

                dialog.Close(text);
                return true;
            });
        }

        public bool Goto(NpcDialog dialog, string pageKey)
        {
            return Guard(nameof(Goto), false, () =>
            {
                if (dialog == null)
                {
                    return false;
                }

                dialog.Goto(pageKey);
                return true;
            });
        }

        public bool AllowPage(NpcDialog dialog, string pageKey)
        {
            return Guard(nameof(AllowPage), false, () =>
            {
                if (dialog == null)
                {
                    return false;
                }

                dialog.Allow(pageKey);
                return true;
            });
        }

        public bool RequestInput(NpcDialog dialog, string inputPageKey)
        {
            return Guard(nameof(RequestInput), false, () =>
            {
                if (dialog == null)
                {
                    return false;
                }

                dialog.RequestInput(inputPageKey);
                return true;
            });
        }

        public bool Confirm(NpcDialog dialog, string yesText, string yesPageKey, string noText = "取消", string noPageKey = "@exit")
        {
            return Guard(nameof(Confirm), false, () =>
            {
                if (dialog == null)
                {
                    return false;
                }

                dialog.Button(yesText, yesPageKey);
                dialog.Button(noText, noPageKey);
                return true;
            });
        }

        public bool ClearNpcDialog(NpcDialog dialog)
        {
            return Guard(nameof(ClearNpcDialog), false, () =>
            {
                if (dialog == null)
                {
                    return false;
                }

                dialog.Clear();
                return true;
            });
        }

        public bool SetEnterMapTarget(TPlayObject player, string mapName, int x, int y)
        {
            return Guard(nameof(SetEnterMapTarget), false, () =>
            {
                if (player == null || string.IsNullOrWhiteSpace(mapName))
                {
                    return false;
                }

                var envir = M2Share.MapManager?.FindMap(mapName);
                if (envir == null)
                {
                    return false;
                }

                player.m_sNpcMoveMap = envir.sMapName;
                player.m_nNpcMoveX = ClampMapCoordinate(x);
                player.m_nNpcMoveY = ClampMapCoordinate(y);
                Trace(player, "SETENTERMAP " + envir.sMapName + " " + x.ToString(CultureInfo.InvariantCulture) + "," + y.ToString(CultureInfo.InvariantCulture));
                return true;
            });
        }

        public bool ClearEnterMapTarget(TPlayObject player)
        {
            return Guard(nameof(ClearEnterMapTarget), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                ClearNpcMoveTarget(player);
                return true;
            });
        }

        public bool TryEnterMap(TPlayObject player)
        {
            return Guard(nameof(TryEnterMap), false, () =>
            {
                if (player == null || string.IsNullOrWhiteSpace(player.m_sNpcMoveMap))
                {
                    return false;
                }

                var targetMap = player.m_sNpcMoveMap;
                var targetX = player.m_nNpcMoveX;
                var targetY = player.m_nNpcMoveY;
                if (!Teleport(player, targetMap, targetX, targetY))
                {
                    return false;
                }

                ClearNpcMoveTarget(player);
                Trace(player, "ENTERMAP " + targetMap + " " + targetX.ToString(CultureInfo.InvariantCulture) + "," + targetY.ToString(CultureInfo.InvariantCulture));
                return true;
            });
        }

        private static short ClampMapCoordinate(int value)
        {
            if (value < short.MinValue)
            {
                return short.MinValue;
            }

            if (value > short.MaxValue)
            {
                return short.MaxValue;
            }

            return (short)value;
        }

        private static void ClearNpcMoveTarget(TPlayObject player)
        {
            player.m_sNpcMoveMap = string.Empty;
            player.m_nNpcMoveX = 0;
            player.m_nNpcMoveY = 0;
        }

        public bool CloseNpcDialog(TPlayObject player, NpcPageCall call)
        {
            return Guard(nameof(CloseNpcDialog), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                var npc = ResolveNpc(player, call);
                if (npc == null)
                {
                    return false;
                }

                player.SendMsg(npc, Grobal2.RM_MERCHANTDLGCLOSE, 0, npc.ObjectId, 0, 0, string.Empty);
                Trace(player, "CLOSE NPC_DIALOG npc=" + npc.ObjectId);
                return true;
            });
        }

        public bool DelayGoto(TPlayObject player, NpcPageCall call, string secondsToken, string pageKey)
        {
            return Guard(nameof(DelayGoto), false, () =>
            {
                if (!long.TryParse(secondsToken, out var seconds))
                {
                    return false;
                }

                return DelayGoto(player, call, seconds, pageKey);
            });
        }

        public bool DelayGoto(TPlayObject player, NpcPageCall call, long seconds, string pageKey)
        {
            return DelayGotoCore(player, call, Math.Max(0L, seconds) * 1000L, pageKey, seconds + "s");
        }

        public bool DelayGotoMilliseconds(TPlayObject player, NpcPageCall call, string millisecondsToken, string pageKey)
        {
            return Guard(nameof(DelayGoto), false, () =>
            {
                if (!long.TryParse(millisecondsToken, out var milliseconds))
                {
                    return false;
                }

                return DelayGotoMilliseconds(player, call, milliseconds, pageKey);
            });
        }

        public bool DelayGotoMilliseconds(TPlayObject player, NpcPageCall call, long milliseconds, string pageKey)
        {
            return DelayGotoCore(player, call, milliseconds, pageKey, milliseconds + "ms");
        }

        public bool DelayDefaultNpcPageMilliseconds(TPlayObject player, long milliseconds, string pageKey)
        {
            return DelayDefaultNpcPageMilliseconds(player, string.Empty, milliseconds, pageKey);
        }

        public bool DelayDefaultNpcPageMilliseconds(TPlayObject player, string npcFileName, long milliseconds, string pageKey)
        {
            return Guard(nameof(DelayDefaultNpcPageMilliseconds), false, () =>
            {
                if (player == null || string.IsNullOrWhiteSpace(pageKey))
                {
                    return false;
                }

                var npc = ResolveDefaultNpc(player, npcFileName);
                if (npc == null)
                {
                    return false;
                }

                var label = NpcPageKeys.NormalizeLabel(pageKey);
                if (string.IsNullOrWhiteSpace(label))
                {
                    return false;
                }

                player.m_nDelayCall = HUtil32._MAX(1, (int)Math.Min(int.MaxValue, Math.Max(0L, milliseconds)));
                player.m_sDelayCallLabel = label;
                player.m_dwDelayCallTick = HUtil32.GetTickCount();
                player.m_boDelayCall = true;
                player.m_DelayCallNPC = npc.ObjectId;

                Trace(player, "DELAYDEFAULTNPC " + milliseconds + "ms -> " + label + " npc=" + npc.ObjectId + " file=" + (npcFileName ?? string.Empty));
                return true;
            });
        }

        public bool ClearDelayGoto(TPlayObject player)
        {
            return Guard(nameof(ClearDelayGoto), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                player.m_boDelayCall = false;
                player.m_nDelayCall = 0;
                player.m_dwDelayCallTick = 0;
                player.m_sDelayCallLabel = string.Empty;
                player.m_DelayCallNPC = 0;
                player.m_boTimeGoto = false;
                player.m_sTimeGotoLable = string.Empty;
                player.m_TimeGotoNPC = null;
                player.m_boTimeGotoClearOnMapChange = false;
                player.m_sTimeGotoMapName = string.Empty;
                Trace(player, "CLEARDELAYGOTO");
                return true;
            });
        }

        private bool DelayGotoCore(TPlayObject player, NpcPageCall call, long milliseconds, string pageKey, string traceDelay)
        {
            return Guard(nameof(DelayGoto), false, () =>
            {
                if (player == null || call == null || string.IsNullOrWhiteSpace(pageKey))
                {
                    return false;
                }

                var npc = ResolveNpc(player, call);
                if (npc == null)
                {
                    return false;
                }

                var label = NpcPageKeys.NormalizeLabel(pageKey);
                if (string.IsNullOrWhiteSpace(label))
                {
                    return false;
                }

                player.m_nDelayCall = HUtil32._MAX(1, (int)Math.Min(int.MaxValue, Math.Max(0L, milliseconds)));
                player.m_sDelayCallLabel = label;
                player.m_dwDelayCallTick = HUtil32.GetTickCount();
                player.m_boDelayCall = true;
                player.m_DelayCallNPC = npc.ObjectId;

                Trace(player, "DELAYGOTO " + traceDelay + " -> " + label + " npc=" + npc.ObjectId);
                return true;
            });
        }

        public bool OpenNpcStoragePanel(TPlayObject player) => OpenNpcStoragePanel(player, null);
        public bool OpenNpcStoragePanel(TPlayObject player, NpcPageCall call)
        {
            return Guard(nameof(OpenNpcStoragePanel), false, () => InvokeMerchantMenu(player, ResolveMerchant(call, M2Share.g_FunctionNPC), M2Share.sSTORAGE));
        }

        public bool OpenNpcConsignPanel(TPlayObject player) => OpenNpcConsignPanel(player, null);
        public bool OpenNpcConsignPanel(TPlayObject player, NpcPageCall call)
        {
            return Guard(nameof(OpenNpcConsignPanel), false, () =>
            {
                if (player == null || !player.bo_YBDEAL)
                {
                    return false;
                }

                var merchant = ResolveMerchant(call, M2Share.g_FunctionNPC);
                if (!IsMerchantAccessible(player, merchant))
                {
                    return false;
                }

                player.SendMsg(merchant, Grobal2.RM_SENDDEALOFFFORM, 0, merchant.ObjectId, 0, 0, string.Empty);
                player.GetBackSellOffItems();
                return true;
            });
        }

        public bool OpenNpcMarketPanel(TPlayObject player, bool userMode = false, MarketPanelType marketType = MarketPanelType.Market, string match = "", ItemType type = ItemType.杂物)
        {
            return Guard(nameof(OpenNpcMarketPanel), false, () =>
            {
                if (player == null)
                {
                    return false;
                }

                if (marketType == MarketPanelType.Consign)
                {
                    return OpenNpcConsignPanel(player);
                }

                if (!string.IsNullOrWhiteSpace(match) || type != ItemType.杂物 || userMode)
                {
                    Trace(player, "OPENNPCMARKET " + (userMode ? "user" : "public") + " match=" + TruncForTrace(match) + " type=" + type);
                }

                var merchant = M2Share.g_FunctionNPC;
                if (!IsMerchantAccessible(player, merchant))
                {
                    return false;
                }

                var handled = false;
                if (merchant.m_boBuy)
                {
                    merchant.UserSelect(player, M2Share.sBUY);
                    handled = true;
                }

                if (merchant.m_boSell)
                {
                    merchant.UserSelect(player, M2Share.sSELL);
                    handled = true;
                }

                return handled;
            });
        }
        public bool OpenNpcSendParcelPanel(TPlayObject player)
        {
            return Guard(nameof(OpenNpcSendParcelPanel), false, () => player != null && player.ClientOpenNpcParcelPanel());
        }

        public NpcParcelCostPreview PreviewNpcParcelCost(TPlayObject player, IEnumerable<int> itemMakeIndexes, uint gold = 0, bool stamped = false)
        {
            return Guard(nameof(PreviewNpcParcelCost), NpcParcelCostPreview.Failed("邮件费用预览失败。"), () =>
                NpcParcelService.Preview(player, itemMakeIndexes, gold, stamped, MailCostOperation.Preview));
        }

        public NpcParcelSendResult SendNpcParcel(TPlayObject player, string receiverName, IEnumerable<int> itemMakeIndexes, uint gold = 0, bool stamped = false)
        {
            return Guard(nameof(SendNpcParcel), NpcParcelSendResult.Failed("邮件发送失败。"), () =>
                NpcParcelService.Send(player, receiverName, itemMakeIndexes, gold, stamped));
        }

        public NpcParcelSendResult SendNpcParcel(TPlayObject player, string receiverName, int itemMakeIndex, uint gold = 0, bool stamped = false)
        {
            return SendNpcParcel(player, receiverName, new[] { itemMakeIndex }, gold, stamped);
        }

        public NpcParcelSendResult SendNpcParcelGold(TPlayObject player, string receiverName, uint gold, bool stamped = false)
        {
            return SendNpcParcel(player, receiverName, Array.Empty<int>(), gold, stamped);
        }

        public NpcParcelCollectResult CollectNpcParcelsDetailed(TPlayObject player)
        {
            return Guard(nameof(CollectNpcParcelsDetailed), NpcParcelCollectResult.Empty("邮件领取失败。"), () =>
                NpcParcelService.Collect(player));
        }

        public bool CollectNpcParcels(TPlayObject player)
        {
            return Guard(nameof(CollectNpcParcels), false, () => CollectNpcParcelsDetailed(player).Success);
        }

        public bool OpenNpcSellPanel(TPlayObject player, NpcPageCall call)
        {
            return Guard(nameof(OpenNpcSellPanel), false, () => InvokeMerchantMenu(player, ResolveMerchant(call), M2Share.sSELL));
        }

        public bool OpenNpcRepairPanel(TPlayObject player, NpcPageCall call, bool specialRepair = false)
        {
            return Guard(nameof(OpenNpcRepairPanel), false, () =>
            {
                var label = specialRepair ? M2Share.sSUPERREPAIR : M2Share.sREPAIR;
                return InvokeMerchantMenu(player, ResolveMerchant(call), label);
            });
        }

        public bool OpenNpcCraftPanel(TPlayObject player, NpcPageCall call)
        {
            return Guard(nameof(OpenNpcCraftPanel), false, () => InvokeMerchantMenu(player, ResolveMerchant(call), M2Share.sMAKEDURG));
        }

        public bool OpenNpcRefinePanel(TPlayObject player)
        {
            return Guard(nameof(OpenNpcRefinePanel), false, () =>
                InvokeCurrentMerchantFeature(player, M2Share.sUPGRADENOW, merchant => merchant.m_boUpgradenow));
        }

        public bool OpenNpcRefineCheckPanel(TPlayObject player)
        {
            return Guard(nameof(OpenNpcRefineCheckPanel), false, () =>
                InvokeCurrentMerchantFeature(player, M2Share.sGETBACKUPGNOW, merchant => merchant.m_boGetBackupgnow));
        }

        public bool OpenNpcRefineCollect(TPlayObject player)
        {
            return Guard(nameof(OpenNpcRefineCollect), false, () =>
                InvokeCurrentMerchantFeature(player, M2Share.sGETBACKUPGNOW, merchant => merchant.m_boGetBackupgnow));
        }

        public bool OpenNpcReplaceWeddingRingPanel(TPlayObject player) => Unsupported(nameof(OpenNpcReplaceWeddingRingPanel), "NPC 婚戒替换面板协议尚未迁移到 C# ScriptApi。");
        public bool OpenNpcBuyPanel(TPlayObject player, NpcPageCall call)
        {
            return Guard(nameof(OpenNpcBuyPanel), false, () => InvokeMerchantMenu(player, ResolveMerchant(call), M2Share.sBUY));
        }

        public bool OpenNpcBuySellPanel(TPlayObject player, NpcPageCall call)
        {
            return Guard(nameof(OpenNpcBuySellPanel), false, () =>
            {
                var merchant = ResolveMerchant(call);
                if (!IsMerchantAccessible(player, merchant))
                {
                    return false;
                }

                var handled = false;
                if (merchant.m_boBuy)
                {
                    merchant.UserSelect(player, M2Share.sBUY);
                    handled = true;
                }

                if (merchant.m_boSell)
                {
                    merchant.UserSelect(player, M2Share.sSELL);
                    handled = true;
                }

                return handled;
            });
        }

        public bool OpenNpcBuyNewPanel(TPlayObject player, NpcPageCall call)
        {
            return OpenNpcBuyPanel(player, call);
        }

        public bool OpenNpcBuySellNewPanel(TPlayObject player, NpcPageCall call)
        {
            return OpenNpcBuySellPanel(player, call);
        }

        public bool OpenNpcBuyBackPanel(TPlayObject player, NpcPageCall call)
        {
            return Guard(nameof(OpenNpcBuyBackPanel), false, () => InvokeMerchantMenu(player, ResolveMerchant(call), M2Share.sGETBACK));
        }

        private static NormNpc ResolveNpc(TPlayObject player, NpcPageCall call = null, NormNpc fallback = null)
        {
            if (call != null && call.NpcObjectId > 0 && M2Share.ObjectManager != null)
            {
                var npc = M2Share.ObjectManager.Get(call.NpcObjectId) as NormNpc;
                if (npc != null)
                {
                    return npc;
                }
            }

            if (player?.m_NPC is NormNpc currentNpc)
            {
                return currentNpc;
            }

            return fallback ?? (M2Share.g_ManageNPC as NormNpc) ?? (M2Share.g_FunctionNPC as NormNpc);
        }

        private static bool TryGotoCurrentNpcLabel(TPlayObject player, string label)
        {
            return player?.m_NPC is NormNpc currentNpc
                && currentNpc.GotoLableIfExists(player, label, false);
        }

        private static NormNpc ResolveDefaultNpc(TPlayObject player, string npcFileName = "")
        {
            if (!string.IsNullOrWhiteSpace(npcFileName))
            {
                var normalizedNpcFileName = LogicKey.NormalizeOrThrow(npcFileName);
                if (string.Equals(normalizedNpcFileName, LogicKey.NormalizeOrThrow("MapQuest_def/QManage"), StringComparison.OrdinalIgnoreCase)
                    && M2Share.g_ManageNPC != null)
                {
                    return M2Share.g_ManageNPC;
                }

                if (string.Equals(normalizedNpcFileName, LogicKey.NormalizeOrThrow("Market_Def/QFunction-0"), StringComparison.OrdinalIgnoreCase)
                    && M2Share.g_FunctionNPC != null)
                {
                    return M2Share.g_FunctionNPC;
                }

                if (string.Equals(normalizedNpcFileName, LogicKey.NormalizeOrThrow("Robot_def/RobotManage"), StringComparison.OrdinalIgnoreCase)
                    && M2Share.g_RobotNPC != null)
                {
                    return M2Share.g_RobotNPC;
                }
            }

            if (M2Share.g_FunctionNPC != null)
            {
                return M2Share.g_FunctionNPC;
            }

            if (M2Share.g_ManageNPC != null)
            {
                return M2Share.g_ManageNPC;
            }

            return player?.m_NPC as NormNpc;
        }

        private static Merchant ResolveMerchant(NpcPageCall call, Merchant fallback = null)
        {
            if (call != null && call.NpcObjectId > 0 && M2Share.UserEngine != null)
            {
                var merchant = M2Share.UserEngine.FindMerchant(call.NpcObjectId) as Merchant;
                if (merchant != null)
                {
                    return merchant;
                }
            }

            return fallback;
        }

        private static Merchant ResolveCurrentMerchant(TPlayObject player, Merchant fallback = null)
        {
            if (player?.m_NPC is Merchant currentMerchant)
            {
                return currentMerchant;
            }

            return fallback;
        }

        private static bool IsMerchantAccessible(TPlayObject player, Merchant merchant)
        {
            if (player == null || merchant == null)
            {
                return false;
            }

            if (merchant == M2Share.g_FunctionNPC)
            {
                return true;
            }

            if (merchant.m_PEnvir == null || player.m_PEnvir == null)
            {
                return false;
            }

            return merchant.m_PEnvir == player.m_PEnvir
                && Math.Abs(merchant.m_nCurrX - player.m_nCurrX) < 15
                && Math.Abs(merchant.m_nCurrY - player.m_nCurrY) < 15;
        }

        private bool InvokeMerchantMenu(TPlayObject player, Merchant merchant, string label)
        {
            return Guard(nameof(InvokeMerchantMenu), false, () =>
            {
                if (!IsMerchantAccessible(player, merchant) || string.IsNullOrWhiteSpace(label))
                {
                    return false;
                }

                merchant.UserSelect(player, label);
                return true;
            });
        }

        private bool InvokeCurrentMerchantFeature(TPlayObject player, string label, Func<Merchant, bool> isEnabled)
        {
            return Guard(nameof(InvokeCurrentMerchantFeature), false, () =>
            {
                var merchant = ResolveCurrentMerchant(player, M2Share.g_FunctionNPC);
                if (!IsMerchantAccessible(player, merchant) || isEnabled?.Invoke(merchant) != true)
                {
                    return false;
                }

                return InvokeMerchantMenu(player, merchant, label);
            });
        }

        private Buff AddBuffCore(TBaseObject target, string buffName, int seconds, Stats stats)
        {
            return Guard(nameof(AddBuff), (Buff)null, () =>
            {
                if (target == null || string.IsNullOrWhiteSpace(buffName))
                {
                    return null;
                }

                var expiresUtc = seconds <= 0 ? DateTime.MinValue : DateTime.UtcNow.AddSeconds(seconds);
                if (!SetDynamicVar(GetObjectVarList(target), "__buff:" + buffName.Trim(), expiresUtc.ToString("O")))
                {
                    return null;
                }

                Trace(target as TPlayObject, "ADDBUFF " + buffName + " " + seconds + "s");
                return new Buff(buffName.Trim(), expiresUtc == DateTime.MinValue ? null : expiresUtc, stats);
            });
        }

        private static MsgType ToMsgType(ChatType type)
        {
            return type switch
            {
                ChatType.Hint => MsgType.Hint,
                ChatType.Shout => MsgType.Notice,
                ChatType.Announcement => MsgType.Notice,
                ChatType.Say => MsgType.Say,
                _ => MsgType.System
            };
        }

        private static int ParseJob(string jobName)
        {
            if (string.IsNullOrWhiteSpace(jobName))
            {
                return -1;
            }

            return jobName.Trim().ToUpperInvariant() switch
            {
                "0" or "WARRIOR" or "WARR" or "战士" => M2Share.jWarr,
                "1" or "WIZARD" or "WIZ" or "法师" => M2Share.jWizard,
                "2" or "TAOIST" or "TAOS" or "道士" => M2Share.jTaos,
                _ => -1
            };
        }

        private static bool TryParseGender(string genderName, out PlayGender gender)
        {
            gender = PlayGender.Man;
            if (string.IsNullOrWhiteSpace(genderName))
            {
                return false;
            }

            switch (genderName.Trim().ToUpperInvariant())
            {
                case "0":
                case "MAN":
                case "MALE":
                case "男":
                    gender = PlayGender.Man;
                    return true;
                case "1":
                case "WOMAN":
                case "FEMALE":
                case "女":
                    gender = PlayGender.WoMan;
                    return true;
                default:
                    return false;
            }
        }

        private static MsgColor ToMsgColor(ChatType type)
        {
            return type switch
            {
                ChatType.Hint => MsgColor.Green,
                ChatType.Shout => MsgColor.Blue,
                ChatType.Announcement => MsgColor.Red,
                ChatType.Say => MsgColor.White,
                _ => MsgColor.Green
            };
        }

        private static int RandomRange(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                minInclusive = 0;
            }

            var width = Math.Max(1, maxExclusive - minInclusive);
            var offset = M2Share.RandomNumber != null
                ? M2Share.RandomNumber.Random(width)
                : Random.Shared.Next(width);
            return minInclusive + offset;
        }

        private static TUserItem CreateUserItem(int itemIndex, GoodItem stdItem)
        {
            return new TUserItem
            {
                wIndex = (ushort)itemIndex,
                MakeIndex = M2Share.GetItemNumber(),
                Dura = stdItem.DuraMax,
                DuraMax = stdItem.DuraMax
            };
        }

        private static bool DeliverUserItem(TBaseObject player, TUserItem userItem)
        {
            if (player == null || userItem == null)
            {
                return false;
            }

            if (player.AddItemToBag(userItem))
            {
                SafeSendAddItem(player as TPlayObject, userItem);
                return true;
            }

            if (player is TPlayObject playObject)
            {
                return playObject.DropItemDown(userItem, 3, false, null, player);
            }

            return false;
        }

        private static int CountItems(TBaseObject player, string itemName, ushort? minDura)
        {
            if (player?.m_ItemList == null || string.IsNullOrWhiteSpace(itemName))
            {
                return 0;
            }

            var count = 0;
            foreach (var item in player.m_ItemList)
            {
                if (ItemNameEquals(item, itemName) && DuraMatches(item, minDura))
                {
                    count++;
                }
            }

            return count;
        }

        private static int CountItems(TBaseObject player, int itemIndex, ushort? minDura)
        {
            if (player?.m_ItemList == null)
            {
                return 0;
            }

            var count = 0;
            foreach (var item in player.m_ItemList)
            {
                if (item != null && item.wIndex == itemIndex && DuraMatches(item, minDura))
                {
                    count++;
                }
            }

            return count;
        }

        private static int CountEquippedItems(TPlayObject player, string itemName)
        {
            if (player?.m_UseItems == null || string.IsNullOrWhiteSpace(itemName))
            {
                return 0;
            }

            var count = 0;
            foreach (var item in player.m_UseItems)
            {
                if (item != null && EquippedItemNameEquals(item, itemName))
                {
                    count++;
                }
            }

            return count;
        }

        private static TUserItem FindBagItem(TBaseObject player, string itemName)
        {
            if (player?.m_ItemList == null || string.IsNullOrWhiteSpace(itemName))
            {
                return null;
            }

            foreach (var item in player.m_ItemList)
            {
                if (ItemNameEquals(item, itemName))
                {
                    return item;
                }
            }

            return null;
        }

        private static TUserItem FindBagItemByMakeIndex(TBaseObject player, int makeIndex)
        {
            if (player?.m_ItemList == null || makeIndex <= 0)
            {
                return null;
            }

            foreach (var item in player.m_ItemList)
            {
                if (item != null && item.MakeIndex == makeIndex)
                {
                    return item;
                }
            }

            return null;
        }

        private static string GetUserItemDisplayName(TUserItem item)
        {
            if (item == null)
            {
                return string.Empty;
            }

            var stdName = M2Share.UserEngine?.GetStdItemName(item.wIndex) ?? string.Empty;
            if (M2Share.UserEngine != null)
            {
                try
                {
                    var displayName = ItmUnit.GetItemName(item);
                    if (!string.IsNullOrWhiteSpace(displayName))
                    {
                        return displayName;
                    }
                }
                catch (Exception ex)
                {
                    LogException(nameof(GetUserItemDisplayName), ex);
                }
            }

            if (!string.IsNullOrWhiteSpace(stdName))
            {
                return stdName;
            }

            return "#" + item.wIndex.ToString(CultureInfo.InvariantCulture);
        }

        private static bool TakeItemsCore(TBaseObject player, Func<TUserItem, bool> predicate, int count, string traceName)
        {
            return TakeItemsCoreCount(player, predicate, count, traceName) == count;
        }

        private static int TakeItemsCoreCount(TBaseObject player, Func<TUserItem, bool> predicate, int count, string traceName)
        {
            if (player?.m_ItemList == null || count <= 0)
            {
                return 0;
            }

            var remaining = count;
            for (var i = player.m_ItemList.Count - 1; i >= 0 && remaining > 0; i--)
            {
                var item = player.m_ItemList[i];
                if (!predicate(item))
                {
                    continue;
                }

                SafeSendDelItems(player as TPlayObject, item);
                player.m_ItemList.RemoveAt(i);
                remaining--;
            }

            SafeRecalcAbilitys(player);
            SafeSendUpdateWeight(player);
            Trace(player as TPlayObject, "TAKEITEM " + traceName + " x" + count + " -> " + (count - remaining));
            return count - remaining;
        }

        private static bool ItemNameEquals(TUserItem item, string itemName)
        {
            if (item == null || string.IsNullOrWhiteSpace(itemName))
            {
                return false;
            }

            var stdName = M2Share.UserEngine?.GetStdItemName(item.wIndex) ?? string.Empty;
            var displayName = GetUserItemDisplayName(item);
            return string.Equals(stdName, itemName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(displayName, itemName, StringComparison.OrdinalIgnoreCase);
        }

        private static bool DuraMatches(TUserItem item, ushort? minDura)
        {
            return item != null && (!minDura.HasValue || item.Dura >= minDura.Value);
        }

        private static bool MapMessageCore(
            Envirnoment envir,
            string mapName,
            int x,
            int y,
            int range,
            string message,
            ChatType type,
            bool useRange,
            TPlayObject tracePlayer)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return true;
            }

            if (envir == null && string.IsNullOrWhiteSpace(mapName))
            {
                return false;
            }

            if (useRange && envir != null && M2Share.UserEngine != null && !_mapMessageSpatialPlayersInUse)
            {
                _mapMessageSpatialPlayersInUse = true;
                List<TBaseObject> players = _mapMessageSpatialPlayers ??= new List<TBaseObject>(256);
                players.Clear();
                try
                {
                    M2Share.UserEngine.GetMapRageHuman(envir, x, y, range, players);
                    for (int index = 0; index < players.Count; index++)
                    {
                        if (players[index] is TPlayObject player)
                        {
                            player.SysMsg(message, ToMsgColor(type), ToMsgType(type));
                        }
                    }

                    Trace(tracePlayer, "MAPMESSAGE " + (envir.sMapName ?? mapName) + " " + TruncForTrace(message));
                    return true;
                }
                finally
                {
                    players.Clear();
                    _mapMessageSpatialPlayersInUse = false;
                }
            }

            foreach (var player in M2Share.UserEngine?.PlayObjects ?? Enumerable.Empty<TPlayObject>())
            {
                if (player == null || player.m_boDeath || player.m_boGhost)
                {
                    continue;
                }

                if (!IsSameMap(player, envir, mapName))
                {
                    continue;
                }

                if (useRange && (Math.Abs(player.m_nCurrX - x) > range || Math.Abs(player.m_nCurrY - y) > range))
                {
                    continue;
                }

                player.SysMsg(message, ToMsgColor(type), ToMsgType(type));
            }

            Trace(tracePlayer, "MAPMESSAGE " + (envir?.sMapName ?? mapName) + " " + TruncForTrace(message));
            return true;
        }

        private static bool IsSameMap(TPlayObject player, Envirnoment envir, string mapName)
        {
            if (player == null)
            {
                return false;
            }

            if (envir != null && player.m_PEnvir == envir)
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(mapName))
            {
                return false;
            }

            var normalizedMapName = mapName.Trim();
            return string.Equals(player.m_sMapName, normalizedMapName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(player.m_sMapFileName, normalizedMapName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(player.m_PEnvir?.sMapName, normalizedMapName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(player.m_PEnvir?.m_sMapFileName, normalizedMapName, StringComparison.OrdinalIgnoreCase);
        }

        private static Envirnoment ResolveMap(TBaseObject target)
        {
            if (target == null)
            {
                return null;
            }

            return target.m_PEnvir
                ?? ResolveMap(!string.IsNullOrWhiteSpace(target.m_sMapName) ? target.m_sMapName : target.m_sMapFileName);
        }

        private static Envirnoment ResolveMap(string mapName)
        {
            if (string.IsNullOrWhiteSpace(mapName))
            {
                return null;
            }

            var normalizedMapName = mapName.Trim();
            var envir = M2Share.MapManager?.FindMap(normalizedMapName);
            if (envir != null)
            {
                return envir;
            }

            foreach (var map in M2Share.MapManager?.Maps ?? Enumerable.Empty<Envirnoment>())
            {
                if (map == null)
                {
                    continue;
                }

                if (string.Equals(map.sMapName, normalizedMapName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(map.m_sMapFileName, normalizedMapName, StringComparison.OrdinalIgnoreCase))
                {
                    return map;
                }
            }

            return null;
        }

        private static string BuildQuestDefinitionKey(int questIndex)
        {
            return "Quests/" + questIndex.ToString(CultureInfo.InvariantCulture);
        }

        private static string BuildQuestProgressVarPrefix(int questIndex)
        {
            return "__quest-progress:" + questIndex.ToString(CultureInfo.InvariantCulture) + ":";
        }

        private static string BuildQuestProgressVarKey(int questIndex, string objectiveKey)
        {
            var normalizedObjectiveKey = string.IsNullOrWhiteSpace(objectiveKey)
                ? "default"
                : objectiveKey.Trim();
            return BuildQuestProgressVarPrefix(questIndex) + normalizedObjectiveKey;
        }

        private static string BuildQuestKillProgressKey(string monsterName)
        {
            return "kill:" + (monsterName ?? string.Empty).Trim();
        }

        private static string BuildQuestFlagProgressKey(int flagIndex)
        {
            return "flag:" + flagIndex.ToString(CultureInfo.InvariantCulture);
        }

        private QuestStatusSnapshot BuildQuestStatus(TBaseObject player, int questIndex, QuestDefinition definition)
        {
            var objectives = BuildQuestObjectives(player, questIndex, definition);
            var targetProgress = 0;
            var progress = 0;
            foreach (var objective in objectives)
            {
                targetProgress += objective.Target;
                progress += Math.Min(objective.Current, objective.Target);
            }

            if (targetProgress == 0)
            {
                progress = GetStoredQuestProgress(player, questIndex, "default");
            }

            return new QuestStatusSnapshot(
                questIndex,
                definition?.Key ?? BuildQuestDefinitionKey(questIndex),
                definition != null,
                player != null && player.GetQuestUnitOpenStatus(questIndex) != 0,
                player != null && player.GetQuestUnitStatus(questIndex) != 0,
                progress,
                targetProgress,
                objectives,
                BuildQuestRewardSnapshot(definition),
                definition?.Description,
                definition?.TaskDescription,
                definition?.ReturnDescription,
                definition?.CompletionDescription);
        }

        private List<QuestObjectiveProgressSnapshot> BuildQuestObjectives(TBaseObject player, int questIndex, QuestDefinition definition)
        {
            var objectives = new List<QuestObjectiveProgressSnapshot>();
            if (player == null || definition == null)
            {
                return objectives;
            }

            foreach (var task in definition.CarryItems)
            {
                var target = Math.Max(0, (int)task.Count);
                objectives.Add(new QuestObjectiveProgressSnapshot(
                    "carryItem",
                    "carry:" + task.ItemName,
                    task.ItemName,
                    CountItems(player, task.ItemName, null),
                    target,
                    task.Message));
            }

            foreach (var task in definition.ItemTasks)
            {
                var target = Math.Max(0, (int)task.Count);
                objectives.Add(new QuestObjectiveProgressSnapshot(
                    "item",
                    "item:" + task.ItemName,
                    task.ItemName,
                    CountItems(player, task.ItemName, null),
                    target,
                    task.Message));
            }

            foreach (var task in definition.KillTasks)
            {
                var key = BuildQuestKillProgressKey(task.MonsterName);
                objectives.Add(new QuestObjectiveProgressSnapshot(
                    "kill",
                    key,
                    task.MonsterName,
                    GetStoredQuestProgress(player, questIndex, key),
                    Math.Max(0, task.Count),
                    task.Message));
            }

            foreach (var task in definition.FlagTasks)
            {
                objectives.Add(new QuestObjectiveProgressSnapshot(
                    "flag",
                    BuildQuestFlagProgressKey(task.Number),
                    task.Number.ToString(CultureInfo.InvariantCulture),
                    player.GetQuestFalgStatus(task.Number) != 0 ? 1 : 0,
                    1,
                    task.Message));
            }

            return objectives;
        }

        private static QuestRewardSnapshot BuildQuestRewardSnapshot(QuestDefinition definition)
        {
            return definition == null
                ? new QuestRewardSnapshot(0, 0, 0, null, null)
                : new QuestRewardSnapshot(
                    definition.GoldReward,
                    definition.ExpReward,
                    definition.CreditReward,
                    definition.FixedRewards,
                    definition.SelectRewards);
        }

        private int GetStoredQuestProgress(TBaseObject player, int questIndex, string objectiveKey)
        {
            if (player == null || questIndex <= 0)
            {
                return 0;
            }

            var raw = GetDynamicVar(
                GetObjectVarList(player),
                BuildQuestProgressVarKey(questIndex, objectiveKey),
                "0");
            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                ? Math.Max(0, value)
                : 0;
        }

        private bool CanGrantQuestRewardsCore(
            TBaseObject player,
            QuestDefinition definition,
            int selectedItemIndex,
            out List<QuestItemRewardDefinition> itemRewards)
        {
            itemRewards = new List<QuestItemRewardDefinition>();
            if (player == null || definition == null)
            {
                return false;
            }

            if (selectedItemIndex < -1 || selectedItemIndex >= definition.SelectRewards.Count)
            {
                return false;
            }

            if (selectedItemIndex >= 0 && definition.SelectRewards.Count == 0)
            {
                return false;
            }

            var maxGold = M2Share.g_Config?.nHumanMaxGold ?? int.MaxValue;
            if (definition.GoldReward > 0 && (uint)Math.Max(0, maxGold - player.m_nGold) < definition.GoldReward)
            {
                return false;
            }

            if (definition.CreditReward > 0)
            {
                if (player is not TPlayObject playObject || (uint)(byte.MaxValue - playObject.m_btCreditPoint) < definition.CreditReward)
                {
                    return false;
                }
            }

            itemRewards.AddRange(definition.FixedRewards.Where(reward => reward.Count > 0));
            if (selectedItemIndex >= 0)
            {
                itemRewards.Add(definition.SelectRewards[selectedItemIndex]);
            }

            var requiredSlots = 0;
            var requiredWeight = 0;
            foreach (var reward in itemRewards)
            {
                if (string.IsNullOrWhiteSpace(reward.ItemName))
                {
                    return false;
                }

                var stdItem = M2Share.UserEngine?.GetStdItem(reward.ItemName);
                if (stdItem == null)
                {
                    return false;
                }

                requiredSlots += reward.Count;
                requiredWeight += stdItem.Weight * reward.Count;
            }

            if (requiredSlots > GetBagFreeSlotCount(player))
            {
                return false;
            }

            return player is not TPlayObject rewardPlayer || rewardPlayer.IsAddWeightAvailable(requiredWeight);
        }

        private static Dictionary<string, int> BuildRequiredQuestItems(QuestDefinition definition)
        {
            var requiredItems = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (definition == null)
            {
                return requiredItems;
            }

            AddRequiredQuestItems(requiredItems, definition.CarryItems);
            AddRequiredQuestItems(requiredItems, definition.ItemTasks);
            return requiredItems;
        }

        private static void AddRequiredQuestItems(
            Dictionary<string, int> requiredItems,
            IEnumerable<QuestItemTaskDefinition> tasks)
        {
            foreach (var task in tasks ?? Enumerable.Empty<QuestItemTaskDefinition>())
            {
                if (string.IsNullOrWhiteSpace(task.ItemName) || task.Count == 0)
                {
                    continue;
                }

                var itemName = task.ItemName.Trim();
                requiredItems.TryGetValue(itemName, out var count);
                requiredItems[itemName] = count + task.Count;
            }
        }

        private static Dictionary<string, TDynamicVar> GetObjectVarList(TBaseObject target)
        {
            if (target is TPlayObject player)
            {
                player.m_DynamicVarList ??= new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);
                return player.m_DynamicVarList;
            }

            return EnsureGlobalVarList();
        }

        private static Dictionary<string, TDynamicVar> GetMapVarList(TBaseObject target)
        {
            var envir = ResolveMap(target);
            if (envir == null)
            {
                return null;
            }

            envir.m_DynamicVarList ??= new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);
            return envir.m_DynamicVarList;
        }

        private static Dictionary<string, TDynamicVar> GetMapVarList(string mapName)
        {
            var envir = ResolveMap(mapName);
            if (envir == null)
            {
                return null;
            }

            envir.m_DynamicVarList ??= new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);
            return envir.m_DynamicVarList;
        }

        private static Dictionary<string, TDynamicVar> EnsureGlobalVarList()
        {
            M2Share.g_DynamicVarList ??= new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);
            return M2Share.g_DynamicVarList;
        }

        private static bool SetDynamicVar(Dictionary<string, TDynamicVar> vars, string key, string value)
        {
            return Guard(nameof(SetDynamicVar), false, () =>
            {
                if (vars == null || string.IsNullOrWhiteSpace(key))
                {
                    return false;
                }

                var normalizedKey = key.Trim();
                vars[normalizedKey] = new TDynamicVar
                {
                    sName = normalizedKey,
                    VarType = VarType.String,
                    sString = value ?? string.Empty,
                    nInternet = 0
                };
                return true;
            });
        }

        private static bool HasDynamicVar(Dictionary<string, TDynamicVar> vars, string key)
        {
            return Guard(nameof(HasDynamicVar), false, () =>
            {
                return vars != null
                    && !string.IsNullOrWhiteSpace(key)
                    && vars.ContainsKey(key.Trim());
            });
        }

        private static bool ClearDynamicVar(Dictionary<string, TDynamicVar> vars, string key)
        {
            return Guard(nameof(ClearDynamicVar), false, () =>
            {
                if (vars == null || string.IsNullOrWhiteSpace(key))
                {
                    return false;
                }

                vars.Remove(key.Trim());
                return true;
            });
        }

        private static string GetDynamicVar(Dictionary<string, TDynamicVar> vars, string key, string defaultValue)
        {
            return Guard(nameof(GetDynamicVar), defaultValue ?? string.Empty, () =>
            {
                if (vars == null || string.IsNullOrWhiteSpace(key))
                {
                    return defaultValue ?? string.Empty;
                }

                return vars.TryGetValue(key.Trim(), out var value)
                    ? value.VarType == VarType.Integer ? value.nInternet.ToString() : value.sString ?? string.Empty
                    : defaultValue ?? string.Empty;
            });
        }

        private static bool TryParseEconomyCurrency(string value, out EconomyCurrency currency)
        {
            currency = EconomyCurrency.Gold;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var normalized = value.Trim();
            switch (normalized.ToUpperInvariant())
            {
                case "GOLD":
                case "金币":
                    currency = EconomyCurrency.Gold;
                    return true;
                case "GAMEGOLD":
                case "GAME_GOLD":
                case "元宝":
                    currency = EconomyCurrency.GameGold;
                    return true;
                case "GAMEPOINT":
                case "GAME_POINT":
                case "游戏点":
                case "积分":
                case "玫瑰花":
                    currency = EconomyCurrency.GamePoint;
                    return true;
                case "GAMEGIRD":
                case "GAME_GIRD":
                case "PAYMENTPOINT":
                case "PAYMENT_POINT":
                case "灵符":
                    currency = EconomyCurrency.GameGird;
                    return true;
                case "GAMEDIAMOND":
                case "GAME_DIAMOND":
                case "金刚石":
                    currency = EconomyCurrency.GameDiamond;
                    return true;
                case "CREDIT":
                case "声望":
                case "声望值":
                    currency = EconomyCurrency.Credit;
                    return true;
                default:
                    return Enum.TryParse(normalized, ignoreCase: true, out currency);
            }
        }

        private static int ClampEconomyRatePercent(int percent)
        {
            return Math.Clamp(percent, 0, MaxEconomyRatePercent);
        }

        private static int ApplyRate(int baseValue, int ratePercent, int maxValue)
        {
            var normalizedBaseValue = Math.Max(0, baseValue);
            var normalizedRate = ClampEconomyRatePercent(ratePercent);
            if (normalizedBaseValue == 0 || normalizedRate == 0)
            {
                return 0;
            }

            var boundedMax = Math.Max(0, maxValue);
            var adjustedValue = normalizedBaseValue / 100.0 * normalizedRate;
            if (adjustedValue >= boundedMax)
            {
                return boundedMax;
            }

            var adjusted = HUtil32.Round(adjustedValue);
            return Math.Clamp(adjusted, 0, boundedMax);
        }

        private static bool IsRateExpired(Dictionary<string, TDynamicVar> vars, string expiresKey)
        {
            var raw = GetDynamicVar(vars, expiresKey, string.Empty);
            return DateTime.TryParse(raw, null, DateTimeStyles.RoundtripKind, out var expiresUtc)
                && RemainingSeconds(expiresUtc) <= 0;
        }

        private static int RemainingSeconds(DateTime expiresUtc)
        {
            if (expiresUtc == DateTime.MinValue)
            {
                return int.MaxValue;
            }

            var remaining = expiresUtc.ToUniversalTime() - DateTime.UtcNow;
            return remaining <= TimeSpan.Zero ? 0 : (int)Math.Ceiling(remaining.TotalSeconds);
        }

        private static bool TryGetCSharpNameList(string listPath, bool createIfMissing, out NameListDefinition list)
        {
            list = null;
            var registry = M2Share.CSharpScriptManager?.CurrentRegistry;
            if (registry == null)
            {
                return false;
            }

            var provider = new CSharpNameListProvider(registry.NameLists.Definitions);
            list = provider.GetByKey(listPath);
            if (list != null)
            {
                return true;
            }

            if (!createIfMissing)
            {
                return false;
            }

            var listKey = BuildNameListDefinitionKey(listPath);
            if (!LogicKey.TryNormalize(listKey, out _))
            {
                return false;
            }

            list = new NameListDefinition(listKey);
            try
            {
                registry.NameLists.Register(list);
            }
            catch (InvalidOperationException)
            {
                provider = new CSharpNameListProvider(registry.NameLists.Definitions);
                list = provider.GetByKey(listPath);
                if (list != null)
                {
                    return true;
                }

                throw;
            }

            registry.MarkRuntimeNameListState(list.Key);
            M2Share.MainOutMessage("[CSharpScripts] 已创建运行时 C# NameList: " + list.Key);
            return true;
        }

        private static string BuildNameListDefinitionKey(string listPath)
        {
            var value = (listPath ?? string.Empty).Trim().Replace('\\', '/').TrimStart('/');
            while (value.Contains("//", StringComparison.Ordinal))
            {
                value = value.Replace("//", "/", StringComparison.Ordinal);
            }

            while (value.StartsWith("../", StringComparison.Ordinal))
            {
                value = value.Substring(3);
            }

            if (value.StartsWith("./", StringComparison.Ordinal))
            {
                value = value.Substring(2);
            }

            if (value.StartsWith("Envir/", StringComparison.OrdinalIgnoreCase))
            {
                value = value.Substring("Envir/".Length);
            }

            if (RuntimeNameListCatalog.TryGetByRelativePath(value, out var runtimeNameList))
            {
                return runtimeNameList.LogicalKey;
            }

            var nameListsIndex = value.IndexOf("NameLists/", StringComparison.OrdinalIgnoreCase);
            if (nameListsIndex >= 0)
            {
                return value.Substring(nameListsIndex);
            }

            return value.StartsWith("NameLists/", StringComparison.OrdinalIgnoreCase)
                ? value
                : "NameLists/" + value;
        }

        private static string BuildNameListDiagnosticKey(string listPath)
        {
            var listKey = BuildNameListDefinitionKey(listPath);
            return listKey.StartsWith("NameLists/", StringComparison.OrdinalIgnoreCase)
                ? listKey
                : "NameLists/" + listKey;
        }

        private static void RecordNameListTxtModeBlockedIfPresent(string listPath, string source)
        {
            var path = ResolveEnvirPath(listPath);
            if (File.Exists(path))
            {
                TxtUsageTracker.RecordBlockedReadKey(BuildNameListDiagnosticKey(listPath), source);
            }
        }

        private static void MarkRuntimeNameListState(NameListDefinition list)
        {
            if (list != null)
            {
                M2Share.CSharpScriptManager?.CurrentRegistry?.MarkRuntimeNameListState(list.Key);
            }
        }

        private static void SaveRuntimeScriptState()
        {
            M2Share.CSharpScriptManager?.SaveRuntimeState();
        }

        private static string FindNameListEntryByFirstToken(NameListDefinition list, string firstToken)
        {
            if (list == null || string.IsNullOrWhiteSpace(firstToken))
            {
                return null;
            }

            foreach (var value in list.Values)
            {
                var line = (value ?? string.Empty).Trim();
                if (string.Equals(FirstToken(line), firstToken.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return value;
                }
            }

            return null;
        }

        private static bool TryGetCSharpValueTable(string fileName, bool createIfMissing, out ValueTableDefinition table)
        {
            table = null;
            var registry = M2Share.CSharpScriptManager?.CurrentRegistry;
            if (registry == null)
            {
                return false;
            }

            var provider = new CSharpValueProvider(registry.Values.Definitions);
            if (provider.TryGetTable(fileName, out table))
            {
                return true;
            }

            if (!createIfMissing)
            {
                return false;
            }

            var tableKey = BuildValueTableDefinitionKey(fileName);
            if (!LogicKey.TryNormalize(tableKey, out _))
            {
                return false;
            }

            table = new ValueTableDefinition(tableKey);
            try
            {
                registry.Values.Register(table);
            }
            catch (InvalidOperationException)
            {
                provider = new CSharpValueProvider(registry.Values.Definitions);
                if (provider.TryGetTable(fileName, out table))
                {
                    return true;
                }

                throw;
            }

            registry.MarkRuntimeValueTableState(table.Key);
            M2Share.MainOutMessage("[CSharpScripts] 已创建运行时 C# ValueTable: " + table.Key);
            return true;
        }

        private static void MarkRuntimeValueTableState(ValueTableDefinition table)
        {
            if (table != null)
            {
                M2Share.CSharpScriptManager?.CurrentRegistry?.MarkRuntimeValueTableState(table.Key);
            }
        }

        private static string BuildValueTableDefinitionKey(string fileName)
        {
            var value = (fileName ?? string.Empty).Trim().Replace('\\', '/').TrimStart('/');
            while (value.Contains("//", StringComparison.Ordinal))
            {
                value = value.Replace("//", "/", StringComparison.Ordinal);
            }

            while (value.StartsWith("../", StringComparison.Ordinal))
            {
                value = value.Substring(3);
            }

            if (value.StartsWith("./", StringComparison.Ordinal))
            {
                value = value.Substring(2);
            }

            if (value.StartsWith("Envir/", StringComparison.OrdinalIgnoreCase))
            {
                value = value.Substring("Envir/".Length);
            }

            var valuesIndex = value.IndexOf("Values/", StringComparison.OrdinalIgnoreCase);
            if (valuesIndex >= 0)
            {
                return value.Substring(valuesIndex);
            }

            return value.StartsWith("Values/", StringComparison.OrdinalIgnoreCase)
                ? value
                : "Values/" + value;
        }

        private static string BuildValueTableDiagnosticKey(string fileName)
        {
            var tableKey = BuildValueTableDefinitionKey(fileName);
            return tableKey.StartsWith("Values/", StringComparison.OrdinalIgnoreCase)
                ? tableKey
                : "Values/" + tableKey;
        }

        private static void RecordRouteTxtModeBlockedIfPresent(string routeKey)
        {
            var definitionKey = BuildRouteDefinitionKey(routeKey);
            if (!LogicKey.TryNormalize(definitionKey, out var normalizedKey))
            {
                return;
            }

            var txtPath = ResolveEnvirPath(normalizedKey + ".txt");
            if (!File.Exists(txtPath))
            {
                return;
            }

            if (!ScriptModePolicy.CanRunTxtScript(normalizedKey))
            {
                TxtUsageTracker.RecordBlockedReadKey(BuildRouteDiagnosticKey(routeKey), "ScriptApi.TryGetRouteDefinition");
            }
        }

        private static string BuildRouteDefinitionKey(string routeKey)
        {
            var value = (routeKey ?? string.Empty).Trim().Replace('\\', '/').TrimStart('/');
            while (value.Contains("//", StringComparison.Ordinal))
            {
                value = value.Replace("//", "/", StringComparison.Ordinal);
            }

            while (value.StartsWith("../", StringComparison.Ordinal))
            {
                value = value.Substring(3);
            }

            if (value.StartsWith("./", StringComparison.Ordinal))
            {
                value = value.Substring(2);
            }

            var routesIndex = value.IndexOf("Routes/", StringComparison.OrdinalIgnoreCase);
            if (routesIndex >= 0)
            {
                return value.Substring(routesIndex);
            }

            return value.StartsWith("Routes/", StringComparison.OrdinalIgnoreCase)
                ? value
                : "Routes/" + value;
        }

        private static string BuildRouteDiagnosticKey(string routeKey)
        {
            var definitionKey = BuildRouteDefinitionKey(routeKey);
            return definitionKey.StartsWith("Routes/", StringComparison.OrdinalIgnoreCase)
                ? definitionKey
                : "Routes/" + definitionKey;
        }

        private static string ResolveEnvirPath(string path)
        {
            var normalized = (path ?? string.Empty)
                .Trim()
                .Replace('/', Path.DirectorySeparatorChar)
                .Replace('\\', Path.DirectorySeparatorChar);
            var isFullyQualified = (normalized.Length >= 2 && char.IsLetter(normalized[0]) && normalized[1] == ':')
                || normalized.StartsWith(new string(Path.DirectorySeparatorChar, 2), StringComparison.Ordinal);
            if (isFullyQualified)
            {
                return Path.GetFullPath(normalized);
            }

            while (normalized.StartsWith("." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                normalized = normalized.Substring(2);
            }

            while (normalized.StartsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal))
            {
                normalized = normalized.Substring(1);
            }

            var configRoot = string.IsNullOrWhiteSpace(M2Share.sConfigPath)
                ? AppContext.BaseDirectory
                : M2Share.sConfigPath;
            var envirDir = string.IsNullOrWhiteSpace(M2Share.g_Config?.sEnvirDir)
                ? ".\\Envir\\"
                : M2Share.g_Config.sEnvirDir;
            var basePath = StartsWithEnvirSegment(normalized)
                ? configRoot
                : Path.Combine(configRoot, envirDir);
            return Path.GetFullPath(Path.Combine(basePath, normalized));
        }

        private static bool StartsWithEnvirSegment(string value)
        {
            return string.Equals(value, "Envir", StringComparison.OrdinalIgnoreCase)
                || value.StartsWith("Envir" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }

        private static string FirstToken(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var trimmed = value.Trim();
            var index = trimmed.IndexOfAny(new[] { ' ', '\t' });
            return index < 0 ? trimmed : trimmed.Substring(0, index);
        }

        private static bool TryParseLegacyDate(string value, out DateTime date)
        {
            var token = FirstToken(value);
            if (DateTime.TryParse(token, CultureInfo.CurrentCulture, DateTimeStyles.None, out date))
            {
                return true;
            }

            return DateTime.TryParse(
                token,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out date);
        }

        private static SystemModule.Common.BoundedSerialExecutor GetFileExecutor(string fullPath)
        {
            return FileExecutors.GetOrAdd(fullPath, _ => new SystemModule.Common.BoundedSerialExecutor(128));
        }

        private static void UpsertIniValue(List<string> lines, string section, string key, string value)
        {
            var targetSection = section ?? string.Empty;
            var sectionStart = targetSection.Length == 0 ? 0 : -1;
            var sectionEnd = lines.Count;

            if (targetSection.Length > 0)
            {
                for (var i = 0; i < lines.Count; i++)
                {
                    var line = lines[i].Trim();
                    if (!line.StartsWith("[", StringComparison.Ordinal) || !line.EndsWith("]", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    var name = line.Substring(1, line.Length - 2).Trim();
                    if (sectionStart >= 0)
                    {
                        sectionEnd = i;
                        break;
                    }

                    if (string.Equals(name, targetSection, StringComparison.OrdinalIgnoreCase))
                    {
                        sectionStart = i + 1;
                    }
                }

                if (sectionStart < 0)
                {
                    if (lines.Count > 0 && lines[lines.Count - 1].Length > 0)
                    {
                        lines.Add(string.Empty);
                    }

                    lines.Add("[" + targetSection + "]");
                    lines.Add(key + "=" + value);
                    return;
                }
            }
            else
            {
                for (var i = 0; i < lines.Count; i++)
                {
                    var line = lines[i].Trim();
                    if (line.StartsWith("[", StringComparison.Ordinal) && line.EndsWith("]", StringComparison.Ordinal))
                    {
                        sectionEnd = i;
                        break;
                    }
                }
            }

            for (var i = sectionStart; i < sectionEnd; i++)
            {
                var line = lines[i];
                var equalsIndex = line.IndexOf('=');
                if (equalsIndex <= 0)
                {
                    continue;
                }

                var lineKey = line.Substring(0, equalsIndex).Trim();
                if (!string.Equals(lineKey, key, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                lines[i] = key + "=" + value;
                return;
            }

            lines.Insert(sectionEnd, key + "=" + value);
        }

        private static void AddStatPair(Stats stats, string pair)
        {
            if (stats == null || string.IsNullOrWhiteSpace(pair))
            {
                return;
            }

            var equalsIndex = pair.IndexOf('=');
            if (equalsIndex <= 0)
            {
                return;
            }

            var key = pair.Substring(0, equalsIndex).Trim();
            var rawValue = pair.Substring(equalsIndex + 1).Trim();
            if (!int.TryParse(rawValue, out var value))
            {
                return;
            }

            if (Enum.TryParse<Stat>(key, true, out var stat))
            {
                stats[stat] = value;
            }
            else
            {
                stats.Extra[key] = value;
            }
        }

        private static bool Unsupported(string apiName, string reason)
        {
            if (UnsupportedLogged.TryAdd(apiName, 1))
            {
                M2Share.MainOutMessage("[CSharpScripts][Api] " + apiName + " 未完整迁移: " + reason);
            }

            return false;
        }

        private static bool WriteScriptLog(ScriptLogLevel level, TPlayObject player, string key, string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return true;
            }

            var prefix = "[CSharpScripts][Api][" + FormatLogLevel(level) + "]";
            if (!string.IsNullOrWhiteSpace(key))
            {
                prefix += "[" + TruncForTrace(key.Trim(), 80) + "]";
            }

            if (player != null)
            {
                prefix += "[player=" + TruncForTrace(GetPlayerDisplayName(player), 40) + "]";
            }

            var normalizedMessage = message.Replace("\r", " ").Replace("\n", " ");
            M2Share.MainOutMessage(prefix + " " + normalizedMessage);

            if (player != null && ScriptTrace.IsEnabled(player))
            {
                ScriptTrace.Record(player, "[Log][" + FormatLogLevel(level) + "] " + TruncForTrace(normalizedMessage, 200));
            }

            return true;
        }

        private static string FormatLogLevel(ScriptLogLevel level)
        {
            return level switch
            {
                ScriptLogLevel.Trace => "Trace",
                ScriptLogLevel.Debug => "Debug",
                ScriptLogLevel.Warning => "Warn",
                ScriptLogLevel.Error => "Error",
                ScriptLogLevel.Diagnostic => "Diagnostic",
                _ => "Info"
            };
        }

        private static string GetPlayerDisplayName(TPlayObject player)
        {
            if (player == null)
            {
                return string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(player.m_sCharName))
            {
                return player.m_sCharName;
            }

            return string.IsNullOrWhiteSpace(player.m_sUserID) ? "Player" : player.m_sUserID;
        }

        private static bool TryConsumeErrorThrottle(string key, int windowSeconds, int maxCount)
        {
            var normalizedKey = NormalizeThrottleKey(key);
            if (string.IsNullOrWhiteSpace(normalizedKey))
            {
                return false;
            }

            var normalizedWindowSeconds = Math.Clamp(windowSeconds, 1, 86400);
            var normalizedMaxCount = Math.Clamp(maxCount, 1, 10000);
            var now = DateTime.UtcNow;
            var state = ErrorThrottles.GetOrAdd(normalizedKey, _ => new ErrorThrottleState
            {
                WindowStartedUtc = now,
                WindowSeconds = normalizedWindowSeconds,
                MaxCount = normalizedMaxCount
            });

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state, 42, "GameSvr/Scripting/ScriptApi.cs :: state"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    var expired = state.WindowStartedUtc == DateTime.MinValue
                        || (now - state.WindowStartedUtc).TotalSeconds >= state.WindowSeconds;
                    var settingsChanged = state.WindowSeconds != normalizedWindowSeconds || state.MaxCount != normalizedMaxCount;
                    if (expired || settingsChanged)
                    {
                        state.WindowStartedUtc = now;
                        state.WindowSeconds = normalizedWindowSeconds;
                        state.MaxCount = normalizedMaxCount;
                        state.AttemptCount = 0;
                        state.LoggedCount = 0;
                        state.SuppressedCount = 0;
                    }

                    state.AttemptCount++;
                    if (state.LoggedCount < state.MaxCount)
                    {
                        state.LoggedCount++;
                        return true;
                    }

                    state.SuppressedCount++;
                    return false;
                }
            }
        }

        private static ScriptErrorThrottleSnapshot GetErrorThrottleSnapshotCore(string key)
        {
            var normalizedKey = NormalizeThrottleKey(key);
            if (string.IsNullOrWhiteSpace(normalizedKey) || !ErrorThrottles.TryGetValue(normalizedKey, out var state))
            {
                return null;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state, 42, "GameSvr/Scripting/ScriptApi.cs :: state"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return new ScriptErrorThrottleSnapshot(
                        normalizedKey,
                        state.WindowStartedUtc,
                        state.WindowSeconds,
                        state.MaxCount,
                        state.AttemptCount,
                        state.LoggedCount,
                        state.SuppressedCount);
                }
            }
        }

        private static string NormalizeThrottleKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return string.Empty;
            }

            var normalized = key.Trim().Replace('\\', '/');
            return normalized.Length <= 160 ? normalized : normalized.Substring(0, 160);
        }

        private static void Trace(TPlayObject player, string message)
        {
            if (player != null && ScriptTrace.IsEnabled(player))
            {
                ScriptTrace.Record(player, "[C#] " + message);
            }
        }

        private static void NotifyFeatureChanged(TBaseObject player)
        {
            if (player == null)
            {
                return;
            }

            if (player.m_btRaceServer == Grobal2.RC_PLAYOBJECT && M2Share.UserEngine == null)
            {
                return;
            }

            player.FeatureChanged();
        }

        private static string TruncForTrace(string value, int maxLength = 80)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var s = value.Replace("\r", " ").Replace("\n", " ");
            return s.Length <= maxLength ? s : s.Substring(0, maxLength) + "...";
        }

        private static T Guard<T>(string apiName, T fallback, Func<T> action)
        {
            try
            {
                return action();
            }
            catch (Exception ex)
            {
                LogException(apiName, ex);
                return fallback;
            }
        }

        private static void LogException(string apiName, Exception exception)
        {
            M2Share.MainOutMessage("[CSharpScripts][Api] " + apiName + " 异常: " + exception);
        }
    }
}
