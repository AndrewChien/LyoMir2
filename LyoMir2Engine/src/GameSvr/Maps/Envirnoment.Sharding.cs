using GameSvr.Simulation;

namespace GameSvr;

public partial class Envirnoment
{
    private sealed class MapShardDescriptorHolder
    {
        public MapShardDescriptorHolder(MapShardDescriptor value)
        {
            Value = value;
        }

        public MapShardDescriptor Value { get; }
    }

    private MapShardDescriptorHolder _mapShardDescriptor;
    private long _shardInstanceId;

    public long ShardInstanceId
    {
        get => Interlocked.Read(ref _shardInstanceId);
        internal set
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            if (Volatile.Read(ref _mapShardDescriptor) != null
                && value != Interlocked.Read(ref _shardInstanceId))
            {
                throw new InvalidOperationException("地图分片描述符发布后不能修改实例 ID。");
            }
            Interlocked.Exchange(ref _shardInstanceId, value);
        }
    }

    internal MapShardDescriptor GetOrCreateMapShardDescriptor()
    {
        MapShardDescriptorHolder holder = Volatile.Read(ref _mapShardDescriptor);
        if (holder != null)
        {
            return holder.Value;
        }

        var created = new MapShardDescriptorHolder(MapShardPartitionPolicy.CreateDescriptor(this));
        holder = Interlocked.CompareExchange(ref _mapShardDescriptor, created, null) ?? created;
        return holder.Value;
    }
}