using System.Buffers.Binary;
using System.Collections.Concurrent;
using GameSvr.Simulation;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class CrossMapTransferCoordinatorTests
{
    [Fact]
    public void SuccessfulTransferUsesRequiredFiveStepOrderAndMovesExactlyOnce()
    {
        using var pool = CreatePool();
        var operations = new ConcurrentQueue<string>();
        var source = new TestEndpoint("A", operations);
        var target = new TestEndpoint("B", operations);
        var route = new TestRouteSwitcher(operations);
        var entity = new CrossMapEntityHandle(7, 3);
        source.Add(entity, new EntityState(10, 20, 95));
        route.Add(entity, source);
        var coordinator = new CrossMapTransferCoordinator(pool, route);
        var request = Request(1, 100, 1, entity, 50, 60);

        var result = coordinator.Execute(request, source, target);

        Assert.Equal(new[]
        {
            "A:freeze_export",
            "B:import",
            "route:A->B",
            "A:source_destroy"
        }, operations);
        Assert.False(source.Contains(entity));
        Assert.True(target.TryGet(entity, out var imported));
        Assert.Equal(new EntityState(50, 60, 95), imported);
        Assert.Same(target, route.Resolve(entity));
        Assert.Equal("A", result.SourceShard);
        Assert.Equal("B", result.TargetShard);
    }

    [Fact]
    public void ImportFailureUnfreezesSourceAndLeavesRouteUnchanged()
    {
        using var pool = CreatePool();
        var operations = new ConcurrentQueue<string>();
        var source = new TestEndpoint("A", operations);
        var target = new TestEndpoint("B", operations) { Failure = FailurePoint.Import };
        var route = new TestRouteSwitcher(operations);
        var entity = new CrossMapEntityHandle(1, 1);
        source.Add(entity, new EntityState(1, 2, 100));
        route.Add(entity, source);
        var coordinator = new CrossMapTransferCoordinator(pool, route);

        Assert.Throws<InvalidOperationException>(() => coordinator.Execute(Request(2, 10, 1, entity, 8, 9), source, target));

        Assert.True(source.Contains(entity));
        Assert.False(source.IsFrozen(entity));
        Assert.False(target.Contains(entity));
        Assert.Same(source, route.Resolve(entity));
        Assert.Equal(new[] { "A:freeze_export", "B:import", "A:unfreeze" }, operations);
    }

    [Fact]
    public void RouteFailureRollsBackTargetThenUnfreezesSource()
    {
        using var pool = CreatePool();
        var operations = new ConcurrentQueue<string>();
        var source = new TestEndpoint("A", operations);
        var target = new TestEndpoint("B", operations);
        var route = new TestRouteSwitcher(operations) { FailSwitch = true };
        var entity = new CrossMapEntityHandle(2, 4);
        source.Add(entity, new EntityState(3, 4, 80));
        route.Add(entity, source);
        var coordinator = new CrossMapTransferCoordinator(pool, route);

        Assert.Throws<InvalidOperationException>(() => coordinator.Execute(Request(3, 11, 2, entity, 30, 40), source, target));

        Assert.True(source.Contains(entity));
        Assert.False(source.IsFrozen(entity));
        Assert.False(target.Contains(entity));
        Assert.Same(source, route.Resolve(entity));
        Assert.Equal(new[]
        {
            "A:freeze_export",
            "B:import",
            "route:A->B",
            "route_rollback:B->A",
            "B:rollback_import",
            "A:unfreeze"
        }, operations);
    }

    [Fact]
    public void SourceDestroyFailureRestoresRouteTargetAndFrozenSource()
    {
        using var pool = CreatePool();
        var operations = new ConcurrentQueue<string>();
        var source = new TestEndpoint("A", operations) { Failure = FailurePoint.Destroy };
        var target = new TestEndpoint("B", operations);
        var route = new TestRouteSwitcher(operations);
        var entity = new CrossMapEntityHandle(5, 6);
        source.Add(entity, new EntityState(11, 12, 65));
        route.Add(entity, source);
        var coordinator = new CrossMapTransferCoordinator(pool, route);

        Assert.Throws<InvalidOperationException>(() => coordinator.Execute(Request(30, 12, 3, entity, 70, 71), source, target));

        Assert.True(source.Contains(entity));
        Assert.False(source.IsFrozen(entity));
        Assert.False(target.Contains(entity));
        Assert.Same(source, route.Resolve(entity));
        Assert.Equal(new[]
        {
            "A:freeze_export",
            "B:import",
            "route:A->B",
            "A:source_destroy",
            "route_rollback:B->A",
            "B:rollback_import",
            "A:unfreeze"
        }, operations);
    }

    [Fact]
    public async Task ConcurrentDuplicateTransferIdExecutesTransactionOnlyOnce()
    {
        using var pool = CreatePool();
        var operations = new ConcurrentQueue<string>();
        var source = new TestEndpoint("A", operations) { FreezeDelay = TimeSpan.FromMilliseconds(30) };
        var target = new TestEndpoint("B", operations);
        var route = new TestRouteSwitcher(operations);
        var entity = new CrossMapEntityHandle(9, 2);
        source.Add(entity, new EntityState(5, 6, 70));
        route.Add(entity, source);
        var coordinator = new CrossMapTransferCoordinator(pool, route);
        var request = Request(4, 20, 5, entity, 80, 90);

        var callers = Enumerable.Range(0, 12)
            .Select(_ => Task.Factory.StartNew(
                () => coordinator.Execute(request, source, target),
                CancellationToken.None,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default))
            .ToArray();
        var results = await Task.WhenAll(callers);

        Assert.All(results, result => Assert.Same(results[0], result));
        Assert.Equal(1, operations.Count(item => item == "A:freeze_export"));
        Assert.Equal(1, operations.Count(item => item == "B:import"));
        Assert.Equal(1, operations.Count(item => item == "route:A->B"));
        Assert.Equal(1, operations.Count(item => item == "A:source_destroy"));
    }

    [Fact]
    public void SourceTickAndSequenceRejectOutOfOrderTransfer()
    {
        using var pool = CreatePool();
        var operations = new ConcurrentQueue<string>();
        var source = new TestEndpoint("A", operations);
        var target = new TestEndpoint("B", operations);
        var route = new TestRouteSwitcher(operations);
        var first = new CrossMapEntityHandle(1, 1);
        var stale = new CrossMapEntityHandle(2, 1);
        source.Add(first, new EntityState(0, 0, 100));
        source.Add(stale, new EntityState(0, 0, 100));
        route.Add(first, source);
        route.Add(stale, source);
        var coordinator = new CrossMapTransferCoordinator(pool, route);

        coordinator.Execute(Request(5, 100, 10, first, 1, 1), source, target);
        var exception = Assert.Throws<InvalidOperationException>(
            () => coordinator.Execute(Request(6, 100, 9, stale, 2, 2), source, target));

        Assert.Contains("顺序倒退", exception.Message, StringComparison.Ordinal);
        Assert.True(source.Contains(stale));
        Assert.Same(source, route.Resolve(stale));
    }

    [Fact]
    public void StaleGenerationIsRejectedByExportAndRolledBack()
    {
        using var pool = CreatePool();
        var operations = new ConcurrentQueue<string>();
        var source = new TestEndpoint("A", operations);
        var target = new TestEndpoint("B", operations);
        var route = new TestRouteSwitcher(operations);
        var current = new CrossMapEntityHandle(12, 8);
        var stale = new CrossMapEntityHandle(12, 7);
        source.Add(current, new EntityState(2, 3, 90));
        route.Add(current, source);
        var coordinator = new CrossMapTransferCoordinator(pool, route);

        Assert.Throws<InvalidOperationException>(() => coordinator.Execute(Request(7, 1, 1, stale, 4, 5), source, target));

        Assert.True(source.Contains(current));
        Assert.False(target.Contains(stale));
    }

    [Fact]
    public void ShardedReplayProducesSameHashFromSameSnapshotAndInputStream()
    {
        var hashes = Enumerable.Range(0, 30).Select(_ => RunDeterministicReplay()).ToArray();

        Assert.All(hashes, hash => Assert.Equal(hashes[0], hash));
        Assert.Equal(0x2B0B0EC461F5F3B8UL, hashes[0]);
    }

    private static ulong RunDeterministicReplay()
    {
        using var pool = CreatePool();
        var operations = new ConcurrentQueue<string>();
        var mapA = new TestEndpoint("A", operations);
        var mapB = new TestEndpoint("B", operations);
        var route = new TestRouteSwitcher(operations);
        var e1 = new CrossMapEntityHandle(1, 1);
        var e2 = new CrossMapEntityHandle(2, 1);
        var e3 = new CrossMapEntityHandle(3, 1);
        mapA.Add(e1, new EntityState(10, 10, 100));
        mapA.Add(e2, new EntityState(20, 20, 80));
        mapB.Add(e3, new EntityState(30, 30, 60));
        route.Add(e1, mapA);
        route.Add(e2, mapA);
        route.Add(e3, mapB);
        var coordinator = new CrossMapTransferCoordinator(pool, route);

        ExecuteLocalTick(pool, 1,
            (mapA, () => mapA.Mutate(e1, state => state with { X = state.X + 2, Health = state.Health - 5 })),
            (mapB, () => mapB.Mutate(e3, state => state with { Y = state.Y - 3, Health = state.Health + 4 })));
        coordinator.Execute(Request(101, 2, 1, e1, 40, 41), mapA, mapB);
        ExecuteLocalTick(pool, 3,
            (mapA, () => mapA.Mutate(e2, state => state with { X = state.X - 7, Health = state.Health + 10 })),
            (mapB, () => mapB.Mutate(e1, state => state with { Y = state.Y + 5, Health = state.Health - 15 })));
        coordinator.Execute(Request(102, 4, 1, e3, 7, 8), mapB, mapA);
        ExecuteLocalTick(pool, 5,
            (mapA, () => mapA.Mutate(e3, state => state with { X = state.X + 1, Y = state.Y + 1 })),
            (mapB, () => mapB.Mutate(e1, state => state with { Health = state.Health + 3 })));

        return HashWorld(5, mapA, mapB);
    }

    private static void ExecuteLocalTick(
        MapShardWorkerPool pool,
        long tick,
        params (TestEndpoint Map, Action Execute)[] work)
    {
        var items = work
            .OrderBy(item => item.Map.ShardId, StringComparer.Ordinal)
            .Select(item => new MapShardWorkItem(item.Map.ShardIdentity, item.Map.ShardId, _ => item.Execute()))
            .ToArray();
        pool.ExecuteTick(tick, items);
    }

    private static ulong HashWorld(long tick, params TestEndpoint[] maps)
    {
        var hash = 14695981039346656037UL;
        hash = Add(hash, tick);
        foreach (var map in maps.OrderBy(item => item.ShardId, StringComparer.Ordinal))
        {
            foreach (var pair in map.Snapshot().OrderBy(item => item.Key.Index).ThenBy(item => item.Key.Generation))
            {
                hash = Add(hash, map.ShardId[0]);
                hash = Add(hash, pair.Key.Index);
                hash = Add(hash, pair.Key.Generation);
                hash = Add(hash, pair.Value.X);
                hash = Add(hash, pair.Value.Y);
                hash = Add(hash, pair.Value.Health);
            }
        }

        return hash;
    }

    private static ulong Add(ulong hash, long value)
    {
        hash ^= unchecked((ulong)value);
        return hash * 1099511628211UL;
    }

    private static CrossMapTransferRequest Request(
        int id,
        long tick,
        long sequence,
        CrossMapEntityHandle entity,
        int x,
        int y)
    {
        return new CrossMapTransferRequest(
            new Guid(id, 0, 0, new byte[8]),
            tick,
            sequence,
            entity,
            x,
            y);
    }

    private static MapShardWorkerPool CreatePool()
    {
        return new MapShardWorkerPool(new MapShardWorkerPoolOptions(2, 128, TimeSpan.FromSeconds(10)));
    }

    private enum FailurePoint
    {
        None,
        Freeze,
        Import,
        Destroy
    }

    private readonly record struct EntityState(int X, int Y, int Health);

    private sealed class TestEndpoint : ICrossMapTransferEndpoint
    {
        private readonly Dictionary<CrossMapEntityHandle, EntityState> _entities = new();
        private readonly HashSet<CrossMapEntityHandle> _frozen = new();
        private readonly ConcurrentQueue<string> _operations;

        public TestEndpoint(string shardId, ConcurrentQueue<string> operations)
        {
            ShardId = shardId;
            ShardIdentity = new Envirnoment { sMapName = shardId };
            _operations = operations;
        }

        public object ShardIdentity { get; }
        public string ShardId { get; }
        public FailurePoint Failure { get; set; }
        public TimeSpan FreezeDelay { get; set; }

        public void Add(CrossMapEntityHandle entity, EntityState state) => _entities.Add(entity, state);

        public bool Contains(CrossMapEntityHandle entity) => _entities.ContainsKey(entity);

        public bool IsFrozen(CrossMapEntityHandle entity) => _frozen.Contains(entity);

        public bool TryGet(CrossMapEntityHandle entity, out EntityState state) => _entities.TryGetValue(entity, out state);

        public IReadOnlyDictionary<CrossMapEntityHandle, EntityState> Snapshot() => new Dictionary<CrossMapEntityHandle, EntityState>(_entities);

        public void Mutate(CrossMapEntityHandle entity, Func<EntityState, EntityState> mutate)
        {
            _entities[entity] = mutate(_entities[entity]);
        }

        public CrossMapTransferSnapshot FreezeAndExport(CrossMapTransferRequest request)
        {
            _operations.Enqueue($"{ShardId}:freeze_export");
            if (FreezeDelay > TimeSpan.Zero)
            {
                Thread.Sleep(FreezeDelay);
            }
            if (Failure == FailurePoint.Freeze)
            {
                throw new InvalidOperationException("freeze failed");
            }
            if (!_entities.TryGetValue(request.Entity, out var state))
            {
                throw new InvalidOperationException("entity or generation not found");
            }
            if (!_frozen.Add(request.Entity))
            {
                throw new InvalidOperationException("entity already frozen");
            }

            var payload = new byte[12];
            BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(0, 4), state.X);
            BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(4, 4), state.Y);
            BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(8, 4), state.Health);
            return new CrossMapTransferSnapshot(request.Entity, payload);
        }

        public void Import(CrossMapTransferRequest request, CrossMapTransferSnapshot snapshot)
        {
            _operations.Enqueue($"{ShardId}:import");
            if (Failure == FailurePoint.Import)
            {
                throw new InvalidOperationException("import failed");
            }
            if (_entities.ContainsKey(request.Entity))
            {
                throw new InvalidOperationException("duplicate target entity");
            }

            var payload = snapshot.Payload.Span;
            var health = BinaryPrimitives.ReadInt32LittleEndian(payload.Slice(8, 4));
            _entities.Add(request.Entity, new EntityState(request.TargetX, request.TargetY, health));
        }

        public void DestroySource(CrossMapTransferRequest request)
        {
            _operations.Enqueue($"{ShardId}:source_destroy");
            if (Failure == FailurePoint.Destroy)
            {
                throw new InvalidOperationException("destroy failed");
            }
            if (!_frozen.Remove(request.Entity) || !_entities.Remove(request.Entity))
            {
                throw new InvalidOperationException("source entity was not frozen");
            }
        }

        public void Unfreeze(CrossMapTransferRequest request)
        {
            _operations.Enqueue($"{ShardId}:unfreeze");
            _frozen.Remove(request.Entity);
        }

        public void RollbackImport(CrossMapTransferRequest request)
        {
            _operations.Enqueue($"{ShardId}:rollback_import");
            _entities.Remove(request.Entity);
        }
    }

    private sealed class TestRouteSwitcher : ICrossMapRouteSwitcher
    {
        private readonly Dictionary<CrossMapEntityHandle, ICrossMapTransferEndpoint> _routes = new();
        private readonly ConcurrentQueue<string> _operations;

        public TestRouteSwitcher(ConcurrentQueue<string> operations)
        {
            _operations = operations;
        }

        public bool FailSwitch { get; set; }

        public void Add(CrossMapEntityHandle entity, ICrossMapTransferEndpoint endpoint) => _routes.Add(entity, endpoint);

        public ICrossMapTransferEndpoint Resolve(CrossMapEntityHandle entity) => _routes[entity];

        public void SwitchRoute(
            CrossMapTransferRequest request,
            ICrossMapTransferEndpoint source,
            ICrossMapTransferEndpoint target)
        {
            _operations.Enqueue($"route:{source.ShardId}->{target.ShardId}");
            if (FailSwitch)
            {
                throw new InvalidOperationException("route failed");
            }
            if (!_routes.TryGetValue(request.Entity, out var current) || !ReferenceEquals(current, source))
            {
                throw new InvalidOperationException("source route mismatch");
            }

            _routes[request.Entity] = target;
        }

        public void RollbackRoute(
            CrossMapTransferRequest request,
            ICrossMapTransferEndpoint source,
            ICrossMapTransferEndpoint target)
        {
            _operations.Enqueue($"route_rollback:{target.ShardId}->{source.ShardId}");
            _routes[request.Entity] = source;
        }
    }
}