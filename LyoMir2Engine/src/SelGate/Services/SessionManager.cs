using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SystemModule;
using SystemModule.Common;

namespace SelGate.Services
{
    public class SessionManager
    {
        /// <summary>
        /// 发送封包（网关-》客户端）
        /// </summary>
        internal const int SendQueueCapacity = 4096;
        internal const int SendQueueByteCapacity = 8 * 1024 * 1024;
        private readonly BoundedPayloadChannel<TMessageData> _sendQueue;
        private readonly ConcurrentDictionary<int, ClientSession> _connectionSessions;
        private readonly LogQueue _logQueue;

        public SessionManager(LogQueue logQueue)
        {
            _logQueue = logQueue;
            _connectionSessions = new ConcurrentDictionary<int, ClientSession>();
            _sendQueue = new BoundedPayloadChannel<TMessageData>(
                SendQueueCapacity,
                SendQueueByteCapacity,
                static message => message.Body?.Length ?? 0);
        }

        public bool TryEnqueueSend(TMessageData message) => _sendQueue.TryWrite(message);

        /// <summary>
        /// 处理DBSvr发送过来的消息
        /// </summary>
        public async Task ProcessSendMessage()
        {
            while (await _sendQueue.WaitToReadAsync())
            {
                while (_sendQueue.TryRead(out var message))
                {
                    var userSession = GetSession(message.SessionId);
                    if (userSession == null)
                    {
                        continue;
                    }
                    if (message.Body[0] == (byte)'+') //收到DB服务器发过来的关闭会话请求
                    {
                        if (message.Body[1] == (byte)'-')
                        {
                            userSession.CloseSession();
                            _logQueue.EnqueueStructured(
                                StructuredLogSeverity.Information,
                                "Session",
                                "Session.CloseRequested",
                                "收到 DBSvr 关闭会话请求。");
                        }
                        else
                        {
                            userSession.ClientThread.KeepAliveTick = HUtil32.GetTickCount();
                        }
                        continue;
                    }
                    userSession.ProcessSvrData(message);
                }
            }
        }

        public void AddSession(int sessionId, ClientSession clientSession)
        {
            _connectionSessions.TryAdd(sessionId, clientSession);
        }

        public ClientSession GetSession(int sessionId)
        {
            if (_connectionSessions.ContainsKey(sessionId))
            {
                return _connectionSessions[sessionId];
            }
            return null;
        }

        public void CloseSession(int sessionId)
        {
            if (!_connectionSessions.TryRemove(sessionId, out var clientSession))
            {
                _logQueue.EnqueueStructured(
                    StructuredLogSeverity.Warning,
                    "Session",
                    "Session.RemoveFailed",
                    "移除用户会话失败。",
                    new StructuredLogFields(
                        StructuredLogField.Integer("sessionId", sessionId)));
            }
        }

        public bool CheckSession(int sessionId)
        {
            if (_connectionSessions.ContainsKey(sessionId))
            {
                return true;
            }
            return false;
        }

        public IList<ClientSession> GetAllSession()
        {
            return _connectionSessions.Values.ToList();
        }
    }
}
