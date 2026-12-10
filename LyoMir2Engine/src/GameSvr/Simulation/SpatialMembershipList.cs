using System.Collections;

namespace GameSvr;

internal interface ISpatialActorMembership
{
    bool Contains(TBaseObject actor);
    bool TryGetOrder(TBaseObject actor, out int order);
}

internal sealed class SpatialMembershipList<TActor> : IList<TActor>, ISpatialActorMembership
    where TActor : TBaseObject
{
    private readonly List<TActor> _items = new();
    private readonly HashSet<TActor> _members = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<TActor, int> _orders = new(ReferenceEqualityComparer.Instance);

    public TActor this[int index]
    {
        get => _items[index];
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            TActor previous = _items[index];
            _items[index] = value;
            if (!_items.Contains(previous))
            {
                _members.Remove(previous);
                _orders.Remove(previous);
            }
            _members.Add(value);
            Reindex(index);
        }
    }

    public int Count => _items.Count;

    public bool IsReadOnly => false;

    public void Add(TActor item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _items.Add(item);
        _members.Add(item);
        _orders[item] = _items.Count - 1;
    }

    public void Clear()
    {
        _items.Clear();
        _members.Clear();
        _orders.Clear();
    }

    public bool Contains(TActor item) => _items.Contains(item);

    bool ISpatialActorMembership.Contains(TBaseObject actor) =>
        actor is TActor typed && _members.Contains(typed);

    bool ISpatialActorMembership.TryGetOrder(TBaseObject actor, out int order)
    {
        if (actor is TActor typed) return _orders.TryGetValue(typed, out order);
        order = -1;
        return false;
    }

    public void CopyTo(TActor[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

    public IEnumerator<TActor> GetEnumerator() => _items.GetEnumerator();

    public int IndexOf(TActor item) => _items.IndexOf(item);

    public void Insert(int index, TActor item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _items.Insert(index, item);
        _members.Add(item);
        Reindex(index);
    }

    public bool Remove(TActor item)
    {
        int index = _items.IndexOf(item);
        if (index < 0) return false;
        _items.RemoveAt(index);
        if (!_items.Contains(item))
        {
            _members.Remove(item);
            _orders.Remove(item);
        }
        Reindex(index);
        return true;
    }

    public void RemoveAt(int index)
    {
        TActor item = _items[index];
        _items.RemoveAt(index);
        if (!_items.Contains(item))
        {
            _members.Remove(item);
            _orders.Remove(item);
        }
        Reindex(index);
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private void Reindex(int start)
    {
        for (int index = start; index < _items.Count; index++) _orders[_items[index]] = index;
    }
}
