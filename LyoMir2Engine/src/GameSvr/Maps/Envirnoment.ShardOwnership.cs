using System.Runtime.CompilerServices;
using GameSvr.Simulation;

namespace GameSvr;

public partial class Envirnoment
{
    private int _mapShardWriteOwnerThreadId;
    private int _mapShardWriteDepth;
    private long _mapShardWriteSourceTick;
    private int _mapShardWriteWorkerIndex = -1;

    internal bool IsCurrentMapShardWriter
    {
        get
        {
            int ownerThreadId = Volatile.Read(ref _mapShardWriteOwnerThreadId);
            return ownerThreadId != 0 && ownerThreadId == Environment.CurrentManagedThreadId;
        }
    }

    internal MapShardWriteScope EnterMapShardWrite(MapShardTickContext context)
    {
        int currentThreadId = Environment.CurrentManagedThreadId;
        int ownerThreadId = Interlocked.CompareExchange(
            ref _mapShardWriteOwnerThreadId,
            currentThreadId,
            0);
        if (ownerThreadId != 0 && ownerThreadId != currentThreadId)
        {
            ReportMapShardWriteViolation("EnterMapShardWrite", currentThreadId, ownerThreadId);
        }

        if (ownerThreadId == 0)
        {
            Volatile.Write(ref _mapShardWriteSourceTick, context.SourceTick);
            Volatile.Write(ref _mapShardWriteWorkerIndex, context.WorkerIndex);
            Volatile.Write(ref _mapShardWriteDepth, 1);
            GameServerMetrics.MapShardWriteLeaseAcquired(context.ShardId);
        }
        else
        {
            _mapShardWriteDepth = checked(_mapShardWriteDepth + 1);
        }

        return new MapShardWriteScope(this, currentThreadId);
    }

    internal void AssertMapShardWriteAccess([CallerMemberName] string operation = null)
    {
        int ownerThreadId = Volatile.Read(ref _mapShardWriteOwnerThreadId);
        int currentThreadId = Environment.CurrentManagedThreadId;
        if (ownerThreadId == 0 || ownerThreadId == currentThreadId)
        {
            return;
        }

        ReportMapShardWriteViolation(operation, currentThreadId, ownerThreadId);
    }

    private void ExitMapShardWrite(int leaseThreadId)
    {
        int currentThreadId = Environment.CurrentManagedThreadId;
        int ownerThreadId = Volatile.Read(ref _mapShardWriteOwnerThreadId);
        if (leaseThreadId != currentThreadId || ownerThreadId != currentThreadId)
        {
            ReportMapShardWriteViolation("ExitMapShardWrite", currentThreadId, ownerThreadId);
        }

        int depth = _mapShardWriteDepth - 1;
        if (depth < 0)
        {
            ReportMapShardWriteViolation("ExitMapShardWriteDepth", currentThreadId, ownerThreadId);
        }
        _mapShardWriteDepth = depth;
        if (depth != 0)
        {
            return;
        }

        Volatile.Write(ref _mapShardWriteSourceTick, 0);
        Volatile.Write(ref _mapShardWriteWorkerIndex, -1);
        Volatile.Write(ref _mapShardWriteOwnerThreadId, 0);
    }

    private void ReportMapShardWriteViolation(string operation, int currentThreadId, int ownerThreadId)
    {
        MapShardDescriptor descriptor = GetOrCreateMapShardDescriptor();
        GameServerMetrics.MapShardWriteOwnershipViolated(descriptor.ShardId, operation ?? string.Empty);
        throw new InvalidOperationException(
            $"地图分片写所有权冲突：shard={descriptor.ShardId}, operation={operation}, " +
            $"currentThread={currentThreadId}, ownerThread={ownerThreadId}, " +
            $"worker={Volatile.Read(ref _mapShardWriteWorkerIndex)}, " +
            $"sourceTick={Volatile.Read(ref _mapShardWriteSourceTick)}。");
    }

    internal readonly struct MapShardWriteScope : IDisposable
    {
        private readonly Envirnoment _owner;
        private readonly int _leaseThreadId;

        public MapShardWriteScope(Envirnoment owner, int leaseThreadId)
        {
            _owner = owner;
            _leaseThreadId = leaseThreadId;
        }

        public void Dispose()
        {
            _owner?.ExitMapShardWrite(_leaseThreadId);
        }
    }
}
