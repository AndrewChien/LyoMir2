using System.Reflection;
using GameSvr.Simulation;

namespace GameSvr.ScriptCompatibilityTests;

[Collection(ScriptMainTickIsolationCollection.Name)]
public sealed class TargetArchitectureMapShardProductionAcceptanceTests : IDisposable
{
    private static readonly FieldInfo PlayersField = typeof(UserEngine).GetField(
        "m_PlayObjectList",
        BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static readonly MethodInfo ProcessPlayersByShard = typeof(UserEngine).GetMethod(
        "ProcessPlayObjectDataByMapShards",
        BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static readonly MethodInfo ProcessMonstersByShard = typeof(UserEngine).GetMethod(
        "ProcessMonstersByMapShards",
        BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static readonly MethodInfo ProcessMerchantsByShard = typeof(UserEngine).GetMethod(
        "ProcessMerchantsByMapShards",
        BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static readonly MethodInfo ProcessNpcsByShard = typeof(UserEngine).GetMethod(
        "ProcessNpcsByMapShards",
        BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static readonly FieldInfo MapDictionaryField = typeof(MapManager).GetField(
        "m_MapList",
        BindingFlags.Instance | BindingFlags.NonPublic)!;

    private readonly Dictionary<string, string?> _environment = new(StringComparer.Ordinal);

    [Fact]
    public void ProductionModeDefaultsToAuthorityAndHasExplicitRollback()
    {
        SetEnvironment(MapShardProductionFeature.ModeEnvironmentVariable, null);
        Assert.Equal(MapShardProductionMode.Authority, MapShardProductionFeature.Mode);

        SetEnvironment(MapShardProductionFeature.ModeEnvironmentVariable, "Disabled");
        Assert.Equal(MapShardProductionMode.Disabled, MapShardProductionFeature.Mode);
        SetEnvironment(MapShardProductionFeature.ModeEnvironmentVariable, "off");
        Assert.Equal(MapShardProductionMode.Disabled, MapShardProductionFeature.Mode);
        SetEnvironment(MapShardProductionFeature.ModeEnvironmentVariable, "invalid");
        Assert.Equal(MapShardProductionMode.Authority, MapShardProductionFeature.Mode);
    }

    [Fact]
    public void RealPlayerMonsterMerchantAndNpcStagesRunIndependentMapsUnderSingleWriterLeases()
    {
        ConfigureAuthorityWorkers();
        int previousHumanLimit = M2Share.g_dwHumLimit;
        var previousEngine = M2Share.UserEngine;
        var engine = new UserEngine();
        try
        {
            M2Share.UserEngine = engine;
            M2Share.g_dwHumLimit = int.MaxValue;
            int now = Environment.TickCount;
            Envirnoment mapA = Map("TARGET-SHARD-A");
            Envirnoment mapB = Map("TARGET-SHARD-B");
            var concurrency = new ParallelProbe(2);
            var playerA = Player(mapA, now, concurrency);
            var playerB = Player(mapB, now, concurrency);
            PlayerList(engine).Add(playerA);
            PlayerList(engine).Add(playerB);

            Assert.True(ProcessPlayerStage(engine, now));
            Assert.Equal(1, playerA.RunCount);
            Assert.Equal(1, playerB.RunCount);
            Assert.True(playerA.HeldMapWriterLease);
            Assert.True(playerB.HeldMapWriterLease);
            Assert.Equal(mapA, playerA.ObservedMap);
            Assert.Equal(mapB, playerB.ObservedMap);
            Assert.NotEqual(playerA.WriterThreadId, playerB.WriterThreadId);
            Assert.True(concurrency.MaximumConcurrent >= 2);
            Assert.Equal(2, engine.MapShardWorkerCount);
            Assert.Equal(2, engine.MapShardAssignedCount);

            var monsterConcurrency = new ParallelProbe(2);
            var monsterA = Monster(mapA, now, monsterConcurrency);
            var monsterB = Monster(mapB, now, monsterConcurrency);
            engine.m_MonGenList.Add(Spawn(mapA, monsterA));
            engine.m_MonGenList.Add(Spawn(mapB, monsterB));
            ProcessStage(ProcessMonstersByShard, engine, now);
            AssertProbe(monsterA, mapA);
            AssertProbe(monsterB, mapB);
            Assert.True(monsterConcurrency.MaximumConcurrent >= 2);

            var merchantConcurrency = new ParallelProbe(2);
            var merchantA = MerchantActor(mapA, now, merchantConcurrency);
            var merchantB = MerchantActor(mapB, now, merchantConcurrency);
            engine.m_MerchantList.Add(merchantA);
            engine.m_MerchantList.Add(merchantB);
            ProcessStage(ProcessMerchantsByShard, engine, now);
            AssertProbe(merchantA, mapA);
            AssertProbe(merchantB, mapB);
            Assert.True(merchantConcurrency.MaximumConcurrent >= 2);

            var npcConcurrency = new ParallelProbe(2);
            var npcA = Npc(mapA, now, npcConcurrency);
            var npcB = Npc(mapB, now, npcConcurrency);
            engine.QuestNPCList.Add(npcA);
            engine.QuestNPCList.Add(npcB);
            ProcessStage(ProcessNpcsByShard, engine, now);
            AssertProbe(npcA, mapA);
            AssertProbe(npcB, mapB);
            Assert.True(npcConcurrency.MaximumConcurrent >= 2);
        }
        finally
        {
            engine.Stop();
            M2Share.UserEngine = previousEngine;
            M2Share.g_dwHumLimit = previousHumanLimit;
        }
    }

    [Fact]
    public void CrossMapMoveFromShardIsDeferredToBoundedWorldCommandBoundary()
    {
        ConfigureAuthorityWorkers();
        int previousHumanLimit = M2Share.g_dwHumLimit;
        MapManager previousMaps = M2Share.MapManager;
        var previousEngine = M2Share.UserEngine;
        var engine = new UserEngine();
        try
        {
            M2Share.UserEngine = engine;
            M2Share.g_dwHumLimit = int.MaxValue;
            M2Share.MapManager = new MapManager();
            int now = Environment.TickCount;
            Envirnoment source = Map("TARGET-SOURCE");
            Envirnoment target = Map("TARGET-TARGET");
            RegisterMap(source);
            RegisterMap(target);
            var player = Player(source, now, null);
            player.m_nCurrX = 2;
            player.m_nCurrY = 2;
            player.MoveTarget = target.sMapName;
            AddActor(source, player);
            PlayerList(engine).Add(player);

            Assert.True(ProcessPlayerStage(engine, now));
            Assert.Equal(1, player.RunCount);
            Assert.Same(source, player.m_PEnvir);
            Assert.Equal(1, engine.PendingWorldDomainCommandCountForValidation);

            Assert.Equal(1, engine.DrainWorldDomainCommandsForValidation(8));
            Assert.Equal(0, engine.PendingWorldDomainCommandCountForValidation);
            Assert.Same(target, player.m_PEnvir);
            Assert.False(ContainsActor(source, 2, 2, player));
            Assert.True(ContainsActor(target, 3, 4, player));
        }
        finally
        {
            engine.Stop();
            M2Share.UserEngine = previousEngine;
            M2Share.MapManager = previousMaps;
            M2Share.g_dwHumLimit = previousHumanLimit;
        }
    }

    [Fact]
    public void DisabledModeRunsTheRealLegacyPlayerStageWithoutStartingShardWorkers()
    {
        SetEnvironment(MapShardProductionFeature.ModeEnvironmentVariable, "Disabled");
        SetEnvironment("LYOMIR2_MAP_SHARD_POC", "0");
        SetEnvironment(CrossMapTransactionFeature.EnvironmentVariable, "0");
        int previousHumanLimit = M2Share.g_dwHumLimit;
        var previousEngine = M2Share.UserEngine;
        var engine = new UserEngine();
        try
        {
            M2Share.UserEngine = engine;
            M2Share.g_dwHumLimit = int.MaxValue;
            int now = Environment.TickCount;
            var player = Player(Map("TARGET-ROLLBACK"), now, null);
            PlayerList(engine).Add(player);

            ProcessConfiguredPlayerStage(engine, now);

            Assert.Equal(1, player.RunCount);
            Assert.Equal(Environment.CurrentManagedThreadId, player.WriterThreadId);
            Assert.Equal(0, engine.MapShardWorkerCount);
            Assert.Equal(0, engine.MapShardAssignedCount);
        }
        finally
        {
            engine.Stop();
            M2Share.UserEngine = previousEngine;
            M2Share.g_dwHumLimit = previousHumanLimit;
        }
    }

    [Fact]
    public void MonsterAiAuthorityDispatchesDueMonstersOnTheirOwningMapWorkers()
    {
        ConfigureAuthorityWorkers();
        SetEnvironment(MonsterAiSchedulerRollout.ModeEnvironmentVariable, "Authority");
        SetEnvironment(MonsterAiSchedulerRollout.MaxMonstersEnvironmentVariable, "1024");
        SetEnvironment(MonsterAiSchedulerRollout.MaxDispatchesEnvironmentVariable, "1024");
        SetEnvironment(MonsterAiSchedulerRollout.WorldTickEnvironmentVariable, "20");
        var previousEngine = M2Share.UserEngine;
        var engine = new UserEngine();
        try
        {
            M2Share.UserEngine = engine;
            int now = Environment.TickCount;
            Envirnoment mapA = Map("TARGET-AI-A");
            Envirnoment mapB = Map("TARGET-AI-B");
            var concurrency = new ParallelProbe(2);
            var monsterA = Monster(mapA, now, concurrency);
            var monsterB = Monster(mapB, now, concurrency);
            engine.m_MonGenList.Add(Spawn(mapA, monsterA));
            engine.m_MonGenList.Add(Spawn(mapB, monsterB));

            ProcessStage(ProcessMonstersByShard, engine, now);
            ProcessStage(ProcessMonstersByShard, engine, unchecked(now + 21));

            AssertProbe(monsterA, mapA);
            AssertProbe(monsterB, mapB);
            Assert.True(concurrency.MaximumConcurrent >= 2);
            Assert.Equal(MonsterAiSchedulerMode.Authority, engine.EffectiveMonsterAiSchedulerMode);
            Assert.Equal(2, engine.MonsterAiDispatches);
        }
        finally
        {
            engine.Stop();
            M2Share.UserEngine = previousEngine;
        }
    }

    public void Dispose()
    {
        foreach ((string name, string? value) in _environment)
        {
            Environment.SetEnvironmentVariable(name, value);
        }
    }

    private void ConfigureAuthorityWorkers()
    {
        SetEnvironment(MapShardProductionFeature.ModeEnvironmentVariable, "Authority");
        SetEnvironment("LYOMIR2_MAP_SHARD_WORKERS", "2");
        SetEnvironment("LYOMIR2_MAP_SHARD_QUEUE_CAPACITY", "64");
        SetEnvironment("LYOMIR2_MAP_SHARD_TICK_TIMEOUT_MS", "5000");
    }

    private static bool ProcessPlayerStage(UserEngine engine, int now)
    {
        var config = new GameSvrConfig
        {
            dwShowLineNoticeTime = int.MaxValue,
            dwSaveHumanRcdTime = int.MaxValue,
            nMonGenRate = 10
        };
        WorldTickSnapshot snapshot = WorldTickSnapshot.Create(1, now, DateTime.UtcNow, config);
        using WorldTickSnapshotContext.Scope scope = WorldTickSnapshotContext.Enter(snapshot);
        return (bool)(ProcessPlayersByShard.Invoke(engine, null) ?? false);
    }

    private static void ProcessConfiguredPlayerStage(UserEngine engine, int now)
    {
        var config = new GameSvrConfig
        {
            dwShowLineNoticeTime = int.MaxValue,
            dwSaveHumanRcdTime = int.MaxValue,
            nMonGenRate = 10
        };
        WorldTickSnapshot snapshot = WorldTickSnapshot.Create(1, now, DateTime.UtcNow, config);
        using WorldTickSnapshotContext.Scope scope = WorldTickSnapshotContext.Enter(snapshot);
        engine.ProcessPlayerStageForValidation();
    }

    private static void ProcessStage(MethodInfo method, UserEngine engine, int now)
    {
        var config = new GameSvrConfig
        {
            dwRegenMonstersTime = int.MaxValue,
            dwShowLineNoticeTime = int.MaxValue,
            dwSaveHumanRcdTime = int.MaxValue,
            nProcessMonsterInterval = 0,
            nMonGenRate = 10
        };
        WorldTickSnapshot snapshot = WorldTickSnapshot.Create(1, now, DateTime.UtcNow, config);
        using WorldTickSnapshotContext.Scope scope = WorldTickSnapshotContext.Enter(snapshot);
        method.Invoke(engine, null);
    }

    private static IList<TPlayObject> PlayerList(UserEngine engine) =>
        (IList<TPlayObject>)PlayersField.GetValue(engine)!;

    private static ProbePlayer Player(Envirnoment map, int now, ParallelProbe? concurrency) => new(concurrency)
    {
        m_PEnvir = map,
        m_sMapName = map.sMapName,
        m_sMapFileName = map.m_sMapFileName,
        m_boLoginNoticeOK = true,
        m_boReadyRun = true,
        m_nRunTime = 0,
        m_dwRunTick = unchecked(now - 1),
        m_dwSearchTime = int.MaxValue,
        m_dwSearchTick = now,
        m_dwShowLineNoticeTick = now,
        m_dwSaveRcdTick = now
    };

    private static ProbeMonster Monster(Envirnoment map, int now, ParallelProbe concurrency) => new(concurrency)
    {
        m_PEnvir = map,
        m_sMapName = map.sMapName,
        m_sMapFileName = map.m_sMapFileName,
        m_TargetCret = new AnimalObject(),
        m_boIsVisibleActive = true,
        m_nRunTime = 0,
        m_dwRunTick = unchecked(now - 1),
        m_dwSearchTime = int.MaxValue,
        m_dwSearchTick = now
    };

    private static MonGenInfo Spawn(Envirnoment map, ProbeMonster monster) => new()
    {
        Envir = map,
        sMapName = map.sMapName,
        CertList = [monster],
        CertCount = 1
    };

    private static ProbeMerchant MerchantActor(Envirnoment map, int now, ParallelProbe concurrency) => new(concurrency)
    {
        m_PEnvir = map,
        m_sMapName = map.sMapName,
        m_sMapFileName = map.m_sMapFileName,
        m_nRunTime = 0,
        m_dwRunTick = unchecked(now - 1),
        m_dwSearchTime = int.MaxValue,
        m_dwSearchTick = now
    };

    private static ProbeNpc Npc(Envirnoment map, int now, ParallelProbe concurrency) => new(concurrency)
    {
        m_PEnvir = map,
        m_sMapName = map.sMapName,
        m_sMapFileName = map.m_sMapFileName,
        m_nRunTime = 0,
        m_dwRunTick = unchecked(now - 1),
        m_dwSearchTime = int.MaxValue,
        m_dwSearchTick = now
    };

    private static void AssertProbe(IShardProbe probe, Envirnoment map)
    {
        Assert.Equal(1, probe.RunCount);
        Assert.True(probe.HeldMapWriterLease);
        Assert.Same(map, probe.ObservedMap);
        Assert.NotEqual(Environment.CurrentManagedThreadId, probe.WriterThreadId);
    }

    private static Envirnoment Map(string name)
    {
        const short width = 16;
        const short height = 16;
        var map = new Envirnoment
        {
            sMapName = name,
            m_sMapFileName = name + ".map",
            nServerIndex = 0,
            wWidth = width,
            wHeight = height
        };
        var layers = new LayeredSpatialCellIndex(width, height);
        var cells = new MapCellinfo[width * height];
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                int offset = x * height + y;
                cells[offset] = new MapCellinfo();
                cells[offset].BindSpatialIndex(layers, x, y);
            }
        }
        typeof(Envirnoment).GetField("MapCellArray", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(map, cells);
        typeof(Envirnoment).GetProperty(
                nameof(Envirnoment.SpatialLayers),
                BindingFlags.Instance | BindingFlags.Public)!
            .SetValue(map, layers);
        return map;
    }

    private static void AddActor(Envirnoment map, TBaseObject actor)
    {
        actor.m_boAddToMaped = false;
        actor.m_boDelFormMaped = true;
        Assert.Same(actor, map.AddToMap(
            actor.m_nCurrX,
            actor.m_nCurrY,
            CellType.OS_MOVINGOBJECT,
            actor));
    }

    private static bool ContainsActor(Envirnoment map, short x, short y, TBaseObject actor)
    {
        var success = false;
        MapCellinfo cell = map.GetMapCellInfo(x, y, ref success);
        return success
               && cell?.ObjList != null
               && cell.ObjList.Any(entry => entry.CellType == CellType.OS_MOVINGOBJECT
                                            && ReferenceEquals(entry.CellObj, actor));
    }

    private static void RegisterMap(Envirnoment map)
    {
        var maps = (Dictionary<string, Envirnoment>)MapDictionaryField.GetValue(M2Share.MapManager)!;
        maps.Add(map.sMapName, map);
    }

    private void SetEnvironment(string name, string? value)
    {
        if (!_environment.ContainsKey(name))
        {
            _environment[name] = Environment.GetEnvironmentVariable(name);
        }
        Environment.SetEnvironmentVariable(name, value);
    }

    private sealed class ParallelProbe
    {
        private readonly CountdownEvent _entered;
        private int _active;
        private int _maximum;

        public ParallelProbe(int expected)
        {
            _entered = new CountdownEvent(expected);
        }

        public int MaximumConcurrent => Volatile.Read(ref _maximum);

        public void Enter()
        {
            int active = Interlocked.Increment(ref _active);
            int observed = Volatile.Read(ref _maximum);
            while (active > observed)
            {
                int previous = Interlocked.CompareExchange(ref _maximum, active, observed);
                if (previous == observed)
                {
                    break;
                }
                observed = previous;
            }
            _entered.Signal();
            try
            {
                Assert.True(_entered.Wait(TimeSpan.FromSeconds(5)));
            }
            finally
            {
                Interlocked.Decrement(ref _active);
            }
        }
    }

    private sealed class ProbePlayer : TPlayObject
    {
        private readonly ParallelProbe? _concurrency;

        public ProbePlayer(ParallelProbe? concurrency)
        {
            _concurrency = concurrency;
        }

        public int RunCount { get; private set; }
        public int WriterThreadId { get; private set; }
        public bool HeldMapWriterLease { get; private set; }
        public Envirnoment? ObservedMap { get; private set; }
        public string? MoveTarget { get; set; }

        public override void Run()
        {
            RunCount++;
            WriterThreadId = Environment.CurrentManagedThreadId;
            ObservedMap = MapShardExecutionContext.CurrentMap;
            HeldMapWriterLease = m_PEnvir?.IsCurrentMapShardWriter == true;
            _concurrency?.Enter();
            if (!string.IsNullOrEmpty(MoveTarget))
            {
                SpaceMove(MoveTarget, 3, 4, 0);
            }
        }

        public override void SearchViewRange()
        {
        }
    }

    private interface IShardProbe
    {
        int RunCount { get; }
        int WriterThreadId { get; }
        bool HeldMapWriterLease { get; }
        Envirnoment? ObservedMap { get; }
    }

    private sealed class ProbeMonster : AnimalObject, IShardProbe
    {
        private readonly ParallelProbe _concurrency;

        public ProbeMonster(ParallelProbe concurrency) => _concurrency = concurrency;
        public int RunCount { get; private set; }
        public int WriterThreadId { get; private set; }
        public bool HeldMapWriterLease { get; private set; }
        public Envirnoment? ObservedMap { get; private set; }

        public override void Run()
        {
            RunCount++;
            WriterThreadId = Environment.CurrentManagedThreadId;
            ObservedMap = MapShardExecutionContext.CurrentMap;
            HeldMapWriterLease = m_PEnvir?.IsCurrentMapShardWriter == true;
            _concurrency.Enter();
        }

        public override void SearchViewRange()
        {
        }
    }

    private sealed class ProbeMerchant : Merchant, IShardProbe
    {
        private readonly ParallelProbe _concurrency;

        public ProbeMerchant(ParallelProbe concurrency) => _concurrency = concurrency;
        public int RunCount { get; private set; }
        public int WriterThreadId { get; private set; }
        public bool HeldMapWriterLease { get; private set; }
        public Envirnoment? ObservedMap { get; private set; }

        public override void Run()
        {
            RunCount++;
            WriterThreadId = Environment.CurrentManagedThreadId;
            ObservedMap = MapShardExecutionContext.CurrentMap;
            HeldMapWriterLease = m_PEnvir?.IsCurrentMapShardWriter == true;
            _concurrency.Enter();
        }

        public override void SearchViewRange()
        {
        }
    }

    private sealed class ProbeNpc : NormNpc, IShardProbe
    {
        private readonly ParallelProbe _concurrency;

        public ProbeNpc(ParallelProbe concurrency) => _concurrency = concurrency;
        public int RunCount { get; private set; }
        public int WriterThreadId { get; private set; }
        public bool HeldMapWriterLease { get; private set; }
        public Envirnoment? ObservedMap { get; private set; }

        public override void Run()
        {
            RunCount++;
            WriterThreadId = Environment.CurrentManagedThreadId;
            ObservedMap = MapShardExecutionContext.CurrentMap;
            HeldMapWriterLease = m_PEnvir?.IsCurrentMapShardWriter == true;
            _concurrency.Enter();
        }

        public override void SearchViewRange()
        {
        }
    }

}
