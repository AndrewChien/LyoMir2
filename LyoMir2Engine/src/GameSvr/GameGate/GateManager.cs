using System.Collections.Concurrent;
using System.Net.Sockets;
using GameSvr.Simulation;
using SystemModule;
using SystemModule.Common;
using GameSvr.Transport;
using SystemModule.Packages;
using SystemModule.Sockets;

namespace GameSvr
{
    public class GateManager
    {
        private static readonly GateManager instance = new GateManager();
        public static GateManager Instance => instance;
        internal static Action<int, int> CloseUserObserverForValidation { get; set; }
        internal static bool SuppressCloseUserTransportForValidation { get; set; }
        private readonly ISocketServer _gateSocket = null;
        private readonly object m_RunSocketSection = null;
        private readonly InternalGatewayFramingMode _framingMode;
        internal const int DefaultReceiveQueueCapacity = GameGateReceiveQueue<GateService>.DefaultCapacity;
        private readonly GameGateReceiveQueue<GateService> _receiveQueue;
        private readonly ConcurrentDictionary<int, GateService> _gateDataService;

        private GateManager()
        {
            m_RunSocketSection = new object();
            _framingMode = InternalGatewayFramingFeature.CurrentMode;
            LoadRunAddr();
            GameGateReceiveQueueOptions receiveOptions = GameGateReceiveQueueOptions.FromEnvironment();
            _receiveQueue = new GameGateReceiveQueue<GateService>(
                static (target, data) => target.HandleReceiveBuffer(data),
                static (target, reason) => target.DisconnectQueuedReceive(reason),
                receiveOptions.Capacity,
                maximumQueuedBytes: receiveOptions.MaximumQueuedBytes);
            _gateDataService = new ConcurrentDictionary<int, GateService>();
            _gateSocket = new ISocketServer(10, 1024);
            _gateSocket.OnClientConnect += GateSocketClientConnect;
            _gateSocket.OnClientDisconnect += GateSocketClientDisconnect;
            _gateSocket.OnClientRead += GateSocketClientRead;
            _gateSocket.OnClientError += GateSocketClientError;
            _gateSocket.Init();
        }

        public void Start()
        {
            _gateSocket.Start(M2Share.g_Config.sGateAddr, M2Share.g_Config.nGatePort);
            M2Share.MainOutMessage($"游戏网关[{ M2Share.g_Config.sGateAddr}:{M2Share.g_Config.nGatePort}]已启动...");
        }

        public void Stop()
        {
            _gateSocket.Shutdown();
            StopMessageQueue();
        }

        internal void StopMessageQueue() => _receiveQueue.Stop();

        private void LoadRunAddr()
        {
            var sFileName = ".\\RunAddr.txt";
            if (File.Exists(sFileName))
            {
                var runAddrList = new StringList();
                runAddrList.LoadFromFile(sFileName);
                M2Share.TrimStringList(runAddrList);
            }
        }

        private void AddGate(AsyncUserToken e)
        {
            const string sGateOpen = "游戏网关({0})已打开...";
            const string sKickGate = "服务器未就绪: {0}";
            if (M2Share.boStartReady)
            {
                if (_gateDataService.Count > 20)
                {
                    e.Socket.Close();
                    return;
                }
                var gateInfo = new TGateInfo();
                gateInfo.nSendMsgCount = 0;
                gateInfo.nSendRemainCount = 0;
                gateInfo.dwSendTick = HUtil32.GetTickCount();
                gateInfo.nSendMsgBytes = 0;
                gateInfo.nSendedMsgCount = 0;
                gateInfo.boUsed = true;
                gateInfo.SocketId = e.ConnectionId;
                gateInfo.Socket = e.Socket;
                gateInfo.UserList = new List<TGateUserInfo>();
                gateInfo.nUserCount = 0;
                gateInfo.boSendKeepAlive = false;
                gateInfo.nSendChecked = 0;
                gateInfo.nSendBlockCount = 0;
                M2Share.MainOutMessage(string.Format(sGateOpen, e.EndPoint));
                _gateDataService.TryAdd(
                    e.ConnectionId,
                    new GateService(e.ConnectionId, gateInfo, _framingMode));
                _gateDataService[e.ConnectionId].StartQueueService();
            }
            else
            {
                M2Share.ErrorMessage(string.Format(sKickGate, e.EndPoint));
                e.Socket.Close();
            }
        }

        public void CloseUser(int gateIdx, int nSocket)
        {
            CloseUserObserverForValidation?.Invoke(gateIdx, nSocket);
            if (SuppressCloseUserTransportForValidation)
            {
                return;
            }

            if (_gateDataService.ContainsKey(gateIdx))
            {
                _gateDataService[gateIdx].CloseUser(nSocket);
            }
            else
            {
                Console.WriteLine("未找到用户对应Socket服务.");
            }
        }

        public void KickUser(string sAccount, int nSessionID, int payMode)
        {
            const string sExceptionMsg = "[Exception] TRunSocket::KickUser";
            const string sKickUserMsg = "当前登录帐号正在其它位置登录，本机已被强行离线!!!";
            try
            {
                var keys = _gateDataService.Keys.ToList();
                for (int i = 0; i < _gateDataService.Count; i++)
                {
                    var gateInfo = _gateDataService[keys[i]].GateInfo;
                    if (gateInfo.boUsed && gateInfo.Socket != null && gateInfo.UserList != null)
                    {
                        HUtil32.EnterCriticalSection(m_RunSocketSection);
                        try
                        {
                            for (var j = 0; j < gateInfo.UserList.Count; j++)
                            {
                                var gateUserInfo = gateInfo.UserList[j];
                                if (gateUserInfo == null)
                                {
                                    continue;
                                }
                                if (gateUserInfo.sAccount == sAccount || gateUserInfo.nSessionID == nSessionID)
                                {
                                    if (gateUserInfo.FrontEngine != null)
                                    {
                                        gateUserInfo.FrontEngine.DeleteHuman(keys[i], gateUserInfo.nSocket, gateUserInfo.nGSocketIdx, gateUserInfo.sAccount, gateUserInfo.nSessionID);
                                    }
                                    if (gateUserInfo.UserEngine != null)
                                    {
                                        gateUserInfo.UserEngine.DeleteUserOpenInfo(keys[i], gateUserInfo.nSocket, gateUserInfo.nGSocketIdx);
                                    }
                                    if (gateUserInfo.PlayObject != null)
                                    {
                                        if (payMode == 0)
                                        {
                                            gateUserInfo.PlayObject.SysMsg(sKickUserMsg, MsgColor.Red, MsgType.Hint);
                                        }
                                        else
                                        {
                                            gateUserInfo.PlayObject.SysMsg("账号付费时间已到,本机已被强行离线,请充值后再继续进行游戏!", MsgColor.Red, MsgType.Hint);
                                        }
                                        gateUserInfo.PlayObject.m_boEmergencyClose = true;
                                        gateUserInfo.PlayObject.m_boSoftClose = true;
                                    }
                                    gateInfo.UserList[j] = null;
                                    gateInfo.nUserCount -= 1;
                                    break;
                                }
                            }
                        }
                        finally
                        {
                            HUtil32.LeaveCriticalSection(m_RunSocketSection);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                M2Share.ErrorMessage(sExceptionMsg);
                M2Share.ErrorMessage(e.Message, MessageType.Error);
            }
        }

        public void CloseAllGate()
        {
            var keys = _gateDataService.Keys.ToList();
            for (int i = 0; i < _gateDataService.Count; i++)
            {
                _gateDataService[keys[i]].GateInfo.Socket.Close();
            }
        }

        public void CloseErrGate(Socket Socket)
        {
            if (Socket.Connected)
            {
                Socket.Close();
            }
        }

        private void CloseGate(AsyncUserToken e)
        {
            TGateUserInfo GateUser;
            IList<TGateUserInfo> UserList;
            TGateInfo Gate;
            const string sGateClose = "游戏网关({0}:{1})已关闭，原因={2}。";
            HUtil32.EnterCriticalSection(m_RunSocketSection);
            try
            {
                if (!_gateDataService.TryGetValue(e.ConnectionId, out GateService gateService))
                {
                    return;
                }
                Gate = gateService.GateInfo;
                if (Gate.Socket == null)
                {
                    return;
                }
                if (Gate.SocketId.Equals(e.ConnectionId))
                {
                    UserList = Gate.UserList;
                    for (var i = 0; i < UserList.Count; i++)
                    {
                        GateUser = UserList[i];
                        if (GateUser != null)
                        {
                            if (GateUser.PlayObject != null)
                            {
                                GateUser.PlayObject.m_boEmergencyClose = true;
                                if (!GateUser.PlayObject.m_boReconnection)
                                {
                                    IdSrvClient.Instance.SendHumanLogOutMsg(GateUser.sAccount, GateUser.nSessionID);
                                }
                            }
                            UserList[i] = null;
                        }
                    }
                    Gate.UserList = null;
                    Gate.boUsed = false;
                    Gate.Socket = null;
                    M2Share.ErrorMessage(string.Format(
                        sGateClose,
                        e.EndPoint?.Address,
                        e.EndPoint?.Port,
                        gateService.DisconnectReason));
                    if (_gateDataService.TryRemove(e.ConnectionId, out GateService removedGateService))
                    {
                        removedGateService.Stop();
                    }
                    else
                    {
                        Console.WriteLine("取消网关服务失败.");
                    }
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(m_RunSocketSection);
            }
        }

        public void SendOutConnectMsg(int nGateIdx, int nSocket, int nGsIdx)
        {
            var defMsg = Grobal2.MakeDefaultMsg(Grobal2.SM_OUTOFCONNECTION, 0, 0, 0, 0);
            var msgHeader = new PacketHeader();
            msgHeader.PacketCode = Grobal2.RUNGATECODE;
            msgHeader.Socket = nSocket;
            msgHeader.SocketIdx = (ushort)nGsIdx;
            msgHeader.Ident = Grobal2.GM_DATA;
            msgHeader.PackLength = ClientPacket.PackSize;
            ClientOutMessage outMessage = new ClientOutMessage(msgHeader, defMsg);
            if (!AddGateBuffer(nGateIdx, outMessage.GetBuffer()))
            {
                Console.WriteLine("发送玩家退出消息失败.");
            }
        }

        /// <summary>
        /// 设置用户对应网关编号
        /// </summary>
        public void SetGateUserList(int nGateIdx, int nSocket, TPlayObject PlayObject)
        {
            if (!_gateDataService.ContainsKey(nGateIdx))
            {
                return;
            }
            var dataService = _gateDataService[nGateIdx];
            dataService?.SetGateUserList(nSocket, PlayObject);
        }

        public void Run()
        {
            var dwRunTick = HUtil32.GetTickCount();
            if (M2Share.boStartReady)
            {
                if (_gateDataService.Count > 0)
                {
                    var gateServiceList = _gateDataService.Values.ToList();
                    foreach (var gateService in gateServiceList)
                    {
                        var gateInfo = gateService.GateInfo;
                        if (gateInfo.Socket != null)
                        {
                            if (HUtil32.GetTickCount() - gateInfo.dwSendTick >= 1000)
                            {
                                gateInfo.dwSendTick = HUtil32.GetTickCount();
                                gateInfo.nSendMsgBytes = gateInfo.nSendBytesCount;
                                gateInfo.nSendedMsgCount = gateInfo.nSendCount;
                                gateInfo.nSendBytesCount = 0;
                                gateInfo.nSendCount = 0;
                            }
                            if (gateInfo.boSendKeepAlive)
                            {
                                gateInfo.boSendKeepAlive = false;
                                SendCheck(gateInfo.Socket, Grobal2.GM_CHECKSERVER);
                            }
                        }
                    }
                }
            }
            M2Share.g_nSockCountMin = HUtil32.GetTickCount() - dwRunTick;
            if (M2Share.g_nSockCountMin > M2Share.g_nSockCountMax)
            {
                M2Share.g_nSockCountMax = M2Share.g_nSockCountMin;
            }
        }

        private void SendGateTestMsg(int nIndex)
        {
            var defMsg = new ClientPacket();
            var msgHdr = new PacketHeader
            {
                PacketCode = Grobal2.RUNGATECODE,
                Socket = 0,
                Ident = Grobal2.GM_TEST,
                PackLength = 100
            };
            var padding = new byte[msgHdr.PackLength - ClientPacket.PackSize];
            var data = GateOutputEnvelope.Create(msgHdr, defMsg, padding);
            if (!M2Share.GateManager.AddGateBuffer(nIndex, data))
            {
                data = null;
            }
        }

        private void SendCheck(Socket Socket, int nIdent)
        {
            if (!Socket.Connected)
            {
                return;
            }
            var MsgHeader = new PacketHeader
            {
                PacketCode = Grobal2.RUNGATECODE,
                Socket = 0,
                Ident = (ushort)nIdent,
                PackLength = 0
            };
            if (Socket.Connected)
            {
                byte[] envelope = GateOutputEnvelope.Create(MsgHeader, null, ReadOnlySpan<byte>.Empty);
                ReadOnlySpan<byte> socketFrame = GateService.SelectSocketFrame(envelope, _framingMode);
                Socket.Send(socketFrame, SocketFlags.None);
            }
        }

        /// <summary>
        /// 添加到网关发送队列
        /// GameSvr->GameGate
        /// </summary>
        /// <returns></returns>
        public bool AddGateBuffer(int gateIdx, byte[] buffer)
        {
            var result = false;
            if (_gateDataService.ContainsKey(gateIdx))
            {
                _gateDataService[gateIdx].HandleSendBuffer(buffer);
                result = true;
            }
            return result;
        }

        internal bool AddGateBuffer(int gateIdx, ReadOnlySpan<byte> buffer)
        {
            if (!_gateDataService.TryGetValue(gateIdx, out GateService gateService))
            {
                return false;
            }

            gateService.HandleSendBuffer(buffer);
            return true;
        }

        /// <summary>
        /// 将共享广播批次的所有权转移到指定 Gate。Gate 不存在时所有权仍属于调用方。
        /// </summary>
        internal bool AddSharedGateBatch(int gateIdx, SharedGateSendBatch batch)
        {
            ArgumentNullException.ThrowIfNull(batch);
            if (!_gateDataService.TryGetValue(gateIdx, out GateService gateService))
            {
                return false;
            }

            gateService.HandleSharedSendBatch(batch);
            return true;
        }

        /// <summary>
        /// 在独立消费者中解析 GameGate 数据；Socket 回调只复制并入队。
        /// </summary>
        public Task StartMessageQueue(CancellationToken cancellation) =>
            _receiveQueue.ProcessAsync(cancellation);

        #region Socket Events

        private void GateSocketClientError(object sender, AsyncSocketErrorEventArgs e)
        {
            if (sender is AsyncUserToken token
                && _gateDataService.TryGetValue(token.ConnectionId, out GateService gateService))
            {
                gateService.RecordSocketError(e.Exception);
            }

            M2Share.LogException(
                "Network",
                "GameGate.SocketError",
                e.Exception,
                "GameGate Socket 通讯异常。");
        }

        private void GateSocketClientDisconnect(object sender, AsyncUserToken e)
        {
            M2Share.GateManager.CloseGate(e);
        }

        private void GateSocketClientConnect(object sender, AsyncUserToken e)
        {
            M2Share.GateManager.AddGate(e);
        }

        private void GateSocketClientRead(object sender, AsyncUserToken e)
        {
            if (_gateDataService.TryGetValue(e.ConnectionId, out GateService gateService))
            {
                if (!_receiveQueue.TryEnqueue(
                    gateService,
                    e.ReceiveBuffer.AsSpan(e.Offset, e.BytesReceived)))
                {
                    gateService.DisconnectQueuedReceive("receive-queue-rejected");
                }
            }
            else
            {
                Console.WriteLine("错误的网关数据");
            }
        }

        #endregion
    }

}
