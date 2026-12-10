using System;
using System.Collections.Generic;
using SystemModule;
using SystemModule.Sockets;

namespace DBSvr
{
    /// <summary>
    /// 账号中心
    /// 登陆会话服务
    /// </summary>
    public class LoginSvrService
    {
        private readonly IClientScoket _socket;
        private readonly IList<TGlobaSessionInfo> GlobaSessionList = null;
        private readonly object _sessionListSync = new();
        private string m_sSockMsg = string.Empty;
        private string sIDAddr;
        private int nIDPort = 0;

        public LoginSvrService(ConfigManager configManager)
        {
            _socket = new IClientScoket();
            _socket.ReceivedDatagram += IDSocketRead;
            _socket.OnConnected += IDSocketConnected;
            _socket.OnDisconnected += IDSocketDisconnected;
            _socket.OnError += IDSocketError;
            sIDAddr = configManager.ReadString("Server", "IDSAddr", DBShare.sIDServerAddr);
            nIDPort = configManager.ReadInteger("Server", "IDSPort", DBShare.nIDServerPort);
            GlobaSessionList = new List<TGlobaSessionInfo>();
        }

        private void IDSocketError(object sender, DSCClientErrorEventArgs e)
        {
            switch (e.ErrorCode)
            {
                case System.Net.Sockets.SocketError.ConnectionRefused:
                    DBShare.MainOutMessage("账号登陆服务器[" + sIDAddr + ":" + nIDPort + "]拒绝链接...");
                    break;
                case System.Net.Sockets.SocketError.ConnectionReset:
                    DBShare.MainOutMessage("账号登陆服务器[" + sIDAddr + ":" + nIDPort + "]关闭连接...");
                    break;
                case System.Net.Sockets.SocketError.TimedOut:
                    DBShare.MainOutMessage("账号登陆服务器[" + sIDAddr + ":" + nIDPort + "]链接超时...");
                    break;
            }
        }

        private void IDSocketConnected(object sender, DSCClientConnectedEventArgs e)
        {
            DBShare.MainOutMessage($"账号登陆服务器[{e.RemoteAddress}:{e.RemotePort}]链接成功.");
        }

        private void IDSocketDisconnected(object sender, DSCClientConnectedEventArgs e)
        {
            DBShare.MainOutMessage($"账号登录服务器[{e.RemoteAddress}:{e.RemotePort}]断开链接.");
        }

        public void Start()
        {
            _socket.Connect(sIDAddr, nIDPort);
        }

        public void Stop()
        {
            _socket.Disconnect();
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sessionListSync, 9, "DBSvr/Services/LoginSocService.cs :: _sessionListSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    for (var i = 0; i < GlobaSessionList.Count; i++)
                    {
                        GlobaSessionList[i] = null;
                    }
                }
            }
        }

        public void CheckConnection()
        {
            if (_socket.IsConnected)
            {
                return;
            }
            if (_socket.IsBusy)
            {
                return;
            }
            _socket.Connect(sIDAddr, nIDPort);
        }

        private void IDSocketRead(object sender, DSCClientDataInEventArgs e)
        {
            m_sSockMsg += HUtil32.GetString(e.Buff, 0, e.BuffLen);
            if (m_sSockMsg.IndexOf(")", StringComparison.Ordinal) > 0)
            {
                ProcessSocketMsg();
            }
        }

        private void ProcessSocketMsg()
        {
            string sData = string.Empty;
            string sCode = string.Empty;
            string sScoketText = m_sSockMsg;
            while ((sScoketText.IndexOf(")", StringComparison.Ordinal) > 0))
            {
                sScoketText = HUtil32.ArrestStringEx(sScoketText, "(", ")", ref sData);
                if (string.IsNullOrEmpty(sData))
                {
                    break;
                }
                string sBody = HUtil32.GetValidStr3(sData, ref sCode, HUtil32.Backslash);
                int nIdent = HUtil32.Str_ToInt(sCode, 0);
                switch (nIdent)
                {
                    case Grobal2.SS_OPENSESSION:
                        ProcessAddSession(sBody);
                        break;
                    case Grobal2.SS_CLOSESESSION:
                        ProcessDelSession(sBody);
                        break;
                    case Grobal2.SS_KEEPALIVE:
                        ProcessGetOnlineCount(sBody);
                        break;
                }
            }
            m_sSockMsg = sScoketText;
        }

        public void SendSocketMsg(short wIdent, string sMsg)
        {
            const string sFormatMsg = "({0}/{1})";
            string sSendText = string.Format(sFormatMsg, wIdent, sMsg);
            if (_socket.IsConnected)
            {
                _socket.SendText(sSendText);
            }
        }

        public bool CheckSession(string sAccount, string sIPaddr, int nSessionID)
        {
            bool result = false;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sessionListSync, 9, "DBSvr/Services/LoginSocService.cs :: _sessionListSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    for (var i = 0; i < GlobaSessionList.Count; i++)
                    {
                        var GlobaSessionInfo = GlobaSessionList[i];
                        if (GlobaSessionInfo != null)
                        {
                            if ((GlobaSessionInfo.sAccount == sAccount) && (GlobaSessionInfo.nSessionID == nSessionID))
                            {
                                result = true;
                                break;
                            }
                        }
                    }
                }
            }
            return result;
        }

        public int CheckSessionLoadRcd(string sAccount, string sIPaddr, int nSessionID, ref bool boFoundSession)
        {
            int result = -1;
            boFoundSession = false;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sessionListSync, 9, "DBSvr/Services/LoginSocService.cs :: _sessionListSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    for (var i = 0; i < GlobaSessionList.Count; i++)
                    {
                        var GlobaSessionInfo = GlobaSessionList[i];
                        if (GlobaSessionInfo != null)
                        {
                            if ((GlobaSessionInfo.sAccount == sAccount) && (GlobaSessionInfo.nSessionID == nSessionID))
                            {
                                boFoundSession = true;
                                if (!GlobaSessionInfo.boLoadRcd)
                                {
                                    GlobaSessionInfo.boLoadRcd = true;
                                    result = 1;
                                }
                                break;
                            }
                        }
                    }
                }
            }
            return result;
        }

        public bool SetSessionSaveRcd(string sAccount)
        {
            bool result = false;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sessionListSync, 9, "DBSvr/Services/LoginSocService.cs :: _sessionListSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    for (var i = 0; i < GlobaSessionList.Count; i++)
                    {
                        var GlobaSessionInfo = GlobaSessionList[i];
                        if (GlobaSessionInfo != null)
                        {
                            if ((GlobaSessionInfo.sAccount == sAccount))
                            {
                                GlobaSessionInfo.boLoadRcd = false;
                                result = true;
                            }
                        }
                    }
                }
            }
            return result;
        }

        internal void AddSessionForValidation(string account, int sessionId, string ipAddress)
        {
            if (string.IsNullOrWhiteSpace(account) || sessionId <= 0)
            {
                return;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sessionListSync, 9, "DBSvr/Services/LoginSocService.cs :: _sessionListSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    for (var i = GlobaSessionList.Count - 1; i >= 0; i--)
                    {
                        var session = GlobaSessionList[i];
                        if (session != null && session.sAccount == account && session.nSessionID == sessionId)
                        {
                            GlobaSessionList.RemoveAt(i);
                        }
                    }

                    GlobaSessionList.Add(new TGlobaSessionInfo
                    {
                        sAccount = account,
                        sIPaddr = string.IsNullOrWhiteSpace(ipAddress) ? "127.0.0.1" : ipAddress,
                        nSessionID = sessionId,
                        boStartPlay = false,
                        boLoadRcd = false,
                        dwAddTick = HUtil32.GetTickCount(),
                        dAddDate = DateTime.Now
                    });
                }
            }
        }

        public void SetGlobaSessionNoPlay(int nSessionID)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sessionListSync, 9, "DBSvr/Services/LoginSocService.cs :: _sessionListSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    for (var i = 0; i < GlobaSessionList.Count; i++)
                    {
                        var GlobaSessionInfo = GlobaSessionList[i];
                        if (GlobaSessionInfo != null)
                        {
                            if ((GlobaSessionInfo.nSessionID == nSessionID))
                            {
                                GlobaSessionInfo.boStartPlay = false;
                                break;
                            }
                        }
                    }
                }
            }
        }

        public void SetGlobaSessionPlay(int nSessionID)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sessionListSync, 9, "DBSvr/Services/LoginSocService.cs :: _sessionListSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    for (var i = 0; i < GlobaSessionList.Count; i++)
                    {
                        var GlobaSessionInfo = GlobaSessionList[i];
                        if (GlobaSessionInfo != null)
                        {
                            if ((GlobaSessionInfo.nSessionID == nSessionID))
                            {
                                GlobaSessionInfo.boStartPlay = true;
                                break;
                            }
                        }
                    }
                }
            }
        }

        public bool GetGlobaSessionStatus(int nSessionID)
        {
            bool result = false;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sessionListSync, 9, "DBSvr/Services/LoginSocService.cs :: _sessionListSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    for (var i = 0; i < GlobaSessionList.Count; i++)
                    {
                        var GlobaSessionInfo = GlobaSessionList[i];
                        if (GlobaSessionInfo != null)
                        {
                            if ((GlobaSessionInfo.nSessionID == nSessionID))
                            {
                                result = GlobaSessionInfo.boStartPlay;
                                break;
                            }
                        }
                    }
                }
            }
            return result;
        }

        public void CloseSession(string sAccount, int nSessionID)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sessionListSync, 9, "DBSvr/Services/LoginSocService.cs :: _sessionListSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    // Iterate backwards so RemoveAt can't invalidate future indices.
                    for (var i = GlobaSessionList.Count - 1; i >= 0; i--)
                    {
                        var globaSessionInfo = GlobaSessionList[i];
                        if (globaSessionInfo != null)
                        {
                            if (globaSessionInfo.nSessionID == nSessionID)
                            {
                                if (globaSessionInfo.sAccount == sAccount)
                                {
                                    GlobaSessionList.RemoveAt(i);
                                    break;
                                }
                            }
                        }
                    }
                }
            }
        }

        private void ProcessAddSession(string sData)
        {
            string sAccount = string.Empty;
            string s10 = string.Empty;
            string s14 = string.Empty;
            string s18 = string.Empty;
            string sIPaddr = string.Empty;
            sData = HUtil32.GetValidStr3(sData, ref sAccount, HUtil32.Backslash);
            sData = HUtil32.GetValidStr3(sData, ref s10, HUtil32.Backslash);
            sData = HUtil32.GetValidStr3(sData, ref s14, HUtil32.Backslash);
            sData = HUtil32.GetValidStr3(sData, ref s18, HUtil32.Backslash);
            sData = HUtil32.GetValidStr3(sData, ref sIPaddr, HUtil32.Backslash);
            TGlobaSessionInfo GlobaSessionInfo = new TGlobaSessionInfo();
            GlobaSessionInfo.sAccount = sAccount;
            GlobaSessionInfo.sIPaddr = sIPaddr;
            GlobaSessionInfo.nSessionID = HUtil32.Str_ToInt(s10, 0);
            //GlobaSessionInfo.n24 = HUtil32.Str_ToInt(s14, 0);
            GlobaSessionInfo.boStartPlay = false;
            GlobaSessionInfo.boLoadRcd = false;
            GlobaSessionInfo.dwAddTick = HUtil32.GetTickCount();
            GlobaSessionInfo.dAddDate = DateTime.Now;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sessionListSync, 9, "DBSvr/Services/LoginSocService.cs :: _sessionListSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    GlobaSessionList.Add(GlobaSessionInfo);
                }
            }
        }

        private void ProcessDelSession(string sData)
        {
            string sAccount = string.Empty;
            sData = HUtil32.GetValidStr3(sData, ref sAccount, HUtil32.Backslash);
            int nSessionID = HUtil32.Str_ToInt(sData, 0);
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sessionListSync, 9, "DBSvr/Services/LoginSocService.cs :: _sessionListSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    // Iterate backwards so RemoveAt can't invalidate future indices.
                    for (var i = GlobaSessionList.Count - 1; i >= 0; i--)
                    {
                        var globaSessionInfo = GlobaSessionList[i];
                        if (globaSessionInfo != null)
                        {
                            if (globaSessionInfo.nSessionID == nSessionID && globaSessionInfo.sAccount == sAccount)
                            {
                                GlobaSessionList.RemoveAt(i);
                                break;
                            }
                        }
                    }
                }
            }
        }

        public bool GetSession(string sAccount, string sIPaddr)
        {
            bool result = false;
            TGlobaSessionInfo GlobaSessionInfo;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sessionListSync, 9, "DBSvr/Services/LoginSocService.cs :: _sessionListSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    for (var i = 0; i < GlobaSessionList.Count; i++)
                    {
                        GlobaSessionInfo = GlobaSessionList[i];
                        if (GlobaSessionInfo != null)
                        {
                            if ((GlobaSessionInfo.sAccount == sAccount) && (GlobaSessionInfo.sIPaddr == sIPaddr))
                            {
                                result = true;
                                break;
                            }
                        }
                    }
                }
            }
            return result;
        }

        private void ProcessGetOnlineCount(string sData)
        {

        }

        public void SendKeepAlivePacket(int userCount)
        {
            if (_socket.IsConnected)
            {
                _socket.SendText("(" + Grobal2.SS_SERVERINFO + "/" + DBShare.sServerName + "/" + "99" + "/" + userCount + ")");
            }
        }
    }
}
