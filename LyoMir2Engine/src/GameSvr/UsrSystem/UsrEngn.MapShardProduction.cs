using GameSvr.Scripting;
using GameSvr.Simulation;
using SystemModule;

namespace GameSvr;

public partial class UserEngine
{
    private sealed class MapShardRuntimeState
    {
        private readonly UserEngine _owner;

        public MapShardRuntimeState(UserEngine owner, Envirnoment map)
        {
            _owner = owner;
            Map = map;
            ProcessPlayers = _ => _owner.ProcessPlayersForMapShard(this);
            ProcessMonsters = _ => _owner.ProcessMonstersForMapShard(this);
            ProcessScheduledMonsters = _ => _owner.ProcessScheduledMonstersForMapShard(this);
            ProcessMerchants = _ => _owner.ProcessMerchantsForMapShard(this);
            ProcessNpcs = _ => _owner.ProcessNpcsForMapShard(this);
            ProcessRespawn = _ => _owner.ProcessRespawnForMapShard(this);
        }

        public Envirnoment Map { get; }
        public List<TPlayObject> Players { get; } = new();
        public List<TPlayObject> RemovedPlayers { get; } = new();
        public List<TPlayObject> PendingPlayerSaves { get; } = new();
        public List<MonGenInfo> MonsterSpawns { get; } = new();
        public List<int> ScheduledMonsterWorkIndexes { get; } = new();
        public List<Merchant> Merchants { get; } = new();
        public List<Merchant> RemovedMerchants { get; } = new();
        public List<NormNpc> Npcs { get; } = new();
        public List<NormNpc> RemovedNpcs { get; } = new();
        public Action<Envirnoment> ProcessPlayers { get; }
        public Action<Envirnoment> ProcessMonsters { get; }
        public Action<Envirnoment> ProcessScheduledMonsters { get; }
        public Action<Envirnoment> ProcessMerchants { get; }
        public Action<Envirnoment> ProcessNpcs { get; }
        public Action<Envirnoment> ProcessRespawn { get; }
        public int PlayerCursor;
        public int MonsterSpawnCursor;
        public int MonsterActorCursor;
        public int MerchantCursor;
        public int NpcCursor;
        public MonGenInfo RespawnSpawn;
        public int RespawnExisting;
        public int RespawnTarget;
        public int RespawnRequested;
        public bool RespawnResult;
    }

    private struct MonsterAiShardWork
    {
        public MonsterAiDispatch Dispatch;
        public MonsterAiBinding Binding;
        public bool Removed;
    }

    private readonly Dictionary<Envirnoment, MapShardRuntimeState> _mapShardRuntimeStates =
        new(ReferenceEqualityComparer.Instance);
    private readonly List<MapShardWorkItem> _mapShardWorkItems = new();
    private readonly List<TPlayObject> _coordinatorRemovedPlayers = new();
    private MonsterAiShardWork[] _monsterAiShardWorks;
    private int _monsterAiShardWorkCount;
    private WorldTickSnapshot _mapShardTickSnapshot;
    private ScriptExecutionBudget.WorldTickState _mapShardScriptBudgetState;

    private void EnsureMapShardRuntime()
    {
        if (!_mapShardProductionEnabled && !_mapShardPocEnabled && !_crossMapTransactionsEnabled)
        {
            return;
        }

        if (Volatile.Read(ref _mapShardWorkerPool) != null)
        {
            return;
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_mapShardRuntimeLock, 100, "GameSvr/UsrSystem/UsrEngn.MapShardProduction.cs :: _mapShardRuntimeLock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_mapShardWorkerPool != null)
                {
                    return;
                }

                var pool = new MapShardWorkerPool(MapShardWorkerPoolOptions.FromEnvironment());
                _mapShardWorkerPool = pool;
                if (_crossMapTransactionsEnabled)
                {
                    _crossMapTransferService = new ProductionCrossMapTransferService(pool);
                }
            }
        }
    }

    private void DisposeMapShardRuntime()
    {
        MapShardWorkerPool pool;
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_mapShardRuntimeLock, 100, "GameSvr/UsrSystem/UsrEngn.MapShardProduction.cs :: _mapShardRuntimeLock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                pool = _mapShardWorkerPool;
                _mapShardWorkerPool = null;
                _crossMapTransferService = null;
            }
        }
        pool?.Dispose();
    }

    internal bool TryDeferCrossMapMoveFromShard(
        TBaseObject actor,
        string targetMapName,
        short targetX,
        short targetY,
        int effect)
    {
        if (!_mapShardProductionEnabled || actor?.m_PEnvir == null || !actor.m_PEnvir.IsCurrentMapShardWriter)
        {
            return false;
        }

        Envirnoment target = M2Share.MapManager?.FindMap(targetMapName);
        Envirnoment source = actor.m_PEnvir;
        if (target == null || ReferenceEquals(source, target))
        {
            return false;
        }

        int objectId = actor.ObjectId;
        long sourceTick = Volatile.Read(ref _currentWorldTick);
        TryEnqueueMapShardDomainCommand(
            sourceTick,
            "map-shard-transfer",
            source.sMapName + "->" + target.sMapName,
            () =>
            {
                if (actor.ObjectId != objectId || actor.m_boGhost || !ReferenceEquals(actor.m_PEnvir, source))
                {
                    return;
                }
                actor.SpaceMove(targetMapName, targetX, targetY, effect);
            });
        return true;
    }

    internal bool RegisterMagicEventFromMapShard(MagicEvent magicEvent)
    {
        ArgumentNullException.ThrowIfNull(magicEvent);
        if (!_mapShardProductionEnabled || MapShardExecutionContext.CurrentMap == null)
        {
            m_MagicEventList.Add(magicEvent);
            return true;
        }

        long sourceTick = Volatile.Read(ref _currentWorldTick);
        bool accepted = TryEnqueueMapShardDomainCommand(
            sourceTick,
            "map-shard-magic-event",
            MapShardExecutionContext.CurrentMap.sMapName ?? string.Empty,
            () => m_MagicEventList.Add(magicEvent));
        if (!accepted)
        {
            for (int index = 0; index < magicEvent.Events.Length; index++)
            {
                Event childEvent = magicEvent.Events[index];
                if (childEvent != null)
                {
                    childEvent.m_boClosed = true;
                    childEvent.Close();
                }
            }
        }
        return accepted;
    }

    private bool TryEnqueueMapShardDomainCommand(
        long sourceTick,
        string domain,
        string reason,
        Action action)
    {
        bool accepted = _worldCommandBuffer.TryEnqueueDomainCommand(
            sourceTick,
            domain,
            reason,
            action);
        if (!accepted)
        {
            M2Share.ErrorMessage(
                $"[MAP-SHARD-COMMAND-REJECTED] domain={domain} reason={reason}");
        }
        return accepted;
    }

    private MapShardRuntimeState GetMapShardRuntimeState(Envirnoment map)
    {
        if (!_mapShardRuntimeStates.TryGetValue(map, out MapShardRuntimeState state))
        {
            state = new MapShardRuntimeState(this, map);
            _mapShardRuntimeStates.Add(map, state);
        }
        return state;
    }

    private void ExecuteMapShardWorkItems()
    {
        if (_mapShardWorkItems.Count == 0)
        {
            return;
        }
        _mapShardScriptBudgetState ??=
            ScriptExecutionBudget.CaptureCurrentWorldTickState() ?? new ScriptExecutionBudget.WorldTickState();
        EnsureMapShardRuntime();
        _mapShardWorkerPool.ExecuteTick(Volatile.Read(ref _currentWorldTick), _mapShardWorkItems);
    }

    private bool ProcessPlayObjectDataByMapShards()
    {
        _mapShardTickSnapshot = WorldTickSnapshotContext.Current;
        _mapShardWorkItems.Clear();
        _coordinatorRemovedPlayers.Clear();
        foreach (MapShardRuntimeState state in _mapShardRuntimeStates.Values)
        {
            state.Players.Clear();
            state.RemovedPlayers.Clear();
            state.PendingPlayerSaves.Clear();
        }

        for (int index = 0; index < m_PlayObjectList.Count; index++)
        {
            TPlayObject player = m_PlayObjectList[index];
            if (player == null || player.m_PEnvir == null)
            {
                continue;
            }
            if (!player.m_boLoginNoticeOK || !player.m_boReadyRun)
            {
                ProcessPlayerCoordinatorLifecycle(player, _mapShardTickSnapshot.TickCount);
            }
            else
            {
                GetMapShardRuntimeState(player.m_PEnvir).Players.Add(player);
            }
        }

        for (int index = 0; index < _coordinatorRemovedPlayers.Count; index++)
        {
            RemovePlayerOnCoordinator(_coordinatorRemovedPlayers[index]);
        }

        foreach (MapShardRuntimeState state in _mapShardRuntimeStates.Values)
        {
            if (state.Players.Count > 0)
            {
                _mapShardWorkItems.Add(MapShardWorkItem.ForMap(state.Map, state.ProcessPlayers));
            }
            else
            {
                state.PlayerCursor = 0;
            }
        }
        ExecuteMapShardWorkItems();

        bool completed = true;
        foreach (MapShardRuntimeState state in _mapShardRuntimeStates.Values)
        {
            completed &= state.PlayerCursor == 0;
            for (int index = 0; index < state.RemovedPlayers.Count; index++)
            {
                TPlayObject player = state.RemovedPlayers[index];
                if (!m_PlayObjectList.Remove(player))
                {
                    continue;
                }
                AddToHumanFreeList(player);
                player.DealCancelA();
                SaveHumanRcd(player);
                M2Share.GateManager.CloseUser(player.m_nGateIdx, player.m_nSocket);
                SendServerGroupMsg(Grobal2.ISM_USERLOGOUT, M2Share.nServerIndex, player.m_sCharName);
            }
            for (int index = 0; index < state.PendingPlayerSaves.Count; index++)
            {
                TPlayObject player = state.PendingPlayerSaves[index];
                if (!player.m_boGhost)
                {
                    player.DealCancelA();
                    SaveHumanRcd(player);
                }
            }
        }
        m_nProcHumIDx = completed ? 0 : 1;
        return completed;
    }

    private void ProcessPlayerCoordinatorLifecycle(TPlayObject player, int currentTick)
    {
        if (unchecked(currentTick - player.m_dwRunTick) <= player.m_nRunTime)
        {
            return;
        }
        player.m_dwRunTick = currentTick;
        if (player.m_boGhost)
        {
            player.Disappear();
            _coordinatorRemovedPlayers.Add(player);
            return;
        }
        if (!player.m_boLoginNoticeOK)
        {
            player.RunNotice();
            return;
        }
        player.m_boReadyRun = true;
        player.UserLogon();
    }

    private void RemovePlayerOnCoordinator(TPlayObject player)
    {
        if (!m_PlayObjectList.Remove(player))
        {
            return;
        }
        AddToHumanFreeList(player);
        player.DealCancelA();
        SaveHumanRcd(player);
        M2Share.GateManager.CloseUser(player.m_nGateIdx, player.m_nSocket);
        SendServerGroupMsg(Grobal2.ISM_USERLOGOUT, M2Share.nServerIndex, player.m_sCharName);
    }

    private void ProcessPlayersForMapShard(MapShardRuntimeState state)
    {
        using WorldTickSnapshotContext.Scope snapshotScope = WorldTickSnapshotContext.Enter(_mapShardTickSnapshot);
        using var scriptIsolation = ScriptMainTickIsolation.EnterWorldTick();
        using var scriptBudget = ScriptExecutionBudget.EnterSharedWorldTick(_mapShardScriptBudgetState);
        using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterSystem(RandomStreamSystem.World);
        try
        {
            int currentTick = _mapShardTickSnapshot.TickCount;
            int index = state.PlayerCursor < state.Players.Count ? state.PlayerCursor : 0;
            int started = HUtil32.GetTickCount();
            while (index < state.Players.Count)
            {
                TPlayObject player = state.Players[index++];
                if (player == null || !ReferenceEquals(player.m_PEnvir, state.Map))
                {
                    continue;
                }
                if (unchecked(currentTick - player.m_dwRunTick) <= player.m_nRunTime)
                {
                    continue;
                }

                player.m_dwRunTick = currentTick;
                if (player.m_boGhost)
                {
                    player.Disappear();
                    state.RemovedPlayers.Add(player);
                    continue;
                }
                if (!player.m_boLoginNoticeOK)
                {
                    player.RunNotice();
                }
                else if (!player.m_boReadyRun)
                {
                    player.m_boReadyRun = true;
                    player.UserLogon();
                }
                else
                {
                    if (unchecked(currentTick - player.m_dwSearchTick) > player.m_dwSearchTime)
                    {
                        player.m_dwSearchTick = currentTick;
                        player.SearchViewRange();
                        player.GameTimeChanged();
                    }
                    ProcessPlayerLineNotice(player, currentTick);
                    player.Run();
                    if (unchecked(currentTick - player.m_dwSaveRcdTick) > _mapShardTickSnapshot.SaveHumanRecordTime
                        && M2Share.FrontEngine != null
                        && !M2Share.FrontEngine.IsFull())
                    {
                        player.m_dwSaveRcdTick = currentTick;
                        state.PendingPlayerSaves.Add(player);
                    }
                }

                if (unchecked(HUtil32.GetTickCount() - started) > M2Share.g_dwHumLimit)
                {
                    state.PlayerCursor = index < state.Players.Count ? index : 0;
                    return;
                }
            }
            state.PlayerCursor = 0;
        }
        catch (Exception ex)
        {
            M2Share.MainOutMessage("[Exception] TUserEngine::ProcessHumans.MapShard");
            M2Share.MainOutMessage(ex.StackTrace);
            state.PlayerCursor = 0;
        }
    }

    private void ProcessPlayerLineNotice(TPlayObject player, int currentTick)
    {
        if (unchecked(currentTick - player.m_dwShowLineNoticeTick) <= _mapShardTickSnapshot.ShowLineNoticeTime)
        {
            return;
        }
        player.m_dwShowLineNoticeTick = currentTick;
        if (M2Share.LineNoticeList.Count > player.m_nShowLineNoticeIdx)
        {
            string message = M2Share.g_ManageNPC.GetLineVariableText(
                player,
                M2Share.LineNoticeList[player.m_nShowLineNoticeIdx]);
            switch (message[0])
            {
                case 'R':
                    player.SysMsg(message.Substring(1), MsgColor.Red, MsgType.Notice);
                    break;
                case 'G':
                    player.SysMsg(message.Substring(1), MsgColor.Green, MsgType.Notice);
                    break;
                case 'B':
                    player.SysMsg(message.Substring(1), MsgColor.Blue, MsgType.Notice);
                    break;
                default:
                    player.SysMsg(message, (MsgColor)_mapShardTickSnapshot.LineNoticeColor, MsgType.Notice);
                    break;
            }
        }
        player.m_nShowLineNoticeIdx++;
        if (M2Share.LineNoticeList.Count <= player.m_nShowLineNoticeIdx)
        {
            player.m_nShowLineNoticeIdx = 0;
        }
    }

    private void ProcessMonstersByMapShards()
    {
        _mapShardTickSnapshot = WorldTickSnapshotContext.Current;
        int currentTick = _mapShardTickSnapshot.TickCount;
        TryRespawnMonsterForMapShard(currentTick);
        int started = HUtil32.GetTickCount();
        if (TryProcessScheduledMonstersByMapShards(currentTick, started))
        {
            return;
        }

        _mapShardWorkItems.Clear();
        foreach (MapShardRuntimeState state in _mapShardRuntimeStates.Values)
        {
            state.MonsterSpawns.Clear();
        }
        for (int index = 0; index < m_MonGenList.Count; index++)
        {
            MonGenInfo spawn = m_MonGenList[index];
            Envirnoment map = spawn?.Envir as Envirnoment
                ?? M2Share.MapManager.FindMap(spawn?.sMapName ?? string.Empty);
            if (map != null)
            {
                GetMapShardRuntimeState(map).MonsterSpawns.Add(spawn);
            }
        }
        foreach (MapShardRuntimeState state in _mapShardRuntimeStates.Values)
        {
            if (state.MonsterSpawns.Count > 0)
            {
                _mapShardWorkItems.Add(MapShardWorkItem.ForMap(state.Map, state.ProcessMonsters));
            }
            else
            {
                state.MonsterSpawnCursor = 0;
                state.MonsterActorCursor = 0;
            }
        }
        ExecuteMapShardWorkItems();

        int totalMonsters = 0;
        for (int spawnIndex = 0; spawnIndex < m_MonGenList.Count; spawnIndex++)
        {
            totalMonsters += m_MonGenList[spawnIndex]?.CertList?.Count ?? 0;
        }
        nMonsterCount = totalMonsters;
        nMonsterProcessPostion = 0;
        m_nMonGenListPosition = 0;
        m_nMonGenCertListPosition = 0;
    }

    private void TryRespawnMonsterForMapShard(int currentTick)
    {
        if (M2Share.g_boStopM2MakeMon
            || unchecked(currentTick - dwRegenMonstersTick) <= _mapShardTickSnapshot.RegenMonstersTime)
        {
            return;
        }
        dwRegenMonstersTick = currentTick;
        if (m_MonGenList.Count == 0)
        {
            return;
        }

        MonGenInfo spawn = m_nCurrMonGen < m_MonGenList.Count ? m_MonGenList[m_nCurrMonGen] : m_MonGenList[0];
        m_nCurrMonGen = m_nCurrMonGen < m_MonGenList.Count - 1 ? m_nCurrMonGen + 1 : 0;
        if (spawn == null || string.IsNullOrEmpty(spawn.sMonName) || _mapShardTickSnapshot.VentureServer)
        {
            return;
        }
        if (spawn.dwStartTick != 0
            && unchecked(currentTick - spawn.dwStartTick) <= ProcessMonsters_GetZenTime(spawn.dwZenTime))
        {
            return;
        }

        Envirnoment map = spawn.Envir as Envirnoment ?? M2Share.MapManager.FindMap(spawn.sMapName);
        if (map == null || map.Flag.boNOHUMNOMON && map.HumCount <= 0)
        {
            return;
        }
        int active = spawn.nActiveCount;
        int target = spawn.nCount / _mapShardTickSnapshot.MonsterGenerationRate * 10;
        if (target <= active)
        {
            spawn.dwStartTick = currentTick;
            return;
        }

        MapShardRuntimeState state = GetMapShardRuntimeState(map);
        state.RespawnSpawn = spawn;
        state.RespawnExisting = active;
        state.RespawnTarget = target;
        state.RespawnRequested = target - active;
        state.RespawnResult = false;
        _mapShardWorkItems.Clear();
        _mapShardWorkItems.Add(MapShardWorkItem.ForMap(map, state.ProcessRespawn));
        ExecuteMapShardWorkItems();
        if (state.RespawnResult)
        {
            spawn.dwStartTick = currentTick;
        }
        state.RespawnSpawn = null;
    }

    private void ProcessRespawnForMapShard(MapShardRuntimeState state)
    {
        using WorldTickSnapshotContext.Scope snapshotScope = WorldTickSnapshotContext.Enter(_mapShardTickSnapshot);
        using var scriptIsolation = ScriptMainTickIsolation.EnterWorldTick();
        using var scriptBudget = ScriptExecutionBudget.EnterSharedWorldTick(_mapShardScriptBudgetState);
        using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterSystem(RandomStreamSystem.Ai);
        state.RespawnResult = ProcessMonsterRespawn(
            state.RespawnSpawn,
            state.Map,
            state.RespawnExisting,
            state.RespawnTarget,
            state.RespawnRequested);
    }

    private void ProcessMonstersForMapShard(MapShardRuntimeState state)
    {
        using WorldTickSnapshotContext.Scope snapshotScope = WorldTickSnapshotContext.Enter(_mapShardTickSnapshot);
        using var scriptIsolation = ScriptMainTickIsolation.EnterWorldTick();
        using var scriptBudget = ScriptExecutionBudget.EnterSharedWorldTick(_mapShardScriptBudgetState);
        using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterSystem(RandomStreamSystem.Ai);
        try
        {
            int currentTick = _mapShardTickSnapshot.TickCount;
            int spawnIndex = state.MonsterSpawnCursor < state.MonsterSpawns.Count ? state.MonsterSpawnCursor : 0;
            int actorIndex = state.MonsterActorCursor;
            int started = HUtil32.GetTickCount();
            for (; spawnIndex < state.MonsterSpawns.Count; spawnIndex++)
            {
                MonGenInfo spawn = state.MonsterSpawns[spawnIndex];
                if (actorIndex >= spawn.CertList.Count)
                {
                    actorIndex = 0;
                }
                while (actorIndex < spawn.CertList.Count)
                {
                    if (spawn.CertList[actorIndex] is not AnimalObject monster
                        || !ReferenceEquals(monster.m_PEnvir, state.Map))
                    {
                        actorIndex++;
                        continue;
                    }
                    if (monster.m_boGhost)
                    {
                        if (unchecked(currentTick - monster.m_dwGhostTick) > 5 * 60 * 1000)
                        {
                            monster.ResetBuffSchedulerTracking();
                            spawn.CertList.RemoveAt(actorIndex);
                            spawn.CertCount--;
                            continue;
                        }
                    }
                    else
                    {
                        ProcessLegacyMonsterForMapShard(monster, currentTick);
                    }
                    actorIndex++;
                    if (unchecked(HUtil32.GetTickCount() - started) > M2Share.g_dwMonLimit)
                    {
                        state.MonsterSpawnCursor = spawnIndex;
                        state.MonsterActorCursor = actorIndex;
                        return;
                    }
                }
                actorIndex = 0;
            }
            state.MonsterSpawnCursor = 0;
            state.MonsterActorCursor = 0;
        }
        catch (Exception ex)
        {
            M2Share.ErrorMessage(ex.StackTrace);
            state.MonsterSpawnCursor = 0;
            state.MonsterActorCursor = 0;
        }
    }

    private void ProcessLegacyMonsterForMapShard(AnimalObject monster, int currentTick)
    {
        if (unchecked(currentTick - monster.m_dwRunTick) <= monster.m_nRunTime)
        {
            return;
        }
        if (monster.m_boDeath && monster.m_boCanReAlive && monster.m_boInvisible && monster.m_pMonGen != null
            && unchecked(currentTick - monster.m_dwReAliveTick) > ProcessMonsters_GetZenTime(monster.m_pMonGen.dwZenTime)
            && monster.ReAliveEx(monster.m_pMonGen))
        {
            monster.m_dwReAliveTick = currentTick;
        }
        if (!ShouldRunMonsterForMapActivity(monster, currentTick))
        {
            return;
        }

        monster.m_dwRunTick = currentTick;
        if (!monster.m_boIsVisibleActive && monster.m_nProcessRunCount < _mapShardTickSnapshot.ProcessMonsterInterval)
        {
            monster.m_nProcessRunCount++;
            return;
        }
        if (unchecked(currentTick - monster.m_dwSearchTick) > monster.m_dwSearchTime)
        {
            monster.m_dwSearchTick = currentTick;
            if (!monster.m_boDeath)
            {
                monster.SearchViewRange();
            }
            else
            {
                monster.SearchViewRange_Death();
            }
        }
        monster.m_nProcessRunCount = 0;
        monster.Run();
    }

    private bool TryProcessScheduledMonstersByMapShards(int currentTick, int processStartTick)
    {
        if (EffectiveMonsterAiSchedulerMode != MonsterAiSchedulerMode.Authority || _monsterAiScheduler == null)
        {
            return false;
        }

        int capacity = _monsterAiSchedulerRollout.MaxDispatchesPerTick;
        if (_monsterAiShardWorks == null || _monsterAiShardWorks.Length < capacity)
        {
            _monsterAiShardWorks = new MonsterAiShardWork[capacity];
        }
        foreach (MapShardRuntimeState state in _mapShardRuntimeStates.Values)
        {
            state.ScheduledMonsterWorkIndexes.Clear();
        }

        _monsterAiShardWorkCount = 0;
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_monsterAiSchedulerSync, 101, "GameSvr/UsrSystem/UsrEngn.MapShardProduction.cs :: _monsterAiSchedulerSync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                ExtendMonsterAiTick(currentTick);
                if (!EnsureMonsterAiSchedulerBootstrapped(currentTick))
                {
                    return false;
                }
                while (_monsterAiShardWorkCount < capacity
                       && _monsterAiScheduler.TryDequeueDue(_monsterAiNowMilliseconds, out MonsterAiDispatch dispatch))
                {
                    if (!_monsterAiBindings.TryGetValue(dispatch.Handle.ObjectId, out MonsterAiBinding binding)
                        || binding.Handle != dispatch.Handle)
                    {
                        FallBackMonsterAiScheduler("AI scheduler binding validation failed.");
                        return true;
                    }
                    Envirnoment map = binding.Monster.m_PEnvir;
                    if (map == null)
                    {
                        FallBackMonsterAiScheduler("AI scheduler monster had no map shard.");
                        return true;
                    }
                    int workIndex = _monsterAiShardWorkCount++;
                    _monsterAiShardWorks[workIndex] = new MonsterAiShardWork
                    {
                        Dispatch = dispatch,
                        Binding = binding
                    };
                    GetMapShardRuntimeState(map).ScheduledMonsterWorkIndexes.Add(workIndex);
                }
            }
        }

        _mapShardWorkItems.Clear();
        foreach (MapShardRuntimeState state in _mapShardRuntimeStates.Values)
        {
            if (state.ScheduledMonsterWorkIndexes.Count > 0)
            {
                _mapShardWorkItems.Add(MapShardWorkItem.ForMap(state.Map, state.ProcessScheduledMonsters));
            }
        }
        ExecuteMapShardWorkItems();

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_monsterAiSchedulerSync, 101, "GameSvr/UsrSystem/UsrEngn.MapShardProduction.cs :: _monsterAiSchedulerSync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                for (int index = 0; index < _monsterAiShardWorkCount; index++)
                {
                    MonsterAiShardWork work = _monsterAiShardWorks[index];
                    if (work.Removed)
                    {
                        RemoveMonsterAiBinding(work.Binding);
                    }
                    else
                    {
                        MonsterAiFrequency frequency = ClassifyMonsterAi(work.Binding.Monster);
                        long delay = ComputeMonsterAiDelay(work.Binding.Monster, currentTick, frequency);
                        if (!_monsterAiScheduler.Complete(work.Binding.Handle, _monsterAiNowMilliseconds, frequency, delay))
                        {
                            FallBackMonsterAiScheduler("AI scheduler completion validation failed.");
                            return true;
                        }
                    }
                    Interlocked.Increment(ref _monsterAiDispatches);
                }
                nMonsterCount = _monsterAiBindings.Count;
            }
        }
        nMonsterProcessPostion = 0;
        m_nMonGenListPosition = 0;
        m_nMonGenCertListPosition = 0;
        return true;
    }

    private void ProcessScheduledMonstersForMapShard(MapShardRuntimeState state)
    {
        using WorldTickSnapshotContext.Scope snapshotScope = WorldTickSnapshotContext.Enter(_mapShardTickSnapshot);
        using var scriptIsolation = ScriptMainTickIsolation.EnterWorldTick();
        using var scriptBudget = ScriptExecutionBudget.EnterSharedWorldTick(_mapShardScriptBudgetState);
        using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterSystem(RandomStreamSystem.Ai);
        for (int index = 0; index < state.ScheduledMonsterWorkIndexes.Count; index++)
        {
            int workIndex = state.ScheduledMonsterWorkIndexes[index];
            MonsterAiShardWork work = _monsterAiShardWorks[workIndex];
            work.Removed = ProcessScheduledMonster(
                work.Binding.Monster,
                work.Binding.Spawn,
                _mapShardTickSnapshot.TickCount,
                _mapShardTickSnapshot.TickCount);
            _monsterAiShardWorks[workIndex] = work;
        }
    }

    private void ProcessMerchantsByMapShards()
    {
        int started = HUtil32.GetTickCount();
        _mapShardTickSnapshot = WorldTickSnapshotContext.Current;
        _mapShardWorkItems.Clear();
        foreach (MapShardRuntimeState state in _mapShardRuntimeStates.Values)
        {
            state.Merchants.Clear();
            state.RemovedMerchants.Clear();
        }
        for (int index = 0; index < m_MerchantList.Count; index++)
        {
            Merchant merchant = m_MerchantList[index];
            if (merchant?.m_PEnvir != null)
            {
                GetMapShardRuntimeState(merchant.m_PEnvir).Merchants.Add(merchant);
            }
        }
        foreach (MapShardRuntimeState state in _mapShardRuntimeStates.Values)
        {
            if (state.Merchants.Count > 0)
            {
                _mapShardWorkItems.Add(MapShardWorkItem.ForMap(state.Map, state.ProcessMerchants));
            }
            else
            {
                state.MerchantCursor = 0;
            }
        }
        ExecuteMapShardWorkItems();
        foreach (MapShardRuntimeState state in _mapShardRuntimeStates.Values)
        {
            for (int index = 0; index < state.RemovedMerchants.Count; index++)
            {
                Merchant merchant = state.RemovedMerchants[index];
                if (m_MerchantList.Remove(merchant))
                {
                    merchant.ResetBuffSchedulerTracking();
                }
            }
        }
        dwProcessMerchantTimeMin = HUtil32.GetTickCount() - started;
        if (dwProcessMerchantTimeMin > dwProcessMerchantTimeMax)
        {
            dwProcessMerchantTimeMax = dwProcessMerchantTimeMin;
        }
    }

    private void ProcessMerchantsForMapShard(MapShardRuntimeState state)
    {
        using WorldTickSnapshotContext.Scope snapshotScope = WorldTickSnapshotContext.Enter(_mapShardTickSnapshot);
        using var scriptIsolation = ScriptMainTickIsolation.EnterWorldTick();
        using var scriptBudget = ScriptExecutionBudget.EnterSharedWorldTick(_mapShardScriptBudgetState);
        using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterSystem(RandomStreamSystem.World);
        int currentTick = _mapShardTickSnapshot.TickCount;
        int started = HUtil32.GetTickCount();
        int index = state.MerchantCursor < state.Merchants.Count ? state.MerchantCursor : 0;
        try
        {
            for (; index < state.Merchants.Count; index++)
            {
                Merchant merchant = state.Merchants[index];
                if (!ReferenceEquals(merchant.m_PEnvir, state.Map))
                {
                    continue;
                }
                if (merchant.m_boGhost)
                {
                    if (unchecked(currentTick - merchant.m_dwGhostTick) > 60 * 1000)
                    {
                        state.RemovedMerchants.Add(merchant);
                    }
                }
                else if (unchecked(currentTick - merchant.m_dwRunTick) > merchant.m_nRunTime)
                {
                    if (unchecked(currentTick - merchant.m_dwSearchTick) > merchant.m_dwSearchTime)
                    {
                        merchant.m_dwSearchTick = currentTick;
                        merchant.SearchViewRange();
                    }
                    if (unchecked(currentTick - merchant.m_dwRunTick) > merchant.m_nRunTime)
                    {
                        merchant.m_dwRunTick = currentTick;
                        merchant.Run();
                    }
                }
                if (unchecked(HUtil32.GetTickCount() - started) > M2Share.g_dwNpcLimit)
                {
                    state.MerchantCursor = index + 1 < state.Merchants.Count ? index + 1 : 0;
                    return;
                }
            }
        }
        catch
        {
            M2Share.ErrorMessage("[Exception] TUserEngine::ProcessMerchants.MapShard");
        }
        state.MerchantCursor = 0;
    }

    private void ProcessNpcsByMapShards()
    {
        int started = HUtil32.GetTickCount();
        _mapShardTickSnapshot = WorldTickSnapshotContext.Current;
        _mapShardWorkItems.Clear();
        foreach (MapShardRuntimeState state in _mapShardRuntimeStates.Values)
        {
            state.Npcs.Clear();
            state.RemovedNpcs.Clear();
        }
        for (int index = 0; index < QuestNPCList.Count; index++)
        {
            NormNpc npc = QuestNPCList[index];
            if (npc?.m_PEnvir != null)
            {
                GetMapShardRuntimeState(npc.m_PEnvir).Npcs.Add(npc);
            }
        }
        foreach (MapShardRuntimeState state in _mapShardRuntimeStates.Values)
        {
            if (state.Npcs.Count > 0)
            {
                _mapShardWorkItems.Add(MapShardWorkItem.ForMap(state.Map, state.ProcessNpcs));
            }
            else
            {
                state.NpcCursor = 0;
            }
        }
        ExecuteMapShardWorkItems();
        foreach (MapShardRuntimeState state in _mapShardRuntimeStates.Values)
        {
            for (int index = 0; index < state.RemovedNpcs.Count; index++)
            {
                NormNpc npc = state.RemovedNpcs[index];
                if (QuestNPCList.Remove(npc))
                {
                    npc.ResetBuffSchedulerTracking();
                }
            }
        }
        dwProcessNpcTimeMin = HUtil32.GetTickCount() - started;
        if (dwProcessNpcTimeMin > dwProcessNpcTimeMax)
        {
            dwProcessNpcTimeMax = dwProcessNpcTimeMin;
        }
    }

    private void ProcessNpcsForMapShard(MapShardRuntimeState state)
    {
        using WorldTickSnapshotContext.Scope snapshotScope = WorldTickSnapshotContext.Enter(_mapShardTickSnapshot);
        using var scriptIsolation = ScriptMainTickIsolation.EnterWorldTick();
        using var scriptBudget = ScriptExecutionBudget.EnterSharedWorldTick(_mapShardScriptBudgetState);
        using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterSystem(RandomStreamSystem.Script);
        int currentTick = _mapShardTickSnapshot.TickCount;
        int started = HUtil32.GetTickCount();
        int index = state.NpcCursor < state.Npcs.Count ? state.NpcCursor : 0;
        try
        {
            for (; index < state.Npcs.Count; index++)
            {
                NormNpc npc = state.Npcs[index];
                if (!ReferenceEquals(npc.m_PEnvir, state.Map))
                {
                    continue;
                }
                if (npc.m_boGhost)
                {
                    if (unchecked(currentTick - npc.m_dwGhostTick) > 60 * 1000)
                    {
                        state.RemovedNpcs.Add(npc);
                    }
                }
                else if (unchecked(currentTick - npc.m_dwRunTick) > npc.m_nRunTime)
                {
                    if (unchecked(currentTick - npc.m_dwSearchTick) > npc.m_dwSearchTime)
                    {
                        npc.m_dwSearchTick = currentTick;
                        npc.SearchViewRange();
                    }
                    if (unchecked(currentTick - npc.m_dwRunTick) > npc.m_nRunTime)
                    {
                        npc.m_dwRunTick = currentTick;
                        npc.Run();
                    }
                }
                if (unchecked(HUtil32.GetTickCount() - started) > M2Share.g_dwNpcLimit)
                {
                    state.NpcCursor = index + 1 < state.Npcs.Count ? index + 1 : 0;
                    return;
                }
            }
        }
        catch
        {
            M2Share.MainOutMessage("[Exception] TUserEngine.ProcessNpcs.MapShard");
        }
        state.NpcCursor = 0;
    }
}
