using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Threading;
using SystemModule.Common;
using SystemModule.Packages;

namespace GameSvr.Transport
{
    public enum InternalGatewayReceiveStatus
    {
        Ready,
        NeedMoreData,
        InvalidLength,
        InvalidPayload,
        Faulted,
        Disposed
    }

    public delegate bool InternalGatewayPayloadHandler(ReadOnlySpan<byte> payload);

    /// <summary>
    /// 单连接长度前缀接收状态机。完整 frame 直接借用输入；只有跨回调半包才持有池化租约。
    /// </summary>
    public sealed class InternalGatewayReceiveStateMachine : IDisposable
    {
        public const int MaximumBufferedBytes =
            InternalGatewayFrameCodec.LengthPrefixSize
            + InternalGatewayFrameCodec.MaximumPayloadLength;

        private readonly ArrayPool<byte> _pool;
        private byte[] _buffer;
        private int _bufferedBytes;
        private int _expectedFrameLength;
        private int _bufferHighWater;
        private int _faulted;
        private int _disposed;
        private long _completedFrames;
        private long _fragmentedFrames;
        private long _protocolErrors;
        private long _rentCount;
        private long _returnCount;
        private int _peakRequestedCapacity;

        public InternalGatewayReceiveStateMachine(ArrayPool<byte> pool = null)
        {
            _pool = pool ?? ArrayPool<byte>.Shared;
        }

        public int BufferedBytes => _bufferedBytes;

        public int CurrentRentedCapacity => _buffer?.Length ?? 0;

        public int PeakRequestedCapacity => Volatile.Read(ref _peakRequestedCapacity);

        public bool IsFaulted => Volatile.Read(ref _faulted) != 0;

        public long CompletedFrameCount => Interlocked.Read(ref _completedFrames);

        public long FragmentedFrameCount => Interlocked.Read(ref _fragmentedFrames);

        public long ProtocolErrorCount => Interlocked.Read(ref _protocolErrors);

        public long RentCount => Interlocked.Read(ref _rentCount);

        public long ReturnCount => Interlocked.Read(ref _returnCount);

        public InternalGatewayReceiveStatus Append(
            ReadOnlySpan<byte> data,
            InternalGatewayPayloadHandler payloadHandler)
        {
            if (payloadHandler == null)
            {
                throw new ArgumentNullException(nameof(payloadHandler));
            }
            if (Volatile.Read(ref _disposed) != 0)
            {
                return InternalGatewayReceiveStatus.Disposed;
            }
            if (IsFaulted)
            {
                return InternalGatewayReceiveStatus.Faulted;
            }
            if (data.IsEmpty)
            {
                return _bufferedBytes == 0
                    ? InternalGatewayReceiveStatus.Ready
                    : InternalGatewayReceiveStatus.NeedMoreData;
            }

            while (!data.IsEmpty)
            {
                if (_bufferedBytes == 0
                    && data.Length >= InternalGatewayFrameCodec.LengthPrefixSize)
                {
                    int payloadLength = BinaryPrimitives.ReadInt32LittleEndian(data);
                    if (!TryGetFrameLength(payloadLength, out int frameLength))
                    {
                        return EnterFault(InternalGatewayReceiveStatus.InvalidLength);
                    }

                    if (data.Length >= frameLength)
                    {
                        bool directAccepted;
                        try
                        {
                            directAccepted = payloadHandler(data.Slice(
                                InternalGatewayFrameCodec.LengthPrefixSize,
                                payloadLength));
                        }
                        catch
                        {
                            EnterFault(InternalGatewayReceiveStatus.Faulted);
                            throw;
                        }
                        if (!directAccepted)
                        {
                            return EnterFault(InternalGatewayReceiveStatus.InvalidPayload);
                        }

                        Interlocked.Increment(ref _completedFrames);
                        data = data.Slice(frameLength);
                        continue;
                    }

                    BeginFragmentedFrame(frameLength, data);
                    return InternalGatewayReceiveStatus.NeedMoreData;
                }

                if (_bufferedBytes < InternalGatewayFrameCodec.LengthPrefixSize)
                {
                    if (_bufferedBytes == 0)
                    {
                        Interlocked.Increment(ref _fragmentedFrames);
                    }
                    EnsureCapacity(InternalGatewayFrameCodec.LengthPrefixSize);
                    int prefixBytes = Math.Min(
                        InternalGatewayFrameCodec.LengthPrefixSize - _bufferedBytes,
                        data.Length);
                    data.Slice(0, prefixBytes).CopyTo(_buffer.AsSpan(_bufferedBytes));
                    AdvanceBufferedBytes(prefixBytes);
                    data = data.Slice(prefixBytes);
                    if (_bufferedBytes < InternalGatewayFrameCodec.LengthPrefixSize)
                    {
                        return InternalGatewayReceiveStatus.NeedMoreData;
                    }
                }

                if (_expectedFrameLength == 0)
                {
                    int payloadLength = BinaryPrimitives.ReadInt32LittleEndian(_buffer);
                    if (!TryGetFrameLength(payloadLength, out _expectedFrameLength))
                    {
                        return EnterFault(InternalGatewayReceiveStatus.InvalidLength);
                    }
                    EnsureCapacity(_expectedFrameLength);
                }

                int copyLength = Math.Min(_expectedFrameLength - _bufferedBytes, data.Length);
                data.Slice(0, copyLength).CopyTo(_buffer.AsSpan(_bufferedBytes));
                AdvanceBufferedBytes(copyLength);
                data = data.Slice(copyLength);
                if (_bufferedBytes < _expectedFrameLength)
                {
                    return InternalGatewayReceiveStatus.NeedMoreData;
                }

                bool accepted;
                try
                {
                    accepted = payloadHandler(_buffer.AsSpan(
                        InternalGatewayFrameCodec.LengthPrefixSize,
                        _expectedFrameLength - InternalGatewayFrameCodec.LengthPrefixSize));
                }
                catch
                {
                    EnterFault(InternalGatewayReceiveStatus.Faulted);
                    throw;
                }
                finally
                {
                    ReleaseFragmentBuffer();
                }

                if (!accepted)
                {
                    return EnterFault(InternalGatewayReceiveStatus.InvalidPayload);
                }
                Interlocked.Increment(ref _completedFrames);
            }

            return _bufferedBytes == 0
                ? InternalGatewayReceiveStatus.Ready
                : InternalGatewayReceiveStatus.NeedMoreData;
        }

        public void Reset()
        {
            if (Volatile.Read(ref _disposed) != 0)
            {
                return;
            }

            ReleaseFragmentBuffer();
            Volatile.Write(ref _faulted, 0);
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            ReleaseFragmentBuffer();
        }

        private void BeginFragmentedFrame(int frameLength, ReadOnlySpan<byte> data)
        {
            EnsureCapacity(frameLength);
            data.CopyTo(_buffer);
            _bufferedBytes = data.Length;
            _bufferHighWater = Math.Max(_bufferHighWater, _bufferedBytes);
            _expectedFrameLength = frameLength;
            Interlocked.Increment(ref _fragmentedFrames);
        }

        private void EnsureCapacity(int requiredLength)
        {
            if (requiredLength < InternalGatewayFrameCodec.LengthPrefixSize
                || requiredLength > MaximumBufferedBytes)
            {
                throw new ArgumentOutOfRangeException(nameof(requiredLength));
            }
            if (_buffer != null && _buffer.Length >= requiredLength)
            {
                return;
            }

            byte[] replacement = PooledByteBuffer.Rent(
                _pool,
                requiredLength,
                MaximumBufferedBytes,
                nameof(requiredLength));
            Interlocked.Increment(ref _rentCount);
            UpdatePeakRequestedCapacity(requiredLength);
            if (_bufferedBytes > 0)
            {
                _buffer.AsSpan(0, _bufferedBytes).CopyTo(replacement);
            }

            ReturnBuffer();
            _buffer = replacement;
            _bufferHighWater = _bufferedBytes;
        }

        private void AdvanceBufferedBytes(int count)
        {
            _bufferedBytes += count;
            _bufferHighWater = Math.Max(_bufferHighWater, _bufferedBytes);
        }

        private InternalGatewayReceiveStatus EnterFault(InternalGatewayReceiveStatus status)
        {
            ReleaseFragmentBuffer();
            Volatile.Write(ref _faulted, 1);
            Interlocked.Increment(ref _protocolErrors);
            return status;
        }

        private void ReleaseFragmentBuffer()
        {
            ReturnBuffer();
            _bufferedBytes = 0;
            _expectedFrameLength = 0;
            _bufferHighWater = 0;
        }

        private void ReturnBuffer()
        {
            byte[] buffer = _buffer;
            if (buffer == null)
            {
                return;
            }

            _buffer = null;
            PooledByteBuffer.ClearAndReturn(_pool, buffer, _bufferHighWater);
            Interlocked.Increment(ref _returnCount);
        }

        private void UpdatePeakRequestedCapacity(int requiredLength)
        {
            int current = Volatile.Read(ref _peakRequestedCapacity);
            while (requiredLength > current)
            {
                int observed = Interlocked.CompareExchange(
                    ref _peakRequestedCapacity,
                    requiredLength,
                    current);
                if (observed == current)
                {
                    return;
                }
                current = observed;
            }
        }

        private static bool TryGetFrameLength(int payloadLength, out int frameLength)
        {
            if (payloadLength < InternalGatewayFrameCodec.MinimumPayloadLength
                || payloadLength > InternalGatewayFrameCodec.MaximumPayloadLength)
            {
                frameLength = 0;
                return false;
            }

            frameLength = InternalGatewayFrameCodec.LengthPrefixSize + payloadLength;
            return true;
        }
    }
}
