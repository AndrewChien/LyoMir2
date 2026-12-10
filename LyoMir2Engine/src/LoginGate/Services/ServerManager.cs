using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SystemModule;
using SystemModule.Common;

namespace LoginGate
{
    public class ServerManager
    {
        private static readonly ServerManager instance = new ServerManager();

        public static ServerManager Instance
        {
            get { return instance; }
        }

        private readonly IList<ServerService> _serverServices;

        /// <summary>
        /// 接收封包（客户端-》网关）
        /// </summary>
        internal const int ReceiveQueueCapacity = 4096;
        internal const int ReceiveQueueByteCapacity = 8 * 1024 * 1024;
        private readonly BoundedPayloadChannel<TMessageData> _reviceMsgList;

        public ServerManager()
        {
            _reviceMsgList = new BoundedPayloadChannel<TMessageData>(
                ReceiveQueueCapacity,
                ReceiveQueueByteCapacity,
                static message => message.Body?.Length ?? 0);
            _serverServices = new List<ServerService>();
        }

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
            for (var i = 0; i < _serverServices.Count; i++)
            {
                if (_serverServices[i] == null)
                {
                    continue;
                }
                _serverServices[i].Start();
            }
        }

        public void Stop()
        {
            for (var i = 0; i < _serverServices.Count; i++)
            {
                if (_serverServices[i] == null)
                {
                    continue;
                }
                _serverServices[i].Stop();
            }
        }

        public bool SendQueue(TMessageData messageData)
        {
            return _reviceMsgList.TryWrite(messageData);
        }

        /// <summary>
        /// 处理客户端发过来的消息
        /// </summary>
        public async Task ProcessReviceMessage()
        {
            while (await _reviceMsgList.WaitToReadAsync())
            {
                while (_reviceMsgList.TryRead(out var message))
                {
                    var clientSession = SessionManager.Instance.GetSession(message.MessageId);
                    clientSession?.HandleUserPacket(message);
                }
            }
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
    }
}
