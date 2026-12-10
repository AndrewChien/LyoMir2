namespace GameSvr.Simulation;

public readonly record struct PathNavigationSnapshot(
    int MapId,
    long MapVersion,
    int Width,
    int Height,
    ReadOnlyMemory<byte> Walkability)
{
    public bool IsValid => MapId > 0 && MapVersion > 0 && Width > 0 && Height > 0 &&
                           Walkability.Length == checked(Width * Height);
}

public readonly record struct PathfindingRequest(
    EntityId Entity,
    uint RequestId,
    PathNavigationSnapshot Navigation,
    int StartX,
    int StartY,
    int TargetX,
    int TargetY);

public readonly record struct PathfindingResult(
    EntityId Entity,
    uint RequestId,
    int MapId,
    long MapVersion,
    int StartX,
    int StartY,
    int TargetX,
    int TargetY,
    bool Found,
    byte Direction,
    bool FromCache);

public readonly record struct BoundedPathfindingMetrics(
    long RequestsAccepted,
    long RequestsRejected,
    long BatchesProcessed,
    long Searches,
    long CacheHits,
    long PathsFound,
    long PathsNotFound,
    long ResultsDropped,
    long NodesExpanded);

/// <summary>
/// A single shared bounded path worker. Requests/results, per-batch work and cache storage all have hard caps.
/// Navigation snapshots are immutable and may safely be read away from the map single-writer thread.
/// </summary>
public sealed class BoundedPathfindingService : IDisposable
{
    private static readonly int[] DeltaX = { 0, 1, 1, 1, 0, -1, -1, -1 };
    private static readonly int[] DeltaY = { -1, -1, 0, 1, 1, 1, 0, -1 };
    private static readonly int[] StepCost = { 10, 14, 10, 14, 10, 14, 10, 14 };

    private readonly object _queueSync = new();
    private int _processActive;
    private readonly PathfindingRequest[] _requests;
    private readonly PathfindingResult[] _results;
    private readonly PathfindingRequest[] _batch;
    private readonly CacheEntry[] _cache;
    private readonly int _cacheMask;
    private readonly int _maxExpandedNodes;
    private readonly SemaphoreSlim _signal = new(0);
    private readonly CancellationTokenSource _stop = new();
    private readonly Task? _worker;
    private int _requestHead;
    private int _requestTail;
    private int _requestCount;
    private int _resultHead;
    private int _resultTail;
    private int _resultCount;
    private int[] _gScore = Array.Empty<int>();
    private int[] _parent = Array.Empty<int>();
    private int[] _fScore = Array.Empty<int>();
    private int[] _seenStamp = Array.Empty<int>();
    private int[] _closedStamp = Array.Empty<int>();
    private int[] _heapPosition = Array.Empty<int>();
    private int[] _heap = Array.Empty<int>();
    private int _heapCount;
    private int _searchStamp;
    private bool _disposed;
    private long _requestsAccepted;
    private long _requestsRejected;
    private long _batchesProcessed;
    private long _searches;
    private long _cacheHits;
    private long _pathsFound;
    private long _pathsNotFound;
    private long _resultsDropped;
    private long _nodesExpanded;

    public BoundedPathfindingService(
        int requestCapacity,
        int resultCapacity,
        int batchSize,
        int cacheCapacity,
        int maxExpandedNodes,
        bool startWorker = true)
    {
        if (requestCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(requestCapacity));
        if (resultCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(resultCapacity));
        if (batchSize <= 0 || batchSize > requestCapacity) throw new ArgumentOutOfRangeException(nameof(batchSize));
        if (cacheCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(cacheCapacity));
        if (maxExpandedNodes <= 0) throw new ArgumentOutOfRangeException(nameof(maxExpandedNodes));

        _requests = new PathfindingRequest[requestCapacity];
        _results = new PathfindingResult[resultCapacity];
        _batch = new PathfindingRequest[batchSize];
        int normalizedCacheCapacity = RoundUpPowerOfTwo(cacheCapacity);
        _cache = new CacheEntry[normalizedCacheCapacity];
        _cacheMask = normalizedCacheCapacity - 1;
        _maxExpandedNodes = maxExpandedNodes;
        _heap = new int[maxExpandedNodes];
        if (startWorker)
        {
            _worker = Task.Run(WorkerLoopAsync);
        }
    }

    public int RequestCapacity => _requests.Length;
    public int ResultCapacity => _results.Length;
    public int BatchSize => _batch.Length;

    public int PendingRequestCount
    {
        get
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_queueSync, 66, "GameSvr.Simulation/BoundedPathfindingService.cs :: _queueSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return _requestCount;
                }
            }
        }
    }

    public int PendingResultCount
    {
        get
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_queueSync, 66, "GameSvr.Simulation/BoundedPathfindingService.cs :: _queueSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return _resultCount;
                }
            }
        }
    }

    public BoundedPathfindingMetrics Metrics => new(
        Interlocked.Read(ref _requestsAccepted),
        Interlocked.Read(ref _requestsRejected),
        Interlocked.Read(ref _batchesProcessed),
        Interlocked.Read(ref _searches),
        Interlocked.Read(ref _cacheHits),
        Interlocked.Read(ref _pathsFound),
        Interlocked.Read(ref _pathsNotFound),
        Interlocked.Read(ref _resultsDropped),
        Interlocked.Read(ref _nodesExpanded));

    public bool TryEnqueue(in PathfindingRequest request)
    {
        if (_disposed || request.RequestId == 0 || !request.Entity.IsValid || !request.Navigation.IsValid)
        {
            Interlocked.Increment(ref _requestsRejected);
            return false;
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_queueSync, 66, "GameSvr.Simulation/BoundedPathfindingService.cs :: _queueSync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_disposed || _requestCount == _requests.Length)
                {
                    Interlocked.Increment(ref _requestsRejected);
                    return false;
                }

                _requests[_requestTail] = request;
                _requestTail = (_requestTail + 1) % _requests.Length;
                _requestCount++;
                Interlocked.Increment(ref _requestsAccepted);
            }
        }

        _signal.Release();
        return true;
    }

    public bool TryDequeueResult(out PathfindingResult result)
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_queueSync, 66, "GameSvr.Simulation/BoundedPathfindingService.cs :: _queueSync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_resultCount == 0)
                {
                    result = default;
                    return false;
                }

                result = _results[_resultHead];
                _results[_resultHead] = default;
                _resultHead = (_resultHead + 1) % _results.Length;
                _resultCount--;
                return true;
            }
        }
    }

    public int ProcessBatchForTests()
    {
        if (_worker != null)
        {
            throw new InvalidOperationException("The background path worker owns batch state; direct test execution is not allowed.");
        }

        return ProcessBatch();
    }

    public void Dispose()
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_queueSync, 66, "GameSvr.Simulation/BoundedPathfindingService.cs :: _queueSync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_disposed) return;
                _disposed = true;
                _requestCount = 0;
                _resultCount = 0;
            }
        }

        _stop.Cancel();
        _signal.Release();
        if (_worker != null)
        {
            try { _worker.GetAwaiter().GetResult(); }
            catch (OperationCanceledException) { }
        }
        _signal.Dispose();
        _stop.Dispose();
    }

    private async Task WorkerLoopAsync()
    {
        while (true)
        {
            await _signal.WaitAsync(_stop.Token).ConfigureAwait(false);
            if (_stop.IsCancellationRequested) return;
            while (ProcessBatch() > 0)
            {
                if (_stop.IsCancellationRequested) return;
            }
        }
    }

    private int ProcessBatch()
    {
        if (Interlocked.CompareExchange(ref _processActive, 1, 0) != 0)
        {
            throw new InvalidOperationException("Path batch state must have exactly one active worker.");
        }

        try
        {
            int count;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_queueSync, 66, "GameSvr.Simulation/BoundedPathfindingService.cs :: _queueSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    count = Math.Min(_requestCount, _batch.Length);
                    for (int i = 0; i < count; i++)
                    {
                        _batch[i] = _requests[_requestHead];
                        _requests[_requestHead] = default;
                        _requestHead = (_requestHead + 1) % _requests.Length;
                    }
                    _requestCount -= count;
                }
            }

            if (count == 0) return 0;
            Interlocked.Increment(ref _batchesProcessed);
            for (int i = 0; i < count; i++)
            {
                PathfindingRequest request = _batch[i];
                _batch[i] = default;
                bool fromCache = TryReadCache(request, out bool found, out byte direction);
                if (fromCache)
                {
                    Interlocked.Increment(ref _cacheHits);
                }
                else
                {
                    Interlocked.Increment(ref _searches);
                    found = TryFindDirection(request, out direction, out int expanded);
                    Interlocked.Add(ref _nodesExpanded, expanded);
                    WriteCache(request, found, direction);
                }

                if (found) Interlocked.Increment(ref _pathsFound);
                else Interlocked.Increment(ref _pathsNotFound);

                var result = new PathfindingResult(
                    request.Entity,
                    request.RequestId,
                    request.Navigation.MapId,
                    request.Navigation.MapVersion,
                    request.StartX,
                    request.StartY,
                    request.TargetX,
                    request.TargetY,
                    found,
                    direction,
                    fromCache);
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_queueSync, 66, "GameSvr.Simulation/BoundedPathfindingService.cs :: _queueSync"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        if (_resultCount == _results.Length)
                        {
                            Interlocked.Increment(ref _resultsDropped);
                        }
                        else
                        {
                            _results[_resultTail] = result;
                            _resultTail = (_resultTail + 1) % _results.Length;
                            _resultCount++;
                        }
                    }
                }
            }
            return count;
        }
        finally
        {
            Volatile.Write(ref _processActive, 0);
        }
    }

    private bool TryFindDirection(in PathfindingRequest request, out byte direction, out int expanded)
    {
        direction = 0;
        expanded = 0;
        PathNavigationSnapshot map = request.Navigation;
        if ((uint)request.StartX >= (uint)map.Width || (uint)request.StartY >= (uint)map.Height ||
            (uint)request.TargetX >= (uint)map.Width || (uint)request.TargetY >= (uint)map.Height)
        {
            return false;
        }

        int start = request.StartX * map.Height + request.StartY;
        int target = request.TargetX * map.Height + request.TargetY;
        if (start == target) return false;
        ReadOnlySpan<byte> walkability = map.Walkability.Span;
        if (walkability[target] == 0) return false;

        EnsureSearchStorage(walkability.Length);
        int stamp = NextSearchStamp();
        _heapCount = 0;
        _seenStamp[start] = stamp;
        _closedStamp[start] = 0;
        _gScore[start] = 0;
        _fScore[start] = Heuristic(request.StartX, request.StartY, request.TargetX, request.TargetY);
        _parent[start] = -1;
        _heapPosition[start] = -1;
        PushHeap(start, Heuristic(request.StartX, request.StartY, request.TargetX, request.TargetY));
        int discovered = 1;

        while (_heapCount > 0 && expanded < _maxExpandedNodes)
        {
            int current = PopHeap(request.TargetX, request.TargetY, map.Height);
            if (_closedStamp[current] == stamp) continue;
            _closedStamp[current] = stamp;
            expanded++;
            if (current == target)
            {
                int next = target;
                while (_parent[next] != start)
                {
                    next = _parent[next];
                    if (next < 0) return false;
                }

                int nextX = next / map.Height;
                int nextY = next % map.Height;
                direction = DirectionFromDelta(nextX - request.StartX, nextY - request.StartY);
                return true;
            }

            int currentX = current / map.Height;
            int currentY = current % map.Height;
            for (byte candidateDirection = 0; candidateDirection < 8; candidateDirection++)
            {
                int nextX = currentX + DeltaX[candidateDirection];
                int nextY = currentY + DeltaY[candidateDirection];
                if ((uint)nextX >= (uint)map.Width || (uint)nextY >= (uint)map.Height) continue;
                int next = nextX * map.Height + nextY;
                if (next != target && walkability[next] == 0) continue;
                if (_closedStamp[next] == stamp) continue;

                int tentative = _gScore[current] + StepCost[candidateDirection];
                if (_seenStamp[next] != stamp)
                {
                    if (discovered == _maxExpandedNodes) continue;
                    discovered++;
                    _seenStamp[next] = stamp;
                    _closedStamp[next] = 0;
                    _gScore[next] = tentative;
                    _fScore[next] = tentative + Heuristic(nextX, nextY, request.TargetX, request.TargetY);
                    _parent[next] = current;
                    _heapPosition[next] = -1;
                    PushHeap(next, tentative + Heuristic(nextX, nextY, request.TargetX, request.TargetY));
                }
                else if (tentative < _gScore[next])
                {
                    _gScore[next] = tentative;
                    _fScore[next] = tentative + Heuristic(nextX, nextY, request.TargetX, request.TargetY);
                    _parent[next] = current;
                    int position = _heapPosition[next];
                    if (position >= 0) SiftUp(position, request.TargetX, request.TargetY, map.Height);
                }
            }
        }
        return false;
    }

    private void EnsureSearchStorage(int cellCount)
    {
        if (_gScore.Length >= cellCount) return;
        _gScore = new int[cellCount];
        _parent = new int[cellCount];
        _fScore = new int[cellCount];
        _seenStamp = new int[cellCount];
        _closedStamp = new int[cellCount];
        _heapPosition = new int[cellCount];
        _searchStamp = 0;
    }

    private int NextSearchStamp()
    {
        if (_searchStamp == int.MaxValue)
        {
            Array.Clear(_seenStamp);
            Array.Clear(_closedStamp);
            _searchStamp = 1;
        }
        else
        {
            _searchStamp++;
            if (_searchStamp == 0) _searchStamp = 1;
        }
        return _searchStamp;
    }

    private void PushHeap(int node, int priority)
    {
        int position = _heapCount++;
        _heap[position] = node;
        _heapPosition[node] = position;
        SiftUpByPriority(position, priority);
    }

    private int PopHeap(int targetX, int targetY, int height)
    {
        int root = _heap[0];
        _heapPosition[root] = -1;
        _heapCount--;
        if (_heapCount > 0)
        {
            int tail = _heap[_heapCount];
            _heap[0] = tail;
            _heapPosition[tail] = 0;
            SiftDown(0, targetX, targetY, height);
        }
        return root;
    }

    private void SiftUp(int position, int targetX, int targetY, int height)
    {
        int node = _heap[position];
        int x = node / height;
        int y = node % height;
        SiftUpByPriority(position, _gScore[node] + Heuristic(x, y, targetX, targetY));
    }

    private void SiftUpByPriority(int position, int priority)
    {
        int node = _heap[position];
        while (position > 0)
        {
            int parentPosition = (position - 1) >> 1;
            int parentNode = _heap[parentPosition];
            if (GetPriority(parentNode) <= priority) break;
            _heap[position] = parentNode;
            _heapPosition[parentNode] = position;
            position = parentPosition;
        }
        _heap[position] = node;
        _heapPosition[node] = position;
    }

    private void SiftDown(int position, int targetX, int targetY, int height)
    {
        int node = _heap[position];
        int nodePriority = Priority(node, targetX, targetY, height);
        while (true)
        {
            int left = (position << 1) + 1;
            if (left >= _heapCount) break;
            int right = left + 1;
            int best = left;
            int bestPriority = Priority(_heap[left], targetX, targetY, height);
            if (right < _heapCount)
            {
                int rightPriority = Priority(_heap[right], targetX, targetY, height);
                if (rightPriority < bestPriority)
                {
                    best = right;
                    bestPriority = rightPriority;
                }
            }
            if (bestPriority >= nodePriority) break;
            int child = _heap[best];
            _heap[position] = child;
            _heapPosition[child] = position;
            position = best;
        }
        _heap[position] = node;
        _heapPosition[node] = position;
    }

    private int GetPriority(int node) => _fScore[node];

    private int Priority(int node, int targetX, int targetY, int height)
    {
        int x = node / height;
        int y = node % height;
        return _gScore[node] + Heuristic(x, y, targetX, targetY);
    }

    private static int Heuristic(int x, int y, int targetX, int targetY)
    {
        int dx = Math.Abs(targetX - x);
        int dy = Math.Abs(targetY - y);
        int diagonal = Math.Min(dx, dy);
        return diagonal * 14 + (Math.Max(dx, dy) - diagonal) * 10;
    }

    private static byte DirectionFromDelta(int dx, int dy)
    {
        for (byte direction = 0; direction < 8; direction++)
        {
            if (DeltaX[direction] == dx && DeltaY[direction] == dy) return direction;
        }
        return 0;
    }

    private bool TryReadCache(in PathfindingRequest request, out bool found, out byte direction)
    {
        int slot = CacheSlot(request);
        ref CacheEntry entry = ref _cache[slot];
        if (entry.Occupied && entry.MapId == request.Navigation.MapId && entry.MapVersion == request.Navigation.MapVersion &&
            entry.StartX == request.StartX && entry.StartY == request.StartY &&
            entry.TargetX == request.TargetX && entry.TargetY == request.TargetY)
        {
            found = entry.Found;
            direction = entry.Direction;
            return true;
        }
        found = false;
        direction = 0;
        return false;
    }

    private void WriteCache(in PathfindingRequest request, bool found, byte direction)
    {
        _cache[CacheSlot(request)] = new CacheEntry(
            true,
            request.Navigation.MapId,
            request.Navigation.MapVersion,
            request.StartX,
            request.StartY,
            request.TargetX,
            request.TargetY,
            found,
            direction);
    }

    private int CacheSlot(in PathfindingRequest request)
    {
        var hash = new HashCode();
        hash.Add(request.Navigation.MapId);
        hash.Add(request.Navigation.MapVersion);
        hash.Add(request.StartX);
        hash.Add(request.StartY);
        hash.Add(request.TargetX);
        hash.Add(request.TargetY);
        return hash.ToHashCode() & _cacheMask;
    }

    private static int RoundUpPowerOfTwo(int value)
    {
        if (value >= 1 << 30) return 1 << 30;
        int result = 1;
        while (result < value) result <<= 1;
        return result;
    }

    private readonly record struct CacheEntry(
        bool Occupied,
        int MapId,
        long MapVersion,
        int StartX,
        int StartY,
        int TargetX,
        int TargetY,
        bool Found,
        byte Direction);
}
