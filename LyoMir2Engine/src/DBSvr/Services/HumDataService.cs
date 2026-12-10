using System;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using SystemModule;
using SystemModule.Common;
using SystemModule.Sockets;

namespace DBSvr
{
    /// <summary>
    /// 玩家数据服务
    /// </summary>
    public class HumDataService
    {
        private readonly ConcurrentDictionary<int, TServerInfo> _servers = new();
        private readonly IList<THumSession> _humSessionList = null;
        private readonly IPlayDataService _playDataService;
        private readonly IPlayRecordService _playRecordService;
        private readonly ISocketServer _serverSocket;
        private readonly LoginSvrService _loginSvrService;
        private readonly object _saveLifecycleLock = new();
        private readonly object _failedSaveLock = new();
        private readonly SemaphoreSlim _characterWriteGate = new(1, 1);
        private readonly ConcurrentDictionary<int, string> _pendingSaves = new();
        private readonly Queue<string> _recentFailedSaves = new();
        private int _nextSaveOperationId;
        private long _failedSaveCount;
        private bool _stopping;

        internal static string SaveBeginReadyFileForValidation { get; set; }

        internal static string SaveBeginReleaseFileForValidation { get; set; }

        public int ConnectedServerCount => _servers.Count;

        public HumDataService(LoginSvrService loginSvrService, IPlayDataService playDataService, IPlayRecordService playRecordService = null)
        {
            _loginSvrService = loginSvrService;
            _playDataService = playDataService;
            _playRecordService = playRecordService;
            _humSessionList = new List<THumSession>();
            _serverSocket = new ISocketServer(ushort.MaxValue, 1024);
            _serverSocket.OnClientConnect += ServerSocketClientConnect;
            _serverSocket.OnClientDisconnect += ServerSocketClientDisconnect;
            _serverSocket.OnClientRead += ServerSocketClientRead;
            _serverSocket.OnClientError += ServerSocketClientError;
            _serverSocket.Init();
        }

        public void Start()
        {
            _serverSocket.Start(DBShare.sServerAddr, DBShare.nServerPort);
            _playDataService.LoadQuickList();
            DBShare.MainOutMessage($"数据库角色服务[{DBShare.sServerAddr}:{DBShare.nServerPort}]已启动.等待链接...");
        }

        public bool StopAndWaitForPendingSaves(TimeSpan timeout, CancellationToken cancellationToken)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_saveLifecycleLock, 8, "DBSvr/Services/HumDataService.cs :: _saveLifecycleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _stopping = true;
                }
            }

            var startFailedSaveCount = FailedSaveCountForValidation;
            var deadlineUtc = DateTime.UtcNow.Add(timeout <= TimeSpan.Zero ? TimeSpan.FromSeconds(30) : timeout);
            var completed = true;
            string waitFailureMessage = null;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_saveLifecycleLock, 8, "DBSvr/Services/HumDataService.cs :: _saveLifecycleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    while (_pendingSaves.Count > 0)
                    {
                        if (cancellationToken.IsCancellationRequested)
                        {
                            waitFailureMessage = "[DBSave] 停服等待被取消，仍有保存未完成: " + DescribePendingSaves();
                            completed = false;
                            break;
                        }

                        var remaining = deadlineUtc - DateTime.UtcNow;
                        if (remaining <= TimeSpan.Zero)
                        {
                            waitFailureMessage = "[DBSave] 停服等待保存完成超时，仍有保存未完成: " + DescribePendingSaves();
                            completed = false;
                            break;
                        }

                        var waitTime = remaining > TimeSpan.FromMilliseconds(250)
                            ? TimeSpan.FromMilliseconds(250)
                            : remaining;
                        __lyoLockScope.Wait(waitTime);
                    }
                }
            }

            if (waitFailureMessage != null)
            {
                DBShare.MainOutMessage(waitFailureMessage);
            }

            try
            {
                _serverSocket.Shutdown();
            }
            catch (Exception ex)
            {
                DBShare.MainOutMessage("[DBSave] 停止角色数据服务 socket 失败: " + ex.Message);
            }

            if (completed)
            {
                var failedDuringWait = FailedSaveCountForValidation - startFailedSaveCount;
                if (failedDuringWait > 0)
                {
                    completed = false;
                    DBShare.MainOutMessage("[DBSave] 角色数据服务 pending save 已清空，但有 "
                        + failedDuringWait
                        + " 个保存明确失败: "
                        + DescribeRecentFailedSaves());
                }
                else
                {
                    DBShare.MainOutMessage("[DBSave] 角色数据服务已停止，pending save=0。");
                }
            }

            return completed;
        }

        private void ServerSocketClientConnect(object sender, AsyncUserToken e)
        {
            TServerInfo ServerInfo;
            string sIPaddr = e.RemoteIPaddr;
            if (!DBShare.CheckServerIP(sIPaddr))
            {
                DBShare.MainOutMessage("非法服务器连接: " + sIPaddr);
                e.Socket.Close();
                return;
            }
            ServerInfo = new TServerInfo();
            ServerInfo.nSckHandle = e.ConnectionId;
            ServerInfo.Data = null;
            ServerInfo.Socket = e.Socket;
            _servers[ServerInfo.nSckHandle] = ServerInfo;
        }

        private void ServerSocketClientDisconnect(object sender, AsyncUserToken e)
        {
            if (_servers.TryRemove(e.ConnectionId, out var serverInfo))
            {
                ClearSocket(serverInfo.Socket);
            }
        }

        private void ServerSocketClientError(object sender, AsyncSocketErrorEventArgs e)
        {

        }

        private void ServerSocketClientRead(object sender, AsyncUserToken e)
        {
            if (!_servers.TryGetValue(e.ConnectionId, out var serverInfo))
            {
                return;
            }

            var nReviceLen = e.BytesReceived;
            var data = new byte[nReviceLen];
            Buffer.BlockCopy(e.ReceiveBuffer, e.Offset, data, 0, nReviceLen);
            if (serverInfo.DataLen == 0
                && data.Length >= 1 + sizeof(int)
                && data[0] == (byte)'#')
            {
                serverInfo.DataLen = BinaryPrimitives.ReadInt32LittleEndian(
                    data.AsSpan(1, sizeof(int)));
            }
            if (serverInfo.Data != null && serverInfo.Data.Length > 0)
            {
                var tempBuff = new byte[serverInfo.Data.Length + nReviceLen];
                Buffer.BlockCopy(serverInfo.Data, 0, tempBuff, 0, serverInfo.Data.Length);
                Buffer.BlockCopy(data, 0, tempBuff, serverInfo.Data.Length, data.Length);
                serverInfo.Data = tempBuff;
            }
            else
            {
                serverInfo.Data = data;
            }
            var len = serverInfo.Data.Length - serverInfo.DataLen;
            if (len > 0)
            {
                var tempBuff = new byte[len];
                Buffer.BlockCopy(serverInfo.Data, serverInfo.DataLen, tempBuff, 0, len);
                ReadOnlySpan<byte> packet = serverInfo.Data.AsSpan(0, serverInfo.DataLen);
                serverInfo.Data = tempBuff;
                ProcessServerPacket(serverInfo, packet);
                serverInfo.DataLen = tempBuff.Length;
            }
            else if (len == 0)
            {
                ProcessServerPacket(serverInfo, serverInfo.Data);
                serverInfo.Data = null;
                serverInfo.DataLen = 0;
            }
        }

        private void ProcessServerPacket(TServerInfo serverInfo, ReadOnlySpan<byte> data)
        {
            var bo25 = false;
            var nQueryId = 0;
            if (data.Length > 0)
            {
                if (!RequestServerPacket.TryRead(data, out RequestServerPacket requestPacket))
                {
                    return;
                }
                nQueryId = requestPacket.QueryId;
                var packet = ProtoBufDecoder.DeSerialize<ServerMessagePacket>(EDcode.DecodeBuff(requestPacket.Message));
                var packetLen = requestPacket.Message.Length + requestPacket.Packet.Length + 6;
                if ((packetLen >= Grobal2.DEFBLOCKSIZE) && nQueryId > 0)
                {
                    var queryId = HUtil32.MakeLong(nQueryId ^ 170, packetLen);
                    if (requestPacket.CheckKey.Length < sizeof(int))
                    {
                        return;
                    }
                    var checkKey = BinaryPrimitives.ReadInt32LittleEndian(requestPacket.CheckKey);
                    if (checkKey == queryId)
                    {
                        ProcessServerMsg(nQueryId, packet, requestPacket.Packet, serverInfo.Socket);
                        bo25 = true;
                    }
                    else
                    {
                        serverInfo.Socket.Close();
                        DBShare.LogStructured(
                            StructuredLogSeverity.Warning,
                            "Network",
                            "Query.InvalidRequestClosed",
                            "关闭错误的查询请求。");
                    }
                }
            }
            serverInfo.Data = null;
            if (!bo25)
            {
                var responsePack = new RequestServerPacket();
                responsePack.QueryId = nQueryId;
                var messagePacket = new ServerMessagePacket(Grobal2.DBR_FAIL, 0, 0, 0, 0);
                responsePack.Message = EDcode.EncodeBuffer(ProtoBufDecoder.Serialize(messagePacket));
                SendRequest(serverInfo.Socket, responsePack);
            }
        }

        private void SendRequest(Socket socket, RequestServerPacket requestPacket)
        {
            if (socket == null)
            {
                return;
            }

            var queryPart = 0;
            if (requestPacket.Packet != null)
            {
                queryPart = HUtil32.MakeLong(requestPacket.QueryId ^ 170, requestPacket.Message.Length + requestPacket.Packet.Length + 6);
            }
            else
            {
                requestPacket.Packet = Array.Empty<byte>();
                queryPart = HUtil32.MakeLong(requestPacket.QueryId ^ 170, requestPacket.Message.Length + 6);
            }
            var nCheckCode = BitConverter.GetBytes(queryPart);
            var codeBuff = EDcode.EncodeBuffer(nCheckCode);
            requestPacket.CheckKey = codeBuff;
            var pk = requestPacket.GetBuffer();
            socket.Send(pk, pk.Length, SocketFlags.None);
        }

        private void SendRequest<T>(Socket socket, RequestServerPacket requestPacket, T packet) where T : class, new()
        {
            if (socket == null)
            {
                return;
            }

            if (packet != null)
            {
                requestPacket.Packet = EDcode.EncodeBuffer(ProtoBufDecoder.Serialize(packet));
            }
            var s = HUtil32.MakeLong(requestPacket.QueryId ^ 170, requestPacket.Message.Length + requestPacket.Packet.Length + 6);
            var nCheckCode = BitConverter.GetBytes(s);
            var codeBuff = EDcode.EncodeBuffer(nCheckCode);
            requestPacket.CheckKey = codeBuff;
            var pk = requestPacket.GetBuffer();
            socket.Send(pk, pk.Length, SocketFlags.None);
        }

        /// <summary>
        /// 清理超时会话
        /// </summary>
        public void ClearTimeoutSession()
        {
            THumSession HumSession;
            int i = 0;
            while (true)
            {
                if (_humSessionList.Count <= i)
                {
                    break;
                }
                HumSession = _humSessionList[i];
                if (!HumSession.bo24)
                {
                    if (HumSession.bo2C)
                    {
                        if ((HUtil32.GetTickCount() - HumSession.lastSessionTick) > 20 * 1000)
                        {
                            HumSession = null;
                            _humSessionList.RemoveAt(i);
                            continue;
                        }
                    }
                    else
                    {
                        if ((HUtil32.GetTickCount() - HumSession.lastSessionTick) > 2 * 60 * 1000)
                        {
                            HumSession = null;
                            _humSessionList.RemoveAt(i);
                            continue;
                        }
                    }
                }
                if ((HUtil32.GetTickCount() - HumSession.lastSessionTick) > 40 * 60 * 1000)
                {
                    HumSession = null;
                    _humSessionList.RemoveAt(i);
                    continue;
                }
                i++;
            }
        }

        public bool CopyHumData(string sSrcChrName, string sDestChrName, string sUserID)
        {
            THumDataInfo HumanRCD = null;
            bool result = false;
            bool bo15 = false;
            try
            {
                int n14 = _playDataService.Index(sSrcChrName);
                if ((n14 >= 0) && (_playDataService.Get(n14, ref HumanRCD) >= 0))
                {
                    bo15 = true;
                }
                if (bo15)
                {
                    n14 = _playDataService.Index(sDestChrName);
                    if ((n14 >= 0))
                    {
                        HumanRCD.Header.sName = sDestChrName;
                        HumanRCD.Data.sCharName = sDestChrName;
                        HumanRCD.Data.sAccount = sUserID;
                        _playDataService.Update(n14, ref HumanRCD);
                        result = true;
                    }
                }
            }
            finally
            {

            }
            return result;
        }

        private void ProcessServerMsg(int nQueryId, ServerMessagePacket packet, byte[] sData, Socket Socket)
        {
            sData = EDcode.DecodeBuff(sData);
            switch (packet.Ident)
            {
                case Grobal2.DB_LOADHUMANRCD:
                    LoadHumanRcd(nQueryId, sData, Socket);
                    break;
                case Grobal2.DB_SAVEHUMANRCD:
                    SaveHumanRcd(nQueryId, packet.Recog, sData, Socket);
                    break;
                case Grobal2.DB_SAVEHUMANRCDEX:
                    SaveHumanRcdEx(nQueryId, sData, packet.Recog, Socket);
                    break;
                case Grobal2.DB_RENAMEHUMANRCD:
                    RenameHumanRcd(nQueryId, sData, Socket);
                    break;
                case Grobal2.DB_APPLYMARKETASSETTRANSACTION:
                    ApplyMarketAssetTransaction(nQueryId, sData, Socket);
                    break;
                default:
                    var responsePack = new RequestServerPacket();
                    responsePack.QueryId = nQueryId;
                    var messagePacket = new ServerMessagePacket(Grobal2.DBR_FAIL, 0, 0, 0, 0);
                    responsePack.Message = EDcode.EncodeBuffer(ProtoBufDecoder.Serialize(messagePacket));
                    SendRequest(Socket, responsePack);
                    break;
            }
        }

        private void LoadHumanRcd(int queryId, byte[] data, Socket Socket)
        {
            var loadHumanPacket = ProtoBufDecoder.DeSerialize<LoadHumDataPacket>(data);
            if (loadHumanPacket == null)
            {
                return;
            }
            THumDataInfo HumanRCD = null;
            bool boFoundSession = false;
            int nCheckCode = -1;
            if ((!string.IsNullOrEmpty(loadHumanPacket.sAccount)) && (!string.IsNullOrEmpty(loadHumanPacket.sChrName)))
            {
                if (loadHumanPacket.boRobotSessionLoad)
                {
                    boFoundSession = RobotPlayerIdentity.IsGeneratedRobotIdentity(
                        loadHumanPacket.sChrName,
                        loadHumanPacket.sAccount,
                        loadHumanPacket.nSessionID);
                    nCheckCode = boFoundSession ? 1 : -1;
                    if (!boFoundSession)
                    {
                        DBShare.MainOutMessage("[非法假人DB加载] 帐号: "
                            + loadHumanPacket.sAccount
                            + " 角色: "
                            + loadHumanPacket.sChrName
                            + " 标识: "
                            + loadHumanPacket.nSessionID);
                    }
                }
                else
                {
                    nCheckCode = _loginSvrService.CheckSessionLoadRcd(loadHumanPacket.sAccount, loadHumanPacket.sUserAddr, loadHumanPacket.nSessionID, ref boFoundSession);
                    if ((nCheckCode < 0) || !boFoundSession)
                    {
                        DBShare.MainOutMessage("[非法请求] " + "帐号: " + loadHumanPacket.sAccount + " IP: " + loadHumanPacket.sUserAddr + " 标识: " + loadHumanPacket.nSessionID);
                    }
                }
            }
            if ((nCheckCode == 1) || boFoundSession)
            {
                int nIndex = _playDataService.Index(loadHumanPacket.sChrName);
                if (nIndex >= 0)
                {
                    if (_playDataService.Get(nIndex, ref HumanRCD) < 0)
                    {
                        nCheckCode = -2;
                    }
                }
                else
                {
                    nCheckCode = -3;
                }
            }
            var responsePack = new RequestServerPacket();
            responsePack.QueryId = queryId;
            if (((nCheckCode == 1) || boFoundSession) && HumanRCD != null)
            {
                var loadHumData = new LoadHumanRcdResponsePacket();
                loadHumData.sChrName = EDcode.EncodeString(loadHumanPacket.sChrName);
                loadHumData.HumDataInfo = HumanRCD;
                var messagePacket = new ServerMessagePacket(Grobal2.DBR_LOADHUMANRCD, 1, 0, 0, 1);
                responsePack.Message = EDcode.EncodeBuffer(ProtoBufDecoder.Serialize(messagePacket));
                SendRequest(Socket, responsePack, loadHumData);
            }
            else
            {
                var messagePacket = new ServerMessagePacket(Grobal2.DBR_LOADHUMANRCD, nCheckCode, 0, 0, 0);
                responsePack.Message = EDcode.EncodeBuffer(ProtoBufDecoder.Serialize(messagePacket));
                SendRequest(Socket, responsePack);
            }
        }

        private void SaveHumanRcd(int queryId, int nRecog, byte[] sMsg, Socket Socket)
        {
            var saveHumDataPacket = ProtoBufDecoder.DeSerialize<SaveHumDataPacket>(sMsg);
            if (saveHumDataPacket == null)
            {
                DBShare.LogStructured(
                    StructuredLogSeverity.Error,
                    "Persistence",
                    "PlayerSave.DecodeFailed",
                    "保存玩家数据出错。",
                    new StructuredLogFields(
                        StructuredLogField.Text("operation", "SaveHumData")));
                return;
            }
            if (!TryBeginSave(saveHumDataPacket.sCharName, out var saveOperationId))
            {
                SendSaveHumanFailure(queryId, Socket);
                return;
            }

            try
            {
                WaitForSaveBeginReleaseForValidation(saveHumDataPacket.sCharName);
                _characterWriteGate.Wait();
                try
                {
                    SaveHumanRcdCore(queryId, nRecog, saveHumDataPacket, Socket);
                }
                finally
                {
                    _characterWriteGate.Release();
                }
            }
            finally
            {
                EndSave(saveOperationId);
            }
        }

        private void ApplyMarketAssetTransaction(int queryId, byte[] data, Socket socket)
        {
            var packet = ProtoBufDecoder.DeSerialize<MarketAssetTransactionPacket>(data);
            if (packet == null || !TryBeginSave("market:" + packet?.TransactionId, out int saveOperationId))
            {
                SendMarketAssetTransactionResponse(queryId, socket, success: false);
                return;
            }

            try
            {
                _characterWriteGate.Wait();
                try
                {
                    bool success = MarketAssetTransactionExecutor.Apply(packet);
                    SendMarketAssetTransactionResponse(queryId, socket, success);
                }
                finally
                {
                    _characterWriteGate.Release();
                }
            }
            catch (Exception ex)
            {
                RecordSaveFailure("market:" + packet.TransactionId);
                DBShare.MainOutMessage("[MARKET-TX] 应用失败: id=" + packet.TransactionId + " Error=" + ex);
                SendMarketAssetTransactionResponse(queryId, socket, success: false);
            }
            finally
            {
                EndSave(saveOperationId);
            }
        }

        private void SendMarketAssetTransactionResponse(int queryId, Socket socket, bool success)
        {
            var response = new RequestServerPacket
            {
                QueryId = queryId,
                Message = EDcode.EncodeBuffer(ProtoBufDecoder.Serialize(
                    new ServerMessagePacket(Grobal2.DBR_APPLYMARKETASSETTRANSACTION, success ? 1 : 0, 0, 0, 0)))
            };
            SendRequest(socket, response);
        }

        private void SaveHumanRcdCore(int queryId, int nRecog, SaveHumDataPacket saveHumDataPacket, Socket Socket)
        {
            var sUserID = saveHumDataPacket.sAccount;
            var sChrName = saveHumDataPacket.sCharName;
            var humanRcd = saveHumDataPacket.HumDataInfo;
            bool bo21 = humanRcd == null;
            if (!bo21)
            {
                bo21 = true;
                int nIndex = _playDataService.Index(sChrName);
                if (nIndex < 0)
                {
                    humanRcd.Header.sName = sChrName;
                    _playDataService.Add(ref humanRcd);
                    nIndex = _playDataService.Index(sChrName);
                }
                if (nIndex >= 0)
                {
                    humanRcd.Header.sName = sChrName;
                    bo21 = !_playDataService.Update(nIndex, ref humanRcd);
                }
                _loginSvrService.SetSessionSaveRcd(sUserID);
            }
            var responsePack = new RequestServerPacket();
            responsePack.QueryId = queryId;
            if (!bo21)
            {
                for (var i = 0; i < _humSessionList.Count; i++)
                {
                    THumSession HumSession = _humSessionList[i];
                    if ((HumSession.sChrName == sChrName) && (HumSession.nIndex == nRecog))
                    {
                        HumSession.lastSessionTick = HUtil32.GetTickCount();
                        break;
                    }
                }
                var messagePacket = new ServerMessagePacket(Grobal2.DBR_SAVEHUMANRCD, 1, 0, 0, 0);
                responsePack.Message = EDcode.EncodeBuffer(ProtoBufDecoder.Serialize(messagePacket));
                SendRequest(Socket, responsePack);
            }
            else
            {
                RecordSaveFailure(sChrName);
                SendSaveHumanFailure(queryId, Socket);
            }
        }

        private void SaveHumanRcdEx(int nQueryId, byte[] sMsg, int nRecog, Socket Socket)
        {
            var saveHumDataPacket = ProtoBufDecoder.DeSerialize<SaveHumDataPacket>(sMsg);
            if (saveHumDataPacket == null)
            {
                DBShare.LogStructured(
                    StructuredLogSeverity.Error,
                    "Persistence",
                    "PlayerSave.DecodeFailed",
                    "保存玩家数据出错。",
                    new StructuredLogFields(
                        StructuredLogField.Text("operation", "SaveHumanData")));
                return;
            }
            var sChrName = saveHumDataPacket.sCharName;
            for (var i = 0; i < _humSessionList.Count; i++)
            {
                THumSession HumSession = _humSessionList[i];
                if ((HumSession.sChrName == sChrName) && (HumSession.nIndex == nRecog))
                {
                    HumSession.bo24 = false;
                    HumSession.Socket = Socket;
                    HumSession.bo2C = true;
                    HumSession.lastSessionTick = HUtil32.GetTickCount();
                    break;
                }
            }
            SaveHumanRcd(nQueryId, nRecog, sMsg, Socket);
        }

        private void RenameHumanRcd(int queryId, byte[] data, Socket socket)
        {
            var renamePacket = ProtoBufDecoder.DeSerialize<RenameHumDataPacket>(data);
            var response = new RenameHumDataResponsePacket();
            var success = false;
            if (renamePacket == null)
            {
                response.sMessage = "改名请求为空。";
            }
            else if (_playDataService.Rename(renamePacket.sOldCharName, renamePacket.sNewCharName, out var playerId, out var message))
            {
                response.nPlayerId = playerId;
                success = true;
                try
                {
                    _playRecordService?.LoadQuickList();
                }
                catch (Exception ex)
                {
                    var rollbackOk = _playDataService.Rename(renamePacket.sNewCharName, renamePacket.sOldCharName, out _, out var rollbackMessage);
                    try
                    {
                        _playDataService.LoadQuickList();
                        _playRecordService?.LoadQuickList();
                    }
                    catch
                    {
                    }

                    success = false;
                    response.sMessage = "刷新角色列表索引失败: " + ex.Message
                        + (rollbackOk ? " 已回滚改名。" : " 回滚改名失败: " + rollbackMessage);
                    DBShare.MainOutMessage("[CHANGEUSERNAME] reload humrecord quick list failed: " + ex);
                }
            }
            else
            {
                response.sMessage = message;
            }

            var responsePack = new RequestServerPacket();
            responsePack.QueryId = queryId;
            var messagePacket = new ServerMessagePacket(Grobal2.DBR_RENAMEHUMANRCD, success ? 1 : 0, 0, 0, 0);
            responsePack.Message = EDcode.EncodeBuffer(ProtoBufDecoder.Serialize(messagePacket));
            SendRequest(socket, responsePack, response);
        }

        private bool TryBeginSave(string charName, out int saveOperationId)
        {
            var rejected = false;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_saveLifecycleLock, 8, "DBSvr/Services/HumDataService.cs :: _saveLifecycleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (_stopping)
                    {
                        saveOperationId = 0;
                        rejected = true;
                    }
                    else
                    {
                        saveOperationId = unchecked(++_nextSaveOperationId);
                        if (saveOperationId == 0)
                        {
                            saveOperationId = unchecked(++_nextSaveOperationId);
                        }

                        _pendingSaves[saveOperationId] = string.IsNullOrWhiteSpace(charName) ? "<unknown>" : charName;
                    }
                }
            }

            if (!rejected)
            {
                return true;
            }

            DBShare.MainOutMessage("[DBSave] 角色数据服务正在停止，拒绝新的保存请求: " + (charName ?? string.Empty));
            RecordSaveFailure("rejected:" + (charName ?? string.Empty));
            return false;
        }

        private static void WaitForSaveBeginReleaseForValidation(string charName)
        {
            if (string.IsNullOrWhiteSpace(SaveBeginReadyFileForValidation) ||
                string.IsNullOrWhiteSpace(SaveBeginReleaseFileForValidation))
            {
                return;
            }

            try
            {
                var readyDirectory = Path.GetDirectoryName(SaveBeginReadyFileForValidation);
                if (!string.IsNullOrWhiteSpace(readyDirectory))
                {
                    Directory.CreateDirectory(readyDirectory);
                }

                File.WriteAllText(
                    SaveBeginReadyFileForValidation,
                    string.IsNullOrWhiteSpace(charName) ? "<unknown>" : charName,
                    Encoding.UTF8);
                DBShare.MainOutMessage("[DBSaveDrain] 验证保存已进入 DBSvr，等待放行文件: " + SaveBeginReleaseFileForValidation);

                var deadlineUtc = DateTime.UtcNow.AddSeconds(60);
                while (!File.Exists(SaveBeginReleaseFileForValidation) && DateTime.UtcNow < deadlineUtc)
                {
                    Thread.Sleep(100);
                }

                if (!File.Exists(SaveBeginReleaseFileForValidation))
                {
                    DBShare.MainOutMessage("[DBSaveDrain] 验证保存等待放行文件超时，继续执行保存: " + SaveBeginReleaseFileForValidation);
                }
            }
            catch (Exception ex)
            {
                DBShare.MainOutMessage("[DBSaveDrain] 验证保存开始钩子失败: " + ex.Message);
            }
        }

        private void EndSave(int saveOperationId)
        {
            if (saveOperationId == 0)
            {
                return;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_saveLifecycleLock, 8, "DBSvr/Services/HumDataService.cs :: _saveLifecycleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _pendingSaves.TryRemove(saveOperationId, out _);
                    Monitor.PulseAll(_saveLifecycleLock);
                }
            }
        }

        private string DescribePendingSaves()
        {
            if (_pendingSaves.IsEmpty)
            {
                return "0";
            }

            return _pendingSaves.Count + " [" + string.Join(", ", _pendingSaves.Values) + "]";
        }

        internal int PendingSaveCountForValidation => _pendingSaves.Count;

        internal long FailedSaveCountForValidation => Interlocked.Read(ref _failedSaveCount);

        internal string DescribeDrainStateSnapshot()
        {
            return "pending="
                + DescribePendingSaves()
                + ", failed="
                + FailedSaveCountForValidation
                + ", recentFailed="
                + DescribeRecentFailedSaves();
        }

        internal bool TryBeginSaveForValidation(string charName, out int saveOperationId)
        {
            return TryBeginSave(charName, out saveOperationId);
        }

        internal void EndSaveForValidation(int saveOperationId)
        {
            EndSave(saveOperationId);
        }

        internal void RecordSaveFailureForValidation(string description)
        {
            RecordSaveFailure(description);
        }

        internal bool SaveHumanRcdForValidation(string account, string charName, THumDataInfo humanRcd)
        {
            var saveHumDataPacket = new SaveHumDataPacket
            {
                sAccount = account,
                sCharName = charName,
                HumDataInfo = humanRcd
            };

            if (!TryBeginSave(saveHumDataPacket.sCharName, out var saveOperationId))
            {
                return false;
            }

            var failedBefore = FailedSaveCountForValidation;
            try
            {
                SaveHumanRcdCore(0, 0, saveHumDataPacket, null);
                return FailedSaveCountForValidation == failedBefore;
            }
            finally
            {
                EndSave(saveOperationId);
            }
        }

        private void RecordSaveFailure(string description)
        {
            Interlocked.Increment(ref _failedSaveCount);
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_failedSaveLock, 7, "DBSvr/Services/HumDataService.cs :: _failedSaveLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _recentFailedSaves.Enqueue(string.IsNullOrWhiteSpace(description) ? "<unknown>" : description.Trim());
                    while (_recentFailedSaves.Count > 20)
                    {
                        _recentFailedSaves.Dequeue();
                    }
                }
            }
        }

        private string DescribeRecentFailedSaves()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_failedSaveLock, 7, "DBSvr/Services/HumDataService.cs :: _failedSaveLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (_recentFailedSaves.Count == 0)
                    {
                        return "<none>";
                    }

                    return string.Join(", ", _recentFailedSaves.ToArray());
                }
            }
        }

        private void SendSaveHumanFailure(int queryId, Socket socket)
        {
            var responsePack = new RequestServerPacket();
            responsePack.QueryId = queryId;
            var messagePacket = new ServerMessagePacket(Grobal2.DBR_LOADHUMANRCD, 0, 0, 0, 0);
            responsePack.Message = EDcode.EncodeBuffer(ProtoBufDecoder.Serialize(messagePacket));
            SendRequest(socket, responsePack);
        }

        private void ClearSocket(Socket Socket)
        {
            THumSession HumSession;
            int nIndex = 0;
            while (true)
            {
                if (_humSessionList.Count <= nIndex)
                {
                    break;
                }
                HumSession = _humSessionList[nIndex];
                if (HumSession.Socket == Socket)
                {
                    HumSession = null;
                    _humSessionList.RemoveAt(nIndex);
                    continue;
                }
                nIndex++;
            }
        }
    }
}
