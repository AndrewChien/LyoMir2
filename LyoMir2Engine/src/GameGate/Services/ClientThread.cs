using System;
using System.Buffers;
using System.Net.Sockets;
using System.Threading;
using SystemModule;
using GameSvr.Transport;
using SystemModule.Packages;
using SystemModule.Sockets;

namespace GameGate
{
    /// <summary>
    /// 网关客户端(GameGate-GameSvr)
    /// </summary>
    public class ClientThread
    {
        private readonly IClientScoket ClientSocket;
        private readonly InternalGatewayFramingMode _framingMode;
        private readonly InternalGatewayReceiveStateMachine _receiveStateMachine;
        private readonly InternalGatewayPayloadHandler _receivePayloadHandler;
        private readonly InternalGatewayPacketHandler _serverPacketHandler;
        private readonly SessionManager _sessionManager;
        private readonly object _receiveStateSync = new object();
        /// <summary>
        /// 网关编号（初始化的时候进行分配）
        /// </summary>
        public int ClientId = 0;
        /// <summary>
        /// 用户会话
        /// </summary>
        public TSessionInfo[] SessionArray = new TSessionInfo[GateShare.MaxSession];
        /// <summary>
        ///  网关游戏服务器之间检测是否失败（超时）
        /// </summary>
        public bool CheckServerFail = false;
        /// <summary>
        /// 网关游戏服务器之间检测是否失败次数
        /// </summary>
        public int CheckServerFailCount = 0;
        /// <summary>
        /// 独立Buffer分区
        /// </summary>
        private byte[] ReceiveBuffer = null;
        /// <summary>
        /// 上次剩下多少字节未处理
        /// </summary>
        private int BuffLen = 0;
        /// <summary>
        /// 网关是否就绪
        /// </summary>
        public bool GateReady = false;
        /// <summary>
        /// 发送总字节数
        /// </summary>
        public int SendBytes;
        /// <summary>
        /// 接收总字节数
        /// </summary>
        public int ReceiveBytes;
        private int _checkRecviceTick = 0;
        private int _checkServerTick = 0;
        private int _checkServerTimeMin = 0;
        private int _checkServerTimeMax = 0;
        private int _stopping;
        /// <summary>
        /// 日志
        /// </summary>
        private LogQueue _logQueue => LogQueue.Instance;

        public ClientThread(int clientId, GameGateInfo gameGate)
            : this(clientId, gameGate, InternalGatewayFramingFeature.CurrentMode)
        {
        }

        internal ClientThread(
            int clientId,
            GameGateInfo gameGate,
            InternalGatewayFramingMode framingMode,
            ArrayPool<byte> receiveBufferPool = null,
            SessionManager sessionManager = null)
        {
            ClientId = clientId;
            _framingMode = framingMode;
            _receiveStateMachine = new InternalGatewayReceiveStateMachine(receiveBufferPool);
            _receivePayloadHandler = HandleServerPayload;
            _serverPacketHandler = HandleServerPacket;
            _sessionManager = sessionManager ?? SessionManager.Instance;
            ClientSocket = new IClientScoket();
            ClientSocket.Host = gameGate.sServerAdress;
            ClientSocket.Port = gameGate.nServerPort;
            ClientSocket.OnConnected += ClientSocketConnect;
            ClientSocket.OnDisconnected += ClientSocketDisconnect;
            if (_framingMode == InternalGatewayFramingMode.LengthPrefixed)
            {
                ClientSocket.ReceivedData += ClientSocketRead;
            }
            else
            {
                ClientSocket.ReceivedDatagram += ClientSocketReadLegacy;
            }
            ClientSocket.OnError += ClientSocketError;
            ReceiveBytes = 0;
            SendBytes = 0;
        }

        public bool IsConnected => ClientSocket.IsConnected;

        public string GetSocketIp()
        {
            return $"{ClientSocket.Host}:{ClientSocket.Port}";
        }

        public void Start()
        {
            ClientSocket.Connect();
        }

        public void ReConnected()
        {
            if (Volatile.Read(ref _stopping) == 0
                && !ClientSocket.IsConnected
                && !ClientSocket.IsBusy)
            {
                ClientSocket.Connect();
            }
        }

        public string GetSessionCount()
        {
            var count = 0;
            for (int i = 0; i < SessionArray.Length; i++)
            {
                if (SessionArray[i] != null && SessionArray[i].Socket != null)
                {
                    count++;
                }
            }
            return count + "/" + count;
        }

        public void Stop()
        {
            if (Interlocked.Exchange(ref _stopping, 1) != 0)
            {
                return;
            }

            ClientSocket.Disconnect();
            lock (_receiveStateSync)
            {
                _receiveStateMachine.Dispose();
            }
        }

        public TSessionInfo[] GetSession()
        {
            return SessionArray;
        }

        private void ClientSocketConnect(object sender, DSCClientConnectedEventArgs e)
        {
            GateReady = true;
            lock (_receiveStateSync)
            {
                _receiveStateMachine.Reset();
                ReceiveBuffer = null;
                BuffLen = 0;
            }
            _checkServerTick = HUtil32.GetTickCount();
            _checkRecviceTick = HUtil32.GetTickCount();
            CheckServerFail = false;
            RestSessionArray();
            _checkServerTimeMin = 0;
            _checkServerTimeMax = 0;
            _logQueue.Enqueue($"[{ClientId}] 游戏引擎[{e.RemoteAddress}:{e.RemotePort}]链接成功.", 1);
            _logQueue.EnqueueDebugging($"线程[{Guid.NewGuid():N}]连接 {e.RemoteAddress}:{e.RemotePort} 成功...");
            ReceiveBytes = 0;
            SendBytes = 0;
            ClientManager.Instance.AddClientThread(ClientId, this);
        }

        private void ClientSocketDisconnect(object sender, DSCClientConnectedEventArgs e)
        {
            for (var i = 0; i < GateShare.MaxSession; i++)
            {
                var userSession = SessionArray[i];
                if (userSession != null)
                {
                    if (userSession.Socket != null && userSession.Socket == e.socket)
                    {
                        userSession.Socket.Close();
                        userSession.Socket = null;
                        userSession.SckHandle = -1;
                    }
                }
            }
            RestSessionArray();
            lock (_receiveStateSync)
            {
                ReceiveBuffer = null;
                BuffLen = 0;
                if (Volatile.Read(ref _stopping) == 0)
                {
                    _receiveStateMachine.Reset();
                }
            }
            GateReady = false;
            _logQueue.Enqueue($"[{ClientId}] 游戏引擎[{e.RemoteAddress}:{e.RemotePort}]断开链接.", 1);
            if (Volatile.Read(ref _stopping) == 0)
            {
                CheckServerFail = true;
            }
            ClientManager.Instance.DeleteClientThread(ClientId);
        }

        /// <summary>
        /// 收到GameSvr发来的消息
        /// </summary>
        private void ClientSocketRead(object sender, Socket socket, ReadOnlySpan<byte> data)
        {
            ProcLengthPrefixedReceiveBuffer(data, disconnectOnProtocolError: true);
            ReceiveBytes += data.Length;
        }

        private void ClientSocketReadLegacy(object sender, DSCClientDataInEventArgs e)
        {
            ProcLegacyReceiveBuffer(e.Buff, e.BuffLen);
            ReceiveBytes += e.BuffLen;
        }

        private const int HeaderMessageSize = 20;

        private void ProcReceiveBuffer(byte[] data, int nMsgLen)
        {
            if (data == null || nMsgLen < 0 || nMsgLen > data.Length)
            {
                throw new ArgumentException("GameSvr 接收缓冲区长度无效。", nameof(nMsgLen));
            }

            if (_framingMode == InternalGatewayFramingMode.LengthPrefixed)
            {
                ProcLengthPrefixedReceiveBuffer(
                    data.AsSpan(0, nMsgLen),
                    disconnectOnProtocolError: false);
                return;
            }

            ProcLegacyReceiveBuffer(data, nMsgLen);
        }

        internal void ProcessReceiveForValidation(byte[] data, int length) =>
            ProcReceiveBuffer(data, length);

        internal int BufferedReceiveBytesForValidation =>
            _framingMode == InternalGatewayFramingMode.LengthPrefixed
                ? _receiveStateMachine.BufferedBytes
                : BuffLen;

        internal long CompletedReceiveFramesForValidation =>
            _receiveStateMachine.CompletedFrameCount;

        internal long FragmentedReceiveFramesForValidation =>
            _receiveStateMachine.FragmentedFrameCount;

        internal long ReceiveProtocolErrorsForValidation =>
            _receiveStateMachine.ProtocolErrorCount;

        internal InternalGatewayFramingMode FramingModeForValidation => _framingMode;

        private void ProcLengthPrefixedReceiveBuffer(
            ReadOnlySpan<byte> data,
            bool disconnectOnProtocolError)
        {
            InternalGatewayReceiveStatus status;
            try
            {
                lock (_receiveStateSync)
                {
                    status = _receiveStateMachine.Append(data, _receivePayloadHandler);
                }
            }
            catch (Exception)
            {
                _logQueue.Enqueue("[Exception] ProcLengthPrefixedReceiveBuffer", 5);
                if (disconnectOnProtocolError)
                {
                    DisconnectForProtocolError(InternalGatewayReceiveStatus.Faulted);
                }
                return;
            }

            if (status is InternalGatewayReceiveStatus.InvalidLength
                or InternalGatewayReceiveStatus.InvalidPayload
                or InternalGatewayReceiveStatus.Faulted
                or InternalGatewayReceiveStatus.Disposed)
            {
                if (disconnectOnProtocolError)
                {
                    DisconnectForProtocolError(status);
                }
            }
        }

        private void ProcLegacyReceiveBuffer(byte[] data, int nMsgLen)
        {
            var bufferOffset = 0;
            try
            {
                byte[] workingBuffer = PrepareReceiveBuffer(data, nMsgLen, out int remainingLength);

                while (remainingLength >= HeaderMessageSize)
                {
                    InternalGatewayPacketHeader packetHeader = InternalGatewayPacketHeader.Read(
                        workingBuffer.AsSpan(bufferOffset, HeaderMessageSize));
                    if (packetHeader.PacketCode == 0)
                    {
                        _logQueue.Enqueue("不应该出现这个文字", 5);
                        break;
                    }
                    if (packetHeader.PacketCode == Grobal2.RUNGATECODE)
                    {
                        var frameLength = checked(Math.Abs(packetHeader.PackLength) + HeaderMessageSize);
                        if (frameLength > remainingLength)
                        {
                            break;
                        }

                        ProcessServerFrame(
                            packetHeader,
                            workingBuffer.AsSpan(
                                bufferOffset + HeaderMessageSize,
                                frameLength - HeaderMessageSize));

                        bufferOffset += frameLength;
                        remainingLength -= frameLength;
                    }
                    else
                    {
                        bufferOffset++;
                        remainingLength--;
                        _logQueue.EnqueueDebugging("看到这行字也有点问题.");
                    }
                }

                PreserveReceiveRemainder(workingBuffer, bufferOffset, remainingLength);
            }
            catch (Exception)
            {
                _logQueue.Enqueue($"[Exception] ProcLegacyReceiveBuffer BuffIndex:{bufferOffset}", 5);
            }
        }

        private byte[] PrepareReceiveBuffer(byte[] data, int nMsgLen, out int remainingLength)
        {
            if (data == null || nMsgLen < 0 || nMsgLen > data.Length)
            {
                throw new ArgumentException("GameSvr 接收缓冲区长度无效。", nameof(nMsgLen));
            }

            if (BuffLen > 0)
            {
                remainingLength = checked(BuffLen + nMsgLen);
                byte[] workingBuffer = GC.AllocateUninitializedArray<byte>(remainingLength);
                ReceiveBuffer.AsSpan(0, BuffLen).CopyTo(workingBuffer);
                data.AsSpan(0, nMsgLen).CopyTo(workingBuffer.AsSpan(BuffLen));
                return workingBuffer;
            }

            remainingLength = nMsgLen;
            return data;
        }

        private void PreserveReceiveRemainder(
            byte[] workingBuffer,
            int bufferOffset,
            int remainingLength)
        {
            if (remainingLength > 0)
            {
                if (bufferOffset > 0)
                {
                    workingBuffer.AsSpan(bufferOffset, remainingLength).CopyTo(workingBuffer);
                }
                ReceiveBuffer = workingBuffer;
                BuffLen = remainingLength;
            }
            else
            {
                ReceiveBuffer = null;
                BuffLen = 0;
            }
        }

        private bool HandleServerPayload(ReadOnlySpan<byte> payload)
        {
            return InternalGatewayLogicalPacketParser.Consume(
                payload,
                _serverPacketHandler) == InternalGatewayPacketParseStatus.Complete;
        }

        private bool HandleServerPacket(
            InternalGatewayPacketHeader header,
            ReadOnlySpan<byte> body) => ProcessServerFrame(header, body);

        private void DisconnectForProtocolError(InternalGatewayReceiveStatus status)
        {
            _logQueue.Enqueue($"GameSvr 内部 frame 协议错误，连接已断开: {status}.", 5);
            DisconnectForReconnect("protocol-error:" + status);
        }

        private bool ProcessServerFrame(
            InternalGatewayPacketHeader packetHeader,
            ReadOnlySpan<byte> body)
        {
            switch (packetHeader.Ident)
            {
                case Grobal2.GM_CHECKSERVER:
                    CheckServerFail = false;
                    CheckServerFailCount = 0;
                    _checkServerTick = HUtil32.GetTickCount();
                    break;
                case Grobal2.GM_SERVERUSERINDEX:
                    var userSession = _sessionManager.GetSession(packetHeader.SocketIdx);
                    if (userSession != null)
                    {
                        userSession.m_nSvrListIdx = packetHeader.UserIndex;
                    }
                    break;
                case Grobal2.GM_RECEIVE_OK:
                    _checkServerTimeMin = HUtil32.GetTickCount() - _checkRecviceTick;
                    if (_checkServerTimeMin > _checkServerTimeMax)
                    {
                        _checkServerTimeMax = _checkServerTimeMin;
                    }
                    _checkRecviceTick = HUtil32.GetTickCount();
                    SendServerMsg(Grobal2.GM_RECEIVE_OK, 0, 0, 0, 0, "");
                    break;
                case Grobal2.GM_DATA:
                    if (_framingMode == InternalGatewayFramingMode.Legacy)
                    {
                        EnqueueLegacyServerMessage(packetHeader, body);
                        return true;
                    }
                    return _sessionManager.TryAddPooledToQueue(
                        packetHeader.SocketIdx,
                        packetHeader.PackLength,
                        body);
                case Grobal2.GM_TEST:
                    break;
            }
            return true;
        }

        private void EnqueueLegacyServerMessage(
            InternalGatewayPacketHeader packetHeader,
            ReadOnlySpan<byte> body)
        {
            var ownedBody = GC.AllocateUninitializedArray<byte>(body.Length);
            body.CopyTo(ownedBody);
            _sessionManager.AddToQueue(new TMessageData
            {
                MessageId = packetHeader.SocketIdx,
                Buffer = ownedBody,
                BufferLen = packetHeader.PackLength
            });
        }

        private void ClientSocketError(object sender, DSCClientErrorEventArgs e)
        {
            string reason;
            switch (e.ErrorCode)
            {
                case System.Net.Sockets.SocketError.ConnectionRefused:
                    reason = "connection-refused";
                    break;
                case System.Net.Sockets.SocketError.ConnectionReset:
                    reason = "connection-reset";
                    break;
                case System.Net.Sockets.SocketError.TimedOut:
                    reason = "socket-timeout";
                    break;
                case System.Net.Sockets.SocketError.NoBufferSpaceAvailable:
                    reason = "send-queue-capacity";
                    break;
                default:
                    reason = "socket-error:" + e.ErrorCode;
                    break;
            }

            _logQueue.Enqueue(
                $"[{ClientId}] 游戏引擎[{ClientSocket.Host}:{ClientSocket.Port}]连接异常，原因={reason}，SocketError={e.ErrorCode}。",
                1);
            GateReady = false;
            if (Volatile.Read(ref _stopping) == 0)
            {
                CheckServerFail = true;
            }
        }

        public void RestSessionArray()
        {
            for (var i = 0; i < GateShare.MaxSession; i++)
            {
                if (SessionArray[i] != null)
                {
                    SessionArray[i].Socket = null;
                    SessionArray[i].nUserListIndex = 0;
                    SessionArray[i].dwReceiveTick = HUtil32.GetTickCount();
                    SessionArray[i].SckHandle = 0;
                    SessionArray[i].SessionId = 0;
                }
            }
        }

        public void SendServerMsg(ushort nIdent, ushort wSocketIndex, int nSocket, ushort nUserListIndex, int nLen,
            string Data)
        {
            if (!string.IsNullOrEmpty(Data))
            {
                var strBuff = HUtil32.GetBytes(Data);
                SendServerMsg(nIdent, wSocketIndex, nSocket, nUserListIndex, nLen, strBuff);
            }
            else
            {
                SendServerMsg(nIdent, wSocketIndex, nSocket, nUserListIndex, nLen, (byte[])null);
            }
        }

        /// <summary>
        /// 玩家进入游戏
        /// </summary>
        public void UserEnter(ushort wSocketIndex, int nSocket, string Data)
        {
            SendServerMsg(Grobal2.GM_OPEN, wSocketIndex, nSocket, 0, Data.Length, Data);
        }

        /// <summary>
        /// 玩家退出游戏
        /// </summary>
        public void UserLeave(int scoket)
        {
            SendServerMsg(Grobal2.GM_CLOSE, 0, scoket, 0, 0, "");
        }

        private void SendServerMsg(ushort nIdent, ushort wSocketIndex, int nSocket, ushort nUserListIndex, int nLen,
            byte[] Data)
        {
            var GateMsg = new PacketHeader();
            GateMsg.PacketCode = Grobal2.RUNGATECODE;
            GateMsg.Socket = nSocket;
            GateMsg.SocketIdx = wSocketIndex;
            GateMsg.Ident = nIdent;
            GateMsg.UserIndex = nUserListIndex;
            GateMsg.PackLength = nLen;
            int dataLength = Data?.Length ?? 0;
            var sendBuffer = GC.AllocateUninitializedArray<byte>(HeaderMessageSize + dataLength);
            GateMsg.Write(sendBuffer);
            if (Data is { Length: > 0 })
            {
                Data.AsSpan().CopyTo(sendBuffer.AsSpan(HeaderMessageSize));
            }
            SendBuffer(sendBuffer);
        }

        /// <summary>
        /// 发送消息到GameSvr
        /// </summary>
        /// <param name="sendBuffer"></param>
        public void SendBuffer(byte[] sendBuffer)
        {
            if (!ClientSocket.IsConnected)
            {
                return;
            }
            byte[] transportBuffer = _framingMode == InternalGatewayFramingMode.LengthPrefixed
                ? InternalGatewayFrameCodec.CreateOwnedFrame(sendBuffer)
                : sendBuffer;
            SendBytes += transportBuffer.Length;
            ClientSocket.Send(transportBuffer);
        }

        public void CheckServerIsTimeOut()
        {
            if ((HUtil32.GetTickCount() - _checkServerTick) > GateShare.dwCheckServerTimeOutTime && CheckServerFailCount <= 20)
            {
                CheckServerFail = true;
                DisconnectForReconnect("heartbeat-timeout");
                CheckServerFailCount++;
                _logQueue.Enqueue($"服务器[{GetSocketIp()}]心跳超时，连接已关闭并等待重连。失败次数={CheckServerFailCount}。", 1);
            }
        }

        private void DisconnectForReconnect(string reason)
        {
            if (Volatile.Read(ref _stopping) != 0)
            {
                return;
            }

            ClientSocket.Disconnect();
            lock (_receiveStateSync)
            {
                if (Volatile.Read(ref _stopping) != 0)
                {
                    return;
                }

                _receiveStateMachine.Reset();
                ReceiveBuffer = null;
                BuffLen = 0;
            }
            RestSessionArray();
            GateReady = false;
            CheckServerFail = true;
            ClientManager.Instance.DeleteClientThread(ClientId);
            _logQueue.EnqueueDebugging(
                $"游戏引擎[{GetSocketIp()}]连接进入重连状态，原因={reason}。");
        }

        public void CheckTimeOutSession()
        {
            for (var j = 0; j < SessionArray.Length; j++)
            {
                var userSession = SessionArray[j];
                if (userSession != null && userSession.Socket != null)
                {
                    if ((HUtil32.GetTickCount() - userSession.dwReceiveTick) > GateShare.dwSessionTimeOutTime) //清理超时用户会话 
                    {
                        userSession.Socket.Close();
                        userSession.Socket = null;
                        userSession.SckHandle = -1;
                    }
                }
                _checkServerTimeMin = HUtil32.GetTickCount() - _checkServerTick;
                if (_checkServerTimeMax < _checkServerTimeMin)
                {
                    _checkServerTimeMax = _checkServerTimeMin;
                }
            }
        }
    }
}
