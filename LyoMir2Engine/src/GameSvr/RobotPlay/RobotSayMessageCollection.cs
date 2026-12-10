namespace GameSvr
{
    internal sealed class RobotSayMessageCollection : IList<string>
    {
        private readonly List<string> _items = new List<string>();
        private string[] _snapshot = Array.Empty<string>();

        internal string[] Snapshot => Volatile.Read(ref _snapshot);

        public int Count => _items.Count;

        public bool IsReadOnly => false;

        public string this[int index]
        {
            get => _items[index];
            set
            {
                _items[index] = value;
                PublishSnapshot();
            }
        }

        public void Add(string item)
        {
            _items.Add(item);
            PublishSnapshot();
        }

        public void Clear()
        {
            if (_items.Count == 0)
            {
                return;
            }

            _items.Clear();
            Volatile.Write(ref _snapshot, Array.Empty<string>());
        }

        public bool Contains(string item) => _items.Contains(item);

        public void CopyTo(string[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

        public IEnumerator<string> GetEnumerator() => _items.GetEnumerator();

        public int IndexOf(string item) => _items.IndexOf(item);

        public void Insert(int index, string item)
        {
            _items.Insert(index, item);
            PublishSnapshot();
        }

        public bool Remove(string item)
        {
            if (!_items.Remove(item))
            {
                return false;
            }

            PublishSnapshot();
            return true;
        }

        public void RemoveAt(int index)
        {
            _items.RemoveAt(index);
            PublishSnapshot();
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

        internal void ReplaceWith(IList<string> source)
        {
            if (ReferenceEquals(source, this))
            {
                return;
            }

            _items.Clear();
            if (source != null)
            {
                if (_items.Capacity < source.Count)
                {
                    _items.Capacity = source.Count;
                }

                for (var index = 0; index < source.Count; index++)
                {
                    _items.Add(source[index]);
                }
            }

            PublishSnapshot();
        }

        private void PublishSnapshot()
        {
            if (_items.Count == 0)
            {
                Volatile.Write(ref _snapshot, Array.Empty<string>());
                return;
            }

            var snapshot = new string[_items.Count];
            _items.CopyTo(snapshot);
            Volatile.Write(ref _snapshot, snapshot);
        }
    }
}
