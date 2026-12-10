using GameSvr.Scripting;

namespace GameSvr.Runtime
{
    /// <summary>
    /// 聚合生命周期一致的脚本运行时服务。上下文发布后各服务引用保持只读，
    /// 业务代码只能修改服务内部状态，不能在运行途中逐项替换全局服务。
    /// </summary>
    public sealed class GameRuntimeServices
    {
        public GameRuntimeServices()
            : this(
                new ShooterRuntimeService(),
                new AreaFlagRuntimeService(),
                new GmeRuntimeService(),
                new EventMapRuntimeService(),
                new ItemEventRuntimeService(),
                new DuelChallengeRuntimeService(),
                new NationRuntimeService(),
                new ScriptEctypeRuntimeService(),
                new GlobalDomainRuntimeService(),
                new ScriptDatabaseRuntimeService())
        {
        }

        internal GameRuntimeServices(
            ShooterRuntimeService shooter,
            AreaFlagRuntimeService areaFlags,
            GmeRuntimeService gme,
            EventMapRuntimeService eventMaps,
            ItemEventRuntimeService itemEvents,
            DuelChallengeRuntimeService duelChallenges,
            NationRuntimeService nations,
            ScriptEctypeRuntimeService ectypes,
            GlobalDomainRuntimeService globalDomains,
            ScriptDatabaseRuntimeService scriptDatabase)
        {
            Shooter = shooter;
            AreaFlags = areaFlags;
            Gme = gme;
            EventMaps = eventMaps;
            ItemEvents = itemEvents;
            DuelChallenges = duelChallenges;
            Nations = nations;
            Ectypes = ectypes;
            GlobalDomains = globalDomains;
            ScriptDatabase = scriptDatabase;
        }

        public ShooterRuntimeService Shooter { get; }

        public AreaFlagRuntimeService AreaFlags { get; }

        public GmeRuntimeService Gme { get; }

        public EventMapRuntimeService EventMaps { get; }

        public ItemEventRuntimeService ItemEvents { get; }

        public DuelChallengeRuntimeService DuelChallenges { get; }

        public NationRuntimeService Nations { get; }

        public ScriptEctypeRuntimeService Ectypes { get; }

        public GlobalDomainRuntimeService GlobalDomains { get; }

        internal ScriptDatabaseRuntimeService ScriptDatabase { get; }

        public void InitializePersistentState()
        {
            Gme?.Initialize();
            EventMaps?.Initialize();
            ItemEvents?.Initialize();
            Nations?.Initialize();
        }

        internal GameRuntimeServices WithShooter(ShooterRuntimeService value)
            => Copy(shooter: value, replaceShooter: true);

        internal GameRuntimeServices WithAreaFlags(AreaFlagRuntimeService value)
            => Copy(areaFlags: value, replaceAreaFlags: true);

        internal GameRuntimeServices WithGme(GmeRuntimeService value)
            => Copy(gme: value, replaceGme: true);

        internal GameRuntimeServices WithEventMaps(EventMapRuntimeService value)
            => Copy(eventMaps: value, replaceEventMaps: true);

        internal GameRuntimeServices WithItemEvents(ItemEventRuntimeService value)
            => Copy(itemEvents: value, replaceItemEvents: true);

        internal GameRuntimeServices WithDuelChallenges(DuelChallengeRuntimeService value)
            => Copy(duelChallenges: value, replaceDuelChallenges: true);

        internal GameRuntimeServices WithNations(NationRuntimeService value)
            => Copy(nations: value, replaceNations: true);

        internal GameRuntimeServices WithEctypes(ScriptEctypeRuntimeService value)
            => Copy(ectypes: value, replaceEctypes: true);

        internal GameRuntimeServices WithGlobalDomains(GlobalDomainRuntimeService value)
            => Copy(globalDomains: value, replaceGlobalDomains: true);

        internal GameRuntimeServices WithScriptDatabase(ScriptDatabaseRuntimeService value)
            => Copy(scriptDatabase: value, replaceScriptDatabase: true);

        internal bool HasSameServices(GameRuntimeServices other)
        {
            return other != null
                && ReferenceEquals(Shooter, other.Shooter)
                && ReferenceEquals(AreaFlags, other.AreaFlags)
                && ReferenceEquals(Gme, other.Gme)
                && ReferenceEquals(EventMaps, other.EventMaps)
                && ReferenceEquals(ItemEvents, other.ItemEvents)
                && ReferenceEquals(DuelChallenges, other.DuelChallenges)
                && ReferenceEquals(Nations, other.Nations)
                && ReferenceEquals(Ectypes, other.Ectypes)
                && ReferenceEquals(GlobalDomains, other.GlobalDomains)
                && ReferenceEquals(ScriptDatabase, other.ScriptDatabase);
        }

        private GameRuntimeServices Copy(
            ShooterRuntimeService shooter = null,
            bool replaceShooter = false,
            AreaFlagRuntimeService areaFlags = null,
            bool replaceAreaFlags = false,
            GmeRuntimeService gme = null,
            bool replaceGme = false,
            EventMapRuntimeService eventMaps = null,
            bool replaceEventMaps = false,
            ItemEventRuntimeService itemEvents = null,
            bool replaceItemEvents = false,
            DuelChallengeRuntimeService duelChallenges = null,
            bool replaceDuelChallenges = false,
            NationRuntimeService nations = null,
            bool replaceNations = false,
            ScriptEctypeRuntimeService ectypes = null,
            bool replaceEctypes = false,
            GlobalDomainRuntimeService globalDomains = null,
            bool replaceGlobalDomains = false,
            ScriptDatabaseRuntimeService scriptDatabase = null,
            bool replaceScriptDatabase = false)
        {
            return new GameRuntimeServices(
                replaceShooter ? shooter : Shooter,
                replaceAreaFlags ? areaFlags : AreaFlags,
                replaceGme ? gme : Gme,
                replaceEventMaps ? eventMaps : EventMaps,
                replaceItemEvents ? itemEvents : ItemEvents,
                replaceDuelChallenges ? duelChallenges : DuelChallenges,
                replaceNations ? nations : Nations,
                replaceEctypes ? ectypes : Ectypes,
                replaceGlobalDomains ? globalDomains : GlobalDomains,
                replaceScriptDatabase ? scriptDatabase : ScriptDatabase);
        }
    }
}
