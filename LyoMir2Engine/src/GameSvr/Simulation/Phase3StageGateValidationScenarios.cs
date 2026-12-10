using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using SystemModule;

namespace GameSvr.Simulation;

internal static class Phase3StageGateValidationScenarios
{
    private const int WorkerCount = 4;
    private const int MapCount = 128;
    private const int MapTickCount = 512;
    private const int ReplayCount = 4;
    private const int MessageSourceCount = 8;
    private const int MessageTargetCount = 8;
    private const int MessagesPerRoute = 128;
    private const int TransferCount = 1_024;
    private const ulong ExpectedMapWorldHash = 0x4F5486FEE16EC315UL;

    private readonly record struct StageGateMessagePayload(
        int Source,
        int Target,
        int Ordinal,
        int UniqueId);

    private sealed class MapReplayState
    {
        public MapReplayState(int index, Envirnoment map, TDoorInfo door)
        {
            Index = index;
            Map = map;
            Door = door;
            HashState = unchecked(14695981039346656037UL ^ (uint)index);
        }

        public int Index { get; }
        public Envirnoment Map { get; }
        public TDoorInfo Door { get; }
        public ulong HashState;
        public int Executions;
        public int ActiveWriters;
        public int MaximumWriters;
        public int WorkerIndex = -1;
    }

    private readonly record struct MapGateResult(
        ulong WorldHash,
        int Executions,
        int Workers,
        int Threads,
        int Processors,
        int MaximumConcurrentWriters,
        int MaximumMapWriters,
        long ElapsedMilliseconds);

    private readonly record struct MessageGateResult(
        int Published,
        int Delivered,
        int DeferredDrains,
        long ElapsedMilliseconds);

    private readonly record struct TransferGateResult(
        int Transfers,
        long LastSequence,
        int RouteSwitches,
        long ElapsedMilliseconds);

    private readonly record struct TemporaryConfigFile(string Path, bool RestoreEmptyFile);

    public static int Validate(Action<string> log)
    {
        log ??= _ => { };
        var temporaryConfigFiles = new List<TemporaryConfigFile>();
        try
        {
            temporaryConfigFiles = EnsureStandaloneConfigFiles();
            MapGateResult map = ValidateMapWorkersAndDeterministicReplay();
            MessageGateResult messages = ValidateShardMessages();
            TransferGateResult transfers = ValidateProductionCrossMapTransfers();
            log(
                "[Phase3StageGate] OK " +
                $"maps={MapCount}, ticks={MapTickCount}, replays={ReplayCount}, " +
                $"executions={map.Executions}, workers={map.Workers}, threads={map.Threads}, " +
                $"processors={map.Processors}, maxConcurrent={map.MaximumConcurrentWriters}, " +
                $"maxPerMap={map.MaximumMapWriters}, hash=0x{map.WorldHash:X16}, mapMs={map.ElapsedMilliseconds}; " +
                $"messages={messages.Delivered}/{messages.Published}, deferredDrains={messages.DeferredDrains}, " +
                $"messageMs={messages.ElapsedMilliseconds}; transfers={transfers.Transfers}, " +
                $"sequence={transfers.LastSequence}, routeSwitches={transfers.RouteSwitches}, " +
                $"transferMs={transfers.ElapsedMilliseconds}.");
            return 0;
        }
        catch (Exception exception)
        {
            log("[Phase3StageGate] FAIL " + exception);
            return 1;
        }
        finally
        {
            for (int index = 0; index < temporaryConfigFiles.Count; index++)
            {
                try
                {
                    TemporaryConfigFile file = temporaryConfigFiles[index];
                    if (file.RestoreEmptyFile)
                    {
                        File.WriteAllBytes(file.Path, Array.Empty<byte>());
                    }
                    else
                    {
                        File.Delete(file.Path);
                    }
                }
                catch
                {
                }
            }
        }
    }

    private static MapGateResult ValidateMapWorkersAndDeterministicReplay()
    {
        ulong expectedHash = 0;
        MapGateResult first = default;
        for (int replay = 0; replay < ReplayCount; replay++)
        {
            MapGateResult current = RunMapReplay();
            if (replay == 0)
            {
                expectedHash = current.WorldHash;
                first = current;
            }
            else
            {
                Require(
                    current.WorldHash == expectedHash,
                    $"deterministic replay diverged at run {replay + 1}: expected=0x{expectedHash:X16}, actual=0x{current.WorldHash:X16}.");
                Require(current.Executions == first.Executions, "deterministic replay execution count changed.");
            }
        }

        Require(
            expectedHash == ExpectedMapWorldHash,
            $"map replay changed the accepted world hash: expected=0x{ExpectedMapWorldHash:X16}, actual=0x{expectedHash:X16}.");

        return first;
    }

    private static MapGateResult RunMapReplay()
    {
        var stopwatch = Stopwatch.StartNew();
        var states = Enumerable.Range(0, MapCount)
            .Select(CreateMapReplayState)
            .ToArray();
        var workerSeen = new int[WorkerCount];
        var workerThreadIds = new int[WorkerCount];
        var processorIds = new ConcurrentDictionary<int, byte>();
        int activeWriters = 0;
        int maximumConcurrentWriters = 0;
        var pool = new MapShardWorkerPool(new MapShardWorkerPoolOptions(
            WorkerCount,
            MapCount,
            TimeSpan.FromSeconds(10)));

        try
        {
            Require(
                SpinWait.SpinUntil(() => pool.LiveWorkerCount == WorkerCount, TimeSpan.FromSeconds(2)),
                "fixed map workers did not all start.");
            ValidateWorkersCanRunConcurrently(pool, states, ref maximumConcurrentWriters);

            MapShardWorkItem[] workItems = states
                .Select(state => new MapShardWorkItem(
                    state.Map,
                    state.Map.sMapName,
                    context =>
                    {
                        int activeForMap = Interlocked.Increment(ref state.ActiveWriters);
                        UpdateMaximum(ref state.MaximumWriters, activeForMap);
                        int active = Interlocked.Increment(ref activeWriters);
                        UpdateMaximum(ref maximumConcurrentWriters, active);
                        try
                        {
                            Require(
                                context.WorkerIndex >= 0 && context.WorkerIndex < WorkerCount,
                                "worker index is outside the configured pool.");
                            if (state.WorkerIndex < 0)
                            {
                                state.WorkerIndex = context.WorkerIndex;
                            }
                            Require(state.WorkerIndex == context.WorkerIndex, "map affinity changed during replay.");
                            Volatile.Write(ref workerSeen[context.WorkerIndex], 1);
                            int threadId = Environment.CurrentManagedThreadId;
                            int previousThread = Interlocked.CompareExchange(
                                ref workerThreadIds[context.WorkerIndex],
                                threadId,
                                0);
                            Require(
                                previousThread == 0 || previousThread == threadId,
                                "a fixed worker index moved to another logical writer thread.");
                            if ((context.SourceTick & 15) == 0)
                            {
                                processorIds.TryAdd(Thread.GetCurrentProcessorId(), 0);
                            }

                            bool opened = ((context.SourceTick + state.Index * 3L) % 11) < 5;
                            state.Door.Status.boOpened = opened;
                            state.Door.Status.dwOpenTick = checked((int)context.SourceTick * 20);
                            state.Map.RefreshDoorSpatialState(state.Door.Status);
                            Require(
                                state.Map.ArroundDoorOpened(state.Door.nX, state.Door.nY) == opened,
                                "door spatial state diverged from the authoritative map state.");
                            state.HashState = AddHash(
                                state.HashState,
                                context.SourceTick ^ ((long)state.Index << 32) ^ (opened ? 1L : 0L));
                            state.Executions++;
                            Thread.SpinWait(256);
                        }
                        finally
                        {
                            Interlocked.Decrement(ref activeWriters);
                            Interlocked.Decrement(ref state.ActiveWriters);
                        }
                    }))
                .ToArray();

            for (long tick = 1; tick <= MapTickCount; tick++)
            {
                pool.ExecuteTick(tick, workItems);
            }

            int executions = states.Sum(state => state.Executions);
            int maximumMapWriters = states.Max(state => state.MaximumWriters);
            Require(executions == MapCount * MapTickCount, "map execution count was lost or duplicated.");
            Require(states.All(state => state.Executions == MapTickCount), "at least one map missed or duplicated a tick.");
            Require(maximumMapWriters == 1, "the same map had concurrent logical writers.");
            Require(workerSeen.Count(value => value != 0) == WorkerCount, "not all fixed workers executed map work.");
            Require(workerThreadIds.Distinct().Count() == WorkerCount, "fixed workers did not retain distinct writer threads.");
            Require(maximumConcurrentWriters >= 2, "independent maps never overlapped execution.");
            int requiredProcessors = Math.Min(2, Environment.ProcessorCount);
            Require(
                processorIds.Count >= requiredProcessors,
                $"map workload used {processorIds.Count} processors; required at least {requiredProcessors}.");
            Require(pool.AssignedShardCount == MapCount, "map-to-worker assignment count changed unexpectedly.");

            ulong worldHash = 14695981039346656037UL;
            for (int index = 0; index < states.Length; index++)
            {
                MapReplayState state = states[index];
                worldHash = AddHash(worldHash, state.Index);
                worldHash = AddHash(worldHash, unchecked((long)state.HashState));
                worldHash = AddHash(worldHash, state.Executions);
                worldHash = AddHash(worldHash, state.Door.Status.boOpened ? 1 : 0);
            }

            stopwatch.Stop();
            return new MapGateResult(
                worldHash,
                executions,
                workerSeen.Count(value => value != 0),
                workerThreadIds.Distinct().Count(),
                processorIds.Count,
                maximumConcurrentWriters,
                maximumMapWriters,
                stopwatch.ElapsedMilliseconds);
        }
        finally
        {
            pool.Dispose();
            Require(pool.LiveWorkerCount == 0, "map workers remained live after pool disposal.");
        }
    }

    private static void ValidateWorkersCanRunConcurrently(
        MapShardWorkerPool pool,
        IReadOnlyList<MapReplayState> states,
        ref int maximumConcurrentWriters)
    {
        using var allEntered = new CountdownEvent(WorkerCount);
        int active = 0;
        int probeMaximum = 0;
        MapShardWorkItem[] probes = states
            .Take(WorkerCount)
            .Select(state => new MapShardWorkItem(state.Map, state.Map.sMapName, _ =>
            {
                int current = Interlocked.Increment(ref active);
                UpdateMaximum(ref probeMaximum, current);
                allEntered.Signal();
                try
                {
                    Require(
                        allEntered.Wait(TimeSpan.FromSeconds(5)),
                        "configured map workers did not enter independent map work concurrently.");
                    Thread.SpinWait(50_000);
                }
                finally
                {
                    Interlocked.Decrement(ref active);
                }
            }))
            .ToArray();

        pool.ExecuteTick(0, probes);
        UpdateMaximum(ref maximumConcurrentWriters, probeMaximum);
        Require(probeMaximum == WorkerCount, "all fixed map workers did not overlap the concurrency probe.");
    }

    private static MessageGateResult ValidateShardMessages()
    {
        var stopwatch = Stopwatch.StartNew();
        int totalMessages = MessageSourceCount * MessageTargetCount * MessagesPerRoute;
        var bus = new ShardMessageBus<StageGateMessagePayload>(
            MessageTargetCount,
            MessageSourceCount,
            MessageSourceCount * MessagesPerRoute);
        string[] sources = Enumerable.Range(0, MessageSourceCount)
            .Select(index => $"gate-source-{index:D2}")
            .ToArray();
        string[] targets = Enumerable.Range(0, MessageTargetCount)
            .Select(index => $"gate-target-{index:D2}")
            .ToArray();
        var entities = Enumerable.Range(0, MessageTargetCount)
            .Select(index => new EntityId(index + 1, 1))
            .ToArray();

        for (int target = 0; target < targets.Length; target++)
        {
            Require(bus.TryRegisterTarget(targets[target]), "message target registration failed.");
            for (int source = 0; source < sources.Length; source++)
            {
                Require(bus.TryRegisterRoute(sources[source], targets[target]), "message route registration failed.");
            }
        }

        Task[] publishers = Enumerable.Range(0, MessageSourceCount)
            .Select(source => Task.Run(() =>
            {
                for (int target = 0; target < MessageTargetCount; target++)
                {
                    for (int ordinal = 0; ordinal < MessagesPerRoute; ordinal++)
                    {
                        int uniqueId = MessageUniqueId(source, target, ordinal);
                        var payload = new StageGateMessagePayload(source, target, ordinal, uniqueId);
                        long sourceTick = ordinal < MessagesPerRoute / 2 ? 100 : 200;
                        Require(
                            bus.TryPublish(
                                (ordinal & 1) == 0 ? ShardMessageKind.Command : ShardMessageKind.Event,
                                sources[source],
                                targets[target],
                                sourceTick,
                                entities[target],
                                payload,
                                out long sequence),
                            "a pre-registered bounded shard message was rejected.");
                        Require(sequence == ordinal + 1L, "per-route publish sequence was not continuous.");
                    }
                }
            }))
            .ToArray();
        Task.WhenAll(publishers).GetAwaiter().GetResult();

        var seen = new bool[totalMessages];
        var lastSequences = new long[MessageSourceCount, MessageTargetCount];
        int delivered = 0;
        int deferredDrains = 0;
        for (int target = 0; target < MessageTargetCount; target++)
        {
            DrainAndValidateMessages(bus, target, 100, seen, lastSequences, ref delivered, out int firstDeferred);
            Require(firstDeferred == 1, "future-tick messages were not deferred at the target boundary.");
            deferredDrains += firstDeferred;
            DrainAndValidateMessages(bus, target, 200, seen, lastSequences, ref delivered, out int secondDeferred);
            Require(secondDeferred == 0, "messages remained deferred after the target reached their source tick.");
        }

        ShardMessageBusMetrics metrics = bus.Metrics;
        Require(delivered == totalMessages, "shard messages were lost or duplicated during drain.");
        Require(seen.All(value => value), "at least one shard message payload was not delivered.");
        Require(metrics.Published == totalMessages, "published message metric does not conserve total messages.");
        Require(metrics.Delivered == totalMessages, "delivered message metric does not conserve total messages.");
        Require(metrics.Rejected == 0, "a pre-sized shard route rejected messages.");
        Require(metrics.Pending == 0, "shard message inboxes were not fully drained.");
        Require(metrics.Stale == 0, "current-generation messages were classified as stale.");
        for (int source = 0; source < MessageSourceCount; source++)
        {
            for (int target = 0; target < MessageTargetCount; target++)
            {
                Require(
                    lastSequences[source, target] == MessagesPerRoute,
                    "a source-target route ended with a missing or duplicated sequence.");
            }
        }

        stopwatch.Stop();
        return new MessageGateResult(totalMessages, delivered, deferredDrains, stopwatch.ElapsedMilliseconds);
    }

    private static void DrainAndValidateMessages(
        ShardMessageBus<StageGateMessagePayload> bus,
        int target,
        long targetTick,
        bool[] seen,
        long[,] lastSequences,
        ref int delivered,
        out int deferred)
    {
        int deliveredInDrain = 0;
        ShardMessageDrainResult result = bus.DrainTarget(
            $"gate-target-{target:D2}",
            targetTick,
            MessageSourceCount * MessagesPerRoute,
            candidate => candidate == new EntityId(target + 1, 1),
            (in ShardMessage<StageGateMessagePayload> message) =>
            {
                StageGateMessagePayload payload = message.Payload;
                Require(payload.Target == target, "message payload reached the wrong target shard.");
                Require(
                    payload.UniqueId == MessageUniqueId(payload.Source, payload.Target, payload.Ordinal),
                    "message payload identity changed in transit.");
                Require(payload.UniqueId >= 0 && payload.UniqueId < seen.Length, "message payload identity is out of range.");
                Require(!seen[payload.UniqueId], "a shard message payload was delivered more than once.");
                seen[payload.UniqueId] = true;
                long expectedSequence = lastSequences[payload.Source, payload.Target] + 1;
                Require(message.Header.Sequence == expectedSequence, "a source-target route was delivered out of order.");
                Require(payload.Ordinal + 1L == expectedSequence, "message payload ordinal diverged from its route sequence.");
                lastSequences[payload.Source, payload.Target] = expectedSequence;
                deliveredInDrain++;
            });
        delivered += deliveredInDrain;
        deferred = result.Deferred;
    }

    private static TransferGateResult ValidateProductionCrossMapTransfers()
    {
        var stopwatch = Stopwatch.StartNew();
        using var pool = new MapShardWorkerPool(new MapShardWorkerPoolOptions(
            2,
            64,
            TimeSpan.FromSeconds(5)));
        Envirnoment mapA = CreateEnvironment("STAGE-GATE-TRANSFER-A", 16, 16);
        Envirnoment mapB = CreateEnvironment("STAGE-GATE-TRANSFER-B", 16, 16);
        var actor = new AnimalObject
        {
            m_PEnvir = mapA,
            m_sMapName = mapA.sMapName,
            m_sMapFileName = mapA.m_sMapFileName,
            m_nCurrX = 2,
            m_nCurrY = 2,
            m_btRaceServer = Grobal2.RC_ANIMAL,
            m_boAddToMaped = false,
            m_boDelFormMaped = true
        };
        Require(
            ReferenceEquals(mapA.AddToMap(2, 2, CellType.OS_MOVINGOBJECT, actor), actor),
            "production actor could not be registered on the source map.");
        var service = new ProductionCrossMapTransferService(pool);
        int routeSwitches = 0;

        for (int transfer = 1; transfer <= TransferCount; transfer++)
        {
            Envirnoment source = actor.m_PEnvir;
            short sourceX = actor.m_nCurrX;
            short sourceY = actor.m_nCurrY;
            Envirnoment target = ReferenceEquals(source, mapA) ? mapB : mapA;
            short targetX = checked((short)(2 + transfer % 12));
            short targetY = checked((short)(2 + (transfer * 7) % 12));
            bool moved = service.TryTransfer(actor, target, targetX, targetY, transfer, () =>
            {
                routeSwitches++;
                return ReferenceEquals(actor.m_PEnvir, target)
                       && actor.m_nCurrX == targetX
                       && actor.m_nCurrY == targetY;
            });

            Require(moved, $"production cross-map transfer {transfer} failed.");
            Require(!ContainsActor(source, sourceX, sourceY, actor), "source map retained the transferred actor.");
            Require(ContainsActor(target, targetX, targetY, actor), "target map lost the transferred actor.");
            Require(CountActorOccurrences(mapA, actor) + CountActorOccurrences(mapB, actor) == 1, "actor was lost or duplicated across maps.");
            Require(ReferenceEquals(actor.m_PEnvir, target), "actor route does not match target map membership.");
            Require(actor.m_sMapName == target.sMapName, "actor map name does not match its route.");
            Require(actor.m_sMapFileName == target.m_sMapFileName, "actor map file does not match its route.");
            Require(actor.m_boAddToMaped && !actor.m_boDelFormMaped, "actor global map membership flags are inconsistent.");
            Require(Volatile.Read(ref actor.m_nCrossMapTransferFrozen) == 0, "actor remained frozen after transfer commit.");
            Require(service.LastSequence == transfer, "production cross-map sequence was lost, duplicated or reordered.");
            Require(service.ActiveContextCount == 0, "production cross-map context leaked after commit.");
            Require(service.RetainedExecutionCount == 0, "cross-map idempotency record leaked after commit.");
            Require(
                mapA.MonCount + mapB.MonCount == 1
                && target.MonCount == 1
                && source.MonCount == 0,
                "map object counts were not conserved by the transfer.");
        }

        Require(routeSwitches == TransferCount, "route switch count does not match committed transfers.");
        Require(ReferenceEquals(actor.m_PEnvir, mapA), "even transfer count should return the actor to map A.");
        stopwatch.Stop();
        return new TransferGateResult(
            TransferCount,
            service.LastSequence,
            routeSwitches,
            stopwatch.ElapsedMilliseconds);
    }

    private static MapReplayState CreateMapReplayState(int index)
    {
        Envirnoment map = CreateEnvironment($"STAGE-GATE-MAP-{index:D3}", 16, 16);
        var status = new TDoorStatus { boOpened = true };
        var door = new TDoorInfo
        {
            nX = 8,
            nY = 8,
            Status = status
        };
        map.m_DoorList.Add(door);
        bool found = false;
        MapCellinfo cell = map.GetMapCellInfo(door.nX, door.nY, ref found);
        Require(found, "validation door cell was not initialized.");
        cell.Add(new CellObject { CellType = CellType.OS_DOOR, CellObj = door });
        map.RefreshDoorSpatialState(status);
        return new MapReplayState(index, map, door);
    }

    private static Envirnoment CreateEnvironment(string name, short width, short height)
    {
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

    private static bool ContainsActor(Envirnoment map, short x, short y, TBaseObject actor)
    {
        bool found = false;
        MapCellinfo cell = map.GetMapCellInfo(x, y, ref found);
        if (!found || cell?.ObjList == null)
        {
            return false;
        }

        return cell.ObjList.Any(entry =>
            entry.CellType == CellType.OS_MOVINGOBJECT
            && ReferenceEquals(entry.CellObj, actor));
    }

    private static int CountActorOccurrences(Envirnoment map, TBaseObject actor)
    {
        int count = 0;
        for (short x = 0; x < map.wWidth; x++)
        {
            for (short y = 0; y < map.wHeight; y++)
            {
                if (ContainsActor(map, x, y, actor))
                {
                    count++;
                }
            }
        }
        return count;
    }

    private static int MessageUniqueId(int source, int target, int ordinal)
    {
        return (source * MessageTargetCount + target) * MessagesPerRoute + ordinal;
    }

    private static List<TemporaryConfigFile> EnsureStandaloneConfigFiles()
    {
        string[] names =
        {
            "Server.conf",
            "Command.conf",
            "String.conf",
            "Exps.conf",
            "Global.conf"
        };
        var created = new List<TemporaryConfigFile>(names.Length);
        for (int index = 0; index < names.Length; index++)
        {
            string path = Path.Combine(AppContext.BaseDirectory, names[index]);
            bool existed = File.Exists(path);
            if (existed && new FileInfo(path).Length > 0)
            {
                continue;
            }

            File.WriteAllText(path, "[Phase3StageGate]\nEnabled=1\n");
            created.Add(new TemporaryConfigFile(path, existed));
        }
        return created;
    }

    private static ulong AddHash(ulong hash, long value)
    {
        hash ^= unchecked((ulong)value);
        return unchecked(hash * 1099511628211UL);
    }

    private static void UpdateMaximum(ref int target, int value)
    {
        int observed = Volatile.Read(ref target);
        while (value > observed)
        {
            int previous = Interlocked.CompareExchange(ref target, value, observed);
            if (previous == observed)
            {
                return;
            }
            observed = previous;
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
