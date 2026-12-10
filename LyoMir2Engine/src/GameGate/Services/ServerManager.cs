using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using SystemModule;

namespace GameGate
{
    public class ServerManager
    {
        private static readonly ServerManager instance = new ServerManager();

        public static ServerManager Instance => instance;

        private readonly IList<ServerService> _serverServices;
        private readonly SessionManager _sessionManager;
        private readonly GatewayFlowControlOptions _flowOptions;
        private readonly Func<long> _timestampProvider;
        private readonly long _maximumBacklogTicks;
        private readonly long _maximumIngressBytes;
        private int _stopped;
        private int _queuedMessages;
        private long _queuedBytes;

        /// <summary>
        /// 接收封包（客户端-》网关）
        /// </summary>
        private readonly Channel<GatewayClientMessage> _reviceMsgList;

        public ServerManager()
            : this(
                GatewayFlowControlOptions.Current,
                SessionManager.Instance,
                Stopwatch.GetTimestamp)
        {
        }

        internal ServerManager(
            GatewayFlowControlOptions flowOptions,
            SessionManager sessionManager = null,
            Func<long> timestampProvider = null)
        {
            _flowOptions = flowOptions
                ?? throw new ArgumentNullException(nameof(flowOptions));
            _sessionManager = sessionManager ?? SessionManager.Instance;
            _timestampProvider = timestampProvider ?? Stopwatch.GetTimestamp;
            _maximumBacklogTicks = GatewayFlowControl.ToTimestampTicks(
                _flowOptions.BacklogTimeout);
            _maximumIngressBytes = checked(
                (long)_flowOptions.IngressQueueCapacity
                * _flowOptions.IngressMaxFrameBytes);
            _reviceMsgList = Channel.CreateBounded<GatewayClientMessage>(
                new BoundedChannelOptions(_flowOptions.IngressQueueCapacity)
                {
                    SingleReader = true,
                    SingleWriter = false,
                    AllowSynchronousContinuations = false,
                    FullMode = BoundedChannelFullMode.Wait
                });
            _serverServices = new List<ServerService>();
        }

        internal int PendingIngressMessages => Volatile.Read(ref _queuedMessages);

        internal long PendingIngressBytes => Interlocked.Read(ref _queuedBytes);

        public void AddServer(ServerService serverService)
        {
            _serverServices.Add(serverService);
        }

        public void RemoveServer(ServerService serverService)
        {
            _serverServices.Remove(serverService);
        }

        public void Start()
        {
            var serverQueueTask = new Task[_serverServices.Count];
            for (var i = 0; i < _serverServices.Count; i++)
            {
                if (_serverServices[i] == null)
                {
                    continue;
                }
                serverQueueTask[i] = _serverServices[i].Start();
            }
            Task.WhenAll(serverQueueTask);
        }

        public void Stop()
        {
            if (Interlocked.Exchange(ref _stopped, 1) == 0)
            {
                _reviceMsgList.Writer.TryComplete();
            }
            for (var i = 0; i < _serverServices.Count; i++)
            {
                if (_serverServices[i] == null)
                {
                    continue;
                }
                _serverServices[i].Stop();
            }
            DrainPendingMessages();
        }

        /// <summary>
        /// 客户端消息添加到队列给服务端处理
        /// GameGate -> GameSvr
        /// </summary>
        public bool SendQueue(TMessageData messageData)
        {
            ClientSession clientSession = _sessionManager.GetSession(messageData.MessageId);
            return clientSession != null
                && TryEnqueueOwned(clientSession.Session, messageData);
        }

        internal bool TrySendQueue(TSessionInfo session, ReadOnlySpan<byte> payload)
        {
            if (session == null)
            {
                return false;
            }
            if (payload.Length <= 0)
            {
                return RejectAndDisconnect(session, "ingress", "invalid-frame", payload.Length);
            }
            if (_flowOptions.Enabled
                && payload.Length > _flowOptions.IngressMaxFrameBytes)
            {
                return RejectAndDisconnect(session, "ingress", "frame-too-large", payload.Length);
            }
            if (!TryReserveIngress(session, payload.Length))
            {
                return RejectAndDisconnect(session, "ingress", "quota-exceeded", payload.Length);
            }

            try
            {
                byte[] owned = GC.AllocateUninitializedArray<byte>(payload.Length);
                payload.CopyTo(owned);
                var message = new TMessageData
                {
                    MessageId = session.SessionId,
                    Buffer = owned,
                    BufferLen = owned.Length
                };
                var queued = new GatewayClientMessage(
                    session,
                    message,
                    _timestampProvider());
                if (_reviceMsgList.Writer.TryWrite(queued))
                {
                    GatewayMetrics.IngressEnqueued(
                        PendingIngressMessages,
                        PendingIngressBytes);
                    return true;
                }
            }
            catch
            {
                ReleaseIngress(session, payload.Length);
                throw;
            }

            ReleaseIngress(session, payload.Length);
            return RejectAndDisconnect(session, "ingress", "queue-closed", payload.Length);
        }

        /// <summary>
        /// 处理客户端发过来的消息
        /// </summary>
        public async Task ProcessReviceMessage()
        {
            try
            {
                while (await _reviceMsgList.Reader.WaitToReadAsync())
                {
                    while (_reviceMsgList.Reader.TryRead(out GatewayClientMessage queued))
                    {
                        ProcessQueuedMessage(queued);
                    }
                }
            }
            finally
            {
                DrainPendingMessages();
            }
        }

        internal bool TryReadForValidation(out TMessageData message)
        {
            if (_reviceMsgList.Reader.TryRead(out GatewayClientMessage queued))
            {
                message = queued.Message;
                ReleaseIngress(queued.Session, queued.Message.BufferLen);
                return true;
            }
            message = default;
            return false;
        }

        internal bool ProcessOneForValidation()
        {
            if (!_reviceMsgList.Reader.TryRead(out GatewayClientMessage queued))
            {
                return false;
            }
            ProcessQueuedMessage(queued);
            return true;
        }

        public IList<ServerService> GetServerList()
        {
            return _serverServices;
        }

        public ClientThread GetClientThread()
        {
            //TODO 根据配置文件有四种模式  默认随机
            //1.轮询分配
            //2.总是分配到最小资源 即网关在线人数最小的那个
            //3.一直分配到一个 直到当前玩家达到配置上线，则开始分配到其他可用网关
            //4.按权重分配
            if (_serverServices.Any())
            {
                var random = RandomNumber.GetInstance().Random(_serverServices.Count);
                return _serverServices[random].ClientThread;
            }
            return null;
        }

        private bool TryEnqueueOwned(TSessionInfo session, TMessageData message)
        {
            if (message.Buffer == null
                || message.BufferLen <= 0
                || message.BufferLen > message.Buffer.Length)
            {
                return RejectAndDisconnect(
                    session,
                    "ingress",
                    "invalid-frame",
                    Math.Max(0, message.BufferLen));
            }
            if (_flowOptions.Enabled
                && message.BufferLen > _flowOptions.IngressMaxFrameBytes)
            {
                return RejectAndDisconnect(
                    session,
                    "ingress",
                    "frame-too-large",
                    message.BufferLen);
            }
            if (!TryReserveIngress(session, message.BufferLen))
            {
                return RejectAndDisconnect(
                    session,
                    "ingress",
                    "quota-exceeded",
                    message.BufferLen);
            }

            var queued = new GatewayClientMessage(
                session,
                message,
                _timestampProvider());
            if (_reviceMsgList.Writer.TryWrite(queued))
            {
                GatewayMetrics.IngressEnqueued(
                    PendingIngressMessages,
                    PendingIngressBytes);
                return true;
            }

            ReleaseIngress(session, message.BufferLen);
            return RejectAndDisconnect(
                session,
                "ingress",
                "queue-closed",
                message.BufferLen);
        }

        private bool TryReserveIngress(TSessionInfo session, int bytes)
        {
            if (Volatile.Read(ref _stopped) != 0
                || Volatile.Read(ref session.FlowControlDisconnected) != 0)
            {
                return false;
            }

            long connectionByteLimit = checked(
                (long)_flowOptions.EffectiveIngressCommandsPerConnection
                * _flowOptions.IngressMaxFrameBytes);
            return GatewayFlowControl.TryReserve(
                ref _queuedMessages,
                _flowOptions.IngressQueueCapacity,
                ref _queuedBytes,
                _maximumIngressBytes,
                ref session.PendingIngressCommands,
                _flowOptions.EffectiveIngressCommandsPerConnection,
                ref session.PendingIngressBytes,
                connectionByteLimit,
                bytes);
        }

        private void ReleaseIngress(TSessionInfo session, int bytes)
        {
            GatewayFlowControl.Release(
                ref _queuedMessages,
                ref _queuedBytes,
                ref session.PendingIngressCommands,
                ref session.PendingIngressBytes,
                bytes);
            GatewayMetrics.IngressDepthChanged(
                PendingIngressMessages,
                PendingIngressBytes);
        }

        private void ProcessQueuedMessage(GatewayClientMessage queued)
        {
            try
            {
                if (_flowOptions.IsBacklogTimeoutEnabled
                    && GatewayFlowControl.IsExpired(
                        queued.EnqueuedTimestamp,
                        _timestampProvider(),
                        _maximumBacklogTicks))
                {
                    GatewayMetrics.BacklogItemExpired("ingress");
                    GatewayFlowControl.Disconnect(
                        queued.Session,
                        "ingress-backlog-expired");
                    return;
                }

                ClientSession clientSession = _sessionManager.GetSession(
                    queued.Message.MessageId);
                if (clientSession == null
                    || !ReferenceEquals(clientSession.Session, queued.Session))
                {
                    return;
                }
                clientSession.HandleSessionPacket(queued.Message);
            }
            catch (Exception ex)
            {
                LogQueue.Instance.Enqueue(ex);
                GatewayFlowControl.Disconnect(
                    queued.Session,
                    "ingress-processing-failed");
            }
            finally
            {
                ReleaseIngress(queued.Session, queued.Message.BufferLen);
            }
        }

        private void DrainPendingMessages()
        {
            while (_reviceMsgList.Reader.TryRead(out GatewayClientMessage queued))
            {
                ReleaseIngress(queued.Session, queued.Message.BufferLen);
            }
        }

        private static bool RejectAndDisconnect(
            TSessionInfo session,
            string stage,
            string reason,
            int bytes)
        {
            GatewayMetrics.FlowRejected(stage, reason, bytes);
            GatewayFlowControl.Disconnect(session, stage + "-" + reason);
            return false;
        }

        private readonly struct GatewayClientMessage
        {
            internal GatewayClientMessage(
                TSessionInfo session,
                TMessageData message,
                long enqueuedTimestamp)
            {
                Session = session;
                Message = message;
                EnqueuedTimestamp = enqueuedTimestamp;
            }

            internal TSessionInfo Session { get; }

            internal TMessageData Message { get; }

            internal long EnqueuedTimestamp { get; }
        }
    }
}
