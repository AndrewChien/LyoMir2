using SystemModule;
using System;
using System.Buffers.Binary;
using System.Threading;
using SystemModule.Sockets;

namespace GameSvr
{
    public class DBService
    {
        private readonly IClientScoket _clientScoket;
        private static int packetLen = 0;
        private byte[] DBSocketRecvBuff;
        private bool DBSocketWorking = false;

        public DBService()
        {
            _clientScoket = new IClientScoket();
            _clientScoket.OnConnected += DbScoketConnected;
            _clientScoket.OnDisconnected += DbScoketDisconnected;
            _clientScoket.ReceivedDatagram += DBSocketRead;
            _clientScoket.OnError += DBSocketError;
            DBSocketWorking = false;
        }

        public void Start()
        {
            CheckConnected();
        }

        public bool StartAndWaitConnected(TimeSpan timeout)
        {
            Start();
            var waitUntilUtc = DateTime.UtcNow.Add(timeout < TimeSpan.Zero ? TimeSpan.Zero : timeout);
            while (DateTime.UtcNow <= waitUntilUtc)
            {
                if (_clientScoket.IsConnected)
                {
                    return true;
                }

                if (!_clientScoket.IsBusy)
                {
                    CheckConnected();
                }

                Thread.Sleep(25);
            }

            return _clientScoket.IsConnected;
        }

        public void Stop()
        {
            _clientScoket.Disconnect();
        }

        public void CheckConnected()
        {
            if (_clientScoket.IsConnected)
            {
                return;
            }
            if (_clientScoket.IsBusy)
            {
                return;
            }
            _clientScoket.Connect(M2Share.g_Config.sDBAddr, M2Share.g_Config.nDBPort);
        }

        internal bool IsConnectedForValidation => _clientScoket.IsConnected;

        public bool SendRequest<T>(int nQueryID, ServerMessagePacket packet, T requet) where T : CmdPacket
        {
            if (!_clientScoket.IsConnected)
            {
                return false;
            }
            DBSocketRecvBuff = null;

            var messageBytes = ProtoBufDecoder.Serialize(packet);
            var payloadBytes = ProtoBufDecoder.Serialize(requet);
            if (messageBytes == null || payloadBytes == null)
            {
                return false;
            }

            var encodedMessage = EDcode.EncodeBuffer(messageBytes);
            var encodedPayload = EDcode.EncodeBuffer(payloadBytes);
            if ((messageBytes.Length > 0 && encodedMessage.Length == 0)
                || (payloadBytes.Length > 0 && encodedPayload.Length == 0))
            {
                return false;
            }

            var requestPacket = new RequestServerPacket
            {
                QueryId = nQueryID,
                Message = encodedMessage,
                Packet = encodedPayload
            };

            var s = HUtil32.MakeLong(nQueryID ^ 170, requestPacket.Message.Length + requestPacket.Packet.Length + 6);
            Span<byte> nCheckCode = stackalloc byte[sizeof(int)];
            BinaryPrimitives.WriteInt32LittleEndian(nCheckCode, s);
            var codeBuff = EDcode.EncodeBuffer(nCheckCode);
            requestPacket.CheckKey = codeBuff;

            var pk = requestPacket.GetBuffer();
            _clientScoket.Send(pk);

            return true;
        }

        private void DbScoketDisconnected(object sender, DSCClientConnectedEventArgs e)
        {
            _clientScoket.IsConnected = false;
            M2Share.ErrorMessage("数据库服务器[" + e.RemoteAddress + ':' + e.RemotePort + "]断开连接...");
        }

        private void DbScoketConnected(object sender, DSCClientConnectedEventArgs e)
        {
            _clientScoket.IsConnected = true;
            M2Share.MainOutMessage("数据库服务器[" + e.RemoteAddress + ':' + e.RemotePort + "]连接成功...", messageColor: System.ConsoleColor.Green);
        }

        private void DBSocketError(object sender, DSCClientErrorEventArgs e)
        {
            _clientScoket.IsConnected = false;
            switch (e.ErrorCode)
            {
                case System.Net.Sockets.SocketError.ConnectionRefused:
                    M2Share.ErrorMessage("数据库服务器[" + M2Share.g_Config.sDBAddr + ":" + M2Share.g_Config.nDBPort + "]拒绝链接...");
                    break;
                case System.Net.Sockets.SocketError.ConnectionReset:
                    M2Share.ErrorMessage("数据库服务器[" + M2Share.g_Config.sDBAddr + ":" + M2Share.g_Config.nDBPort + "]关闭连接...");
                    break;
                case System.Net.Sockets.SocketError.TimedOut:
                    M2Share.ErrorMessage("数据库服务器[" + M2Share.g_Config.sDBAddr + ":" + M2Share.g_Config.nDBPort + "]链接超时...");
                    break;
            }
        }

        private void DBSocketRead(object sender, DSCClientDataInEventArgs e)
        {
            HUtil32.EnterCriticalSection(M2Share.UserDBSection);
            try
            {
                var data = e.Buff;
                if (packetLen == 0 && data[0] == (byte)'#')
                {
                    packetLen = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(1, sizeof(int)));
                }
                if (DBSocketRecvBuff != null && DBSocketRecvBuff.Length > 0)
                {
                    var tempBuff = new byte[DBSocketRecvBuff.Length + e.BuffLen];
                    Buffer.BlockCopy(DBSocketRecvBuff, 0, tempBuff, 0, DBSocketRecvBuff.Length);
                    Buffer.BlockCopy(e.Buff, 0, tempBuff, DBSocketRecvBuff.Length, e.BuffLen);
                    DBSocketRecvBuff = tempBuff;
                }
                else
                {
                    DBSocketRecvBuff = e.Buff;
                }
                var len = DBSocketRecvBuff.Length - packetLen;
                if (len > 0)
                {
                    var tempBuff = new byte[len];
                    Buffer.BlockCopy(DBSocketRecvBuff, packetLen, tempBuff, 0, len);
                    data = DBSocketRecvBuff[..packetLen];
                    DBSocketRecvBuff = tempBuff;
                    DBSocketWorking = true;
                    ProcessData(data);
                    packetLen = tempBuff.Length;
                }
                else if (len == 0)
                {
                    DBSocketWorking = true;
                    ProcessData(DBSocketRecvBuff);
                    DBSocketRecvBuff = null;
                    packetLen = 0;
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(M2Share.UserDBSection);
            }
        }

        private void ProcessData(byte[] data)
        {
            try
            {
                if (!DBSocketWorking) return;
                if (RequestServerPacket.TryRead(data, out RequestServerPacket responsePacket)
                    && responsePacket.PacketLen > 0)
                {
                    var respCheckCode = responsePacket.QueryId;
                    var nLen = responsePacket.Message.Length + responsePacket.Packet.Length + 6;
                    if (nLen >= 12)
                    {
                        var nCheckCode = HUtil32.MakeLong(respCheckCode ^ 170, nLen);
                        if (nCheckCode == BinaryPrimitives.ReadInt32LittleEndian(responsePacket.CheckKey))
                        {
                            HumDataService.AddToProcess(respCheckCode, responsePacket);
                        }
                        else
                        {
                            M2Share.g_Config.nLoadDBErrorCount++;
                        }
                    }
                }
            }
            finally
            {
                DBSocketWorking = false;
            }
        }
    }
}
