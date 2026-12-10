using System.Buffers;
using System.Buffers.Binary;
using System.Collections;
using System.Runtime.InteropServices;
using SystemModule;
using SystemModule.Common;
using SystemModule.Packages;

namespace GameSvr.Simulation;

internal sealed class SharedWorldOutputPayload
{
    private readonly byte[] _body;

    public SharedWorldOutputPayload(ushort messageType, byte[] body)
        : this(messageType, ReadSubjectId(body), body)
    {
    }

    public SharedWorldOutputPayload(ushort messageType, int subjectId, byte[] body)
    {
        ArgumentNullException.ThrowIfNull(body);
        if (body.Length < ClientPacket.PackSize)
        {
            throw new ArgumentException("客户端负载必须包含完整的 ClientPacket。", nameof(body));
        }
        if (BinaryPrimitives.ReadInt32LittleEndian(body) != subjectId)
        {
            throw new ArgumentException("客户端负载主体与显式主体不一致。", nameof(subjectId));
        }

        MessageType = messageType;
        SubjectId = subjectId;
        _body = body;
    }

    public ushort MessageType { get; }

    public int SubjectId { get; }

    public ReadOnlyMemory<byte> Body => _body;

    internal ArraySegment<byte> BodySegment => new(_body, 0, _body.Length);

    private static int ReadSubjectId(byte[] body)
    {
        ArgumentNullException.ThrowIfNull(body);
        if (body.Length < ClientPacket.PackSize)
        {
            throw new ArgumentException("客户端负载必须包含完整的 ClientPacket。", nameof(body));
        }

        return BinaryPrimitives.ReadInt32LittleEndian(body);
    }
}

internal readonly record struct WorldClientOutput(
    int Socket,
    ushort SocketIndex,
    SharedWorldOutputPayload Payload)
{
    public int WireLength => PacketHeader.PacketSize + Payload.Body.Length;
}

/// <summary>
/// 一个长度前缀/header 租约加多个共享只读正文段。所有权转移到 SendQueue，发送结束后统一释放。
/// </summary>
internal sealed class SharedGateSendBatch : IList<ArraySegment<byte>>, IDisposable
{
    internal const int MaximumSocketSegments = 16;

    private readonly ArrayPool<byte> _metadataPool;
    private readonly ArrayPool<WorldClientOutput> _outputPool;
    private readonly int _metadataLength;
    private readonly int _outputCount;
    private readonly int _segmentCount;
    private readonly int _prefixedLength;
    private byte[] _metadata;
    private WorldClientOutput[] _outputs;
    private int _segmentIndex;
    private int _segmentOffset;
    private int _sendLength;
    private int _remainingLength;
    private int _disposed;

    private SharedGateSendBatch(
        byte[] metadata,
        int metadataLength,
        WorldClientOutput[] outputs,
        int outputCount,
        int prefixedLength,
        ArrayPool<byte> metadataPool,
        ArrayPool<WorldClientOutput> outputPool)
    {
        _metadata = metadata;
        _metadataLength = metadataLength;
        _outputs = outputs;
        _outputCount = outputCount;
        _segmentCount = checked(outputCount * 2);
        _prefixedLength = prefixedLength;
        _sendLength = prefixedLength;
        _remainingLength = prefixedLength;
        _metadataPool = metadataPool;
        _outputPool = outputPool;
    }

    public int Count
    {
        get
        {
            ThrowIfDisposed();
            return Math.Min(MaximumSocketSegments, _segmentCount - _segmentIndex);
        }
    }

    public bool IsReadOnly => true;

    public ArraySegment<byte> this[int index]
    {
        get
        {
            ThrowIfDisposed();
            int count = Math.Min(MaximumSocketSegments, _segmentCount - _segmentIndex);
            if ((uint)index >= (uint)count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            ArraySegment<byte> segment = GetSegment(_segmentIndex + index);
            if (index == 0 && _segmentOffset != 0)
            {
                return new ArraySegment<byte>(
                    segment.Array,
                    segment.Offset + _segmentOffset,
                    segment.Count - _segmentOffset);
            }
            return segment;
        }
        set => throw new NotSupportedException();
    }

    internal int OutputCount => _outputCount;

    internal int SendLength => _sendLength;

    internal int RemainingLength
    {
        get
        {
            ThrowIfDisposed();
            return _remainingLength;
        }
    }

    internal static SharedGateSendBatch Create(
        ReadOnlySpan<WorldClientOutput> outputs,
        ArrayPool<byte> metadataPool,
        ArrayPool<WorldClientOutput> outputPool)
    {
        if (outputs.IsEmpty || outputs.Length > WorldOutputBatcher.MaximumBatchMessages)
        {
            throw new ArgumentOutOfRangeException(nameof(outputs));
        }
        ArgumentNullException.ThrowIfNull(metadataPool);
        ArgumentNullException.ThrowIfNull(outputPool);

        int metadataLength = checked(sizeof(int) + outputs.Length * PacketHeader.PacketSize);
        int prefixedLength = metadataLength;
        for (int index = 0; index < outputs.Length; index++)
        {
            ArgumentNullException.ThrowIfNull(outputs[index].Payload);
            prefixedLength = checked(prefixedLength + outputs[index].Payload.Body.Length);
        }
        if (prefixedLength > WorldOutputBatcher.MaximumBatchBytes)
        {
            throw new ArgumentOutOfRangeException(nameof(outputs));
        }

        WorldClientOutput[] outputLease = outputPool.Rent(outputs.Length);
        byte[] metadataLease = null;
        try
        {
            outputs.CopyTo(outputLease);
            metadataLease = PooledByteBuffer.Rent(
                metadataPool,
                metadataLength,
                checked(sizeof(int) + WorldOutputBatcher.MaximumBatchMessages * PacketHeader.PacketSize),
                nameof(outputs));
            WriteMetadata(metadataLease.AsSpan(0, metadataLength), outputs, prefixedLength);
            return new SharedGateSendBatch(
                metadataLease,
                metadataLength,
                outputLease,
                outputs.Length,
                prefixedLength,
                metadataPool,
                outputPool);
        }
        catch
        {
            if (metadataLease != null)
            {
                PooledByteBuffer.ClearAndReturn(metadataPool, metadataLease, metadataLength);
            }
            Array.Clear(outputLease, 0, outputs.Length);
            outputPool.Return(outputLease, clearArray: false);
            throw;
        }
    }

    internal static SharedGateSendBatch Create(
        WorldClientOutput output,
        ArrayPool<byte> metadataPool,
        ArrayPool<WorldClientOutput> outputPool)
    {
        return Create(
            MemoryMarshal.CreateReadOnlySpan(ref output, 1),
            metadataPool,
            outputPool);
    }

    internal void DisableLengthPrefix()
    {
        ThrowIfDisposed();
        if (_segmentIndex != 0 || _segmentOffset != 0 || _remainingLength != _prefixedLength)
        {
            throw new InvalidOperationException("发送开始后不能切换内部 framing。");
        }

        _segmentOffset = sizeof(int);
        _sendLength -= sizeof(int);
        _remainingLength -= sizeof(int);
    }

    internal void Advance(int sentBytes)
    {
        ThrowIfDisposed();
        if (sentBytes <= 0 || sentBytes > _remainingLength)
        {
            throw new ArgumentOutOfRangeException(nameof(sentBytes));
        }

        int remaining = sentBytes;
        while (remaining > 0)
        {
            ArraySegment<byte> segment = GetSegment(_segmentIndex);
            int available = segment.Count - _segmentOffset;
            if (remaining < available)
            {
                _segmentOffset += remaining;
                remaining = 0;
            }
            else
            {
                remaining -= available;
                _segmentIndex++;
                _segmentOffset = 0;
            }
        }
        _remainingLength -= sentBytes;
    }

    internal void CopyTo(Span<byte> destination)
    {
        ThrowIfDisposed();
        if (destination.Length < _remainingLength)
        {
            throw new ArgumentException("目标缓冲区长度不足。", nameof(destination));
        }

        int offset = 0;
        for (int absoluteIndex = _segmentIndex; absoluteIndex < _segmentCount; absoluteIndex++)
        {
            ArraySegment<byte> segment = GetSegment(absoluteIndex);
            if (absoluteIndex == _segmentIndex && _segmentOffset != 0)
            {
                segment = new ArraySegment<byte>(
                    segment.Array,
                    segment.Offset + _segmentOffset,
                    segment.Count - _segmentOffset);
            }
            segment.AsSpan().CopyTo(destination[offset..]);
            offset += segment.Count;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        byte[] metadata = Interlocked.Exchange(ref _metadata, null);
        WorldClientOutput[] outputs = Interlocked.Exchange(ref _outputs, null);
        if (metadata != null)
        {
            PooledByteBuffer.ClearAndReturn(_metadataPool, metadata, _metadataLength);
        }
        if (outputs != null)
        {
            Array.Clear(outputs, 0, _outputCount);
            _outputPool.Return(outputs, clearArray: false);
        }
    }

    public IEnumerator<ArraySegment<byte>> GetEnumerator()
    {
        for (int index = 0; index < Count; index++)
        {
            yield return this[index];
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public int IndexOf(ArraySegment<byte> item) => throw new NotSupportedException();

    public bool Contains(ArraySegment<byte> item) => throw new NotSupportedException();

    public void CopyTo(ArraySegment<byte>[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);
        if (arrayIndex < 0 || array.Length - arrayIndex < Count)
        {
            throw new ArgumentOutOfRangeException(nameof(arrayIndex));
        }
        for (int index = 0; index < Count; index++)
        {
            array[arrayIndex + index] = this[index];
        }
    }

    public void Add(ArraySegment<byte> item) => throw new NotSupportedException();

    public void Insert(int index, ArraySegment<byte> item) => throw new NotSupportedException();

    public bool Remove(ArraySegment<byte> item) => throw new NotSupportedException();

    public void RemoveAt(int index) => throw new NotSupportedException();

    public void Clear() => throw new NotSupportedException();

    private static void WriteMetadata(
        Span<byte> destination,
        ReadOnlySpan<WorldClientOutput> outputs,
        int prefixedLength)
    {
        BinaryPrimitives.WriteInt32LittleEndian(destination, prefixedLength - sizeof(int));
        for (int index = 0; index < outputs.Length; index++)
        {
            WorldClientOutput output = outputs[index];
            Span<byte> header = destination.Slice(
                sizeof(int) + index * PacketHeader.PacketSize,
                PacketHeader.PacketSize);
            BinaryPrimitives.WriteUInt32LittleEndian(header, Grobal2.RUNGATECODE);
            BinaryPrimitives.WriteInt32LittleEndian(header[4..], output.Socket);
            BinaryPrimitives.WriteUInt16LittleEndian(header[8..], output.SocketIndex);
            BinaryPrimitives.WriteUInt16LittleEndian(header[10..], Grobal2.GM_DATA);
            BinaryPrimitives.WriteInt32LittleEndian(header[12..], 0);
            BinaryPrimitives.WriteInt32LittleEndian(header[16..], output.Payload.Body.Length);
        }
    }

    private ArraySegment<byte> GetSegment(int absoluteIndex)
    {
        int outputIndex = absoluteIndex >> 1;
        if ((absoluteIndex & 1) != 0)
        {
            return _outputs[outputIndex].Payload.BodySegment;
        }

        int metadataOffset = outputIndex == 0
            ? 0
            : sizeof(int) + outputIndex * PacketHeader.PacketSize;
        int metadataCount = outputIndex == 0
            ? sizeof(int) + PacketHeader.PacketSize
            : PacketHeader.PacketSize;
        return new ArraySegment<byte>(_metadata, metadataOffset, metadataCount);
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
    }
}

internal readonly record struct BroadcastPayloadCacheSnapshot(
    long Tick,
    int Count,
    long Serialized,
    long Reused,
    long Rejected);

internal sealed class TickBroadcastPayloadCache
{
    internal const int DefaultCapacity = 4096;

    private readonly object _sync = new();
    private readonly Dictionary<BroadcastPayloadKey, SharedWorldOutputPayload> _payloads;
    private readonly int _capacity;
    private long _tick = long.MinValue;
    private long _serialized;
    private long _reused;
    private long _rejected;

    public TickBroadcastPayloadCache(int capacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity));
        }

        _capacity = capacity;
        _payloads = new Dictionary<BroadcastPayloadKey, SharedWorldOutputPayload>(capacity);
    }

    public SharedWorldOutputPayload GetOrCreate(
        long tick,
        ClientPacket packet,
        string message,
        out bool reused)
    {
        ArgumentNullException.ThrowIfNull(packet);
        message ??= string.Empty;
        var key = new BroadcastPayloadKey(
            packet.Recog,
            packet.Ident,
            packet.Param,
            packet.Tag,
            packet.Series,
            message);

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 56, "GameSvr/Simulation/BroadcastOutputPipeline.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_tick != tick)
                {
                    if (tick < _tick)
                    {
                        SharedWorldOutputPayload stale = Serialize(key);
                        reused = false;
                        _serialized++;
                        GameServerMetrics.BroadcastPayloadSerialized(stale.Body.Length);
                        return stale;
                    }

                    _payloads.Clear();
                    _tick = tick;
                }

                if (_payloads.TryGetValue(key, out var existing))
                {
                    reused = true;
                    _reused++;
                    GameServerMetrics.BroadcastPayloadReused(existing.Body.Length);
                    return existing;
                }

                var created = Serialize(key);
                reused = false;
                _serialized++;
                GameServerMetrics.BroadcastPayloadSerialized(created.Body.Length);
                if (_payloads.Count < _capacity)
                {
                    _payloads.Add(key, created);
                }
                else
                {
                    _rejected++;
                    GameServerMetrics.BroadcastPayloadCacheRejected();
                }

                return created;
            }
        }
    }

    public BroadcastPayloadCacheSnapshot Snapshot()
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 56, "GameSvr/Simulation/BroadcastOutputPipeline.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                return new BroadcastPayloadCacheSnapshot(
                    _tick,
                    _payloads.Count,
                    _serialized,
                    _reused,
                    _rejected);
            }
        }
    }

    public static int CapacityFromEnvironment()
    {
        const int minimum = 64;
        const int maximum = 65_536;
        return int.TryParse(Environment.GetEnvironmentVariable("LYOMIR2_BROADCAST_PAYLOAD_CACHE"), out int value)
            && value >= minimum
            && value <= maximum
                ? value
                : DefaultCapacity;
    }

    private static SharedWorldOutputPayload Serialize(BroadcastPayloadKey key)
    {
        byte[] messageBytes = string.IsNullOrEmpty(key.Message)
            ? Array.Empty<byte>()
            : HUtil32.GetBytes(key.Message);
        var body = new byte[ClientPacket.PackSize + messageBytes.Length];
        var destination = body.AsSpan();
        BinaryPrimitives.WriteInt32LittleEndian(destination, key.Recog);
        BinaryPrimitives.WriteUInt16LittleEndian(destination[4..], key.Ident);
        BinaryPrimitives.WriteUInt16LittleEndian(destination[6..], key.Param);
        BinaryPrimitives.WriteUInt16LittleEndian(destination[8..], key.Tag);
        BinaryPrimitives.WriteUInt16LittleEndian(destination[10..], key.Series);
        messageBytes.CopyTo(destination[ClientPacket.PackSize..]);
        return new SharedWorldOutputPayload(key.Ident, key.Recog, body);
    }

    private readonly record struct BroadcastPayloadKey(
        int Recog,
        ushort Ident,
        ushort Param,
        ushort Tag,
        ushort Series,
        string Message);
}

internal sealed class WorldOutputBatcher : IDisposable
{
    internal const int DefaultMaxBatchBytes = 64 * 1024;
    internal const int DefaultMaxBatchMessages = 256;
    internal const int MinimumBatchBytes = 512;
    internal const int MaximumBatchBytes = 1024 * 1024;
    internal const int MinimumBatchMessages = 2;
    internal const int MaximumBatchMessages = 4096;

    private readonly ArrayPool<byte> _pool;
    private readonly ArrayPool<WorldClientOutput> _outputPool;
    private readonly Dictionary<int, PendingGateBatch> _pendingByGate = new();
    private int _maxBatchBytes;
    private int _maxBatchMessages;
    private readonly Action<WorldOutputCommand> _drainExecutor;
    private Action<int, ReadOnlyMemory<byte>> _activeExecute;
    private Func<int, SharedGateSendBatch, bool> _activeSharedExecute;
    private int _disposed;

    public WorldOutputBatcher(
        int maxBatchBytes,
        int maxBatchMessages,
        ArrayPool<byte> pool = null,
        ArrayPool<WorldClientOutput> outputPool = null)
    {
        ValidateLimits(maxBatchBytes, maxBatchMessages);

        _maxBatchBytes = maxBatchBytes;
        _maxBatchMessages = maxBatchMessages;
        _pool = pool ?? ArrayPool<byte>.Shared;
        _outputPool = outputPool ?? ArrayPool<WorldClientOutput>.Shared;
        _drainExecutor = AcceptQueuedOutput;
    }

    public int Drain(
        WorldCommandBuffer commandBuffer,
        int maxCommands,
        Action<int, ReadOnlyMemory<byte>> execute,
        Func<int, SharedGateSendBatch, bool> executeShared)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        ArgumentNullException.ThrowIfNull(commandBuffer);
        ArgumentNullException.ThrowIfNull(execute);
        ArgumentNullException.ThrowIfNull(executeShared);

        if (_activeExecute != null || _activeSharedExecute != null)
        {
            throw new InvalidOperationException("广播输出批处理器不支持重入 Drain。");
        }

        _activeExecute = execute;
        _activeSharedExecute = executeShared;
        try
        {
            int processed = commandBuffer.DrainOutputs(maxCommands, _drainExecutor);
            FlushAll();
            return processed;
        }
        finally
        {
            _activeExecute = null;
            _activeSharedExecute = null;
        }
    }

    internal void UpdateLimits(int maxBatchBytes, int maxBatchMessages)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        ValidateLimits(maxBatchBytes, maxBatchMessages);
        if (_activeExecute != null || _activeSharedExecute != null)
        {
            throw new InvalidOperationException("广播输出批处理器不能在 Drain 期间调整上限。");
        }

        foreach (PendingGateBatch pending in _pendingByGate.Values)
        {
            if (pending.Count != 0)
            {
                throw new InvalidOperationException("广播输出批处理器存在尚未刷新的批次，不能调整上限。");
            }
        }

        if (_maxBatchBytes == maxBatchBytes && _maxBatchMessages == maxBatchMessages)
        {
            return;
        }

        foreach (PendingGateBatch pending in _pendingByGate.Values)
        {
            pending.Reset();
        }

        _maxBatchBytes = maxBatchBytes;
        _maxBatchMessages = maxBatchMessages;
    }

    public void ExecuteSingle(
        int gateIndex,
        WorldClientOutput output,
        Func<int, SharedGateSendBatch, bool> executeShared)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        ArgumentNullException.ThrowIfNull(executeShared);
        SharedGateSendBatch batch = SharedGateSendBatch.Create(output, _pool, _outputPool);
        bool transferred = false;
        try
        {
            transferred = executeShared(gateIndex, batch);
            GameServerMetrics.BroadcastBatchFlushed(1, batch.SendLength);
        }
        finally
        {
            if (!transferred)
            {
                batch.Dispose();
            }
        }
    }

    public static int MaxBatchBytesFromEnvironment()
    {
        return int.TryParse(Environment.GetEnvironmentVariable("LYOMIR2_BROADCAST_MAX_BATCH_BYTES"), out int value)
            && value >= MinimumBatchBytes
            && value <= MaximumBatchBytes
                ? value
                : DefaultMaxBatchBytes;
    }

    public static int MaxBatchMessagesFromEnvironment()
    {
        return int.TryParse(Environment.GetEnvironmentVariable("LYOMIR2_BROADCAST_MAX_BATCH_MESSAGES"), out int value)
            && value >= MinimumBatchMessages
            && value <= MaximumBatchMessages
                ? value
                : DefaultMaxBatchMessages;
    }

    private static void ValidateLimits(int maxBatchBytes, int maxBatchMessages)
    {
        if (maxBatchBytes is < MinimumBatchBytes or > MaximumBatchBytes)
        {
            throw new ArgumentOutOfRangeException(nameof(maxBatchBytes));
        }

        if (maxBatchMessages is < MinimumBatchMessages or > MaximumBatchMessages)
        {
            throw new ArgumentOutOfRangeException(nameof(maxBatchMessages));
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        foreach (PendingGateBatch pending in _pendingByGate.Values)
        {
            pending.Reset();
        }
        _pendingByGate.Clear();
    }

    private void AcceptQueuedOutput(WorldOutputCommand command)
    {
        Action<int, ReadOnlyMemory<byte>> execute = _activeExecute;
        Func<int, SharedGateSendBatch, bool> executeShared = _activeSharedExecute;
        if (execute == null || executeShared == null)
        {
            throw new InvalidOperationException("广播输出批处理器缺少活动输出委托。");
        }

        Accept(command, execute, executeShared);
    }

    private void Accept(
        WorldOutputCommand command,
        Action<int, ReadOnlyMemory<byte>> execute,
        Func<int, SharedGateSendBatch, bool> executeShared)
    {
        if (!command.IsClientOutput)
        {
            FlushGate(command.GateIndex, executeShared);
            execute(command.GateIndex, command.Buffer);
            return;
        }

        WorldClientOutput output = command.ClientOutput;
        int required = output.WireLength;
        if (required + sizeof(int) > _maxBatchBytes)
        {
            FlushGate(command.GateIndex, executeShared);
            ExecuteSingle(command.GateIndex, output, executeShared);
            return;
        }

        if (!_pendingByGate.TryGetValue(command.GateIndex, out PendingGateBatch pending))
        {
            pending = new PendingGateBatch();
            _pendingByGate.Add(command.GateIndex, pending);
        }

        if (pending.Count > 0
            && (pending.Tick != command.ProducedAtTick
                || pending.MessageType != output.Payload.MessageType
                || pending.Count >= _maxBatchMessages
                || pending.Length + required > _maxBatchBytes))
        {
            Flush(command.GateIndex, pending, executeShared);
        }

        pending.Tick = command.ProducedAtTick;
        pending.MessageType = output.Payload.MessageType;
        pending.Outputs.Add(output);
        pending.Length += required;
    }

    private void FlushAll()
    {
        Func<int, SharedGateSendBatch, bool> executeShared = _activeSharedExecute
            ?? throw new InvalidOperationException("广播输出批处理器缺少共享输出委托。");
        foreach (KeyValuePair<int, PendingGateBatch> pair in _pendingByGate)
        {
            Flush(pair.Key, pair.Value, executeShared);
        }
    }

    private void FlushGate(
        int gateIndex,
        Func<int, SharedGateSendBatch, bool> executeShared)
    {
        if (_pendingByGate.TryGetValue(gateIndex, out PendingGateBatch pending))
        {
            Flush(gateIndex, pending, executeShared);
        }
    }

    private void Flush(
        int gateIndex,
        PendingGateBatch pending,
        Func<int, SharedGateSendBatch, bool> executeShared)
    {
        if (pending.Count == 0)
        {
            return;
        }

        int count = pending.Count;
        int length = pending.Length;
        SharedGateSendBatch batch = SharedGateSendBatch.Create(
            CollectionsMarshal.AsSpan(pending.Outputs),
            _pool,
            _outputPool);
        pending.Clear();
        bool transferred = false;
        try
        {
            transferred = executeShared(gateIndex, batch);
            GameServerMetrics.BroadcastBatchFlushed(count, length);
        }
        finally
        {
            if (!transferred)
            {
                batch.Dispose();
            }
        }
    }

    private sealed class PendingGateBatch
    {
        public readonly List<WorldClientOutput> Outputs = new();
        public int Length = sizeof(int);
        public int Count => Outputs.Count;
        public long Tick;
        public ushort MessageType;

        public void Clear()
        {
            Outputs.Clear();
            Length = sizeof(int);
            Tick = 0;
            MessageType = 0;
        }

        public void Reset() => Clear();
    }
}

internal static class BroadcastOutputFeature
{
    public static bool IsEnabled
    {
        get
        {
            string value = Environment.GetEnvironmentVariable("LYOMIR2_BROADCAST_BATCHING");
            return !string.Equals(value, "0", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase);
        }
    }
}
