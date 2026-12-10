using System.Buffers;
using System.Diagnostics;
using System.Net.Sockets;
using System.Threading.Channels;
using GameSvr.Simulation;
using SystemModule.Common;

namespace GameSvr
{
    public sealed class SendQueue
    {
        internal const int DefaultQueueCapacity = 1024;
        internal const long DefaultMaxQueuedBytes = 4L * 1024 * 1024;
        internal const int DefaultMaxBatchBytes = 64 * 1024;
        internal const int DefaultMaxBatchMessages = 64;
        internal const int MaximumQueueCapacity = 65_536;
        internal const long MaximumQueuedBytes = 64L * 1024 * 1024;
        internal const int MaximumMessageBytes = 4 * 1024 * 1024;
        internal const int MaximumBatchBytes = 1024 * 1024;
        internal const int MaximumBatchMessages = 4096;

        private readonly Channel<SendBuffer> _sendQueue;
        private readonly Func<ReadOnlyMemory<byte>, CancellationToken, ValueTask<int>> _sendAsync;
        private readonly Func<IList<ArraySegment<byte>>, CancellationToken, ValueTask<int>> _sendSegmentsAsync;
        private readonly ArrayPool<byte> _bufferPool;
        private readonly CancellationTokenSource _cancellation;
        private readonly long _maxQueuedBytes;
        private readonly int _maxBatchBytes;
        private readonly int _maxBatchMessages;
        private readonly bool _batchingEnabled;
        private readonly Action<Exception> _sendFailureHandler;
        private long _queuedBytes;
        private int _queueCount;
        private int _processState;
        private int _stopped;

        public SendQueue(Socket socket, Action<Exception> sendFailureHandler = null)
            : this(
                (buffer, cancellationToken) => socket.SendAsync(buffer, SocketFlags.None, cancellationToken),
                ArrayPool<byte>.Shared,
                DefaultQueueCapacity,
                DefaultMaxQueuedBytes,
                DefaultMaxBatchBytes,
                DefaultMaxBatchMessages,
                IsBatchingEnabledFromEnvironment(),
                (buffers, _) =>
                    new ValueTask<int>(socket.SendAsync(buffers, SocketFlags.None)),
                sendFailureHandler)
        {
            if (socket == null) throw new ArgumentNullException(nameof(socket));
        }

        internal SendQueue(
            Func<ReadOnlyMemory<byte>, CancellationToken, ValueTask<int>> sendAsync,
            ArrayPool<byte> bufferPool,
            int queueCapacity,
            long maxQueuedBytes,
            int maxBatchBytes,
            int maxBatchMessages,
            bool batchingEnabled,
            Func<IList<ArraySegment<byte>>, CancellationToken, ValueTask<int>> sendSegmentsAsync = null,
            Action<Exception> sendFailureHandler = null)
        {
            _sendAsync = sendAsync ?? throw new ArgumentNullException(nameof(sendAsync));
            _sendSegmentsAsync = sendSegmentsAsync;
            _bufferPool = bufferPool ?? throw new ArgumentNullException(nameof(bufferPool));
            if (queueCapacity is <= 0 or > MaximumQueueCapacity) throw new ArgumentOutOfRangeException(nameof(queueCapacity));
            if (maxQueuedBytes is <= 0 or > MaximumQueuedBytes) throw new ArgumentOutOfRangeException(nameof(maxQueuedBytes));
            if (maxBatchBytes is <= 0 or > MaximumBatchBytes) throw new ArgumentOutOfRangeException(nameof(maxBatchBytes));
            if (maxBatchMessages is <= 0 or > MaximumBatchMessages) throw new ArgumentOutOfRangeException(nameof(maxBatchMessages));

            _maxQueuedBytes = maxQueuedBytes;
            _maxBatchBytes = maxBatchBytes;
            _maxBatchMessages = maxBatchMessages;
            _batchingEnabled = batchingEnabled;
            _sendFailureHandler = sendFailureHandler;
            _cancellation = new CancellationTokenSource();
            _sendQueue = Channel.CreateBounded<SendBuffer>(new BoundedChannelOptions(queueCapacity)
            {
                SingleReader = true,
                SingleWriter = false,
                FullMode = BoundedChannelFullMode.Wait,
                AllowSynchronousContinuations = false
            });
        }

        /// <summary>
        /// ?????????
        /// </summary>
        public int GetQueueCount => Volatile.Read(ref _queueCount);

        internal long QueuedBytes => Interlocked.Read(ref _queuedBytes);

        /// <summary>
        /// ?????????????????????
        /// ?? false ???????????????????????/???????????????
        /// </summary>
        public bool TryAddToQueue(ReadOnlySpan<byte> buffer)
        {
            if (buffer.IsEmpty)
            {
                return true;
            }
            if (buffer.Length > MaximumMessageBytes
                || Volatile.Read(ref _stopped) != 0
                || !TryReserveBytes(buffer.Length))
            {
                GameServerMetrics.NetworkMessageRejected(buffer.Length);
                return false;
            }

            GameServerMetrics.NetworkSendQueueReserved(buffer.Length);
            byte[] rented;
            try
            {
                rented = PooledByteBuffer.Rent(
                    _bufferPool,
                    buffer.Length,
                    MaximumMessageBytes,
                    nameof(buffer));
            }
            catch
            {
                ReleaseReservedBytes(buffer.Length);
                GameServerMetrics.NetworkSendQueueReleased(buffer.Length);
                throw;
            }

            try
            {
                buffer.CopyTo(rented);
            }
            catch
            {
                PooledByteBuffer.ClearAndReturn(_bufferPool, rented, buffer.Length);
                ReleaseReservedBytes(buffer.Length);
                GameServerMetrics.NetworkSendQueueReleased(buffer.Length);
                throw;
            }

            Interlocked.Increment(ref _queueCount);
            bool written;
            try
            {
                written = _sendQueue.Writer.TryWrite(new SendBuffer(rented, buffer.Length));
            }
            catch
            {
                Interlocked.Decrement(ref _queueCount);
                PooledByteBuffer.ClearAndReturn(_bufferPool, rented, buffer.Length);
                ReleaseReservedBytes(buffer.Length);
                GameServerMetrics.NetworkSendQueueReleased(buffer.Length);
                throw;
            }

            if (!written)
            {
                Interlocked.Decrement(ref _queueCount);
                PooledByteBuffer.ClearAndReturn(_bufferPool, rented, buffer.Length);
                ReleaseReservedBytes(buffer.Length);
                GameServerMetrics.NetworkSendQueueReleased(buffer.Length);
                GameServerMetrics.NetworkMessageRejected(buffer.Length);
                return false;
            }

            GameServerMetrics.NetworkMessageEnqueued();
            return true;
        }

        /// <summary>
        /// 入队共享 scatter/gather 批次。成功后队列取得所有权；失败时调用方仍负责 Dispose。
        /// </summary>
        internal bool TryAddSharedBatch(SharedGateSendBatch batch)
        {
            ArgumentNullException.ThrowIfNull(batch);
            int length = batch.SendLength;
            if (length <= 0
                || length > MaximumMessageBytes
                || Volatile.Read(ref _stopped) != 0
                || !TryReserveBytes(length))
            {
                GameServerMetrics.NetworkMessageRejected(length);
                return false;
            }

            GameServerMetrics.NetworkSendQueueReserved(length);
            Interlocked.Increment(ref _queueCount);
            bool written;
            try
            {
                written = _sendQueue.Writer.TryWrite(new SendBuffer(batch));
            }
            catch
            {
                Interlocked.Decrement(ref _queueCount);
                ReleaseReservedBytes(length);
                GameServerMetrics.NetworkSendQueueReleased(length);
                throw;
            }

            if (!written)
            {
                Interlocked.Decrement(ref _queueCount);
                ReleaseReservedBytes(length);
                GameServerMetrics.NetworkSendQueueReleased(length);
                GameServerMetrics.NetworkMessageRejected(length);
                return false;
            }

            GameServerMetrics.NetworkMessageEnqueued();
            return true;
        }

        public void Stop()
        {
            if (Interlocked.Exchange(ref _stopped, 1) != 0)
            {
                return;
            }

            _sendQueue.Writer.TryComplete();
            _cancellation.Cancel();
            if (Interlocked.CompareExchange(ref _processState, 2, 0) == 0)
            {
                DrainAndReturnQueuedBuffers();
            }
        }

        /// <summary>
        /// ???????????????? GameGate?
        /// GameSvr -&gt; GameGate
        /// </summary>
        public async Task ProcessSendQueue()
        {
            var previousState = Interlocked.CompareExchange(ref _processState, 1, 0);
            if (previousState == 2)
            {
                return;
            }
            if (previousState != 0)
            {
                throw new InvalidOperationException("??????????????");
            }

            try
            {
                while (await _sendQueue.Reader.WaitToReadAsync(_cancellation.Token).ConfigureAwait(false))
                {
                    while (_sendQueue.Reader.TryRead(out var first))
                    {
                        OnDequeued(first.Length);
                        if (first.IsShared)
                        {
                            await SendSharedAsync(first, _cancellation.Token).ConfigureAwait(false);
                        }
                        else if (CanStartBatch(first))
                        {
                            await SendBatchAsync(first, _cancellation.Token).ConfigureAwait(false);
                        }
                        else
                        {
                            await SendSingleAsync(first, _cancellation.Token).ConfigureAwait(false);
                        }
                    }
                }
            }
            catch (OperationCanceledException) when (_cancellation.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"?????????{ex}");
                Interlocked.Exchange(ref _stopped, 1);
                _sendQueue.Writer.TryComplete(ex);
                _cancellation.Cancel();
                try
                {
                    _sendFailureHandler?.Invoke(ex);
                }
                catch (Exception callbackException)
                {
                    Debug.WriteLine($"Gate send failure callback failed: {callbackException}");
                }
            }
            finally
            {
                DrainAndReturnQueuedBuffers();
            }
        }


        internal static bool IsBatchingEnabledFromEnvironment()
        {
            var value = Environment.GetEnvironmentVariable("LYOMIR2_GATE_SEND_BATCHING");
            return !string.Equals(value, "0", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase);
        }

        private bool CanStartBatch(SendBuffer first)
        {
            return _batchingEnabled
                && !first.IsShared
                && first.Length < _maxBatchBytes
                && _sendQueue.Reader.TryPeek(out var next)
                && !next.IsShared
                && first.Length + next.Length <= _maxBatchBytes;
        }

        private async ValueTask SendSingleAsync(SendBuffer item, CancellationToken cancellationToken)
        {
            try
            {
                using var sendMetrics = GameServerMetrics.MeasureNetworkSend();
                await SendAllAsync(item.Buffer.AsMemory(0, item.Length), cancellationToken).ConfigureAwait(false);
                GameServerMetrics.NetworkBatchSent(1, item.Length);
            }
            finally
            {
                item.Dispose(_bufferPool);
            }
        }

        private async ValueTask SendSharedAsync(
            SendBuffer item,
            CancellationToken cancellationToken)
        {
            SharedGateSendBatch batch = item.SharedBatch;
            try
            {
                if (_sendSegmentsAsync == null)
                {
                    throw new InvalidOperationException("共享广播发送需要 scatter/gather Socket 委托。");
                }

                using var sendMetrics = GameServerMetrics.MeasureNetworkSend();
                while (batch.RemainingLength > 0)
                {
                    int remaining = batch.RemainingLength;
                    int sent = await _sendSegmentsAsync(batch, cancellationToken).ConfigureAwait(false);
                    if (sent <= 0 || sent > remaining)
                    {
                        throw new IOException("scatter/gather Socket 返回了无效发送长度。");
                    }
                    batch.Advance(sent);
                }
                GameServerMetrics.NetworkBatchSent(batch.OutputCount, item.Length);
            }
            finally
            {
                item.Dispose(_bufferPool);
            }
        }

        private async ValueTask SendBatchAsync(SendBuffer first, CancellationToken cancellationToken)
        {
            var batchBuffer = PooledByteBuffer.Rent(
                _bufferPool,
                _maxBatchBytes,
                MaximumBatchBytes,
                nameof(_maxBatchBytes));
            var batchLength = 0;
            var messageCount = 0;
            try
            {
                CopyToBatchAndReturn(first, batchBuffer, ref batchLength, ref messageCount);
                while (messageCount < _maxBatchMessages
                    && _sendQueue.Reader.TryPeek(out var next)
                    && !next.IsShared
                    && batchLength + next.Length <= _maxBatchBytes
                    && _sendQueue.Reader.TryRead(out next))
                {
                    OnDequeued(next.Length);
                    CopyToBatchAndReturn(next, batchBuffer, ref batchLength, ref messageCount);
                }

                using var sendMetrics = GameServerMetrics.MeasureNetworkSend();
                await SendAllAsync(batchBuffer.AsMemory(0, batchLength), cancellationToken).ConfigureAwait(false);
                GameServerMetrics.NetworkBatchSent(messageCount, batchLength);
            }
            finally
            {
                PooledByteBuffer.ClearAndReturn(_bufferPool, batchBuffer, batchLength);
            }
        }

        private void CopyToBatchAndReturn(SendBuffer item, byte[] batchBuffer, ref int batchLength, ref int messageCount)
        {
            try
            {
                item.Buffer.AsSpan(0, item.Length).CopyTo(batchBuffer.AsSpan(batchLength));
                batchLength += item.Length;
                messageCount++;
            }
            finally
            {
                item.Dispose(_bufferPool);
            }
        }

        private async ValueTask SendAllAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken)
        {
            var sent = 0;
            while (sent < buffer.Length)
            {
                var sendLength = await _sendAsync(buffer[sent..], cancellationToken).ConfigureAwait(false);
                if (sendLength <= 0 || sendLength > buffer.Length - sent)
                {
                    throw new IOException("?????????????");
                }
                sent += sendLength;
            }
        }

        private bool TryReserveBytes(int length)
        {
            while (true)
            {
                var current = Interlocked.Read(ref _queuedBytes);
                if (length > _maxQueuedBytes - current)
                {
                    return false;
                }
                if (Interlocked.CompareExchange(ref _queuedBytes, current + length, current) == current)
                {
                    return true;
                }
            }
        }

        private void OnDequeued(int length)
        {
            Interlocked.Decrement(ref _queueCount);
            ReleaseReservedBytes(length);
            GameServerMetrics.NetworkSendQueueReleased(length);
        }

        private void ReleaseReservedBytes(int length)
        {
            Interlocked.Add(ref _queuedBytes, -length);
        }

        private void DrainAndReturnQueuedBuffers()
        {
            while (_sendQueue.Reader.TryRead(out var item))
            {
                OnDequeued(item.Length);
                item.Dispose(_bufferPool);
            }
        }

        private readonly struct SendBuffer
        {
            public SendBuffer(byte[] buffer, int length)
            {
                Buffer = buffer;
                Length = length;
                SharedBatch = null;
            }

            public SendBuffer(SharedGateSendBatch sharedBatch)
            {
                SharedBatch = sharedBatch ?? throw new ArgumentNullException(nameof(sharedBatch));
                Buffer = null;
                Length = sharedBatch.SendLength;
            }

            public byte[] Buffer { get; }
            public int Length { get; }
            public SharedGateSendBatch SharedBatch { get; }
            public bool IsShared => SharedBatch != null;

            public void Dispose(ArrayPool<byte> bufferPool)
            {
                if (SharedBatch != null)
                {
                    SharedBatch.Dispose();
                    return;
                }
                PooledByteBuffer.ClearAndReturn(bufferPool, Buffer, Length);
            }
        }
    }
}
