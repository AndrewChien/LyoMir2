using System.Diagnostics;
using System.Buffers;
using System.Net.Sockets;
using GameSvr.Simulation;
using SystemModule;
using GameSvr.Transport;
using SystemModule.Packages;

namespace GameSvr
{
    public class GateService
    {
        private readonly int _gateIdx;
        private readonly TGateInfo _gateInfo;
        private readonly SendQueue _sendQueue;
        private readonly object runSocketSection;
        private readonly InternalGatewayFramingMode _framingMode;
        private readonly InternalGatewayReceiveStateMachine _receiveStateMachine;
        private readonly InternalGatewayPayloadHandler _receivePayloadHandler;
        private readonly InternalGatewayPacketHandler _gatePacketHandler;
        private byte[] GameBuffer;
        private int nBuffLen;
        private string _disconnectReason;
        private int _disconnectRequested;

        public GateService(int gateIdx, TGateInfo gateInfo)
            : this(gateIdx, gateInfo, InternalGatewayFramingFeature.CurrentMode)
        {
        }

        internal GateService(
            int gateIdx,
            TGateInfo gateInfo,
            InternalGatewayFramingMode framingMode,
            ArrayPool<byte> receiveBufferPool = null)
        {
            _gateIdx = gateIdx;
            _gateInfo = gateInfo;
            _framingMode = framingMode;
            _receiveStateMachine = new InternalGatewayReceiveStateMachine(receiveBufferPool);
            _receivePayloadHandler = HandleGatePayload;
            _gatePacketHandler = HandleGatePacket;
            runSocketSection = new object();
            _sendQueue = new SendQueue(
                gateInfo.Socket,
                exception => Disconnect("send-io-fault", exception));
        }

        public TGateInfo GateInfo => _gateInfo;

        internal string DisconnectReason =>
            Volatile.Read(ref _disconnectReason) ?? "remote-close";

        public void StartQueueService()
        {
            Task.Run(async () =>
            {
                await _sendQueue.ProcessSendQueue();
            });
        }

        public void Stop()
        {
            _sendQueue.Stop();
            _receiveStateMachine.Dispose();
        }

        /// <summary>
        /// 处理接收到的数据
        /// GameGate -> GameSvr
        /// </summary>
        public void HandleReceiveBuffer(int nMsgLen, byte[] data)
        {
            if (data == null || nMsgLen < 0 || nMsgLen > data.Length)
            {
                M2Share.ErrorMessage("[Exception] TRunSocket::ExecGateBuffers -> pBuffer");
                return;
            }

            HandleReceiveBuffer(data.AsSpan(0, nMsgLen));
        }

        internal void HandleReceiveBuffer(ReadOnlySpan<byte> data)
        {
            if (_framingMode == InternalGatewayFramingMode.LengthPrefixed)
            {
                HandleLengthPrefixedReceiveBuffer(data);
                return;
            }

            HandleLegacyReceiveBuffer(data);
        }

        internal void DisconnectQueuedReceive(string reason)
        {
            Disconnect(reason);
        }

        internal void RecordSocketError(Exception exception)
        {
            var socketError = exception?.InnerException as SocketException;
            string reason = socketError == null
                ? "socket-error"
                : "socket-error:" + socketError.SocketErrorCode;
            Interlocked.CompareExchange(ref _disconnectReason, reason, null);
        }

        private void HandleLengthPrefixedReceiveBuffer(ReadOnlySpan<byte> data)
        {
            InternalGatewayReceiveStatus status;
            try
            {
                status = _receiveStateMachine.Append(data, _receivePayloadHandler);
            }
            catch (Exception exception)
            {
                M2Share.ErrorMessage(
                    $"[Exception] TRunSocket::ExecGateBuffers -> pooled receive state: {exception.Message}");
                DisconnectForProtocolError(InternalGatewayReceiveStatus.Faulted);
                return;
            }

            if (status is InternalGatewayReceiveStatus.InvalidLength
                or InternalGatewayReceiveStatus.InvalidPayload
                or InternalGatewayReceiveStatus.Faulted
                or InternalGatewayReceiveStatus.Disposed)
            {
                DisconnectForProtocolError(status);
            }
        }

        private void HandleLegacyReceiveBuffer(ReadOnlySpan<byte> data)
        {
            const string sExceptionMsg1 = "[Exception] TRunSocket::ExecGateBuffers -> pBuffer";
            const string sExceptionMsg2 = "[Exception] TRunSocket::ExecGateBuffers -> @pwork,ExecGateMsg ";
            if (data.IsEmpty)
            {
                return;
            }

            byte[] ownedWorkingBuffer = null;
            ReadOnlySpan<byte> workingBuffer;
            int remainingLength;
            try
            {
                if (nBuffLen > 0)
                {
                    if (GameBuffer == null || nBuffLen > GameBuffer.Length)
                    {
                        M2Share.ErrorMessage(sExceptionMsg1);
                        GameBuffer = null;
                        nBuffLen = 0;
                        return;
                    }

                    remainingLength = checked(nBuffLen + data.Length);
                    ownedWorkingBuffer = GC.AllocateUninitializedArray<byte>(remainingLength);
                    GameBuffer.AsSpan(0, nBuffLen).CopyTo(ownedWorkingBuffer);
                    data.CopyTo(ownedWorkingBuffer.AsSpan(nBuffLen));
                    workingBuffer = ownedWorkingBuffer;
                }
                else
                {
                    workingBuffer = data;
                    remainingLength = data.Length;
                }
            }
            catch
            {
                M2Share.ErrorMessage(sExceptionMsg1);
                return;
            }

            var bufferOffset = 0;
            try
            {
                while (remainingLength >= PacketHeader.PacketSize)
                {
                    InternalGatewayPacketHeader msgHeader = InternalGatewayPacketHeader.Read(
                        workingBuffer.Slice(bufferOffset, PacketHeader.PacketSize));
                    if (msgHeader.PacketCode == 0)
                    {
                        break;
                    }

                    var packetLength = Math.Abs(msgHeader.PackLength) + PacketHeader.PacketSize;
                    if (msgHeader.PacketCode == Grobal2.RUNGATECODE && packetLength < 0x8000)
                    {
                        if (remainingLength < packetLength)
                        {
                            break;
                        }

                        ReadOnlySpan<byte> body = msgHeader.PackLength > 0
                            ? workingBuffer.Slice(bufferOffset + PacketHeader.PacketSize, msgHeader.PackLength)
                            : ReadOnlySpan<byte>.Empty;
                        //M2Share.GateManager.AddGameGateQueue(_gateIdx, msgHeader, body); //添加到处理队列
                        ExecGateBuffers(msgHeader, body);
                        bufferOffset += packetLength;
                        remainingLength -= packetLength;
                    }
                    else
                    {
                        bufferOffset++;
                        remainingLength--;
                        Console.WriteLine("注意看这里，看到这句话就是GameSvr封包处理出了问题.");
                    }
                }
            }
            catch (Exception)
            {
                M2Share.ErrorMessage(sExceptionMsg2);
            }

            if (remainingLength > 0)
            {
                if (ownedWorkingBuffer != null)
                {
                    workingBuffer.Slice(bufferOffset, remainingLength).CopyTo(ownedWorkingBuffer);
                    GameBuffer = ownedWorkingBuffer;
                }
                else
                {
                    GameBuffer = GC.AllocateUninitializedArray<byte>(remainingLength);
                    workingBuffer.Slice(bufferOffset, remainingLength).CopyTo(GameBuffer);
                }
                nBuffLen = remainingLength;
            }
            else
            {
                GameBuffer = null;
                nBuffLen = 0;
            }
        }

        internal int BufferedReceiveBytes =>
            _framingMode == InternalGatewayFramingMode.LengthPrefixed
                ? _receiveStateMachine.BufferedBytes
                : nBuffLen;

        internal long CompletedReceiveFrames =>
            _receiveStateMachine.CompletedFrameCount;

        internal long FragmentedReceiveFrames =>
            _receiveStateMachine.FragmentedFrameCount;

        internal long ReceiveProtocolErrors =>
            _receiveStateMachine.ProtocolErrorCount;

        internal InternalGatewayFramingMode FramingMode => _framingMode;

        private bool HandleGatePayload(ReadOnlySpan<byte> payload)
        {
            return InternalGatewayLogicalPacketParser.Consume(
                payload,
                _gatePacketHandler,
                maximumPacketLength: 0x7FFF) == InternalGatewayPacketParseStatus.Complete;
        }

        private bool HandleGatePacket(
            InternalGatewayPacketHeader header,
            ReadOnlySpan<byte> body)
        {
            ExecGateBuffers(
                header,
                header.PackLength > 0 ? body : ReadOnlySpan<byte>.Empty);
            return true;
        }

        private void DisconnectForProtocolError(InternalGatewayReceiveStatus status)
        {
            Disconnect("protocol-error:" + status);
        }

        internal static PacketHeader ReadPacketHeader(ReadOnlySpan<byte> buffer)
        {
            return PacketHeader.Read(buffer);
        }

        /// <summary>
        /// 添加到网关发送队列
        /// GameSvr -> GameGate
        /// todo 合并小封包然后再次发送
        /// </summary>
        /// <returns></returns>
        public void HandleSendBuffer(byte[] buffer)
        {
            HandleSendBuffer(buffer == null ? ReadOnlySpan<byte>.Empty : buffer.AsSpan());
        }

        internal void HandleSendBuffer(ReadOnlySpan<byte> buffer)
        {
            if (!GateInfo.boUsed && GateInfo.Socket == null)
            {
                return;
            }
            const string sExceptionMsg = "[Exception] TRunSocket::SendGateBuffers -> SendBuff";
            var dwRunTick = HUtil32.GetTickCount();
            if (GateInfo.nSendChecked > 0)// 如果网关未回复状态消息，则不再发送数据
            {
                if ((HUtil32.GetTickCount() - GateInfo.dwSendCheckTick) > M2Share.g_dwSocCheckTimeOut) // 2 * 1000
                {
                    GateInfo.nSendChecked = 0;
                    GateInfo.nSendBlockCount = 0;
                }
                return;
            }
            try
            {
                if (buffer.Length < sizeof(int))
                {
                    throw new ArgumentException("网关发送缓冲区长度不足。", nameof(buffer));
                }

                var sourceLength = buffer.Length;
                if (GateInfo.nSendChecked == 0 && GateInfo.nSendBlockCount + sourceLength >= M2Share.g_Config.nCheckBlock * 10)
                {
                    if (GateInfo.nSendBlockCount == 0 && M2Share.g_Config.nCheckBlock * 10 <= sourceLength)
                    {
                        return;
                    }
                    SendCheck(GateInfo.Socket, Grobal2.GM_RECEIVE_OK);
                    GateInfo.nSendChecked = 1;
                    GateInfo.dwSendCheckTick = HUtil32.GetTickCount();
                }

                var sendBlock = M2Share.g_Config.nSendBlock;
                if (sendBlock <= 0)
                {
                    throw new InvalidOperationException("网关发送块大小必须大于零。");
                }

                ReadOnlySpan<byte> socketFrame = SelectSocketFrame(buffer, _framingMode);
                var sourceOffset = 0;
                var remainingLength = socketFrame.Length;
                while (remainingLength > 0)
                {
                    var chunkLength = Math.Min(sendBlock, remainingLength);
                    if (GateInfo.Socket != null)
                    {
                        if (!_sendQueue.TryAddToQueue(socketFrame.Slice(sourceOffset, chunkLength)))
                        {
                            Disconnect("send-queue-capacity");
                            return;
                        }
                        GateInfo.nSendCount++;
                        GateInfo.nSendBytesCount += chunkLength;
                    }

                    if (chunkLength == sendBlock)
                    {
                        GateInfo.nSendBlockCount += chunkLength;
                    }
                    else if (GateInfo.Socket != null)
                    {
                        GateInfo.nSendBlockCount += chunkLength;
                    }

                    sourceOffset += chunkLength;
                    remainingLength -= chunkLength;
                }

                if ((HUtil32.GetTickCount() - dwRunTick) > M2Share.g_dwSocLimit)
                {
                    return;
                }
            }
            catch (Exception e)
            {
                M2Share.LogException(
                    "Network",
                    "GameGate.SendBufferFailed",
                    e,
                    sExceptionMsg);
                Disconnect("send-buffer-fault", e);
            }
        }

        /// <summary>
        /// 消费共享只读广播批次；正文段保持共享，只有长度前缀和每接收者 header 来自池化元数据。
        /// </summary>
        internal void HandleSharedSendBatch(SharedGateSendBatch batch)
        {
            ArgumentNullException.ThrowIfNull(batch);
            const string exceptionMessage = "[Exception] TRunSocket::SendSharedGateBatch";
            bool transferred = false;
            try
            {
                if (!GateInfo.boUsed && GateInfo.Socket == null)
                {
                    return;
                }

                int prefixedLength = batch.SendLength;
                if (GateInfo.nSendChecked > 0)
                {
                    if ((HUtil32.GetTickCount() - GateInfo.dwSendCheckTick) > M2Share.g_dwSocCheckTimeOut)
                    {
                        GateInfo.nSendChecked = 0;
                        GateInfo.nSendBlockCount = 0;
                    }
                    return;
                }

                if (GateInfo.nSendBlockCount + prefixedLength >= M2Share.g_Config.nCheckBlock * 10)
                {
                    if (GateInfo.nSendBlockCount == 0
                        && M2Share.g_Config.nCheckBlock * 10 <= prefixedLength)
                    {
                        return;
                    }
                    SendCheck(GateInfo.Socket, Grobal2.GM_RECEIVE_OK);
                    GateInfo.nSendChecked = 1;
                    GateInfo.dwSendCheckTick = HUtil32.GetTickCount();
                }

                int sendBlock = M2Share.g_Config.nSendBlock;
                if (sendBlock <= 0)
                {
                    throw new InvalidOperationException("网关发送块大小必须大于零。");
                }
                if (_framingMode == InternalGatewayFramingMode.Legacy)
                {
                    batch.DisableLengthPrefix();
                }

                int sendLength = batch.SendLength;
                if (GateInfo.Socket == null)
                {
                    return;
                }
                if (!_sendQueue.TryAddSharedBatch(batch))
                {
                    Disconnect("send-queue-capacity");
                    return;
                }
                transferred = true;

                int remaining = sendLength;
                while (remaining > 0)
                {
                    int chunkLength = Math.Min(sendBlock, remaining);
                    GateInfo.nSendCount++;
                    GateInfo.nSendBytesCount += chunkLength;
                    GateInfo.nSendBlockCount += chunkLength;
                    remaining -= chunkLength;
                }
            }
            catch (Exception exception)
            {
                M2Share.LogException(
                    "Network",
                    "GameGate.SendSharedBatchFailed",
                    exception,
                    exceptionMessage);
                Disconnect("send-shared-batch-fault", exception);
            }
            finally
            {
                if (!transferred)
                {
                    batch.Dispose();
                }
            }
        }

        private void Disconnect(string reason, Exception exception = null)
        {
            reason = string.IsNullOrWhiteSpace(reason) ? "unspecified" : reason.Trim();
            Interlocked.CompareExchange(ref _disconnectReason, reason, null);
            if (Interlocked.Exchange(ref _disconnectRequested, 1) != 0)
            {
                return;
            }

            string message = "GameGate 连接已主动断开: reason=" + DisconnectReason
                + ", gate=" + _gateIdx
                + ", queuedMessages=" + _sendQueue.GetQueueCount
                + ", queuedBytes=" + _sendQueue.QueuedBytes + ".";
            if (exception == null)
            {
                M2Share.ErrorMessage(message, MessageType.Error);
            }
            else
            {
                M2Share.LogException(
                    "Network",
                    "GameGate.ConnectionDisconnected",
                    exception,
                    message);
            }

            _sendQueue.Stop();
            Socket socket = GateInfo.Socket;
            if (socket == null)
            {
                return;
            }

            try
            {
                socket.Shutdown(SocketShutdown.Both);
            }
            catch (SocketException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            finally
            {
                socket.Close();
            }
        }

        private void SendCheck(Socket Socket, ushort nIdent)
        {
            if (!Socket.Connected)
            {
                return;
            }
            var msgHeader = new PacketHeader
            {
                PacketCode = Grobal2.RUNGATECODE,
                Socket = 0,
                Ident = nIdent,
                PackLength = 0
            };
            if (Socket.Connected)
            {
                SendDirectFrame(Socket, msgHeader);
            }
        }

        private void SendDirectFrame(Socket socket, PacketHeader header)
        {
            byte[] envelope = GateOutputEnvelope.Create(header, null, ReadOnlySpan<byte>.Empty);
            ReadOnlySpan<byte> socketFrame = SelectSocketFrame(envelope, _framingMode);
            socket.Send(socketFrame, SocketFlags.None);
        }

        internal static ReadOnlySpan<byte> SelectSocketFrame(
            ReadOnlySpan<byte> envelope,
            InternalGatewayFramingMode framingMode)
        {
            InternalGatewayFrameReadStatus status = InternalGatewayFrameCodec.TryReadFrame(
                envelope,
                out ReadOnlySpan<byte> payload,
                out int consumedLength);
            if (status != InternalGatewayFrameReadStatus.Complete || consumedLength != envelope.Length)
            {
                throw new ArgumentException("GameSvr 输出不是一个完整的长度前缀内部 frame。", nameof(envelope));
            }

            return framingMode == InternalGatewayFramingMode.LengthPrefixed
                ? envelope
                : payload;
        }

        /// <summary>
        /// 执行网关封包消息
        /// </summary>
        private void ExecGateBuffers(
            InternalGatewayPacketHeader packet,
            ReadOnlySpan<byte> data)
        {
            if (packet.PackLength == 0)
            {
                ExecGateMsg(_gateIdx, GateInfo, packet, ReadOnlySpan<byte>.Empty, packet.PackLength);
            }
            else
            {
                ExecGateMsg(_gateIdx, GateInfo, packet, data, packet.PackLength);
            }
        }

        private bool DoClientCertification_GetCertification(string sMsg, ref string sAccount, ref string sChrName, ref int nSessionID, ref int nClientVersion, ref bool boFlag, ref byte[] tHWID)
        {
            var result = false;
            var sCodeStr = string.Empty;
            var sClientVersion = string.Empty;
            var sHWID = string.Empty;
            var sIdx = string.Empty;
            const string sExceptionMsg = "[Exception] TRunSocket::DoClientCertification -> GetCertification";
            try
            {
                var sData = EDcode.DeCodeString(sMsg);
                if (sData.Length > 2 && sData[0] == '*' && sData[1] == '*')
                {
                    sData = sData.Substring(2, sData.Length - 2);
                    sData = HUtil32.GetValidStr3(sData, ref sAccount, HUtil32.Backslash);
                    sData = HUtil32.GetValidStr3(sData, ref sChrName, HUtil32.Backslash);
                    sData = HUtil32.GetValidStr3(sData, ref sCodeStr, HUtil32.Backslash);
                    sData = HUtil32.GetValidStr3(sData, ref sClientVersion, HUtil32.Backslash);
                    sData = HUtil32.GetValidStr3(sData, ref sIdx, HUtil32.Backslash);
                    sData = HUtil32.GetValidStr3(sData, ref sHWID, HUtil32.Backslash);
                    nSessionID = HUtil32.Str_ToInt(sCodeStr, 0);
                    if (sIdx == "0")
                    {
                        boFlag = true;
                    }
                    else
                    {
                        boFlag = false;
                    }
                    if (!string.IsNullOrEmpty(sAccount) && !string.IsNullOrEmpty(sChrName) && nSessionID >= 2 && !string.IsNullOrEmpty(sHWID))
                    {
                        nClientVersion = HUtil32.Str_ToInt(sClientVersion, 0);
                        tHWID = MD5.MD5UnPrInt(sHWID);
                        result = true;
                    }
                    Debug.WriteLine($"Account:[{sAccount}] ChrName:[{sChrName}] Code:[{sCodeStr}] ClientVersion:[{sClientVersion}] HWID:[{sHWID}]");
                }
            }
            catch
            {
                M2Share.ErrorMessage(sExceptionMsg, MessageType.Error);
            }
            return result;
        }

        private void DoClientCertification(int GateIdx, TGateUserInfo GateUser, int nSocket, string sMsg)
        {
            var sData = string.Empty;
            var sAccount = string.Empty;
            var sChrName = string.Empty;
            var nSessionID = 0;
            var boFlag = false;
            var nClientVersion = 0;
            var nPayMent = 0;
            var nPayMode = 0;
            byte[] HWID = MD5.g_MD5EmptyDigest;
            TSessInfo SessInfo;
            const string sExceptionMsg = "[Exception] TRunSocket::DoClientCertification";
            const string sDisable = "*disable*";
            try
            {
                if (string.IsNullOrEmpty(GateUser.sAccount))
                {
                    if (HUtil32.TagCount(sMsg, '!') > 0)
                    {
                        sData = HUtil32.ArrestStringEx(sMsg, "#", "!", ref sMsg);
                        sMsg = sMsg.Substring(1, sMsg.Length - 1);
                        if (DoClientCertification_GetCertification(sMsg, ref sAccount, ref sChrName, ref nSessionID, ref nClientVersion, ref boFlag, ref HWID))
                        {
                            SessInfo = IdSrvClient.Instance.GetAdmission(sAccount, GateUser.sIPaddr, nSessionID, ref nPayMode, ref nPayMent);
                            if (SessInfo != null && nPayMent > 0)
                            {
                                GameOverloadLoginDecision admission = M2Share.OverloadProtection.TryAdmitHumanLogin();
                                if (!admission.Accepted)
                                {
                                    M2Share.GateManager.SendOutConnectMsg(GateIdx, nSocket, GateUser.nGSocketIdx);
                                    IdSrvClient.Instance.SendHumanLogOutMsg(sAccount, nSessionID);
                                    GateUser.sAccount = sDisable;
                                    GateUser.boCertification = false;
                                    CloseUser(nSocket);
                                    if ((admission.RejectionSequence & 255) == 1)
                                    {
                                        M2Share.MainOutMessage(
                                            "[OVERLOAD-LOGIN-REJECTED] level=" + GameOverloadProtection.StateKey(admission.Level)
                                            + " rejected=" + admission.RejectionSequence
                                            + " reason=" + admission.Reason);
                                    }
                                    return;
                                }

                                GateUser.boCertification = true;
                                GateUser.sAccount = sAccount.Trim();
                                GateUser.sCharName = sChrName.Trim();
                                GateUser.nSessionID = nSessionID;
                                GateUser.nClientVersion = nClientVersion;
                                GateUser.SessInfo = SessInfo;
                                GateUser.FrontEngine = M2Share.FrontEngine;
                                GateUser.UserEngine = M2Share.UserEngine;
                                try
                                {
                                    if (!M2Share.FrontEngine.AddToLoadRcdList(sAccount, sChrName, GateUser.sIPaddr, boFlag, nSessionID, nPayMent, nPayMode, nClientVersion, nSocket, GateUser.nGSocketIdx, GateIdx))
                                    {
                                        GateUser.sAccount = sDisable;
                                        GateUser.boCertification = false;
                                        CloseUser(nSocket);
                                    }
                                }
                                catch
                                {
                                    M2Share.ErrorMessage(sExceptionMsg);
                                }
                            }
                            else
                            {
                                GateUser.sAccount = sDisable;
                                GateUser.boCertification = false;
                                CloseUser(nSocket);
                            }
                        }
                        else
                        {
                            GateUser.sAccount = sDisable;
                            GateUser.boCertification = false;
                            CloseUser(nSocket);
                        }
                    }
                }
            }
            catch
            {
                M2Share.ErrorMessage(sExceptionMsg);
            }
        }

        public void CloseUser(int nSocket)
        {
            TGateUserInfo GateUser;
            if (GateInfo.UserList.Count > 0)
            {
                HUtil32.EnterCriticalSections(runSocketSection);
                try
                {
                    for (var i = 0; i < GateInfo.UserList.Count; i++)
                    {
                        if (GateInfo.UserList[i] != null)
                        {
                            GateUser = GateInfo.UserList[i];
                            if (GateUser == null)
                            {
                                continue;
                            }
                            if (GateUser.nSocket == nSocket)
                            {
                                if (GateUser.FrontEngine != null)
                                {
                                    GateUser.FrontEngine.DeleteHuman(_gateIdx, GateUser.nSocket, GateUser.nGSocketIdx, GateUser.sAccount, GateUser.nSessionID);
                                }
                                if (GateUser.UserEngine != null)
                                {
                                    GateUser.UserEngine.DeleteUserOpenInfo(_gateIdx, GateUser.nSocket, GateUser.nGSocketIdx);
                                }
                                if (GateUser.PlayObject != null)
                                {
                                    if (!GateUser.PlayObject.m_boOffLineFlag)
                                    {
                                        GateUser.PlayObject.m_boSoftClose = true;
                                    }
                                }
                                if (GateUser.PlayObject != null && GateUser.PlayObject.m_boGhost && !GateUser.PlayObject.m_boReconnection)
                                {
                                    IdSrvClient.Instance.SendHumanLogOutMsg(GateUser.sAccount, GateUser.nSessionID);
                                }
                                if (GateUser.PlayObject != null && GateUser.PlayObject.m_boSoftClose && GateUser.PlayObject.m_boReconnection && GateUser.PlayObject.m_boEmergencyClose)
                                {
                                    IdSrvClient.Instance.SendHumanLogOutMsg(GateUser.sAccount, GateUser.nSessionID);
                                }
                                GateInfo.UserList[i] = null;
                                GateInfo.nUserCount -= 1;
                                break;
                            }
                        }
                    }
                }
                finally
                {
                    HUtil32.LeaveCriticalSections(runSocketSection);
                }
            }
        }

        private int OpenNewUser(int nSocket, ushort nGSocketIdx, string sIPaddr, IList<TGateUserInfo> UserList)
        {
            int result;
            var GateUser = new TGateUserInfo
            {
                sAccount = string.Empty,
                sCharName = String.Empty,
                sIPaddr = sIPaddr,
                nSocket = nSocket,
                nGSocketIdx = nGSocketIdx,
                nSessionID = 0,
                UserEngine = null,
                FrontEngine = null,
                PlayObject = null,
                dwNewUserTick = HUtil32.GetTickCount(),
                boCertification = false
            };
            for (var i = 0; i < UserList.Count; i++)
            {
                if (UserList[i] == null)
                {
                    UserList[i] = GateUser;
                    result = i;
                    return result;
                }
            }
            UserList.Add(GateUser);
            result = UserList.Count - 1;
            return result;
        }

        private void SendNewUserMsg(Socket Socket, int nSocket, int nSocketIndex, int nUserIdex)
        {
            if (!Socket.Connected)
            {
                return;
            }
            var MsgHeader = new PacketHeader();
            MsgHeader.PacketCode = Grobal2.RUNGATECODE;
            MsgHeader.Socket = nSocket;
            MsgHeader.SocketIdx = (ushort)nSocketIndex;
            MsgHeader.Ident = Grobal2.GM_SERVERUSERINDEX;
            MsgHeader.UserIndex = (ushort)nUserIdex;
            MsgHeader.PackLength = 0;
            if (Socket.Connected)
            {
                SendDirectFrame(Socket, MsgHeader);
            }
        }

        private void ExecGateMsg(
            int GateIdx,
            TGateInfo Gate,
            InternalGatewayPacketHeader MsgHeader,
            ReadOnlySpan<byte> MsgBuff,
            int nMsgLen)
        {
            int nUserIdx;
            const string sExceptionMsg = "[Exception] TRunSocket::ExecGateMsg";
            try
            {
                switch (MsgHeader.Ident)
                {
                    case Grobal2.GM_OPEN:
                        var sIPaddr = HUtil32.GetString(MsgBuff.Slice(0, nMsgLen));
                        nUserIdx = OpenNewUser(MsgHeader.Socket, MsgHeader.SocketIdx, sIPaddr, Gate.UserList);
                        SendNewUserMsg(Gate.Socket, MsgHeader.Socket, MsgHeader.SocketIdx, nUserIdx + 1);
                        Gate.nUserCount++;
                        break;
                    case Grobal2.GM_CLOSE:
                        CloseUser(MsgHeader.Socket);
                        break;
                    case Grobal2.GM_CHECKCLIENT:
                        Gate.boSendKeepAlive = true;
                        break;
                    case Grobal2.GM_RECEIVE_OK:
                        Gate.nSendChecked = 0;
                        Gate.nSendBlockCount = 0;
                        break;
                    case Grobal2.GM_DATA:
                        TGateUserInfo GateUser = null;
                        if (MsgHeader.UserIndex >= 1)
                        {
                            nUserIdx = MsgHeader.UserIndex - 1;
                            if (Gate.UserList.Count > nUserIdx)
                            {
                                GateUser = Gate.UserList[nUserIdx];
                                if (GateUser != null && GateUser.nSocket != MsgHeader.Socket)
                                {
                                    GateUser = null;
                                }
                            }
                        }
                        if (GateUser == null)
                        {
                            for (var i = 0; i < Gate.UserList.Count; i++)
                            {
                                if (Gate.UserList[i] == null)
                                {
                                    continue;
                                }
                                if (Gate.UserList[i].nSocket == MsgHeader.Socket)
                                {
                                    GateUser = Gate.UserList[i];
                                    break;
                                }
                            }
                        }
                        if (GateUser != null)
                        {
                            if (GateUser.PlayObject != null && GateUser.UserEngine != null)
                            {
                                if (GateUser.boCertification && nMsgLen >= 12)
                                {
                                    var defMsg = ClientPacket.Read(MsgBuff);
                                    var payload = nMsgLen == 12
                                        ? string.Empty
                                        : EDcode.DeCodeString(MsgBuff.Slice(12, MsgBuff.Length - 13));
                                    if (!GateUser.UserEngine.EnqueueUserMessage(GateUser.PlayObject, defMsg, payload))
                                    {
                                        CloseUser(MsgHeader.Socket);
                                    }
                                }
                            }
                            else
                            {
                                var sMsg = HUtil32.StrPas(MsgBuff);
                                DoClientCertification(GateIdx, GateUser, MsgHeader.Socket, sMsg);
                            }
                        }
                        break;
                }
            }
            catch
            {
                M2Share.ErrorMessage(sExceptionMsg);
            }
        }

        /// <summary>
        /// 设置用户对应网关编号
        /// </summary>
        public void SetGateUserList(int nSocket, TPlayObject PlayObject)
        {
            HUtil32.EnterCriticalSection(runSocketSection);
            try
            {
                for (var i = 0; i < GateInfo.UserList.Count; i++)
                {
                    var gateUserInfo = GateInfo.UserList[i];
                    if (gateUserInfo != null && gateUserInfo.nSocket == nSocket)
                    {
                        gateUserInfo.FrontEngine = null;
                        gateUserInfo.UserEngine = M2Share.UserEngine;
                        gateUserInfo.PlayObject = PlayObject;
                        break;
                    }
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(runSocketSection);
            }
        }
    }
}
