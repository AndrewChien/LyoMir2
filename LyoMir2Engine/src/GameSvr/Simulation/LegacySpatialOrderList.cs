using System.Collections;

namespace GameSvr;

internal sealed class LegacySpatialOrderList<T> : IList<T>
{
    private readonly List<T> _items = new();
    private readonly Action<T, int> _setOrder;

    public LegacySpatialOrderList(Action<T, int> setOrder)
    {
        _setOrder = setOrder ?? throw new ArgumentNullException(nameof(setOrder));
    }

    public T this[int index]
    {
        get => _items[index];
        set
        {
            _setOrder(_items[index], -1);
            _items[index] = value;
            Reindex(index);
        }
    }

    public int Count => _items.Count;

    public bool IsReadOnly => false;

    public void Add(T item)
    {
        _items.Add(item);
        _setOrder(item, _items.Count - 1);
    }

    public void Clear()
    {
        for (int index = 0; index < _items.Count; index++) _setOrder(_items[index], -1);
        _items.Clear();
    }

    public bool Contains(T item) => _items.Contains(item);

    public void CopyTo(T[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

    public IEnumerator<T> GetEnumerator() => _items.GetEnumerator();

    public int IndexOf(T item) => _items.IndexOf(item);

    public void Insert(int index, T item)
    {
        _items.Insert(index, item);
        Reindex(index);
    }

    public bool Remove(T item)
    {
        int index = _items.IndexOf(item);
        if (index < 0) return false;
        _setOrder(_items[index], -1);
        _items.RemoveAt(index);
        Reindex(index);
        return true;
    }

    public void RemoveAt(int index)
    {
        _setOrder(_items[index], -1);
        _items.RemoveAt(index);
        Reindex(index);
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private void Reindex(int start)
    {
        for (int index = start; index < _items.Count; index++) _setOrder(_items[index], index);
    }
}

internal static class LegacySpatialOrder
{
    internal static readonly Action<MonGenInfo, int> SetSpawn =
        static (spawn, order) => spawn.SpatialLegacyOrder = order;

    internal static readonly Action<TBaseObject, int> SetCertificate =
        static (actor, order) => actor.SpatialLegacyOrder = order;
}
