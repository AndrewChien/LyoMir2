using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using SystemModule.Common;
using GameSvr.Transport;
using SystemModule.Packages;

namespace GameGate
{
    public class SessionManager
    {
        private static readonly SessionManager instance = new();

        public static SessionManager Instance => instance;

        /// <summary>
        /// 发送封包（网关-》客户端）
        /// </summary>
        private readonly Channel<GatewayServerMessage> _sendMsgList;
        private readonly ConcurrentDictionary<int, ClientSession> _sessionMap;
        private readonly ArrayPool<byte> _messagePool;
        private readonly GatewayFlowControlOptions _flowOptions;
        private readonly Func<long> _timestampProvider;
        private readonly long _maximumBacklogTicks;
        private readonly bool _acceptMissingSessionsForValidation;
        private int _stopped;
        private int _peakRequestedCapacity;
        private int _queuedMessages;
        private long _queuedBytes;
        private int _unattributedMessages;
        private long _unattributedBytes;
        private long _pooledRentCount;
        private long _pooledReturnCount;
        private long _outstandingPooledMessages;

        private SessionManager()
            : this(
                ArrayPool<byte>.Shared,
                GatewayFlowControlOptions.Current,
                acceptMissingSessionsForValidation: false,
                Stopwatch.GetTimestamp)
        {
        }

        internal SessionManager(ArrayPool<byte> messagePool)
            : this(
                messagePool,
                GatewayFlowControlOptions.Current,
                acceptMissingSessionsForValidation: true,
                Stopwatch.GetTimestamp)
        {
        }

        internal SessionManager(
            ArrayPool<byte> messagePool,
            GatewayFlowControlOptions flowOptions,
            bool acceptMissingSessionsForValidation = true,
            Func<long> timestampProvider = null)
        {
            _messagePool = messagePool
                ?? throw new ArgumentNullException(nameof(messagePool));
            _flowOptions = flowOptions
                ?? throw new ArgumentNullException(nameof(flowOptions));
            _timestampProvider = timestampProvider ?? Stopwatch.GetTimestamp;
            _maximumBacklogTicks = GatewayFlowControl.ToTimestampTicks(
                _flowOptions.BacklogTimeout);
            _acceptMissingSessionsForValidation = acceptMissingSessionsForValidation;
            _sessionMap = new ConcurrentDictionary<int, ClientSession>();
            _sendMsgList = Channel.CreateBounded<GatewayServerMessage>(
                new BoundedChannelOptions(_flowOptions.ServerMessageQueueCapacity)
                {
                    SingleReader = true,
                    SingleWriter = false,
                    AllowSynchronousContinuations = false,
                    FullMode = BoundedChannelFullMode.Wait
                });
        }

        internal long PooledRentCount => Interlocked.Read(ref _pooledRentCount);

        internal long PooledReturnCount => Interlocked.Read(ref _pooledReturnCount);

        internal long OutstandingPooledMessages =>
            Interlocked.Read(ref _outstandingPooledMessages);

        internal int PeakRequestedCapacity => Volatile.Read(ref _peakRequestedCapacity);

        internal int PendingServerOutputMessages => Volatile.Read(ref _queuedMessages);

        internal long PendingServerOutputBytes => Interlocked.Read(ref _queuedBytes);

        /// <summary>
        /// 添加到消息处理队列
        /// </summary>
        public bool AddToQueue(TMessageData messageData)
        {
            if (!TryResolveTarget(messageData.MessageId, out TSessionInfo targetSession))
            {
                return true;
            }
            if (messageData.Buffer == null)
            {
                throw new ArgumentNullException(nameof(messageData.Buffer));
            }
            int payloadLength = GetPayloadLength(messageData.BufferLen);
            if (payloadLength > messageData.Buffer.Length)
            {
                throw new ArgumentException(
                    "网关消息正文长度超出 owned 缓冲区。",
                    nameof(messageData));
            }
            if (payloadLength > _flowOptions.OutboundMaxFrameBytes)
            {
                return HandleRejectedTarget(
                    targetSession,
                    "server-output",
                    "frame-too-large",
                    payloadLength);
            }
            if (!TryReserveOutput(targetSession, payloadLength))
            {
                return HandleRejectedTarget(
                    targetSession,
                    "server-output",
                    "quota-exceeded",
                    payloadLength);
            }

            var message = new GatewayServerMessage(
                messageData.MessageId,
                messageData.BufferLen,
                messageData.Buffer,
                payloadLength,
                targetSession,
                _timestampProvider(),
                this,
                returnBufferToPool: false);
            return TryPublish(message, targetSession);
        }

        internal bool TryAddPooledToQueue(
            int messageId,
            int signedLength,
            ReadOnlySpan<byte> payload)
        {
            ValidateMessageLength(signedLength, payload.Length);
            if (!TryResolveTarget(messageId, out TSessionInfo targetSession))
            {
                return true;
            }
            if (payload.Length > _flowOptions.OutboundMaxFrameBytes)
            {
                return HandleRejectedTarget(
                    targetSession,
                    "server-output",
                    "frame-too-large",
                    payload.Length);
            }
            if (!TryReserveOutput(targetSession, payload.Length))
            {
                return HandleRejectedTarget(
                    targetSession,
                    "server-output",
                    "quota-exceeded",
                    payload.Length);
            }

            GatewayServerMessage message;
            try
            {
                message = CreatePooledMessage(
                    messageId,
                    signedLength,
                    payload,
                    targetSession);
            }
            catch
            {
                ReleaseReservation(targetSession, payload.Length);
                throw;
            }
            return TryPublish(message, targetSession);
        }

        /// <summary>
        /// 处理M2发过来的消息
        /// </summary>
        public async Task ProcessSendMessage()
        {
            try
            {
                while (await _sendMsgList.Reader.WaitToReadAsync())
                {
                    while (_sendMsgList.Reader.TryRead(out GatewayServerMessage message))
                    {
                        ProcessMessage(message);
                    }
                }
            }
            finally
            {
                Stop();
            }
        }

        public void Stop()
        {
            if (Interlocked.Exchange(ref _stopped, 1) == 0)
            {
                _sendMsgList.Writer.TryComplete();
            }
            DrainPendingMessages();
        }

        public void AddSession(int sessionId, ClientSession clientSession)
        {
            _sessionMap.TryAdd(sessionId, clientSession);
        }

        public ClientSession GetSession(int sessionId)
        {
            _sessionMap.TryGetValue(sessionId, out ClientSession clientSession);
            return clientSession;
        }

        public void CloseSession(int sessionId)
        {
            _sessionMap.TryRemove(sessionId, out _);
        }

        public bool CheckSession(int sessionId)
        {
            return _sessionMap.ContainsKey(sessionId);
        }

        public IList<ClientSession> GetAllSession()
        {
            return _sessionMap.Values.ToList();
        }

        internal bool TryReadForValidation(out GatewayServerMessage message) =>
            _sendMsgList.Reader.TryRead(out message);

        internal bool ProcessOneForValidation()
        {
            if (!_sendMsgList.Reader.TryRead(out GatewayServerMessage message))
            {
                return false;
            }
            ProcessMessage(message);
            return true;
        }

        internal void ReleaseQueuedMessage(
            TSessionInfo targetSession,
            byte[] buffer,
            int usedLength,
            bool returnBufferToPool)
        {
            try
            {
                if (returnBufferToPool)
                {
                    PooledByteBuffer.ClearAndReturn(
                        _messagePool,
                        buffer,
                        usedLength);
                    Interlocked.Increment(ref _pooledReturnCount);
                    Interlocked.Decrement(ref _outstandingPooledMessages);
                }
            }
            finally
            {
                ReleaseReservation(targetSession, usedLength);
            }
        }

        private GatewayServerMessage CreatePooledMessage(
            int messageId,
            int signedLength,
            ReadOnlySpan<byte> payload,
            TSessionInfo targetSession)
        {
            int maximumPayloadLength =
                InternalGatewayFrameCodec.MaximumPayloadLength - PacketHeader.PacketSize;
            byte[] buffer = PooledByteBuffer.Rent(
                _messagePool,
                payload.Length,
                maximumPayloadLength,
                nameof(payload));
            Interlocked.Increment(ref _pooledRentCount);
            Interlocked.Increment(ref _outstandingPooledMessages);
            UpdatePeakRequestedCapacity(payload.Length);
            try
            {
                payload.CopyTo(buffer);
                return new GatewayServerMessage(
                    messageId,
                    signedLength,
                    buffer,
                    payload.Length,
                    targetSession,
                    _timestampProvider(),
                    this,
                    returnBufferToPool: true);
            }
            catch
            {
                PooledByteBuffer.ClearAndReturn(_messagePool, buffer, payload.Length);
                Interlocked.Increment(ref _pooledReturnCount);
                Interlocked.Decrement(ref _outstandingPooledMessages);
                throw;
            }
        }

        private bool TryPublish(
            GatewayServerMessage message,
            TSessionInfo targetSession)
        {
            if (_sendMsgList.Writer.TryWrite(message))
            {
                GatewayMetrics.ServerOutputEnqueued(
                    PendingServerOutputMessages,
                    PendingServerOutputBytes);
                return true;
            }

            int bytes = message.PayloadLength;
            message.Dispose();
            if (Volatile.Read(ref _stopped) != 0)
            {
                return false;
            }
            return HandleRejectedTarget(
                targetSession,
                "server-output",
                "queue-closed",
                bytes);
        }

        private bool TryReserveOutput(
            TSessionInfo targetSession,
            int payloadLength)
        {
            if (Volatile.Read(ref _stopped) != 0
                || (targetSession != null
                    && Volatile.Read(ref targetSession.FlowControlDisconnected) != 0))
            {
                return false;
            }

            ref int connectionMessages = ref (targetSession == null
                ? ref _unattributedMessages
                : ref targetSession.PendingServerOutputMessages);
            ref long connectionBytes = ref (targetSession == null
                ? ref _unattributedBytes
                : ref targetSession.PendingServerOutputBytes);
            return GatewayFlowControl.TryReserve(
                ref _queuedMessages,
                _flowOptions.ServerMessageQueueCapacity,
                ref _queuedBytes,
                _flowOptions.OutboundGlobalBytes,
                ref connectionMessages,
                _flowOptions.EffectiveOutboundMessagesPerConnection(
                    _flowOptions.ServerMessageQueueCapacity),
                ref connectionBytes,
                _flowOptions.EffectiveOutboundBytesPerConnection,
                payloadLength);
        }

        private void ReleaseReservation(TSessionInfo targetSession, int payloadLength)
        {
            ref int connectionMessages = ref (targetSession == null
                ? ref _unattributedMessages
                : ref targetSession.PendingServerOutputMessages);
            ref long connectionBytes = ref (targetSession == null
                ? ref _unattributedBytes
                : ref targetSession.PendingServerOutputBytes);
            GatewayFlowControl.Release(
                ref _queuedMessages,
                ref _queuedBytes,
                ref connectionMessages,
                ref connectionBytes,
                payloadLength);
            GatewayMetrics.ServerOutputDepthChanged(
                PendingServerOutputMessages,
                PendingServerOutputBytes);
        }

        private void ProcessMessage(GatewayServerMessage message)
        {
            try
            {
                TSessionInfo targetSession = message.TargetSession;
                if (_flowOptions.IsBacklogTimeoutEnabled
                    && GatewayFlowControl.IsExpired(
                        message.EnqueuedTimestamp,
                        _timestampProvider(),
                        _maximumBacklogTicks))
                {
                    GatewayMetrics.BacklogItemExpired("server-output");
                    GatewayFlowControl.Disconnect(
                        targetSession,
                        "server-output-backlog-expired");
                    return;
                }

                ClientSession userSession = GetSession(message.MessageId);
                if (userSession == null
                    || (targetSession != null
                        && !ReferenceEquals(userSession.Session, targetSession)))
                {
                    return;
                }
                userSession.ProcessSvrData(
                    message.SignedLength,
                    message.Payload);
            }
            catch (Exception ex)
            {
                LogQueue.Instance.Enqueue(ex);
                GatewayFlowControl.Disconnect(
                    message.TargetSession,
                    "server-output-processing-failed");
            }
            finally
            {
                message.Dispose();
            }
        }

        private bool TryResolveTarget(
            int messageId,
            out TSessionInfo targetSession)
        {
            ClientSession clientSession = GetSession(messageId);
            if (clientSession != null)
            {
                targetSession = clientSession.Session;
                return true;
            }
            targetSession = null;
            return _acceptMissingSessionsForValidation;
        }

        private static void ValidateMessageLength(int signedLength, int payloadLength)
        {
            if (GetPayloadLength(signedLength) != payloadLength)
            {
                throw new ArgumentException(
                    "网关消息有符号长度与正文长度不一致。",
                    nameof(signedLength));
            }
        }

        private static int GetPayloadLength(int signedLength)
        {
            if (signedLength == int.MinValue)
            {
                throw new ArgumentOutOfRangeException(nameof(signedLength));
            }
            return Math.Abs(signedLength);
        }

        private void DrainPendingMessages()
        {
            while (_sendMsgList.Reader.TryRead(out GatewayServerMessage message))
            {
                message.Dispose();
            }
        }

        private static bool HandleRejectedTarget(
            TSessionInfo targetSession,
            string stage,
            string reason,
            int bytes)
        {
            GatewayMetrics.FlowRejected(stage, reason, bytes);
            if (targetSession == null)
            {
                return false;
            }
            GatewayFlowControl.Disconnect(targetSession, stage + "-" + reason);
            return true;
        }

        private void UpdatePeakRequestedCapacity(int requestedCapacity)
        {
            int current = Volatile.Read(ref _peakRequestedCapacity);
            while (requestedCapacity > current)
            {
                int observed = Interlocked.CompareExchange(
                    ref _peakRequestedCapacity,
                    requestedCapacity,
                    current);
                if (observed == current)
                {
                    return;
                }
                current = observed;
            }
        }
    }
}
