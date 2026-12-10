namespace GameSvr.Scripting
{
    internal sealed class BoundedLruCache<TKey, TValue> where TKey : notnull
    {
        private readonly object _gate = new object();
        private readonly Dictionary<TKey, LinkedListNode<Entry>> _entries;
        private readonly LinkedList<Entry> _lru = new LinkedList<Entry>();

        public BoundedLruCache(IEqualityComparer<TKey> comparer = null)
        {
            _entries = new Dictionary<TKey, LinkedListNode<Entry>>(comparer ?? EqualityComparer<TKey>.Default);
        }

        public int Count
        {
            get
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 50, "GameSvr/Scripting/BoundedLruCache.cs :: _gate"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        return _entries.Count;
                    }
                }
            }
        }

        public bool TryGetValue(TKey key, out TValue value)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 50, "GameSvr/Scripting/BoundedLruCache.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!_entries.TryGetValue(key, out var node))
                    {
                        value = default;
                        return false;
                    }

                    _lru.Remove(node);
                    _lru.AddFirst(node);
                    value = node.Value.Value;
                    return true;
                }
            }
        }

        public int Set(TKey key, TValue value, int maxEntries)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 50, "GameSvr/Scripting/BoundedLruCache.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (maxEntries <= 0)
                    {
                        return ClearCore();
                    }

                    if (_entries.TryGetValue(key, out var existing))
                    {
                        existing.Value = new Entry(key, value);
                        _lru.Remove(existing);
                        _lru.AddFirst(existing);
                    }
                    else
                    {
                        var node = new LinkedListNode<Entry>(new Entry(key, value));
                        _entries.Add(key, node);
                        _lru.AddFirst(node);
                    }

                    return TrimCore(maxEntries);
                }
            }
        }

        public bool Remove(TKey key)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 50, "GameSvr/Scripting/BoundedLruCache.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!_entries.Remove(key, out var node))
                    {
                        return false;
                    }

                    _lru.Remove(node);
                    return true;
                }
            }
        }

        public int Trim(int maxEntries)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 50, "GameSvr/Scripting/BoundedLruCache.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return TrimCore(Math.Max(0, maxEntries));
                }
            }
        }

        public int Clear()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 50, "GameSvr/Scripting/BoundedLruCache.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return ClearCore();
                }
            }
        }

        private int TrimCore(int maxEntries)
        {
            var evicted = 0;
            while (_entries.Count > maxEntries)
            {
                var last = _lru.Last;
                if (last == null)
                {
                    break;
                }

                _lru.RemoveLast();
                _entries.Remove(last.Value.Key);
                evicted++;
            }

            return evicted;
        }

        private int ClearCore()
        {
            var count = _entries.Count;
            _entries.Clear();
            _lru.Clear();
            return count;
        }

        private readonly struct Entry
        {
            public Entry(TKey key, TValue value)
            {
                Key = key;
                Value = value;
            }

            public TKey Key { get; }
            public TValue Value { get; }
        }
    }
}
