using System.Buffers.Binary;
using System.Collections.Concurrent;

namespace GameSvr.Simulation;

internal static class CrossMapMutationAuthorization
{
    [ThreadStatic]
    private static TBaseObject _authorizedActor;

    internal static Scope Enter(TBaseObject actor)
    {
        TBaseObject previous = _authorizedActor;
        _authorizedActor = actor;
        return new Scope(previous);
    }

    internal static bool IsAuthorized(TBaseObject actor) => ReferenceEquals(_authorizedActor, actor);

    internal readonly struct Scope : IDisposable
    {
        private readonly TBaseObject _previous;

        internal Scope(TBaseObject previous)
        {
            _previous = previous;
        }

        public void Dispose()
        {
            _authorizedActor = _previous;
        }
    }
}

internal static class CrossMapTransactionFeature
{
    internal const string EnvironmentVariable = "LYOMIR2_CROSS_MAP_TRANSACTIONS";

    public static bool IsEnabled => ReadBoolean(EnvironmentVariable, false);

    private static bool ReadBoolean(string name, bool fallback)
    {
        string value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }

        return value.Trim().ToLowerInvariant() switch
        {
            "1" or "true" or "on" => true,
            "0" or "false" or "off" => false,
            _ => fallback
        };
    }
}

internal sealed class ProductionCrossMapTransferService : ICrossMapRouteSwitcher
{
    private sealed class TransferContext
    {
        public TransferContext(
            TBaseObject actor,
            Envirnoment source,
            Envirnoment target,
            short sourceX,
            short sourceY,
            short targetX,
            short targetY,
            Func<bool> validateRoute)
        {
            Actor = actor;
            Source = source;
            Target = target;
            SourceX = sourceX;
            SourceY = sourceY;
            TargetX = targetX;
            TargetY = targetY;
            ValidateRoute = validateRoute;
        }

        public TBaseObject Actor { get; }
        public Envirnoment Source { get; }
        public Envirnoment Target { get; }
        public short SourceX { get; }
        public short SourceY { get; }
        public short TargetX { get; }
        public short TargetY { get; }
        public Func<bool> ValidateRoute { get; }
        public bool Frozen;
        public bool Imported;
        public bool TargetCounted;
        public bool RouteSwitched;
        public bool SourceRemoved;
    }

    private sealed class Endpoint : ICrossMapTransferEndpoint
    {
        private readonly ProductionCrossMapTransferService _owner;
        private readonly Guid _transferId;
        private readonly bool _source;

        public Endpoint(ProductionCrossMapTransferService owner, Guid transferId, bool source)
        {
            _owner = owner;
            _transferId = transferId;
            _source = source;
        }

        private TransferContext Context => _owner.GetContext(_transferId);

        public object ShardIdentity => _source ? Context.Source : Context.Target;

        public string ShardId => MapShardPartitionPolicy.Describe(
            _source ? Context.Source : Context.Target).ShardId;

        public CrossMapTransferSnapshot FreezeAndExport(CrossMapTransferRequest request)
        {
            if (!_source)
            {
                throw new InvalidOperationException("只有源分片可以冻结并导出。");
            }

            TransferContext context = Context;
            if (!ReferenceEquals(context.Actor.m_PEnvir, context.Source)
                || context.Actor.m_nCurrX != context.SourceX
                || context.Actor.m_nCurrY != context.SourceY
                || !context.Actor.m_boAddToMaped
                || context.Actor.m_boDelFormMaped
                || !ContainsMovingObject(
                    context.Source,
                    context.SourceX,
                    context.SourceY,
                    context.Actor))
            {
                throw new InvalidOperationException("源对象位置或地图成员状态在冻结前已变化。");
            }

            if (Interlocked.CompareExchange(ref context.Actor.m_nCrossMapTransferFrozen, 1, 0) != 0)
            {
                throw new InvalidOperationException($"对象 {context.Actor.ObjectId} 已处于跨图冻结状态。");
            }

            context.Frozen = true;
            try
            {
                byte[] payload = new byte[16];
                BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(0, 4), context.Actor.ObjectId);
                BinaryPrimitives.WriteInt16LittleEndian(payload.AsSpan(4, 2), context.SourceX);
                BinaryPrimitives.WriteInt16LittleEndian(payload.AsSpan(6, 2), context.SourceY);
                BinaryPrimitives.WriteInt16LittleEndian(payload.AsSpan(8, 2), context.TargetX);
                BinaryPrimitives.WriteInt16LittleEndian(payload.AsSpan(10, 2), context.TargetY);
                BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(12, 4), request.Entity.Generation);
                return new CrossMapTransferSnapshot(request.Entity, payload);
            }
            catch
            {
                context.Frozen = false;
                Volatile.Write(ref context.Actor.m_nCrossMapTransferFrozen, 0);
                throw;
            }
        }

        public void Import(CrossMapTransferRequest request, CrossMapTransferSnapshot snapshot)
        {
            if (_source)
            {
                throw new InvalidOperationException("源分片不能执行目标导入。");
            }

            TransferContext context = Context;
            ReadOnlySpan<byte> payload = snapshot.Payload.Span;
            if (payload.Length != 16
                || BinaryPrimitives.ReadInt32LittleEndian(payload[..4]) != context.Actor.ObjectId
                || BinaryPrimitives.ReadInt16LittleEndian(payload.Slice(4, 2)) != context.SourceX
                || BinaryPrimitives.ReadInt16LittleEndian(payload.Slice(6, 2)) != context.SourceY
                || BinaryPrimitives.ReadInt16LittleEndian(payload.Slice(8, 2)) != context.TargetX
                || BinaryPrimitives.ReadInt16LittleEndian(payload.Slice(10, 2)) != context.TargetY
                || BinaryPrimitives.ReadInt32LittleEndian(payload.Slice(12, 4)) != request.Entity.Generation)
            {
                throw new InvalidOperationException("跨图导出快照与目标导入上下文不一致。");
            }

            using CrossMapMutationAuthorization.Scope authorization =
                CrossMapMutationAuthorization.Enter(context.Actor);
            object added = context.Target.AddToMap(
                context.TargetX,
                context.TargetY,
                CellType.OS_MOVINGOBJECT,
                context.Actor);
            if (added == null)
            {
                throw new InvalidOperationException("目标分片导入失败：目标格不可加入对象。");
            }

            context.Imported = true;
            try
            {
                // 同一对象在五阶段事务中会短暂同时存在于源/目标格；旧全局成员位无法为目标图计数，需显式补计数。
                context.Target.AddObject(context.Actor);
                context.TargetCounted = true;
            }
            catch
            {
                context.Actor.m_boDelFormMaped = true;
                context.Target.DeleteFromMap(
                    context.TargetX,
                    context.TargetY,
                    CellType.OS_MOVINGOBJECT,
                    context.Actor);
                context.Imported = false;
                context.Actor.m_boDelFormMaped = false;
                context.Actor.m_boAddToMaped = true;
                throw;
            }
        }

        public void DestroySource(CrossMapTransferRequest request)
        {
            if (!_source)
            {
                throw new InvalidOperationException("只有源分片可以销毁源状态。");
            }

            TransferContext context = Context;
            using CrossMapMutationAuthorization.Scope authorization =
                CrossMapMutationAuthorization.Enter(context.Actor);
            int removed = context.Source.DeleteFromMap(
                context.SourceX,
                context.SourceY,
                CellType.OS_MOVINGOBJECT,
                context.Actor);
            if (removed != 1)
            {
                throw new InvalidOperationException($"源分片销毁失败：DeleteFromMap 返回 {removed}。");
            }

            // DeleteFromMap 会把旧全局成员位切为“已删除”；目标导入已成功，提交时恢复为“已加入”。
            context.SourceRemoved = true;
            context.Actor.m_boDelFormMaped = false;
            context.Actor.m_boAddToMaped = true;
            context.Frozen = false;
            Volatile.Write(ref context.Actor.m_nCrossMapTransferFrozen, 0);
        }

        public void Unfreeze(CrossMapTransferRequest request)
        {
            TransferContext context = Context;
            context.Actor.m_boDelFormMaped = false;
            context.Actor.m_boAddToMaped = true;
            context.Frozen = false;
            Volatile.Write(ref context.Actor.m_nCrossMapTransferFrozen, 0);
        }

        public void RollbackImport(CrossMapTransferRequest request)
        {
            if (_source)
            {
                return;
            }

            TransferContext context = Context;
            if (!context.Imported)
            {
                return;
            }

            using CrossMapMutationAuthorization.Scope authorization =
                CrossMapMutationAuthorization.Enter(context.Actor);
            int removed = context.Target.DeleteFromMap(
                context.TargetX,
                context.TargetY,
                CellType.OS_MOVINGOBJECT,
                context.Actor);
            if (removed != 1)
            {
                throw new InvalidOperationException($"目标分片回滚失败：DeleteFromMap 返回 {removed}。");
            }

            context.Imported = false;
            context.TargetCounted = false;
        }
    }

    private readonly CrossMapTransferCoordinator _coordinator;
    private readonly ConcurrentDictionary<Guid, TransferContext> _contexts = new();
    private long _sequence;

    public ProductionCrossMapTransferService(MapShardWorkerPool workerPool)
    {
        _coordinator = new CrossMapTransferCoordinator(workerPool, this);
    }

    internal int ActiveContextCount => _contexts.Count;

    internal int RetainedExecutionCount => _coordinator.ExecutionCount;

    internal long LastSequence => Interlocked.Read(ref _sequence);

    public bool TryTransfer(
        TBaseObject actor,
        Envirnoment target,
        short targetX,
        short targetY,
        long sourceTick,
        Func<bool> validateRoute)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(validateRoute);
        Envirnoment source = actor.m_PEnvir
            ?? throw new InvalidOperationException("跨图对象没有源地图。");
        if (ReferenceEquals(source, target))
        {
            return false;
        }

        Guid transferId = Guid.NewGuid();
        var context = new TransferContext(
            actor,
            source,
            target,
            actor.m_nCurrX,
            actor.m_nCurrY,
            targetX,
            targetY,
            validateRoute);
        if (!_contexts.TryAdd(transferId, context))
        {
            throw new InvalidOperationException("无法注册跨图事务上下文。");
        }

        var sourceEndpoint = new Endpoint(this, transferId, true);
        var targetEndpoint = new Endpoint(this, transferId, false);
        long sequence = Interlocked.Increment(ref _sequence);
        var request = new CrossMapTransferRequest(
            transferId,
            Math.Max(0, sourceTick),
            sequence,
            new CrossMapEntityHandle(actor.ObjectId, 1),
            targetX,
            targetY);
        try
        {
            _coordinator.Execute(request, sourceEndpoint, targetEndpoint);
            return true;
        }
        catch
        {
            bool safelyRestored = ReferenceEquals(actor.m_PEnvir, source)
                                  && actor.m_nCurrX == context.SourceX
                                  && actor.m_nCurrY == context.SourceY
                                  && actor.m_boAddToMaped
                                  && !actor.m_boDelFormMaped
                                  && !context.Imported
                                  && !context.TargetCounted
                                  && !context.RouteSwitched
                                  && !context.SourceRemoved
                                  && ContainsMovingObject(
                                      source,
                                      context.SourceX,
                                      context.SourceY,
                                      actor)
                                  && Volatile.Read(ref actor.m_nCrossMapTransferFrozen) == 0;
            if (safelyRestored)
            {
                return false;
            }

            throw;
        }
        finally
        {
            _coordinator.Forget(transferId);
            _contexts.TryRemove(transferId, out _);
        }
    }

    public void SwitchRoute(
        CrossMapTransferRequest request,
        ICrossMapTransferEndpoint source,
        ICrossMapTransferEndpoint target)
    {
        TransferContext context = GetContext(request.TransferId);
        ClearVisibility(context.Actor);
        context.Actor.m_PEnvir = context.Target;
        context.Actor.m_sMapName = context.Target.sMapName;
        context.Actor.m_sMapFileName = context.Target.m_sMapFileName;
        context.Actor.m_nCurrX = context.TargetX;
        context.Actor.m_nCurrY = context.TargetY;
        context.RouteSwitched = true;
        if (!context.ValidateRoute())
        {
            throw new InvalidOperationException("目标地图坐标钩子拒绝跨图导入。");
        }
    }

    public void RollbackRoute(
        CrossMapTransferRequest request,
        ICrossMapTransferEndpoint source,
        ICrossMapTransferEndpoint target)
    {
        TransferContext context = GetContext(request.TransferId);
        if (context.SourceRemoved)
        {
            throw new InvalidOperationException("源销毁提交后不得回滚路由；生产端点必须保证销毁提交后不再抛出异常。");
        }

        context.Actor.m_PEnvir = context.Source;
        context.Actor.m_sMapName = context.Source.sMapName;
        context.Actor.m_sMapFileName = context.Source.m_sMapFileName;
        context.Actor.m_nCurrX = context.SourceX;
        context.Actor.m_nCurrY = context.SourceY;
        context.RouteSwitched = false;
    }

    private TransferContext GetContext(Guid transferId)
    {
        if (_contexts.TryGetValue(transferId, out TransferContext context))
        {
            return context;
        }

        throw new InvalidOperationException($"跨图事务上下文不存在：{transferId}。");
    }

    private static bool ContainsMovingObject(
        Envirnoment environment,
        short x,
        short y,
        TBaseObject actor)
    {
        var success = false;
        MapCellinfo cell = environment.GetMapCellInfo(x, y, ref success);
        if (!success || cell?.ObjList == null)
        {
            return false;
        }

        for (int index = 0; index < cell.ObjList.Count; index++)
        {
            CellObject entry = cell.ObjList[index];
            if (entry.CellType == CellType.OS_MOVINGOBJECT
                && ReferenceEquals(entry.CellObj, actor))
            {
                return true;
            }
        }

        return false;
    }

    private static void ClearVisibility(TBaseObject actor)
    {
        actor.m_VisibleHumanList?.Clear();
        if (actor.m_VisibleItems != null)
        {
            for (int index = 0; index < actor.m_VisibleItems.Count; index++)
            {
                actor.m_VisibleItems[index] = null;
            }

            actor.m_VisibleItems.Clear();
        }

        if (actor.m_VisibleActors != null)
        {
            for (int index = 0; index < actor.m_VisibleActors.Count; index++)
            {
                actor.m_VisibleActors[index] = null;
            }

            actor.m_VisibleActors.Clear();
        }

        actor.m_VisibleEvents?.Clear();
    }
}
