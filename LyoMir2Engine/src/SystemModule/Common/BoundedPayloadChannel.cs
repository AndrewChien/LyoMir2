using System;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace SystemModule.Common
{
    public sealed class BoundedPayloadChannel<T>
    {
        private const long CountUnit = 1L << 32;
        private readonly Channel<Entry> _channel;
        private readonly Func<T, int> _sizeOf;
        private long _budget;

        public BoundedPayloadChannel(
            int capacity,
            int byteCapacity,
            Func<T, int> sizeOf,
            bool singleReader = true)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }
            if (byteCapacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(byteCapacity));
            }

            Capacity = capacity;
            ByteCapacity = byteCapacity;
            _sizeOf = sizeOf ?? throw new ArgumentNullException(nameof(sizeOf));
            _channel = Channel.CreateBounded<Entry>(new BoundedChannelOptions(capacity)
            {
                SingleReader = singleReader,
                SingleWriter = false,
                FullMode = BoundedChannelFullMode.Wait,
                AllowSynchronousContinuations = false
            });
        }

        public int Capacity { get; }

        public int ByteCapacity { get; }

        public int PendingCount => (int)(Volatile.Read(ref _budget) >> 32);

        public int PendingBytes => (int)(Volatile.Read(ref _budget) & uint.MaxValue);

        public bool TryWrite(T item)
        {
            int size = _sizeOf(item);
            if (size < 0)
            {
                throw new InvalidOperationException("消息负载大小不得为负数。");
            }
            if (!TryReserve(size))
            {
                return false;
            }

            if (_channel.Writer.TryWrite(new Entry(item, size)))
            {
                return true;
            }

            Release(size);
            return false;
        }

        public ValueTask<bool> WaitToReadAsync(CancellationToken cancellationToken = default) =>
            _channel.Reader.WaitToReadAsync(cancellationToken);

        public bool TryRead(out T item)
        {
            if (_channel.Reader.TryRead(out Entry entry))
            {
                Release(entry.Size);
                item = entry.Item;
                return true;
            }

            item = default;
            return false;
        }

        public bool TryComplete(Exception error = null) => _channel.Writer.TryComplete(error);

        private bool TryReserve(int size)
        {
            while (true)
            {
                long current = Volatile.Read(ref _budget);
                int count = (int)(current >> 32);
                int bytes = (int)(current & uint.MaxValue);
                if (count >= Capacity || size > ByteCapacity - bytes)
                {
                    return false;
                }

                long next = ((long)(count + 1) << 32) | (uint)(bytes + size);
                if (Interlocked.CompareExchange(ref _budget, next, current) == current)
                {
                    return true;
                }
            }
        }

        private void Release(int size)
        {
            long remaining = Interlocked.Add(ref _budget, -CountUnit - size);
            if (remaining < 0)
            {
                throw new InvalidOperationException("有界消息队列预算发生下溢。");
            }
        }

        private readonly struct Entry
        {
            public Entry(T item, int size)
            {
                Item = item;
                Size = size;
            }

            public T Item { get; }

            public int Size { get; }
        }
    }
}
