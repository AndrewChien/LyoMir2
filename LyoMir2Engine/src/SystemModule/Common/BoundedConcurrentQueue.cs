using System;
using System.Collections.Concurrent;
using System.Threading;

namespace SystemModule.Common
{
    public sealed class BoundedConcurrentQueue<T>
    {
        private readonly ConcurrentQueue<T> _queue = new ConcurrentQueue<T>();
        private readonly int _capacity;
        private int _reservedCount;
        private long _droppedCount;

        public BoundedConcurrentQueue(int capacity)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }
            _capacity = capacity;
        }

        public int Capacity => _capacity;
        public int Count => Volatile.Read(ref _reservedCount);
        public bool IsEmpty => _queue.IsEmpty;
        public long DroppedCount => Interlocked.Read(ref _droppedCount);

        public bool TryEnqueue(T item)
        {
            while (true)
            {
                int count = Volatile.Read(ref _reservedCount);
                if (count >= _capacity)
                {
                    Interlocked.Increment(ref _droppedCount);
                    return false;
                }
                if (Interlocked.CompareExchange(ref _reservedCount, count + 1, count) == count)
                {
                    break;
                }
            }

            try
            {
                _queue.Enqueue(item);
                return true;
            }
            catch
            {
                Interlocked.Decrement(ref _reservedCount);
                throw;
            }
        }

        public bool TryDequeue(out T item)
        {
            if (!_queue.TryDequeue(out item))
            {
                return false;
            }
            Interlocked.Decrement(ref _reservedCount);
            return true;
        }
    }
}
