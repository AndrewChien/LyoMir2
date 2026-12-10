namespace MirClient.Rendering.Vulkan;

public sealed class VulkanTextureCache<TKey> : IDisposable where TKey : notnull
{
    private readonly object _gate = new();
    private readonly Dictionary<TKey, LinkedListNode<Entry>> _map;
    private readonly LinkedList<Entry> _lru = new();
    private readonly List<VulkanTexture2D> _retired = new();
    private long _currentBytes;
    private long _hits;
    private long _misses;
    private int _frameDepth;

    public VulkanTextureCache(long budgetBytes, IEqualityComparer<TKey>? comparer = null)
    {
        if (budgetBytes < 0)
            throw new ArgumentOutOfRangeException(nameof(budgetBytes), "Budget must be non-negative.");

        BudgetBytes = budgetBytes;
        _map = new Dictionary<TKey, LinkedListNode<Entry>>(comparer);
    }

    public long BudgetBytes { get; private set; }

    public VulkanTextureCacheStats Stats
    {
        get
        {
            lock (_gate)
            {
                return new VulkanTextureCacheStats(
                    Count: _map.Count,
                    BudgetBytes: BudgetBytes,
                    CurrentBytes: _currentBytes,
                    Hits: _hits,
                    Misses: _misses);
            }
        }
    }

    public IDisposable BeginFrame()
    {
        lock (_gate)
        {
            if (_frameDepth == 0)
                DisposeRetiredLocked();
            _frameDepth++;
        }

        return new FrameScope(this);
    }

    public bool TryGet(TKey key, out VulkanTexture2D texture)
    {
        lock (_gate)
        {
            if (_map.TryGetValue(key, out LinkedListNode<Entry>? node))
            {
                _hits++;
                texture = node.Value.Texture;
                TouchLocked(node);
                return true;
            }

            _misses++;
            texture = null!;
            return false;
        }
    }

    public VulkanTexture2D GetOrCreate(TKey key, Func<VulkanTexture2D> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        if (TryGet(key, out VulkanTexture2D cached))
            return cached;

        VulkanTexture2D created = factory();
        try
        {
            lock (_gate)
            {
                if (_map.TryGetValue(key, out LinkedListNode<Entry>? existing))
                {
                    TouchLocked(existing);
                    created.Dispose();
                    return existing.Value.Texture;
                }

                AddLocked(key, created, trim: _frameDepth == 0);
                return created;
            }
        }
        catch
        {
            created.Dispose();
            throw;
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            foreach (Entry entry in _lru)
            {
                _retired.Add(entry.Texture);
            }

            _map.Clear();
            _lru.Clear();
            _currentBytes = 0;
            if (_frameDepth == 0)
                DisposeRetiredLocked();
        }
    }

    public void Dispose() => Clear();

    public void SetBudget(long budgetBytes)
    {
        if (budgetBytes < 0)
            throw new ArgumentOutOfRangeException(nameof(budgetBytes), "Budget must be non-negative.");

        lock (_gate)
        {
            BudgetBytes = budgetBytes;
            if (_frameDepth == 0)
                TrimLocked();
        }
    }

    private void EndFrame()
    {
        lock (_gate)
        {
            if (_frameDepth <= 0)
                throw new InvalidOperationException("EndFrame without BeginFrame.");

            _frameDepth--;
            if (_frameDepth == 0)
                TrimLocked();
        }
    }

    private void AddLocked(TKey key, VulkanTexture2D texture, bool trim)
    {
        long bytes = EstimateBytes(texture);
        var node = new LinkedListNode<Entry>(new Entry(key, texture, bytes));
        _lru.AddFirst(node);
        _map.Add(key, node);
        _currentBytes = checked(_currentBytes + bytes);

        if (trim)
            TrimLocked();
    }

    private void TouchLocked(LinkedListNode<Entry> node)
    {
        if (node.List != _lru)
            return;

        if (node != _lru.First)
        {
            _lru.Remove(node);
            _lru.AddFirst(node);
        }
    }

    private void TrimLocked()
    {
        long budget = BudgetBytes;
        if (budget <= 0)
        {
            while (_lru.Last is { } last)
                EvictNodeLocked(last);

            return;
        }

        while (_currentBytes > budget && _lru.Last is { } node)
        {
            EvictNodeLocked(node);
        }
    }

    private void EvictNodeLocked(LinkedListNode<Entry> node)
    {
        _lru.Remove(node);
        _map.Remove(node.Value.Key);
        _currentBytes = checked(_currentBytes - node.Value.Bytes);
        _retired.Add(node.Value.Texture);
    }

    private static long EstimateBytes(VulkanTexture2D texture) => checked((long)texture.Width * texture.Height * 4);

    private void DisposeRetiredLocked()
    {
        if (_retired.Count == 0)
            return;

        foreach (VulkanTexture2D texture in _retired)
        {
            texture.Dispose();
        }

        _retired.Clear();
    }

    private readonly struct Entry(TKey key, VulkanTexture2D texture, long bytes)
    {
        public TKey Key { get; } = key;
        public VulkanTexture2D Texture { get; } = texture;
        public long Bytes { get; } = bytes;
    }

    public readonly record struct VulkanTextureCacheStats(int Count, long BudgetBytes, long CurrentBytes, long Hits, long Misses);

    private readonly struct FrameScope(VulkanTextureCache<TKey> cache) : IDisposable
    {
        public void Dispose() => cache.EndFrame();
    }
}

