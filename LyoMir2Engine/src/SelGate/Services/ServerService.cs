using System;
using System.Threading.Tasks;
using SystemModule;
using SystemModule.Common;
using SystemModule.Sockets;

namespace SelGate.Services
{
    /// <summary>
    /// 客户端服务端(Mir2-SelGate)
    /// </summary>
    public class ServerService
    {
        private readonly LogQueue _logQueue;
        private readonly ISocketServer _serverSocket;
        private readonly SessionManager _sessionManager;
        /// <summary>
        /// 接收封包（客户端-》网关）
        /// </summary>
        internal const int ReceiveQueueCapacity = 4096;
        internal const int ReceiveQueueByteCapacity = 8 * 1024 * 1024;
        private readonly BoundedPayloadChannel<TMessageData> _snedQueue;
        private readonly ClientManager _clientManager;
        private readonly ConfigManager _configManager;

        public ServerService(LogQueue logQueue, ConfigManager configManager, SessionManager sessionManager, ClientManager clientManager)
        {
            _logQueue = logQueue;
            _sessionManager = sessionManager;
            _clientManager = clientManager;
            _configManager = configManager;
            _snedQueue = new BoundedPayloadChannel<TMessageData>(
                ReceiveQueueCapacity,
                ReceiveQueueByteCapacity,
                static message => message.Body?.Length ?? 0);
            _serverSocket = new ISocketServer(ushort.MaxValue, 512);
            _serverSocket.OnClientConnect += ServerSocketClientConnect;
            _serverSocket.OnClientDisconnect += ServerSocketClientDisconnect;
            _serverSocket.OnClientRead += ServerSocketClientRead;
            _serverSocket.OnClientError += ServerSocketClientError;
            _serverSocket.Init();
        }

        public void Start()
        {
            int gatePort = _configManager.GateConfig.m_nGateCount > 0
                ? _configManager.m_xGameGateList[0].nGatePort
                : GateShare.GatePort;
            if (gatePort < 1 || gatePort > ushort.MaxValue)
            {
                throw new InvalidOperationException($"SelGate 监听端口配置无效：GatePort0={gatePort}，有效范围为 1-65535。");
            }

            GateShare.GatePort = gatePort;
            _serverSocket.Start(GateShare.GateAddr, gatePort);
        }

        public void Stop()
        {
            _serverSocket.Shutdown();
        }

        /// <summary>
        /// 处理客户端发过来的消息
        /// </summary>
        public async Task ProcessReviceMessage()
        {
            while (await _snedQueue.WaitToReadAsync())
            {
                while (_snedQueue.TryRead(out var message))
                {
                    var clientSession = _sessionManager.GetSession(message.SessionId);
                    clientSession?.HandleUserPacket(message);
                }
            }
        }

        private void ServerSocketClientConnect(object sender, AsyncUserToken e)
        {
            var clientThread = _clientManager.GetClientThread();
            if (clientThread == null)
            {
                _logQueue.Enqueue("获取服务器实例失败。", 5);
                return;
            }
            var sRemoteAddress = e.RemoteIPaddr;
            _logQueue.EnqueueDebugging($"用户[{sRemoteAddress}]分配到数据库服务器[{clientThread.ClientId}] Server:{clientThread.GetSocketIp()}");
            TSessionInfo sessionInfo = null;
            for (var nIdx = 0; nIdx < clientThread.MaxSession; nIdx++)
            {
                sessionInfo = clientThread.SessionArray[nIdx];
                if (sessionInfo == null)
                {
                    sessionInfo = new TSessionInfo();
                    sessionInfo.Socket = e.Socket;
                    sessionInfo.SocketId = e.ConnectionId;
                    sessionInfo.dwReceiveTick = HUtil32.GetTickCount();
                    sessionInfo.ClientIP = e.RemoteIPaddr;
                    break;
                }
            }
            if (sessionInfo != null)
            {
                _logQueue.Enqueue("开始连接: " + sRemoteAddress, 5);
                _clientManager.AddClientThread(e.ConnectionId, clientThread);//链接成功后建立对应关系
                var userSession = new ClientSession(_configManager, sessionInfo, clientThread, _logQueue);
                userSession.UserEnter();
                _sessionManager.AddSession(sessionInfo.SocketId, userSession);
            }
            else
            {
                e.Socket.Close();
                _logQueue.Enqueue("禁止连接: " + sRemoteAddress, 1);
            }
        }

        private void ServerSocketClientDisconnect(object sender, AsyncUserToken e)
        {
            var sRemoteAddr = e.RemoteIPaddr;
            var nSockIndex = e.ConnectionId;
            var clientThread = _clientManager.GetClientThread(nSockIndex);
            if (clientThread != null && clientThread.boGateReady)
            {
                var userSession = _sessionManager.GetSession(nSockIndex);
                if (userSession != null)
                {
                    var clientSession = _sessionManager.GetSession(e.ConnectionId);
                    clientSession?.UserLeave();
                    clientSession?.CloseSession();
                    _logQueue.Enqueue("断开连接: " + sRemoteAddr, 5);
                }
                _sessionManager.CloseSession(nSockIndex);
            }
            else
            {
                _logQueue.Enqueue("断开链接: " + sRemoteAddr, 5);
                _logQueue.EnqueueDebugging($"获取用户对应网关失败 RemoteAddr:[{sRemoteAddr}] ConnectionId:[{e.ConnectionId}]");
            }
            _clientManager.DeleteClientThread(e.ConnectionId);
        }

        private void ServerSocketClientError(object sender, AsyncSocketErrorEventArgs e)
        {
            _logQueue.Enqueue($"客户端链接错误.[{e.Exception.ErrorCode}]", 5);
        }

        private void ServerSocketClientRead(object sender, AsyncUserToken token)
        {
            var connectionId = token.ConnectionId;
            var userClient = _clientManager.GetClientThread(connectionId);
            var sRemoteAddress = token.RemoteIPaddr;
            if (userClient == null)
            {
                _logQueue.Enqueue("非法攻击: " + sRemoteAddress, 5);
                _logQueue.EnqueueDebugging($"获取用户对应网关失败 RemoteAddr:[{sRemoteAddress}] ConnectionId:[{connectionId}]");
                return;
            }
            if (!userClient.boGateReady)
            {
                _logQueue.Enqueue("未就绪: " + sRemoteAddress, 5);
                _logQueue.EnqueueDebugging($"游戏引擎链接失败 Server:[{userClient.GetSocketIp()}] ConnectionId:[{connectionId}]");
                return;
            }
            var data = new byte[token.BytesReceived];
            Array.Copy(token.ReceiveBuffer, token.Offset, data, 0, data.Length);
            var userData = new TMessageData();
            userData.Body = data;
            userData.SessionId = connectionId;
            if (!_snedQueue.TryWrite(userData))
            {
                token.Socket.Close();
                _logQueue.EnqueueStructured(
                    SystemModule.Common.StructuredLogSeverity.Warning,
                    "Network",
                    "ReceiveQueue.CapacityRejected",
                    "SelGate 接收队列达到条数或字节硬上限，已断开连接。",
                    new SystemModule.Common.StructuredLogFields(
                        SystemModule.Common.StructuredLogField.Integer("sessionId", connectionId),
                        SystemModule.Common.StructuredLogField.Integer("capacity", ReceiveQueueCapacity),
                        SystemModule.Common.StructuredLogField.Integer("byteCapacity", ReceiveQueueByteCapacity)));
            }
        }
    }
}
