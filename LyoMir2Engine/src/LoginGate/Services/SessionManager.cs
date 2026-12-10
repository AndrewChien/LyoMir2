using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SystemModule;
using SystemModule.Common;

namespace LoginGate
{
    public class SessionManager
    {
        /// <summary>
        /// 发送封包（网关-》客户端）
        /// </summary>
        internal const int SendQueueCapacity = 4096;
        internal const int SendQueueByteCapacity = 8 * 1024 * 1024;
        private readonly BoundedPayloadChannel<TMessageData> _sendQueue;
        private readonly ConcurrentDictionary<int, ClientSession> _sessionMap;

        public SessionManager()
        {
            _sessionMap = new ConcurrentDictionary<int, ClientSession>();
            _sendQueue = new BoundedPayloadChannel<TMessageData>(
                SendQueueCapacity,
                SendQueueByteCapacity,
                static message => message.Body?.Length ?? 0);
        }

        public static SessionManager Instance { get; } = new SessionManager();

        public bool TryEnqueueSend(TMessageData message) => _sendQueue.TryWrite(message);

        /// <summary>
        /// 处理LoginSvr发送过来的消息
        /// </summary>
        public async Task ProcessSendMessage()
        {
            while (await _sendQueue.WaitToReadAsync())
            {
                while (_sendQueue.TryRead(out var message))
                {
                    var userSession = GetSession(message.MessageId);
                    if (userSession == null)
                    {
                        continue;
                    }
                    if (message.Body[0] == (byte)'+') //收到DB服务器发过来的关闭会话请求
                    {
                        if (message.Body[1] == (byte)'-')
                        {
                            userSession.CloseSession();
                            LogQueue.Instance.EnqueueStructured(
                                StructuredLogSeverity.Information,
                                "Session",
                                "Session.CloseRequested",
                                "收到 LoginSvr 关闭会话请求。");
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
            _sessionMap.TryAdd(sessionId, clientSession);
        }

        public ClientSession GetSession(int sessionId)
        {
            if (_sessionMap.ContainsKey(sessionId))
            {
                return _sessionMap[sessionId];
            }
            return null;
        }

        public void CloseSession(int sessionId)
        {
            if (_sessionMap.TryRemove(sessionId, out var clientSession))
            {
                clientSession.Session.Socket.Close();
            }
        }

        public bool CheckSession(int sessionId)
        {
            if (_sessionMap.ContainsKey(sessionId))
            {
                return true;
            }
            return false;
        }

        public IList<ClientSession> GetAllSession()
        {
            return _sessionMap.Values.ToList();
        }
    }
}
