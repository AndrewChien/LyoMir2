using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace GameGate
{
    public sealed class SendQueue
    {
        private readonly ConcurrentDictionary<TSessionInfo, ConnectionSendState> _connections;
        private readonly Func<TSessionInfo, ReadOnlyMemory<byte>, CancellationToken, ValueTask<int>> _sendAsync;
        private readonly GatewayFlowControlOptions _flowOptions;
        private readonly Func<long> _timestampProvider;
        private readonly long _maximumBacklogTicks;
        private readonly TaskCompletionSource _completion;
        private readonly LogQueue _logQueue = LogQueue.Instance;
        private int _stopped;
        private int _activeProcessors;
        private int _queuedMessages;
        private long _queuedBytes;

        public SendQueue()
            : this(
                SendToSocketAsync,
                GatewayFlowControlOptions.Current,
                Stopwatch.GetTimestamp)
        {
        }

        internal SendQueue(
            Func<TSessionInfo, ReadOnlyMemory<byte>, CancellationToken, ValueTask<int>> sendAsync,
            GatewayFlowControlOptions flowOptions,
            Func<long> timestampProvider = null)
        {
            _sendAsync = sendAsync
                ?? throw new ArgumentNullException(nameof(sendAsync));
            _flowOptions = flowOptions
                ?? throw new ArgumentNullException(nameof(flowOptions));
            _timestampProvider = timestampProvider ?? Stopwatch.GetTimestamp;
            _maximumBacklogTicks = GatewayFlowControl.ToTimestampTicks(
                _flowOptions.BacklogTimeout);
            _connections = new ConcurrentDictionary<TSessionInfo, ConnectionSendState>(
                ReferenceEqualityComparer.Instance);
            _completion = new TaskCompletionSource(
                TaskCreationOptions.RunContinuationsAsynchronously);
        }

        public int GetQueueCount => Volatile.Read(ref _queuedMessages);

        internal long QueuedBytes => Interlocked.Read(ref _queuedBytes);

        internal int ConnectionStateCount => _connections.Count;

        /// <summary>
        /// 添加到发送队列
        /// </summary>
        public bool AddToQueue(TSessionInfo session, byte[] buffer)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }
            if (buffer == null)
            {
                throw new ArgumentNullException(nameof(buffer));
            }
            if (buffer.Length <= 0 || buffer.Length > _flowOptions.OutboundMaxFrameBytes)
            {
                return RejectAndDisconnect(session, "frame-too-large", buffer.Length);
            }
            if (Volatile.Read(ref _stopped) != 0
                || Volatile.Read(ref session.FlowControlDisconnected) != 0)
            {
                return false;
            }
            if (!TryReserve(session, buffer.Length))
            {
                return RejectAndDisconnect(session, "quota-exceeded", buffer.Length);
            }

            ConnectionSendState state = _connections.GetOrAdd(
                session,
                static target => new ConnectionSendState(target));
            bool startProcessor = false;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 95, "GameGate/SendQueue.cs :: state.SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!state.Closed
                        && Volatile.Read(ref _stopped) == 0
                        && Volatile.Read(ref session.FlowControlDisconnected) == 0)
                    {
                        state.Queue.Enqueue(new SendQueueData(
                            session,
                            buffer,
                            _timestampProvider()));
                        GatewayMetrics.ClientOutputEnqueued(buffer.Length);
                        if (!state.Running)
                        {
                            state.Running = true;
                            Interlocked.Increment(ref _activeProcessors);
                            startProcessor = true;
                        }
                    }
                    else
                    {
                        Release(session, buffer.Length, releaseMetric: false);
                        return false;
                    }
                }
            }

            if (startProcessor)
            {
                _ = ProcessConnectionQueue(state);
            }
            return true;
        }

        /// <summary>
        /// 等待发送队列停止并排空。
        /// </summary>
        public async Task ProcessSendQueue()
        {
            await _completion.Task.ConfigureAwait(false);
        }

        public void Stop()
        {
            if (Interlocked.Exchange(ref _stopped, 1) != 0)
            {
                return;
            }

            foreach (ConnectionSendState state in _connections.Values)
            {
                bool cancel;
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 95, "GameGate/SendQueue.cs :: state.SyncRoot"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        state.Closed = true;
                        cancel = state.Running;
                        if (!cancel)
                        {
                            DrainStateUnderLock(state);
                        }
                    }
                }
                if (cancel)
                {
                    state.Cancellation.Cancel();
                }
            }

            TryCompleteStop();
        }

        internal void CloseSession(TSessionInfo session)
        {
            if (session == null)
            {
                return;
            }
            Interlocked.CompareExchange(ref session.FlowControlDisconnected, 1, 0);
            if (!_connections.TryRemove(session, out ConnectionSendState state))
            {
                return;
            }

            bool cancel;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 95, "GameGate/SendQueue.cs :: state.SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    state.Closed = true;
                    cancel = state.Running;
                    if (!cancel)
                    {
                        DrainStateUnderLock(state);
                    }
                }
            }
            if (cancel)
            {
                state.Cancellation.Cancel();
            }
        }

        internal int PendingForConnection(TSessionInfo session) =>
            Volatile.Read(ref session.PendingClientSendMessages);

        internal long PendingBytesForConnection(TSessionInfo session) =>
            Interlocked.Read(ref session.PendingClientSendBytes);

        private async Task ProcessConnectionQueue(ConnectionSendState state)
        {
            bool failed = false;
            try
            {
                while (true)
                {
                    SendQueueData queued;
                    using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 95, "GameGate/SendQueue.cs :: state.SyncRoot"))
                    {
                        lock (__lyoLockScope.Target)
                        {
                            __lyoLockScope.MarkAcquired();
                            if (state.Queue.Count == 0)
                            {
                                state.Running = false;
                                return;
                            }
                            queued = state.Queue.Peek();
                        }
                    }

                    if (IsExpired(queued.EnqueuedTimestamp))
                    {
                        GatewayMetrics.BacklogItemExpired("client-send");
                        GatewayFlowControl.Disconnect(
                            state.Session,
                            "client-send-backlog-expired");
                        failed = true;
                        return;
                    }

                    int sent = await SendEntireFrame(state, queued).ConfigureAwait(false);
                    using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 95, "GameGate/SendQueue.cs :: state.SyncRoot"))
                    {
                        lock (__lyoLockScope.Target)
                        {
                            __lyoLockScope.MarkAcquired();
                            SendQueueData removed = state.Queue.Dequeue();
                            if (!ReferenceEquals(removed.Buffer, queued.Buffer))
                            {
                                throw new InvalidOperationException(
                                    "GameGate 客户端发送队列 FIFO 失配。");
                            }
                        }
                    }
                    Release(queued.Session, queued.Buffer.Length);
                    GatewayMetrics.ClientOutputSent(sent);
                }
            }
            catch (GatewayBacklogExpiredException)
            {
                failed = true;
                GatewayMetrics.BacklogItemExpired("client-send");
                GatewayFlowControl.Disconnect(
                    state.Session,
                    "client-send-backlog-expired");
            }
            catch (OperationCanceledException)
                when (state.Cancellation.IsCancellationRequested)
            {
                failed = true;
                if (Volatile.Read(ref _stopped) == 0 && !state.Closed)
                {
                    GatewayMetrics.BacklogItemExpired("client-send");
                    GatewayFlowControl.Disconnect(
                        state.Session,
                        "client-send-backlog-expired");
                }
            }
            catch (Exception ex)
            {
                failed = true;
                _logQueue.Enqueue(ex);
                GatewayFlowControl.Disconnect(
                    state.Session,
                    "client-send-failed");
            }
            finally
            {
                if (failed || Volatile.Read(ref _stopped) != 0)
                {
                    using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 95, "GameGate/SendQueue.cs :: state.SyncRoot"))
                    {
                        lock (__lyoLockScope.Target)
                        {
                            __lyoLockScope.MarkAcquired();
                            state.Closed = true;
                            state.Running = false;
                            DrainStateUnderLock(state);
                        }
                    }
                }
                if (Interlocked.Decrement(ref _activeProcessors) == 0)
                {
                    TryCompleteStop();
                }
            }
        }

        private async ValueTask<int> SendEntireFrame(
            ConnectionSendState state,
            SendQueueData queued)
        {
            int totalSent = 0;
            while (totalSent < queued.Buffer.Length)
            {
                if (_flowOptions.IsBacklogTimeoutEnabled)
                {
                    long now = _timestampProvider();
                    if (GatewayFlowControl.IsExpired(
                        queued.EnqueuedTimestamp,
                        now,
                        _maximumBacklogTicks))
                    {
                        throw new GatewayBacklogExpiredException();
                    }
                    state.Cancellation.CancelAfter(
                        GatewayFlowControl.GetRemaining(
                            queued.EnqueuedTimestamp,
                            now,
                            _maximumBacklogTicks));
                }

                int sent = await _sendAsync(
                    queued.Session,
                    queued.Buffer.AsMemory(totalSent),
                    state.Cancellation.Token).ConfigureAwait(false);
                state.Cancellation.CancelAfter(Timeout.InfiniteTimeSpan);
                if (sent <= 0 || sent > queued.Buffer.Length - totalSent)
                {
                    throw new SocketException((int)SocketError.ConnectionReset);
                }
                totalSent += sent;
            }
            return totalSent;
        }

        private bool TryReserve(TSessionInfo session, int bytes)
        {
            return GatewayFlowControl.TryReserve(
                ref _queuedMessages,
                _flowOptions.ClientSendQueueCapacity,
                ref _queuedBytes,
                _flowOptions.OutboundGlobalBytes,
                ref session.PendingClientSendMessages,
                _flowOptions.EffectiveOutboundMessagesPerConnection(
                    _flowOptions.ClientSendQueueCapacity),
                ref session.PendingClientSendBytes,
                _flowOptions.EffectiveOutboundBytesPerConnection,
                bytes);
        }

        private void Release(
            TSessionInfo session,
            int bytes,
            bool releaseMetric = true)
        {
            GatewayFlowControl.Release(
                ref _queuedMessages,
                ref _queuedBytes,
                ref session.PendingClientSendMessages,
                ref session.PendingClientSendBytes,
                bytes);
            if (releaseMetric)
            {
                GatewayMetrics.ClientOutputReleased(bytes);
            }
        }

        private bool RejectAndDisconnect(
            TSessionInfo session,
            string reason,
            int bytes)
        {
            GatewayMetrics.FlowRejected("client-send", reason, bytes);
            GatewayFlowControl.Disconnect(session, "client-send-" + reason);
            if (_connections.TryRemove(session, out ConnectionSendState state))
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 95, "GameGate/SendQueue.cs :: state.SyncRoot"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        state.Closed = true;
                    }
                }
                state.Cancellation.Cancel();
            }
            return false;
        }

        private bool IsExpired(long enqueuedTimestamp) =>
            _flowOptions.IsBacklogTimeoutEnabled
            && GatewayFlowControl.IsExpired(
                enqueuedTimestamp,
                _timestampProvider(),
                _maximumBacklogTicks);

        private void DrainStateUnderLock(ConnectionSendState state)
        {
            while (state.Queue.Count > 0)
            {
                SendQueueData queued = state.Queue.Dequeue();
                Release(queued.Session, queued.Buffer.Length);
            }
        }

        private void TryCompleteStop()
        {
            if (Volatile.Read(ref _stopped) != 0
                && Volatile.Read(ref _activeProcessors) == 0)
            {
                _completion.TrySetResult();
            }
        }

        private static ValueTask<int> SendToSocketAsync(
            TSessionInfo session,
            ReadOnlyMemory<byte> buffer,
            CancellationToken cancellationToken)
        {
            Socket socket = Volatile.Read(ref session.Socket);
            if (socket == null || !socket.Connected)
            {
                return ValueTask.FromResult(0);
            }
            return socket.SendAsync(buffer, SocketFlags.None, cancellationToken);
        }

        private sealed class ConnectionSendState
        {
            internal ConnectionSendState(TSessionInfo session)
            {
                Session = session;
                Queue = new Queue<SendQueueData>(4);
                Cancellation = new CancellationTokenSource();
            }

            internal object SyncRoot { get; } = new();

            internal TSessionInfo Session { get; }

            internal Queue<SendQueueData> Queue { get; }

            internal CancellationTokenSource Cancellation { get; }

            internal bool Running { get; set; }

            internal bool Closed { get; set; }
        }

        private sealed class GatewayBacklogExpiredException : Exception
        {
        }
    }

    internal readonly struct SendQueueData
    {
        internal SendQueueData(
            TSessionInfo session,
            byte[] buffer,
            long enqueuedTimestamp)
        {
            Session = session;
            Buffer = buffer;
            EnqueuedTimestamp = enqueuedTimestamp;
        }

        internal TSessionInfo Session { get; }

        internal byte[] Buffer { get; }

        internal long EnqueuedTimestamp { get; }
    }
}
