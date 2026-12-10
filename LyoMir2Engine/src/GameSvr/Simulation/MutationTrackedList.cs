using System.Collections;

namespace GameSvr
{
    internal sealed class MutationTrackedList<T> : IList<T>
    {
        private readonly List<T> _items;
        private int _version;

        public MutationTrackedList()
        {
            _items = new List<T>();
        }

        public MutationTrackedList(int capacity)
        {
            _items = new List<T>(capacity);
        }

        public int Version => Volatile.Read(ref _version);

        public T this[int index]
        {
            get => _items[index];
            set
            {
                _items[index] = value;
                Interlocked.Increment(ref _version);
            }
        }

        public int Count => _items.Count;

        public bool IsReadOnly => false;

        public void Add(T item)
        {
            _items.Add(item);
            Interlocked.Increment(ref _version);
        }

        public void Clear()
        {
            _items.Clear();
            Interlocked.Increment(ref _version);
        }

        public bool Contains(T item) => _items.Contains(item);

        public void CopyTo(T[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

        public IEnumerator<T> GetEnumerator() => _items.GetEnumerator();

        public int IndexOf(T item) => _items.IndexOf(item);

        public void Insert(int index, T item)
        {
            _items.Insert(index, item);
            Interlocked.Increment(ref _version);
        }

        public bool Remove(T item)
        {
            if (!_items.Remove(item))
            {
                return false;
            }

            Interlocked.Increment(ref _version);
            return true;
        }

        public void RemoveAt(int index)
        {
            _items.RemoveAt(index);
            Interlocked.Increment(ref _version);
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
