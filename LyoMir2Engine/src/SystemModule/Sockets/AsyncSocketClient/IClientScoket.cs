using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace SystemModule.Sockets
{
    public partial class IClientScoket
    {
        private readonly int buffersize = 1024;//缓冲区大小
        private Socket cli = null;//客户端Socket
        private readonly byte[] databuffer;//缓冲区
        public bool IsConnected;//连接是否成功
        public string Host = string.Empty;
        public int Port = 0;
        public bool IsBusy = false;

        public event DSCClientOnConnectedHandler OnConnected;//连接成功事件

        public event DSCClientOnErrorHandler OnError;//错误事件

        public event DSCClientOnDataInHandler ReceivedDatagram;//接收到数据事件

        public event DSCClientOnBorrowedDataInHandler ReceivedData;//同步借用接收段事件

        public event DSCClientOnDisconnectedHandler OnDisconnected;//断开连接事件

        private readonly ClientSocketTransportMode _transportMode;

        public IClientScoket()
            : this(ClientSocketTransportFeature.CurrentMode)
        {
        }

        internal IClientScoket(ClientSocketTransportMode transportMode)
        {
            _transportMode = transportMode;
            this.databuffer = transportMode == ClientSocketTransportMode.LegacyApm
                ? new byte[this.buffersize]
                : null;//旧 APM 回滚路径独占缓冲区
        }

        internal ClientSocketTransportMode TransportMode => _transportMode;

        public void Connect()
        {
            if (!string.IsNullOrEmpty(Host) && Port > 0)
            {
                Connect(Host, Port);
            }
            else
            {
                throw new Exception("IP地址或端口号错误");
            }
        }

        public void Connect(string ip, int port)//连接到终结点
        {
            Host = ip;
            Port = port;
            if (_transportMode == ClientSocketTransportMode.SocketAsyncEventArgs)
            {
                ConnectModern(ip, port);
                return;
            }

            this.cli = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            IPEndPoint remoteEP = new IPEndPoint(IPAddress.Parse(ip), port);
            try
            {
                IsBusy = true;
                this.cli.BeginConnect(remoteEP, this.HandleConnect, this.cli);//开始异步连接
            }
            catch (ObjectDisposedException)
            {
                RaiseDisconnectedEvent();
            }
            catch (SocketException exception)
            {
                if (exception.ErrorCode == (int)SocketError.ConnectionReset)
                {
                    this.RaiseDisconnectedEvent();//引发断开连接事件
                }
                this.RaiseErrorEvent(exception);//引发错误事件
            }
        }

        private void HandleConnect(IAsyncResult iar)
        {
            Socket asyncState = (Socket)iar.AsyncState;
            try
            {
                asyncState.EndConnect(iar); //结束异步连接
                if (null != this.OnConnected)
                {
                    IsConnected = true;
                    this.OnConnected(this, new DSCClientConnectedEventArgs(this.cli)); //引发连接成功事件
                }
                this.StartWaitingForData(asyncState); //开始接收数据
            }
            catch (ObjectDisposedException)
            {
                RaiseDisconnectedEvent();
                IsConnected = false;
            }
            catch (SocketException exception)
            {
                if (exception.ErrorCode == (int)SocketError.ConnectionReset)
                {
                    this.RaiseDisconnectedEvent(); //引发断开连接事件
                }
                this.RaiseErrorEvent(exception); //引发错误事件
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void StartWaitingForData(Socket soc)
        {
            try
            {
                //开始异步接收数据
                soc.BeginReceive(this.databuffer, 0, this.buffersize, SocketFlags.None, this.HandleIncomingData, soc);
            }
            catch (ObjectDisposedException)
            {
                RaiseDisconnectedEvent();
            }
            catch (SocketException exception)
            {
                if (exception.ErrorCode == (int)SocketError.ConnectionReset)
                {
                    this.RaiseDisconnectedEvent();//引发断开连接事件
                }
                this.RaiseErrorEvent(exception);//引发错误事件
            }
        }

        private void HandleIncomingData(IAsyncResult parameter)
        {
            var asyncState = (Socket)parameter.AsyncState;
            try
            {
                var length = asyncState.EndReceive(parameter);//结束异步接收数据
                if (0 == length)
                {
                    this.RaiseDisconnectedEvent();//引发断开连接事件
                }
                else
                {
                    RaiseReceivedData(asyncState, this.databuffer, 0, length);
                    if (ReferenceEquals(this.cli, asyncState) && IsConnected)
                    {
                        this.StartWaitingForData(asyncState);//继续接收数据
                    }
                }
            }
            catch (ObjectDisposedException)
            {
                this.RaiseDisconnectedEvent();//引发断开连接事件
            }
            catch (SocketException exception)
            {
                if (exception.ErrorCode == (int)SocketError.ConnectionReset)
                {
                    this.RaiseDisconnectedEvent();//引发断开连接事件
                }
                this.RaiseErrorEvent(exception);//引发错误事件
            }
        }

        public void SendText(string str)
        {
            if (string.IsNullOrEmpty(str))
            {
                return;
            }
            var buffer = LegacyProtocolEncoding.Gb2312.GetBytes(str);
            Send(buffer);
        }

        public void Send(byte[] buffer)
        {
            if (_transportMode == ClientSocketTransportMode.SocketAsyncEventArgs)
            {
                SendModern(buffer);
                return;
            }

            try
            {
                //开始异步发送数据
                this.cli.BeginSend(buffer, 0, buffer.Length, SocketFlags.None, this.HandleSendFinished, this.cli);
            }
            catch (ObjectDisposedException)
            {
                this.RaiseDisconnectedEvent();//引发断开连接事件
            }
            catch (SocketException exception)
            {
                if (exception.ErrorCode == (int)SocketError.ConnectionReset)
                {
                    this.RaiseDisconnectedEvent();//引发断开连接事件
                }
                this.RaiseErrorEvent(exception);//引发错误事件
            }
        }

        private void HandleSendFinished(IAsyncResult parameter)
        {
            try
            {
                ((Socket)parameter.AsyncState).EndSend(parameter);//结束异步发送数据
            }
            catch (ObjectDisposedException)
            {
                this.RaiseDisconnectedEvent();
            }
            catch (SocketException exception)
            {
                if (exception.ErrorCode == (int)SocketError.ConnectionReset)
                {
                    this.RaiseDisconnectedEvent();//引发断开连接事件
                }
                this.RaiseErrorEvent(exception);
            }
            catch (Exception exception_debug)
            {
                Debug.WriteLine("调试：" + exception_debug.Message);
            }
        }

        private void RaiseDisconnectedEvent()
        {
            if (null != this.OnDisconnected)
            {
                this.OnDisconnected(this, new DSCClientConnectedEventArgs(this.cli));
            }
            IsConnected = false;
        }

        private void RaiseErrorEvent(SocketException error)
        {
            if (null != this.OnError)
            {
                this.OnError(this, new DSCClientErrorEventArgs(Host, Port, error.ErrorCode, error));
            }
        }

        private void RaiseReceivedData(
            Socket socket,
            byte[] buffer,
            int offset,
            int length)
        {
            DSCClientOnBorrowedDataInHandler borrowedHandler = ReceivedData;
            borrowedHandler?.Invoke(this, socket, buffer.AsSpan(offset, length));

            DSCClientOnDataInHandler ownedHandler = ReceivedDatagram;
            if (ownedHandler == null)
            {
                return;
            }

            byte[] destinationArray = new byte[length];
            buffer.AsSpan(offset, length).CopyTo(destinationArray);
            ownedHandler(this, new DSCClientDataInEventArgs(socket, destinationArray));
        }

        public void Disconnect()
        {
            if (_transportMode == ClientSocketTransportMode.SocketAsyncEventArgs)
            {
                DisconnectModern();
                return;
            }

            try
            {
                if (cli != null)
                {
                    this.cli.Shutdown(SocketShutdown.Both);
                    this.cli.Close();
                }
            }
            catch (Exception) { }
            finally
            {
                IsBusy = false;
                IsConnected = false;
            }
        }
    }
}
