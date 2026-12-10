using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace SystemModule.Sockets
{
    /// <summary>
    /// 异步Socket通讯服务器类
    /// </summary>
    public class ISocketServer
    {
        private IdWorker _idWorker;
        /// <summary>
        /// 缓冲区同步对象
        /// </summary>
        private Object m_bufferLock = new Object();
        /// <summary>
        /// 接收数据事件对象集合
        /// </summary>
        ConcurrentDictionary<long, AsyncUserToken> m_tokens;
        /// <summary>
        /// 设计同时处理的连接最大数
        /// </summary>
        int m_numConnections;
        /// <summary>
        /// 用于每一个Socket I/O操作使用的缓冲区大小
        /// </summary>
        int m_BufferSize;
        /// <summary>
        /// 为所有Socket操作准备的一个大的可重用的缓冲区集合
        /// </summary>
        BufferManager m_bufferManager;
        /// <summary>
        /// 需要分配空间的操作数目:为 读、写、接收等 操作预分配空间(接受操作可以不分配)
        /// </summary>
        const int opsToPreAlloc = 2;
        /// <summary>
        /// 用来侦听到达的连接请求的Socket
        /// </summary>
        Socket listenSocket;
        /// <summary>
        /// 读Socket操作的SocketAsyncEventArgs可重用对象池
        /// </summary>
        SocketAsyncEventArgsPool m_readPool;
        /// <summary>
        /// 写Socket操作的SocketAsyncEventArgs可重用对象池
        /// </summary>
        SocketAsyncEventArgsPool m_writePool;
        bool isActive = false;
        bool isShuttingDown = false;
        // 测试用
        /// <summary>
        /// 服务器接收到的总字节数计数器
        /// </summary>
        long m_totalBytesRead;
        /// <summary>
        /// 服务器发送的字节总数
        /// </summary>
        long m_totalBytesWrite;
        /// <summary>
        /// 连接到服务器的Socket总数
        /// </summary>
        long m_numConnectedSockets;
        /// <summary>
        /// 最大接受请求数信号量
        /// </summary>
        Semaphore m_maxNumberAcceptedClients;

        /// <summary>
        /// 获取已经连接的Socket总数
        /// </summary>
        public long NumConnectedSockets
        {
            get { return m_numConnectedSockets; }
        }
        /// <summary>
        /// 获取接收到的字节总数
        /// </summary>
        public long TotalBytesRead
        {
            get { return m_totalBytesRead; }
        }
        /// <summary>
        /// 获取发送的字节总数
        /// </summary>
        public long TotalBytesWrite
        {
            get { return m_totalBytesWrite; }
        }
        /// <summary>
        /// 客户端已经连接事件
        /// </summary>
        public event EventHandler<AsyncUserToken> OnClientConnect;
        /// <summary>
        /// 客户端错误事件
        /// </summary>
        public event EventHandler<AsyncSocketErrorEventArgs> OnClientError;
        /// <summary>
        /// 接收到数据事件
        /// </summary>
        public event EventHandler<AsyncUserToken> OnClientRead;
        /// <summary>
        /// 数据发送完成
        /// </summary>
        public event EventHandler<AsyncUserToken> OnDataSendCompleted;
        /// <summary>
        /// 客户端断开连接事件
        /// </summary>
        public event EventHandler<AsyncUserToken> OnClientDisconnect;

        /// <summary>
        /// 客户端是否在线
        /// </summary>
        /// <param name="connectionId"></param>
        /// <returns>在线返回true，否则返回false</returns>
        public bool IsOnline(int connectionId)
        {
            if (!this.m_tokens.ContainsKey(connectionId))
            {
                return false;
            }
            else
            {
                return true;
            }
        }

        public IList<AsyncUserToken> GetSockets()
        {
            return this.m_tokens.Values.ToList();
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="numConnections">服务器允许连接的客户端总数</param>
        /// <param name="receiveBufferSize">接收缓冲区大小</param>
        public ISocketServer(int numConnections, int BufferSize)//构造函数
        {
            // 重置接收和发送字节总数
            m_totalBytesRead = 0;
            m_totalBytesWrite = 0;
            m_numConnectedSockets = 0;
            // 数据库设计连接容量
            m_numConnections = numConnections;
            // 接收缓冲区大小
            m_BufferSize = BufferSize;

            // 为最大数目Socket 同时能拥有高性能的读、写通讯表现而分配缓冲区空间

            m_bufferManager = new BufferManager(BufferSize * numConnections * opsToPreAlloc, BufferSize);

            // 读写池
            m_readPool = new SocketAsyncEventArgsPool(numConnections, ResetReadEventArgs);
            m_writePool = new SocketAsyncEventArgsPool(numConnections, ResetWriteEventArgs);

            // 接收数据事件参数对象集合
            m_tokens = new ConcurrentDictionary<long, AsyncUserToken>();

            // 初始信号量
            m_maxNumberAcceptedClients = new Semaphore(numConnections, numConnections);

            _idWorker = new IdWorker(new Random().Next(10));
        }

        /// <summary>
        /// 用预分配的可重用缓冲区和上下文对象初始化服务器.        
        /// </summary>
        public void Init()
        {
            // 为所有的I/O操作分配一个大的字节缓冲区.目的是防止内存碎片的产生             
            m_bufferManager.InitBuffer();

            // 可重用的SocketAsyncEventArgs,用于重复接受客户端使用
            SocketAsyncEventArgs readWriteEventArg;
            AsyncUserToken token;
            // 预分配一个 SocketAsyncEventArgs 对象池

            // 预分配SocketAsyncEventArgs读对象池
            for (int i = 0; i < m_numConnections; i++)
            {
                // 预分配一个 可重用的SocketAsyncEventArgs 对象
                //readWriteEventArg = new SocketAsyncEventArgs();
                // 创建token时同时创建了一个和token关联的用于读数据的SocketAsyncEventArgs对象,
                // 并且创建的SocketAsyncEventArgs对象的UserToken属性值为该token
                token = new AsyncUserToken();
                //token.ReadEventArgs = readWriteEventArg;
                //readWriteEventArg.Completed += new EventHandler<SocketAsyncEventArgs>(IO_Completed);
                // 注册一个SocketAsyncEventArgs完成事件
                token.ReadEventArgs.Completed += new EventHandler<SocketAsyncEventArgs>(IO_Completed);
                //readWriteEventArg.UserToken = new AsyncUserToken();

                // 从缓冲区池中分配一个字节缓冲区给 SocketAsyncEventArg 对象
                //m_bufferManager.SetBuffer(readWriteEventArg);
                m_bufferManager.SetBuffer(token.ReadEventArgs);
                //((AsyncUserToken)readWriteEventArg.UserToken).SetReceivedBytes(readWriteEventArg.Buffer, readWriteEventArg.Offset, 0);
                //设定接收缓冲区及偏移量
                token.SetBuffer(token.ReadEventArgs.Buffer, token.ReadEventArgs.Offset, token.ReadEventArgs.Count);
                // 添加一个 SocketAsyncEventArg 到池中
                if (!m_readPool.TryAdd(token.ReadEventArgs))
                {
                    token.ReadEventArgs.Dispose();
                    throw new InvalidOperationException("接收事件参数对象池已达到硬容量。");
                }
            }
            // 预分配SocketAsyncEventArgs写对象池
            for (int i = 0; i < m_numConnections; i++)
            {
                // 预分配一个 可重用的SocketAsyncEventArgs 对象
                readWriteEventArg = new SocketAsyncEventArgs();
                readWriteEventArg.Completed += new EventHandler<SocketAsyncEventArgs>(IO_Completed);
                readWriteEventArg.UserToken = null;

                // 从缓冲区池中分配一个字节缓冲区给 SocketAsyncEventArg 对象
                m_bufferManager.SetBuffer(readWriteEventArg);
                //readWriteEventArg.SetBuffer(null, 0, 0);

                // 添加一个 SocketAsyncEventArg 到池中
                if (!m_writePool.TryAdd(readWriteEventArg))
                {
                    readWriteEventArg.Dispose();
                    throw new InvalidOperationException("发送事件参数对象池已达到硬容量。");
                }
            }
        }

        /// <summary>
        /// 启动异步Socket服务
        /// 支持指定IP和端口
        /// </summary>
        /// <param name="Port"></param>
        public void Start(string ip, int port)
        {
            if (ip == "*" || ip == "all")
            {
                Start(port);
            }
            else
            {
                Start(new IPEndPoint(IPAddress.Parse(ip), port));
                isActive = true;
            }
        }

        /// <summary>
        /// 启动异步Scoket服务
        /// 绑定本机所有IP并指定端口
        /// </summary>
        /// <param name="port"></param>
        public void Start(int port)
        {
            Start(new IPEndPoint(IPAddress.Any, port));
            isActive = true;
        }

        public bool Active
        {
            get { return isActive; }
        }

        /// <summary>
        /// 启动异步Socket服务器
        /// </summary>
        /// <param name="localEndPoint">要绑定的本地终结点</param>
        private void Start(IPEndPoint localEndPoint)// 启动
        {
            try
            {
                isShuttingDown = false;
                // 创建一个侦听到达连接的Socket
                if (null != listenSocket)
                {
                    listenSocket.Close();
                    listenSocket = null;
                }

                listenSocket = new Socket(localEndPoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                listenSocket.Bind(localEndPoint);
                // 用一个侦听1000个连接的队列启动服务器
                listenSocket.NoDelay = false;
                listenSocket.ReceiveBufferSize = 4096;
                listenSocket.SendBufferSize = 4096;
                listenSocket.ReceiveTimeout = 20000;
                listenSocket.SendTimeout = 10000;
                listenSocket.Listen(1000);
            }
            catch (ObjectDisposedException)
            {

            }
            catch (SocketException ex)
            {
                listenSocket?.Dispose();
                listenSocket = null;
                isActive = false;

                string message;
                if (ex.SocketErrorCode == SocketError.AddressAlreadyInUse)
                {
                    message = $"服务器启动失败：监听地址[{localEndPoint}]已被占用，请关闭占用该端口的进程或修改端口配置";
                }
                else if (ex.SocketErrorCode == SocketError.AddressNotAvailable)
                {
                    message = $"服务器启动失败：监听地址[{localEndPoint}]不是本机可用地址";
                }
                else
                {
                    message = $"服务器启动失败：无法监听[{localEndPoint}]，Socket错误={ex.SocketErrorCode}({ex.ErrorCode})：{ex.Message}";
                }

                throw new AsyncSocketException(message, AsyncSocketErrorCode.ServerStartFailure, ex);
            }
            catch (Exception exception_debug)
            {
                Debug.WriteLine("调试：" + exception_debug.Message);
                throw;
            }
            // 在侦听Socket上抛出接受委托.      

            StartAccept(null); // (第一次不采用可重用的SocketAsyncEventArgs对象来接受请求的Socket的Accept方式)

            Debug.WriteLine("服务器启动成功....");
        }

        /// <summary>
        /// 开始接受连接请求
        /// </summary>
        /// <param name="acceptEventArg"></param>
        private void StartAccept(SocketAsyncEventArgs acceptEventArg)
        {
            if (isShuttingDown || listenSocket == null)
            {
                return;
            }

            if (acceptEventArg == null)
            {
                acceptEventArg = new SocketAsyncEventArgs();
                acceptEventArg.Completed += new EventHandler<SocketAsyncEventArgs>(AcceptEventArg_Completed);
            }
            else
            {
                // 由于上下文对象正在被使用Socket必须被清理
                acceptEventArg.AcceptSocket = null;
            }
            try
            {
                //m_maxNumberAcceptedClients.WaitOne(TimeSpan.FromMilliseconds(200));// 对信号量进行一次P操作

                bool willRaiseEvent = listenSocket.AcceptAsync(acceptEventArg);
                if (!willRaiseEvent)
                {
                    ProcessAccept(acceptEventArg);
                }
            }
            catch (ObjectDisposedException)
            {
            }
            catch (SocketException socketException)
            {
                RaiseErrorEvent(null, new AsyncSocketException("服务器接受客户端请求发生一次异常", socketException));
                // 接受客户端发生异常
                //throw new AsyncSocketException("服务器接受客户端请求发生一次异常", AsyncSocketErrorCode.ServerAcceptFailure);
            }
            catch (Exception exception_debug)
            {
                Debug.WriteLine("调试：" + exception_debug.Message);
                throw;
            }
        }

        /// <summary>
        /// 这个方法是关联异步接受操作的回调方法并且当接收操作完成时被调用        
        /// </summary>
        void AcceptEventArg_Completed(object sender, SocketAsyncEventArgs e)
        {
            if (isShuttingDown)
            {
                return;
            }

            ProcessAccept(e);
        }

        private void ProcessAccept(SocketAsyncEventArgs e)
        {
            if (isShuttingDown)
            {
                e.AcceptSocket?.Dispose();
                e.AcceptSocket = null;
                return;
            }

            if (e.SocketError != SocketError.Success || e.AcceptSocket == null)
            {
                if (e.SocketError != SocketError.OperationAborted)
                {
                    RaiseErrorEvent(null, new AsyncSocketException("服务器接受客户端请求失败", new SocketException((int)e.SocketError)));
                }
                StartAccept(e);
                return;
            }

            SocketAsyncEventArgs readEventArg = null;
            AsyncUserToken token = null;
            try
            {
                if (!m_readPool.TryRent(out readEventArg))
                {
                    e.AcceptSocket.Dispose();
                    e.AcceptSocket = null;
                    RaiseErrorEvent(null, new AsyncSocketException("接收事件参数对象池已耗尽，拒绝超出容量的连接。", AsyncSocketErrorCode.ServerAcceptFailure));
                    return;
                }

                token = (AsyncUserToken)readEventArg.UserToken;
                token.ActivateFromPool();
                token.Socket = e.AcceptSocket;
                token.ConnectionId = (int)_idWorker.nextId();
                if ((token.ConnectionId <= 0 || token.ConnectionId > ushort.MaxValue) && token.Socket != null)
                {
                    token.ConnectionId = (int)token.Socket.Handle;
                }
                if (token.ConnectionId <= 0 || token.ConnectionId > ushort.MaxValue)
                {
                    Console.WriteLine("生成SocketId异常.");
                    RequestClientClose(token);
                    readEventArg = null;
                    return;
                }
                if (!m_tokens.TryAdd(token.ConnectionId, token))
                {
                    Console.WriteLine("Socket链接异常");
                    RequestClientClose(token);
                    readEventArg = null;
                    return;
                }

                OnClientConnect?.Invoke(this, token);
                StartReceive(token, readEventArg);
                readEventArg = null;
            }
            catch (ObjectDisposedException)
            {
                if (token != null)
                {
                    readEventArg = null;
                    RaiseDisconnectedEvent(token);
                }
            }
            catch (SocketException socketException)
            {
                if (token != null)
                {
                    readEventArg = null;
                    if (socketException.ErrorCode == (int)SocketError.ConnectionReset)
                    {
                        RaiseDisconnectedEvent(token);
                    }
                    else
                    {
                        RaiseErrorEvent(token, new AsyncSocketException("在SocketAsyncEventArgs对象上执行异步接收数据操作时发生SocketException异常", socketException));
                        RaiseDisconnectedEvent(token);
                    }
                }
            }
            catch (Exception exception_debug)
            {
                Debug.WriteLine("调试：" + exception_debug.Message);
                if (token != null)
                {
                    readEventArg = null;
                    RaiseDisconnectedEvent(token);
                }
            }
            finally
            {
                if (readEventArg != null)
                {
                    m_readPool.TryReturn(readEventArg);
                }
                if (!isShuttingDown)
                {
                    StartAccept(e);
                }
            }
        }

        /// <summary>
        /// 这个方法在一个Socket读或者发送操作完成时被调用
        /// </summary> 
        /// <param name="e">和完成的接受操作关联的SocketAsyncEventArg对象</param>
        void IO_Completed(object sender, SocketAsyncEventArgs e)
        {
            // 确定刚刚完成的操作类型并调用关联的句柄
            switch (e.LastOperation)
            {
                case SocketAsyncOperation.Receive:
                    ((AsyncUserToken)e.UserToken).CompleteReceive();
                    ProcessReceive(e);
                    break;
                case SocketAsyncOperation.Send:
                    ProcessSend(e);
                    break;
                default:
                    throw new ArgumentException("最后一次在Socket上的操作不是接收或者发送操作");
            }
        }

        /// <summary>
        /// 这个方法在异步接收操作完成时调用.  
        /// 如果远程主机关闭连接Socket将关闭        
        /// </summary>
        private void ProcessReceive(SocketAsyncEventArgs e)
        {
            AsyncUserToken token = (AsyncUserToken)e.UserToken;
            // 检查远程主机是否关闭连接
            if (e.BytesTransferred > 0 && e.SocketError == SocketError.Success)
            {
                // 增加接收到的字节总数
                Interlocked.Add(ref m_totalBytesRead, e.BytesTransferred);
                Debug.WriteLine($"服务器读取字节总数:{BytesToReadableValue(m_totalBytesRead)}");
                //byte[] destinationArray = new byte[e.BytesTransferred];// 目的字节数组
                //Array.Copy(e.Buffer, 0, destinationArray, 0, e.BytesTransferred);
                token.SetBytesReceived(e.BytesTransferred);

                EventHandler<AsyncUserToken> handler = OnClientRead;
                // 如果订户事件将为空(null)
                handler?.Invoke(this, token);// 抛出接收到数据事件
                try
                {
                    StartReceive(token, e);
                }
                catch (ObjectDisposedException)
                {
                    RaiseDisconnectedEvent(token);
                }
                catch (SocketException socketException)
                {
                    if (socketException.ErrorCode == (int)SocketError.ConnectionReset)
                    {
                        RaiseDisconnectedEvent(token);
                    }
                    else
                    {
                        RaiseErrorEvent(token, new AsyncSocketException("在SocketAsyncEventArgs对象上执行异步接收数据操作时发生SocketException异常", socketException));
                        RaiseDisconnectedEvent(token);
                    }
                }
                catch (Exception exception_debug)
                {
                    Debug.WriteLine("调试：" + exception_debug.Message);
                    RaiseDisconnectedEvent(token);
                    throw;
                }
            }
            else
            {
                RaiseDisconnectedEvent(token);
            }
        }

        public void SendAsync(int connectionId, byte[] buffer)
        {
            SendAsyncCore(connectionId, buffer, null, false);
        }

        /// <summary>
        /// 发送数据，可以携带操作类型。
        /// </summary>
        public void SendAsync(int connectionId, byte[] buffer, object operation)
        {
            SendAsyncCore(connectionId, buffer, operation, true);
        }

        private void SendAsyncCore(int connectionId, byte[] buffer, object operation, bool setOperation)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (!m_tokens.TryGetValue(connectionId, out AsyncUserToken token))
            {
                throw new AsyncSocketException($"客户端:{connectionId}已经关闭或者未连接", AsyncSocketErrorCode.ClientSocketNoExist);
            }
            if (!m_writePool.TryRent(out SocketAsyncEventArgs writeEventArgs))
            {
                throw new AsyncSocketException("发送事件参数对象池已耗尽，拒绝无界扩容。", AsyncSocketErrorCode.ThrowSocketException);
            }

            writeEventArgs.UserToken = token;
            token.Operation = setOperation ? operation : null;
            try
            {
                if (buffer.Length <= m_BufferSize)
                {
                    Array.Copy(buffer, 0, writeEventArgs.Buffer, writeEventArgs.Offset, buffer.Length);
                    writeEventArgs.SetBuffer(writeEventArgs.Buffer, writeEventArgs.Offset, buffer.Length);
                }
                else
                {
                    using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(m_bufferLock, 91, "SystemModule/Sockets/AsyncSocketServer/IServerSocket.cs :: m_bufferLock"))
                    {
                        lock (__lyoLockScope.Target)
                        {
                            __lyoLockScope.MarkAcquired();
                            m_bufferManager.FreeBuffer(writeEventArgs);
                        }
                    }
                    writeEventArgs.SetBuffer(buffer, 0, buffer.Length);
                }

                bool willRaiseEvent = token.Socket.SendAsync(writeEventArgs);
                if (!willRaiseEvent)
                {
                    ProcessSend(writeEventArgs);
                }
            }
            catch (ObjectDisposedException)
            {
                ReturnWriteEventArgs(writeEventArgs);
                RaiseDisconnectedEvent(token);
            }
            catch (SocketException socketException)
            {
                ReturnWriteEventArgs(writeEventArgs);
                if (socketException.ErrorCode == (int)SocketError.ConnectionReset)
                {
                    RaiseDisconnectedEvent(token);
                }
                else
                {
                    RaiseErrorEvent(token, new AsyncSocketException("在SocketAsyncEventArgs对象上执行异步发送数据操作时发生SocketException异常", socketException));
                }
            }
            catch
            {
                ReturnWriteEventArgs(writeEventArgs);
                throw;
            }
        }

        /// <summary>
        /// 这个方法当一个异步发送操作完成时被调用.
        /// </summary>
        /// <param name="e"></param>
        private void ProcessSend(SocketAsyncEventArgs e)
        {
            AsyncUserToken token = (AsyncUserToken)e.UserToken;
            int bytesTransferred = e.BytesTransferred;
            SocketError socketError = e.SocketError;
            Interlocked.Add(ref m_totalBytesWrite, bytesTransferred);
            ReturnWriteEventArgs(e);

            if (socketError == SocketError.Success)
            {
                Debug.WriteLine($"发送总字节数:{BytesToReadableValue(bytesTransferred)}");
                OnDataSendCompleted?.Invoke(this, token);
            }
            else
            {
                RaiseDisconnectedEvent(token);
            }
        }

        public void Disconnect(int connectionId)//断开连接(形参 连接ID)
        {
            AsyncUserToken token;
            if (!this.m_tokens.TryGetValue(connectionId, out token))
            {
                throw new AsyncSocketException($"客户端:{connectionId}已经关闭或者未连接", AsyncSocketErrorCode.ClientSocketNoExist);
                //return;//不存在该ID客户端
            }
            RaiseDisconnectedEvent(token);//抛出断开连接事件
        }

        private void RaiseDisconnectedEvent(AsyncUserToken token)
        {
            if (token == null)
            {
                return;
            }

            bool removed = ((ICollection<KeyValuePair<long, AsyncUserToken>>)m_tokens)
                .Remove(new KeyValuePair<long, AsyncUserToken>(token.ConnectionId, token));
            if (removed)
            {
                try
                {
                    OnClientDisconnect?.Invoke(this, token);
                }
                finally
                {
                    RequestClientClose(token);
                }
                return;
            }

            // The first disconnect path owns notification and socket closure. A receive
            // completion racing with it only needs to finish a previously deferred return.
            FinalizeClientClose(token);
        }

        private void StartReceive(AsyncUserToken token, SocketAsyncEventArgs eventArgs)
        {
            if (!token.TryBeginReceive())
            {
                RequestClientClose(token);
                return;
            }

            try
            {
                bool willRaiseEvent = token.Socket.ReceiveAsync(eventArgs);
                if (!willRaiseEvent)
                {
                    token.CompleteReceive();
                    ProcessReceive(eventArgs);
                }
            }
            catch
            {
                token.CompleteReceive();
                throw;
            }
        }

        private void RequestClientClose(AsyncUserToken token)
        {
            bool canFinalize = token.RequestClose();
            Socket socket = token.Socket;
            if (socket != null)
            {
                try
                {
                    socket.Shutdown(SocketShutdown.Both);
                }
                catch (ObjectDisposedException)
                {
                }
                catch (SocketException)
                {
                }
                finally
                {
                    socket.Close();
                }
            }

            if (canFinalize)
            {
                FinalizeClientClose(token);
            }
        }

        private void FinalizeClientClose(AsyncUserToken token)
        {
            if (token.TryFinalizeClose() && !m_readPool.TryReturn(token.ReadEventArgs))
            {
                Debug.Fail("接收事件参数归还失败：检测到外来实例、重复归还或容量破坏。");
            }
        }

        private bool ReturnWriteEventArgs(SocketAsyncEventArgs eventArgs)
        {
            if (eventArgs.Buffer != null && eventArgs.Count > m_BufferSize)
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(m_bufferLock, 91, "SystemModule/Sockets/AsyncSocketServer/IServerSocket.cs :: m_bufferLock"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        if (!m_bufferManager.SetBuffer(eventArgs))
                        {
                            throw new InvalidOperationException("无法恢复发送事件参数的固定缓冲区。");
                        }
                    }
                }
            }
            return m_writePool.TryReturn(eventArgs);
        }

        private void ResetReadEventArgs(SocketAsyncEventArgs eventArgs)
        {
            if (eventArgs.Buffer != null)
            {
                Array.Clear(eventArgs.Buffer, eventArgs.Offset, eventArgs.Count);
            }
            eventArgs.AcceptSocket = null;
            eventArgs.RemoteEndPoint = null;
            eventArgs.SocketFlags = SocketFlags.None;
            eventArgs.DisconnectReuseSocket = false;
            if (eventArgs.UserToken is AsyncUserToken token)
            {
                token.ResetForPool();
                token.SetBuffer(eventArgs.Buffer, eventArgs.Offset, eventArgs.Count);
            }
        }

        private void ResetWriteEventArgs(SocketAsyncEventArgs eventArgs)
        {
            if (eventArgs.Buffer != null)
            {
                int clearLength = Math.Min(eventArgs.Count, eventArgs.Buffer.Length - eventArgs.Offset);
                if (clearLength > 0)
                {
                    Array.Clear(eventArgs.Buffer, eventArgs.Offset, clearLength);
                }
                if (eventArgs.Count != m_BufferSize)
                {
                    eventArgs.SetBuffer(eventArgs.Buffer, eventArgs.Offset, m_BufferSize);
                }
            }
            eventArgs.UserToken = null;
            eventArgs.AcceptSocket = null;
            eventArgs.RemoteEndPoint = null;
            eventArgs.SocketFlags = SocketFlags.None;
            eventArgs.DisconnectReuseSocket = false;
        }

        private void RaiseErrorEvent(AsyncUserToken token, AsyncSocketException exception)
        {
            EventHandler<AsyncSocketErrorEventArgs> handler = OnClientError;
            // 如果订户事件将为空(null)
            if (handler != null)
            {
                if (null != token)
                {
                    handler(token, new AsyncSocketErrorEventArgs(exception));//抛出客户端错误事件
                }
                else
                {
                    handler(null, new AsyncSocketErrorEventArgs(exception));//抛出服务器错误事件
                }
            }
        }

        public void Shutdown()
        {
            isShuttingDown = true;
            isActive = false;
            if (null != this.listenSocket)
            {
                this.listenSocket.Close();//停止侦听
                this.listenSocket = null;
            }
            foreach (AsyncUserToken token in this.m_tokens.Values)
            {
                try
                {
                    RaiseDisconnectedEvent(token);
                }
                // 编译时打开注释调试时关闭
                //catch(Exception){ }
                // 编译时关闭调试时打开
                catch (Exception exception_debug)
                {
                    Debug.WriteLine("调试:" + exception_debug.Message);
                }
            }
            this.m_tokens.Clear();
            isActive = false;
        }

        /// <summary>
        /// 获取文件大小的显示字符串
        /// </summary>
        /// <returns></returns>
        private string BytesToReadableValue(long length)
        {
            int byteConversion = 1024;
            double bytes = Convert.ToDouble(length);
            // 超过EB的单位已经没有实际转换意义了, 太大了, 忽略不用
            if (bytes >= Math.Pow(byteConversion, 6)) // EB
            {
                return string.Concat(Math.Round(bytes / Math.Pow(byteConversion, 6), 2), " EB");
            }
            if (bytes >= Math.Pow(byteConversion, 5)) // PB
            {
                return string.Concat(Math.Round(bytes / Math.Pow(byteConversion, 5), 2), " PB");
            }
            if (bytes >= Math.Pow(byteConversion, 4)) // TB
            {
                return string.Concat(Math.Round(bytes / Math.Pow(byteConversion, 4), 2), " TB");
            }
            if (bytes >= Math.Pow(byteConversion, 3)) // GB
            {
                return string.Concat(Math.Round(bytes / Math.Pow(byteConversion, 3), 2), " GB");
            }
            if (bytes >= Math.Pow(byteConversion, 2)) // MB
            {
                return string.Concat(Math.Round(bytes / Math.Pow(byteConversion, 2), 2), " MB");
            }
            if (bytes >= byteConversion) // KB
            {
                return string.Concat(Math.Round(bytes / byteConversion, 2), " KB");
            }
            return string.Concat(bytes, " Bytes");// Bytes
        }
    }
}
