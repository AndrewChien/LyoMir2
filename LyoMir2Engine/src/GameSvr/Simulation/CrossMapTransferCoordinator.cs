using System.Runtime.ExceptionServices;

namespace GameSvr.Simulation;

internal readonly record struct CrossMapEntityHandle(int Index, int Generation)
{
    public void Validate()
    {
        if (Index < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Index));
        }

        if (Generation <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Generation));
        }
    }
}

internal sealed record CrossMapTransferRequest(
    Guid TransferId,
    long SourceTick,
    long Sequence,
    CrossMapEntityHandle Entity,
    int TargetX,
    int TargetY)
{
    public ShardMessageHeader ToMessageHeader(string sourceShard, string targetShard)
    {
        return new ShardMessageHeader(
            ShardMessageKind.Command,
            sourceShard,
            targetShard,
            SourceTick,
            new EntityId(Entity.Index, checked((uint)Entity.Generation)),
            Sequence);
    }
}

internal sealed record CrossMapTransferSnapshot(
    CrossMapEntityHandle Entity,
    ReadOnlyMemory<byte> Payload);

internal sealed record CrossMapTransferResult(
    Guid TransferId,
    long SourceTick,
    long Sequence,
    CrossMapEntityHandle Entity,
    string SourceShard,
    string TargetShard);

internal interface ICrossMapTransferEndpoint
{
    object ShardIdentity { get; }

    string ShardId { get; }

    CrossMapTransferSnapshot FreezeAndExport(CrossMapTransferRequest request);

    void Import(CrossMapTransferRequest request, CrossMapTransferSnapshot snapshot);

    void DestroySource(CrossMapTransferRequest request);

    void Unfreeze(CrossMapTransferRequest request);

    void RollbackImport(CrossMapTransferRequest request);
}

internal interface ICrossMapRouteSwitcher
{
    void SwitchRoute(
        CrossMapTransferRequest request,
        ICrossMapTransferEndpoint source,
        ICrossMapTransferEndpoint target);

    void RollbackRoute(
        CrossMapTransferRequest request,
        ICrossMapTransferEndpoint source,
        ICrossMapTransferEndpoint target);
}

/// <summary>
/// 在地图单写者边界上执行“冻结 → 导出 → 目标导入 → 路由切换 → 源销毁”。
/// TransferId 提供幂等语义，SourceTick + Sequence 提供每来源分片的稳定顺序。
/// </summary>
internal sealed class CrossMapTransferCoordinator
{
    private readonly record struct SourceOrder(long Tick, long Sequence) : IComparable<SourceOrder>
    {
        public int CompareTo(SourceOrder other)
        {
            var tickOrder = Tick.CompareTo(other.Tick);
            return tickOrder != 0 ? tickOrder : Sequence.CompareTo(other.Sequence);
        }
    }

    private sealed class TransferExecution
    {
        public TransferExecution(
            CrossMapTransferRequest request,
            ICrossMapTransferEndpoint source,
            ICrossMapTransferEndpoint target)
        {
            Request = request;
            Source = source;
            Target = target;
        }

        public CrossMapTransferRequest Request { get; }
        public ICrossMapTransferEndpoint Source { get; }
        public ICrossMapTransferEndpoint Target { get; }
        public bool Started { get; set; }
        public bool Running { get; set; }
        public CrossMapTransferResult Result { get; set; }
        public ExceptionDispatchInfo Failure { get; set; }
    }

    private readonly MapShardWorkerPool _workerPool;
    private readonly ICrossMapRouteSwitcher _routeSwitcher;
    private readonly object _orderLock = new();
    private readonly Dictionary<object, SourceOrder> _lastOrderBySource = new(ReferenceEqualityComparer.Instance);
    private readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, TransferExecution> _executions = new();

    public CrossMapTransferCoordinator(MapShardWorkerPool workerPool, ICrossMapRouteSwitcher routeSwitcher)
    {
        _workerPool = workerPool ?? throw new ArgumentNullException(nameof(workerPool));
        _routeSwitcher = routeSwitcher ?? throw new ArgumentNullException(nameof(routeSwitcher));
    }

    public CrossMapTransferResult Execute(
        CrossMapTransferRequest request,
        ICrossMapTransferEndpoint source,
        ICrossMapTransferEndpoint target)
    {
        Validate(request, source, target);
        var execution = _executions.GetOrAdd(
            request.TransferId,
            _ => new TransferExecution(request, source, target));

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(execution, 61, "GameSvr/Simulation/CrossMapTransferCoordinator.cs :: execution"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                EnsureSameTransfer(execution, request, source, target);
                while (execution.Running)
                {
                    __lyoLockScope.Wait();
                }

                if (execution.Result != null)
                {
                    GameServerMetrics.CrossMapTransferDuplicate();
                    return execution.Result;
                }

                if (execution.Failure != null)
                {
                    GameServerMetrics.CrossMapTransferDuplicate();
                    execution.Failure.Throw();
                }

                if (execution.Started)
                {
                    throw new InvalidOperationException("跨图事务处于无结果的非法终态。");
                }

                execution.Started = true;
                execution.Running = true;
            }
        }

        try
        {
            ReserveSourceOrder(source, request);
            var result = ExecuteCore(request, source, target);
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(execution, 61, "GameSvr/Simulation/CrossMapTransferCoordinator.cs :: execution"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    execution.Result = result;
                    execution.Running = false;
                    Monitor.PulseAll(execution);
                }
            }

            GameServerMetrics.CrossMapTransferCompleted(source.ShardId, target.ShardId);
            return result;
        }
        catch (Exception exception)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(execution, 61, "GameSvr/Simulation/CrossMapTransferCoordinator.cs :: execution"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    execution.Failure = ExceptionDispatchInfo.Capture(exception);
                    execution.Running = false;
                    Monitor.PulseAll(execution);
                }
            }

            GameServerMetrics.CrossMapTransferFailed(source.ShardId, target.ShardId);
            throw;
        }
    }

    internal int ExecutionCount => _executions.Count;

    internal bool Forget(Guid transferId)
    {
        return _executions.TryRemove(transferId, out _);
    }

    private CrossMapTransferResult ExecuteCore(
        CrossMapTransferRequest request,
        ICrossMapTransferEndpoint source,
        ICrossMapTransferEndpoint target)
    {
        CrossMapTransferSnapshot snapshot = null;
        var frozen = false;
        var imported = false;
        var routeAttempted = false;

        try
        {
            ExecuteOnShard(request.SourceTick, source, () =>
            {
                snapshot = source.FreezeAndExport(request);
                frozen = true;
                ValidateSnapshot(request, snapshot);
            });
            GameServerMetrics.CrossMapTransferStep("freeze_export");

            ExecuteOnShard(request.SourceTick, target, () => target.Import(request, snapshot));
            imported = true;
            GameServerMetrics.CrossMapTransferStep("target_import");

            routeAttempted = true;
            _routeSwitcher.SwitchRoute(request, source, target);
            GameServerMetrics.CrossMapTransferStep("route_switch");

            ExecuteOnShard(request.SourceTick, source, () => source.DestroySource(request));
            GameServerMetrics.CrossMapTransferStep("source_destroy");

            return new CrossMapTransferResult(
                request.TransferId,
                request.SourceTick,
                request.Sequence,
                request.Entity,
                source.ShardId,
                target.ShardId);
        }
        catch (Exception transactionFailure)
        {
            var failures = new List<Exception> { transactionFailure };
            if (routeAttempted)
            {
                TryRollback(() => _routeSwitcher.RollbackRoute(request, source, target), failures);
            }

            if (imported)
            {
                TryRollback(
                    () => ExecuteOnShard(request.SourceTick, target, () => target.RollbackImport(request)),
                    failures);
            }

            if (frozen)
            {
                TryRollback(
                    () => ExecuteOnShard(request.SourceTick, source, () => source.Unfreeze(request)),
                    failures);
            }

            GameServerMetrics.CrossMapTransferRolledBack();
            if (failures.Count == 1)
            {
                ExceptionDispatchInfo.Capture(transactionFailure).Throw();
            }

            throw new AggregateException("跨图事务失败，且至少一个回滚步骤失败。", failures);
        }
    }

    private void ExecuteOnShard(long sourceTick, ICrossMapTransferEndpoint endpoint, Action action)
    {
        try
        {
            _workerPool.ExecuteTick(sourceTick, new[]
            {
                new MapShardWorkItem(endpoint.ShardIdentity, endpoint.ShardId, _ => action())
            });
        }
        catch (AggregateException exception) when (exception.InnerExceptions.Count == 1)
        {
            ExceptionDispatchInfo.Capture(exception.InnerExceptions[0]).Throw();
        }
    }

    private void ReserveSourceOrder(ICrossMapTransferEndpoint source, CrossMapTransferRequest request)
    {
        var incoming = new SourceOrder(request.SourceTick, request.Sequence);
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_orderLock, 60, "GameSvr/Simulation/CrossMapTransferCoordinator.cs :: _orderLock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_lastOrderBySource.TryGetValue(source.ShardIdentity, out var previous) && incoming.CompareTo(previous) <= 0)
                {
                    throw new InvalidOperationException(
                        $"跨图事务顺序倒退：source={source.ShardId}, previous={previous.Tick}/{previous.Sequence}, incoming={incoming.Tick}/{incoming.Sequence}。");
                }

                _lastOrderBySource[source.ShardIdentity] = incoming;
            }
        }
    }

    private static void Validate(
        CrossMapTransferRequest request,
        ICrossMapTransferEndpoint source,
        ICrossMapTransferEndpoint target)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(source.ShardIdentity);
        ArgumentNullException.ThrowIfNull(target.ShardIdentity);
        if (request.TransferId == Guid.Empty)
        {
            throw new ArgumentException("TransferId 不能为空。", nameof(request));
        }

        if (request.SourceTick < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request.SourceTick));
        }

        if (request.Sequence <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request.Sequence));
        }

        request.Entity.Validate();
        ShardMessageHeader header = request.ToMessageHeader(source.ShardId, target.ShardId);
        if (!header.IsValid)
        {
            throw new ArgumentException("跨图事务必须满足统一分片消息头契约。", nameof(request));
        }
        if (ReferenceEquals(source.ShardIdentity, target.ShardIdentity))
        {
            throw new ArgumentException("源地图与目标地图不能是同一分片。", nameof(target));
        }
    }

    private static void EnsureSameTransfer(
        TransferExecution execution,
        CrossMapTransferRequest request,
        ICrossMapTransferEndpoint source,
        ICrossMapTransferEndpoint target)
    {
        if (execution.Request != request ||
            !ReferenceEquals(execution.Source, source) ||
            !ReferenceEquals(execution.Target, target))
        {
            throw new InvalidOperationException($"TransferId {request.TransferId} 已绑定到另一事务内容。");
        }
    }

    private static void ValidateSnapshot(CrossMapTransferRequest request, CrossMapTransferSnapshot snapshot)
    {
        if (snapshot == null)
        {
            throw new InvalidOperationException("源分片导出了空快照。");
        }

        if (snapshot.Entity != request.Entity)
        {
            throw new InvalidOperationException("源分片导出的实体 generation 与请求不一致。");
        }
    }

    private static void TryRollback(Action rollback, ICollection<Exception> failures)
    {
        try
        {
            rollback();
        }
        catch (Exception exception)
        {
            failures.Add(exception);
        }
    }
}