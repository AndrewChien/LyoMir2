using System;
using System.Collections.Generic;
using System.Net.Sockets;

namespace SystemModule.Sockets
{
    /// <summary>
    /// 固定容量、可验证归还状态的 SocketAsyncEventArgs 对象池。
    /// </summary>
    internal sealed class SocketAsyncEventArgsPool
    {
        private readonly Stack<SocketAsyncEventArgs> m_pool;
        private readonly HashSet<SocketAsyncEventArgs> m_owned;
        private readonly HashSet<SocketAsyncEventArgs> m_available;
        private readonly Action<SocketAsyncEventArgs> m_reset;
        private readonly int m_capacity;

        /// <summary>
        /// 使用硬容量和完全重置回调初始化对象池。
        /// </summary>
        public SocketAsyncEventArgsPool(int capacity, Action<SocketAsyncEventArgs> reset)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            m_reset = reset ?? throw new ArgumentNullException(nameof(reset));
            m_capacity = capacity;
            m_pool = new Stack<SocketAsyncEventArgs>(capacity);
            m_owned = new HashSet<SocketAsyncEventArgs>(capacity);
            m_available = new HashSet<SocketAsyncEventArgs>(capacity);
        }

        /// <summary>
        /// 注册一个由本池独占管理的预分配实例。达到硬容量或重复注册时返回 false。
        /// </summary>
        public bool TryAdd(SocketAsyncEventArgs item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(m_pool, 92, "SystemModule/Sockets/SocketAsyncEventArgPool.cs :: m_pool"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (m_owned.Count >= m_capacity || m_owned.Contains(item))
                    {
                        return false;
                    }

                    m_reset(item);
                    m_owned.Add(item);
                    m_available.Add(item);
                    m_pool.Push(item);
                    return true;
                }
            }
        }

        /// <summary>
        /// 尝试租借一个实例；池空时不分配、不扩容。
        /// </summary>
        public bool TryRent(out SocketAsyncEventArgs item)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(m_pool, 92, "SystemModule/Sockets/SocketAsyncEventArgPool.cs :: m_pool"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (m_pool.Count == 0)
                    {
                        item = null;
                        return false;
                    }

                    item = m_pool.Pop();
                    m_available.Remove(item);
                    return true;
                }
            }
        }

        /// <summary>
        /// 完全重置并归还本池拥有的租借实例。外来实例和重复归还均被拒绝。
        /// </summary>
        public bool TryReturn(SocketAsyncEventArgs item)
        {
            if (item == null) return false;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(m_pool, 92, "SystemModule/Sockets/SocketAsyncEventArgPool.cs :: m_pool"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!m_owned.Contains(item) || m_available.Contains(item) || m_pool.Count >= m_capacity)
                    {
                        return false;
                    }

                    m_reset(item);
                    m_available.Add(item);
                    m_pool.Push(item);
                    return true;
                }
            }
        }

        public int Capacity => m_capacity;

        public int Count
        {
            get
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(m_pool, 92, "SystemModule/Sockets/SocketAsyncEventArgPool.cs :: m_pool"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        return m_pool.Count;
                    }
                }
            }
        }
    }
}