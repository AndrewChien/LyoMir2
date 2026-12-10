using System.Buffers;
using System.Threading.Channels;
using GameSvr.Simulation;
using SystemModule.Common;
using GameSvr.Transport;
using SystemModule.Packages;

namespace GameSvr;

internal readonly record struct GameGateReceiveQueueOptions(int Capacity, long MaximumQueuedBytes)
{
    internal const string CapacityEnvironmentVariable = "LYOMIR2_GAMESVR_RECEIVE_CAPACITY";
    internal const string MaximumQueuedBytesEnvironmentVariable = "LYOMIR2_GAMESVR_RECEIVE_BYTES";
    internal const int MaximumCapacity = 65_536;
    internal const long MaximumBytes = 1024L * 1024 * 1024;

    internal static GameGateReceiveQueueOptions FromEnvironment() => Parse(
        Environment.GetEnvironmentVariable(CapacityEnvironmentVariable),
        Environment.GetEnvironmentVariable(MaximumQueuedBytesEnvironmentVariable));

    internal static GameGateReceiveQueueOptions Parse(string capacity, string maximumQueuedBytes)
    {
        int parsedCapacity = int.TryParse(capacity, out int capacityValue)
            && capacityValue is > 0 and <= MaximumCapacity
                ? capacityValue
                : GameGateReceiveQueue<object>.DefaultCapacity;
        long parsedBytes = long.TryParse(maximumQueuedBytes, out long bytesValue)
            && bytesValue is > 0 and <= MaximumBytes
                ? bytesValue
                : GameGateReceiveQueue<object>.DefaultMaximumQueuedBytes;
        return new GameGateReceiveQueueOptions(parsedCapacity, parsedBytes);
    }
}

internal delegate void GameGateReceiveHandler<TTarget>(TTarget target, ReadOnlySpan<byte> data)
    where TTarget : class;

internal sealed class GameGateReceiveQueue<TTarget>
    where TTarget : class
{
    internal const int DefaultCapacity = 4096;
    internal const int MaximumChunkBytes =
        InternalGatewayFrameCodec.LengthPrefixSize
        + InternalGatewayFrameCodec.MaximumPayloadLength;
    internal const long DefaultMaximumQueuedBytes = 64L * 1024 * 1024;

    private readonly Channel<ReceiveLease> _queue;
    private readonly ArrayPool<byte> _bufferPool;
    private readonly GameGateReceiveHandler<TTarget> _receiveHandler;
    private readonly Action<TTarget, string> _disconnectHandler;
    private readonly long _maximumQueuedBytes;
    private int _stopRequested;
    private int _pendingCount;
    private long _pendingBytes;
    private long _rentCount;
    private long _returnCount;

    internal GameGateReceiveQueue(
        GameGateReceiveHandler<TTarget> receiveHandler,
        Action<TTarget, string> disconnectHandler,
        int capacity = DefaultCapacity,
        ArrayPool<byte> bufferPool = null,
        long maximumQueuedBytes = DefaultMaximumQueuedBytes)
    {
        ArgumentNullException.ThrowIfNull(receiveHandler);
        ArgumentNullException.ThrowIfNull(disconnectHandler);
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity));
        }
        if (maximumQueuedBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumQueuedBytes));
        }

        _bufferPool = bufferPool ?? ArrayPool<byte>.Shared;
        _receiveHandler = receiveHandler;
        _disconnectHandler = disconnectHandler;
        _maximumQueuedBytes = maximumQueuedBytes;
        _queue = Channel.CreateBounded<ReceiveLease>(new BoundedChannelOptions(capacity)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.Wait,
            AllowSynchronousContinuations = false
        });
    }

    internal int PendingCount => Volatile.Read(ref _pendingCount);

    internal long PendingBytes => Interlocked.Read(ref _pendingBytes);

    internal long MaximumQueuedBytesForValidation => _maximumQueuedBytes;

    internal long RentCount => Interlocked.Read(ref _rentCount);

    internal long ReturnCount => Interlocked.Read(ref _returnCount);

    internal bool TryEnqueue(TTarget target, ReadOnlySpan<byte> data)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (data.IsEmpty || data.Length > MaximumChunkBytes || Volatile.Read(ref _stopRequested) != 0)
        {
            GameServerMetrics.NetworkMessageRejected(data.Length);
            return false;
        }
        if (!TryReserveQueuedBytes(data.Length))
        {
            GameServerMetrics.NetworkMessageRejected(data.Length);
            return false;
        }

        byte[] buffer = null;
        try
        {
            buffer = PooledByteBuffer.Rent(
                _bufferPool,
                data.Length,
                MaximumChunkBytes,
                nameof(data));
            Interlocked.Increment(ref _rentCount);
            GameServerMetrics.NetworkReceiveLeaseRented();
            data.CopyTo(buffer);
        }
        catch (Exception exception) when (exception is not StackOverflowException)
        {
            if (buffer != null)
            {
                ReturnUnqueued(buffer, data.Length);
            }
            ReleaseReservedBytes(data.Length);
            GameServerMetrics.NetworkMessageRejected(data.Length);
            return false;
        }

        var lease = new ReceiveLease(this, target, buffer, data.Length);
        Interlocked.Increment(ref _pendingCount);
        if (!_queue.Writer.TryWrite(lease))
        {
            lease.Dispose();
            GameServerMetrics.NetworkMessageRejected(data.Length);
            return false;
        }

        GameServerMetrics.NetworkMessageReceived(PendingCount);
        GameServerMetrics.NetworkReceiveQueueBytesChanged(PendingBytes);
        return true;
    }

    internal async Task ProcessAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (await _queue.Reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false))
            {
                while (_queue.Reader.TryRead(out ReceiveLease lease))
                {
                    Process(lease);
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            Stop();
            while (_queue.Reader.TryRead(out ReceiveLease lease))
            {
                lease.Dispose();
            }

            GameServerMetrics.NetworkReceiveQueueDepthChanged(0);
            GameServerMetrics.NetworkReceiveQueueBytesChanged(0);
        }
    }

    internal bool ProcessOneForValidation()
    {
        if (!_queue.Reader.TryRead(out ReceiveLease lease))
        {
            return false;
        }

        Process(lease);
        return true;
    }

    internal void Stop()
    {
        if (Interlocked.Exchange(ref _stopRequested, 1) == 0)
        {
            _queue.Writer.TryComplete();
        }
    }

    private void Process(ReceiveLease lease)
    {
        try
        {
            _receiveHandler(lease.Target, lease.Memory.Span);
        }
        catch (Exception exception) when (exception is not StackOverflowException)
        {
            GameServerMetrics.NetworkReceiveDispatchFailed();
            try
            {
                _disconnectHandler(lease.Target, "receive-dispatch-fault");
            }
            catch (Exception disconnectException) when (disconnectException is not StackOverflowException)
            {
                GameServerMetrics.NetworkReceiveDisconnectFailed();
            }
        }
        finally
        {
            lease.Dispose();
        }
    }

    private void Release(byte[] buffer, int length)
    {
        PooledByteBuffer.ClearAndReturn(_bufferPool, buffer, length);
        Interlocked.Increment(ref _returnCount);
        int pendingCount = Interlocked.Decrement(ref _pendingCount);
        long pendingBytes = Interlocked.Add(ref _pendingBytes, -length);
        GameServerMetrics.NetworkReceiveLeaseReturned();
        GameServerMetrics.NetworkReceiveQueueDepthChanged(Math.Max(0, pendingCount));
        GameServerMetrics.NetworkReceiveQueueBytesChanged(Math.Max(0, pendingBytes));
    }

    private void ReturnUnqueued(byte[] buffer, int length)
    {
        PooledByteBuffer.ClearAndReturn(_bufferPool, buffer, length);
        Interlocked.Increment(ref _returnCount);
        GameServerMetrics.NetworkReceiveLeaseReturned();
    }

    private bool TryReserveQueuedBytes(int length)
    {
        while (true)
        {
            long current = Interlocked.Read(ref _pendingBytes);
            if (current > _maximumQueuedBytes - length)
            {
                return false;
            }

            if (Interlocked.CompareExchange(ref _pendingBytes, current + length, current) == current)
            {
                return true;
            }
        }
    }

    private void ReleaseReservedBytes(int length)
    {
        long pendingBytes = Interlocked.Add(ref _pendingBytes, -length);
        GameServerMetrics.NetworkReceiveQueueBytesChanged(Math.Max(0, pendingBytes));
    }

    private readonly struct ReceiveLease : IDisposable
    {
        private readonly GameGateReceiveQueue<TTarget> _owner;
        private readonly byte[] _buffer;

        internal ReceiveLease(
            GameGateReceiveQueue<TTarget> owner,
            TTarget target,
            byte[] buffer,
            int length)
        {
            _owner = owner;
            Target = target;
            _buffer = buffer;
            Length = length;
        }

        internal TTarget Target { get; }

        internal int Length { get; }

        internal ReadOnlyMemory<byte> Memory => new(_buffer, 0, Length);

        public void Dispose()
        {
            _owner.Release(_buffer, Length);
        }
    }
}
