namespace GameSvr.Simulation;

public readonly record struct ObserverRegistration(
    EntityId Observer,
    int MapId,
    int X,
    int Y,
    int ViewRange,
    SpatialLayer Layers,
    EntityId ExcludedEntity = default,
    uint ExcludedFactionMask = 0);

public enum VisibilityDeltaKind : byte
{
    Entered = 1,
    Left = 2,
    Changed = 3
}

public readonly record struct VisibilityDelta(VisibilityDeltaKind Kind, SpatialEntry Entry);

public readonly record struct VisibilityDeltaDrainResult(
    int WrittenCount,
    int RemainingCount,
    int DroppedCount,
    bool RequiresResync);

public readonly record struct VisibilitySnapshotResult(int MatchedCount, int WrittenCount)
{
    public bool Truncated => WrittenCount < MatchedCount;
}

/// <summary>
/// Single-writer, bounded observer grid. Structural changes only inspect cells intersecting the old/new
/// view rectangles. Unchanged ticks perform no scan and allocate nothing.
/// </summary>
public sealed class ObserverGrid
{
    private readonly UniformGridSpatialIndex _entities;
    private readonly UniformGridSpatialIndex _observers;
    private readonly ObserverState?[] _observerStates;
    private readonly SpatialEntry[] _entityScratch;
    private readonly SpatialEntry[] _observerScratch;
    private readonly uint[] _entityCandidateStamps;
    private readonly uint[] _observerCandidateStamps;
    private uint _entityCandidateStamp;
    private uint _observerCandidateStamp;
    private int _maxViewRange;

    public ObserverGrid(
        int maxEntityHandleIndex,
        int maxObserverHandleIndex,
        int maxPendingDeltasPerObserver = 256,
        int cellSize = UniformGridSpatialIndex.DefaultCellSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxEntityHandleIndex);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxObserverHandleIndex);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxPendingDeltasPerObserver);

        _entities = new UniformGridSpatialIndex(maxEntityHandleIndex, cellSize);
        _observers = new UniformGridSpatialIndex(maxObserverHandleIndex, cellSize);
        _observerStates = new ObserverState[maxObserverHandleIndex];
        _entityScratch = new SpatialEntry[maxEntityHandleIndex];
        _observerScratch = new SpatialEntry[maxObserverHandleIndex];
        _entityCandidateStamps = new uint[maxEntityHandleIndex];
        _observerCandidateStamps = new uint[maxObserverHandleIndex];
        MaxPendingDeltasPerObserver = maxPendingDeltasPerObserver;
    }

    public int EntityCount => _entities.Count;

    public int ObserverCount => _observers.Count;

    public int MaxPendingDeltasPerObserver { get; }

    public bool TryAddEntity(in SpatialEntry entry)
    {
        if (!IsEntityHandleInRange(entry.Entity) || !_entities.TryAdd(entry))
        {
            return false;
        }

        int count = QueryObserversNear(entry);
        for (int i = 0; i < count; i++)
        {
            SpatialEntry observer = _observerScratch[i];
            if (!TryGetObserverState(observer.Entity, out ObserverState state) ||
                !IsVisible(state.Registration, entry))
            {
                continue;
            }

            if (state.Visible.Add(entry.Entity))
            {
                state.Enqueue(VisibilityDeltaKind.Entered, entry);
            }
        }

        return true;
    }

    public bool TryUpdateEntity(
        EntityId entity,
        int mapId,
        int x,
        int y,
        SpatialLayer layer,
        uint factionMask = 0)
    {
        if (!_entities.TryGet(entity, out SpatialEntry previous) || layer == SpatialLayer.None)
        {
            return false;
        }

        SpatialEntry current = previous with
        {
            MapId = mapId,
            X = x,
            Y = y,
            Layer = layer,
            FactionMask = factionMask
        };

        BeginObserverCandidatePass();
        EvaluateEntityAgainstNearbyObservers(previous, previous, current);
        EvaluateEntityAgainstNearbyObservers(current, previous, current);
        return _entities.TryUpdate(entity, mapId, x, y, layer, factionMask);
    }

    public bool TryRemoveEntity(EntityId entity)
    {
        if (!_entities.TryGet(entity, out SpatialEntry previous))
        {
            return false;
        }

        int count = QueryObserversNear(previous);
        for (int i = 0; i < count; i++)
        {
            SpatialEntry observer = _observerScratch[i];
            if (!TryGetObserverState(observer.Entity, out ObserverState state) ||
                !state.Visible.Remove(previous.Entity))
            {
                continue;
            }

            state.Enqueue(VisibilityDeltaKind.Left, previous);
        }

        return _entities.TryRemove(entity);
    }

    /// <summary>
    /// Marks an entity whose non-spatial visibility semantics changed. Only observers that already
    /// geometrically contain the entity receive a Changed delta; no global entity scan is performed.
    /// </summary>
    public bool TryTouchEntity(EntityId entity)
    {
        if (!_entities.TryGet(entity, out SpatialEntry entry))
        {
            return false;
        }

        int count = QueryObserversNear(entry);
        for (int i = 0; i < count; i++)
        {
            SpatialEntry observer = _observerScratch[i];
            if (TryGetObserverState(observer.Entity, out ObserverState state) &&
                state.Visible.Contains(entity) &&
                IsVisible(state.Registration, entry))
            {
                state.Enqueue(VisibilityDeltaKind.Changed, entry);
            }
        }

        return true;
    }

    /// <summary>
    /// Marks an observer whose filtering semantics changed. The operation is bounded by the observer's
    /// current view rectangle and does not inspect unrelated map cells.
    /// </summary>
    public bool TryTouchObserver(EntityId observer)
    {
        if (!TryGetObserverState(observer, out ObserverState state))
        {
            return false;
        }

        int count = QueryEntitiesInSquare(state.Registration);
        for (int i = 0; i < count; i++)
        {
            SpatialEntry entry = _entityScratch[i];
            if (state.Visible.Contains(entry.Entity) && IsVisible(state.Registration, entry))
            {
                state.Enqueue(VisibilityDeltaKind.Changed, entry);
            }
        }

        return true;
    }

    public bool TryAddObserver(in ObserverRegistration registration)
    {
        if (!ValidateObserver(registration) ||
            _observerStates[registration.Observer.Index] != null)
        {
            return false;
        }

        if (!_observers.TryAdd(ToSpatialEntry(registration)))
        {
            return false;
        }

        var state = new ObserverState(registration, MaxPendingDeltasPerObserver);
        _observerStates[registration.Observer.Index] = state;
        _maxViewRange = Math.Max(_maxViewRange, registration.ViewRange);

        int count = QueryEntitiesInSquare(registration);
        for (int i = 0; i < count; i++)
        {
            SpatialEntry entry = _entityScratch[i];
            if (!IsVisible(registration, entry))
            {
                continue;
            }

            state.Visible.Add(entry.Entity);
            state.Enqueue(VisibilityDeltaKind.Entered, entry);
        }

        return true;
    }

    public bool TryUpdateObserver(in ObserverRegistration registration)
    {
        if (!TryGetObserverState(registration.Observer, out ObserverState state) ||
            !ValidateObserver(registration))
        {
            return false;
        }

        ObserverRegistration previous = state.Registration;
        if (previous == registration)
        {
            return true;
        }

        BeginEntityCandidatePass();
        EvaluateObserverAgainstNearbyEntities(state, previous, registration);
        EvaluateObserverAgainstNearbyEntities(state, registration, registration);

        state.Registration = registration;
        _maxViewRange = Math.Max(_maxViewRange, registration.ViewRange);
        return _observers.TryUpdate(
            registration.Observer,
            registration.MapId,
            registration.X,
            registration.Y,
            SpatialLayer.Player);
    }

    public bool TryRemoveObserver(EntityId observer)
    {
        if (!TryGetObserverState(observer, out ObserverState state))
        {
            return false;
        }

        state.Clear();
        _observerStates[observer.Index] = null;
        return _observers.TryRemove(observer);
    }

    public bool IsEntityReferenced(EntityId entity)
    {
        if (!IsEntityHandleInRange(entity))
        {
            return false;
        }

        for (int i = 0; i < _observerStates.Length; i++)
        {
            ObserverState? state = _observerStates[i];
            if (state != null && (state.Visible.Contains(entity) || state.HasPending(entity)))
            {
                return true;
            }
        }

        return false;
    }

    public bool TryGetEntity(EntityId entity, out SpatialEntry entry) => _entities.TryGet(entity, out entry);

    public SpatialQueryResult QueryEntities(in SpatialQuery query, Span<SpatialEntry> destination) =>
        _entities.Query(query, destination);

    public bool TryGetObserver(EntityId observer, out ObserverRegistration registration)
    {
        if (TryGetObserverState(observer, out ObserverState state))
        {
            registration = state.Registration;
            return true;
        }

        registration = default;
        return false;
    }

    public VisibilityDeltaDrainResult Drain(EntityId observer, Span<VisibilityDelta> destination)
    {
        if (!TryGetObserverState(observer, out ObserverState state))
        {
            return default;
        }

        int written = state.Drain(destination);
        return new VisibilityDeltaDrainResult(
            written,
            state.PendingCount,
            state.DroppedCount,
            state.RequiresResync);
    }

    public VisibilitySnapshotResult CopyVisible(EntityId observer, Span<SpatialEntry> destination)
    {
        if (!TryGetObserverState(observer, out ObserverState state))
        {
            return default;
        }

        int matched = 0;
        int written = 0;
        foreach (EntityId entity in state.Visible)
        {
            if (!_entities.TryGet(entity, out SpatialEntry entry))
            {
                continue;
            }

            matched++;
            if (written < destination.Length)
            {
                destination[written++] = entry;
            }
        }

        return new VisibilitySnapshotResult(matched, written);
    }

    public bool AcknowledgeResync(EntityId observer)
    {
        if (!TryGetObserverState(observer, out ObserverState state))
        {
            return false;
        }

        state.AcknowledgeResync();
        return true;
    }

    private void EvaluateEntityAgainstNearbyObservers(
        in SpatialEntry center,
        in SpatialEntry previous,
        in SpatialEntry current)
    {
        int count = QueryObserversNear(center);
        for (int i = 0; i < count; i++)
        {
            SpatialEntry observer = _observerScratch[i];
            if (IsObserverCandidateVisited(observer.Entity) ||
                !TryGetObserverState(observer.Entity, out ObserverState state))
            {
                continue;
            }

            bool wasVisible = state.Visible.Contains(previous.Entity);
            bool isVisible = IsVisible(state.Registration, current);
            ApplyVisibilityChange(state, wasVisible, isVisible, previous != current, previous, current);
        }
    }

    private void EvaluateObserverAgainstNearbyEntities(
        ObserverState state,
        in ObserverRegistration queryArea,
        in ObserverRegistration current)
    {
        int count = QueryEntitiesInSquare(queryArea);
        for (int i = 0; i < count; i++)
        {
            SpatialEntry entry = _entityScratch[i];
            if (IsEntityCandidateVisited(entry.Entity))
            {
                continue;
            }

            bool wasVisible = state.Visible.Contains(entry.Entity);
            bool isVisible = IsVisible(current, entry);
            ApplyVisibilityChange(state, wasVisible, isVisible, state.Registration != current, entry, entry);
        }
    }

    private static void ApplyVisibilityChange(
        ObserverState state,
        bool wasVisible,
        bool isVisible,
        bool changed,
        in SpatialEntry previous,
        in SpatialEntry current)
    {
        if (wasVisible == isVisible)
        {
            if (wasVisible && changed)
            {
                state.Enqueue(VisibilityDeltaKind.Changed, current);
            }

            return;
        }

        if (isVisible)
        {
            state.Visible.Add(current.Entity);
            state.Enqueue(VisibilityDeltaKind.Entered, current);
        }
        else
        {
            state.Visible.Remove(previous.Entity);
            state.Enqueue(VisibilityDeltaKind.Left, previous);
        }
    }

    private int QueryObserversNear(in SpatialEntry entity)
    {
        SpatialQueryResult result = _observers.Query(
            new SpatialQuery(
                entity.MapId,
                entity.X,
                entity.Y,
                GetSquareCoverRadius(_maxViewRange),
                SpatialLayer.Player),
            _observerScratch);
        return result.WrittenCount;
    }

    private int QueryEntitiesInSquare(in ObserverRegistration observer)
    {
        SpatialQueryResult result = _entities.Query(
            new SpatialQuery(
                observer.MapId,
                observer.X,
                observer.Y,
                GetSquareCoverRadius(observer.ViewRange),
                SpatialLayer.All),
            _entityScratch);
        return result.WrittenCount;
    }

    private static bool IsVisible(in ObserverRegistration observer, in SpatialEntry entry)
    {
        if (entry.MapId != observer.MapId ||
            entry.Entity == observer.ExcludedEntity ||
            (entry.Layer & observer.Layers) == 0 ||
            (observer.ExcludedFactionMask != 0 &&
             (entry.FactionMask & observer.ExcludedFactionMask) != 0))
        {
            return false;
        }

        return Math.Abs((long)entry.X - observer.X) <= observer.ViewRange &&
               Math.Abs((long)entry.Y - observer.Y) <= observer.ViewRange;
    }

    private bool ValidateObserver(in ObserverRegistration registration) =>
        registration.Observer.IsValid &&
        (uint)registration.Observer.Index < (uint)_observerStates.Length &&
        registration.ViewRange >= 0 &&
        registration.Layers != SpatialLayer.None;

    private bool IsEntityHandleInRange(EntityId entity) =>
        entity.IsValid && (uint)entity.Index < (uint)_entityScratch.Length;

    private bool TryGetObserverState(EntityId observer, out ObserverState state)
    {
        if (observer.IsValid &&
            (uint)observer.Index < (uint)_observerStates.Length &&
            _observerStates[observer.Index] is { } found &&
            found.Registration.Observer == observer)
        {
            state = found;
            return true;
        }

        state = null!;
        return false;
    }

    private void BeginEntityCandidatePass()
    {
        _entityCandidateStamp++;
        if (_entityCandidateStamp != 0)
        {
            return;
        }

        Array.Clear(_entityCandidateStamps);
        _entityCandidateStamp = 1;
    }

    private void BeginObserverCandidatePass()
    {
        _observerCandidateStamp++;
        if (_observerCandidateStamp != 0)
        {
            return;
        }

        Array.Clear(_observerCandidateStamps);
        _observerCandidateStamp = 1;
    }

    private bool IsEntityCandidateVisited(EntityId entity)
    {
        int index = entity.Index;
        if ((uint)index >= (uint)_entityCandidateStamps.Length ||
            _entityCandidateStamps[index] == _entityCandidateStamp)
        {
            return true;
        }

        _entityCandidateStamps[index] = _entityCandidateStamp;
        return false;
    }

    private bool IsObserverCandidateVisited(EntityId observer)
    {
        int index = observer.Index;
        if ((uint)index >= (uint)_observerCandidateStamps.Length ||
            _observerCandidateStamps[index] == _observerCandidateStamp)
        {
            return true;
        }

        _observerCandidateStamps[index] = _observerCandidateStamp;
        return false;
    }

    private static int GetSquareCoverRadius(int viewRange)
    {
        if (viewRange == 0)
        {
            return 0;
        }

        double diagonal = Math.Sqrt(2d * viewRange * (double)viewRange);
        return checked((int)Math.Ceiling(diagonal));
    }

    private static SpatialEntry ToSpatialEntry(in ObserverRegistration registration) =>
        new(
            registration.Observer,
            registration.Observer.Index,
            registration.MapId,
            registration.X,
            registration.Y,
            SpatialLayer.Player);

    private sealed class ObserverState
    {
        private readonly VisibilityDelta[] _pending;
        private readonly Dictionary<EntityId, int> _pendingIndices;

        public ObserverState(ObserverRegistration registration, int pendingCapacity)
        {
            Registration = registration;
            Visible = new HashSet<EntityId>();
            _pending = new VisibilityDelta[pendingCapacity];
            _pendingIndices = new Dictionary<EntityId, int>(pendingCapacity);
        }

        public ObserverRegistration Registration;

        public HashSet<EntityId> Visible { get; }

        public bool HasPending(EntityId entity) => _pendingIndices.ContainsKey(entity);

        public int PendingCount { get; private set; }

        public int DroppedCount { get; private set; }

        public bool RequiresResync { get; private set; }

        public void Enqueue(VisibilityDeltaKind kind, in SpatialEntry entry)
        {
            if (_pendingIndices.TryGetValue(entry.Entity, out int existingIndex))
            {
                VisibilityDeltaKind existingKind = _pending[existingIndex].Kind;
                if (existingKind == VisibilityDeltaKind.Entered)
                {
                    if (kind == VisibilityDeltaKind.Left)
                    {
                        RemovePendingAt(existingIndex);
                    }
                    else
                    {
                        _pending[existingIndex] = new VisibilityDelta(VisibilityDeltaKind.Entered, entry);
                    }
                }
                else if (existingKind == VisibilityDeltaKind.Left)
                {
                    _pending[existingIndex] = kind == VisibilityDeltaKind.Entered
                        ? new VisibilityDelta(VisibilityDeltaKind.Changed, entry)
                        : new VisibilityDelta(VisibilityDeltaKind.Left, entry);
                }
                else
                {
                    _pending[existingIndex] = kind == VisibilityDeltaKind.Left
                        ? new VisibilityDelta(VisibilityDeltaKind.Left, entry)
                        : new VisibilityDelta(VisibilityDeltaKind.Changed, entry);
                }

                return;
            }

            if (PendingCount >= _pending.Length)
            {
                DroppedCount++;
                RequiresResync = true;
                return;
            }

            _pending[PendingCount] = new VisibilityDelta(kind, entry);
            _pendingIndices.Add(entry.Entity, PendingCount);
            PendingCount++;
        }

        public int Drain(Span<VisibilityDelta> destination)
        {
            int written = Math.Min(destination.Length, PendingCount);
            for (int i = 0; i < written; i++)
            {
                VisibilityDelta delta = _pending[PendingCount - 1];
                PendingCount--;
                _pending[PendingCount] = default;
                _pendingIndices.Remove(delta.Entry.Entity);
                destination[i] = delta;
            }

            return written;
        }

        public void AcknowledgeResync()
        {
            Array.Clear(_pending, 0, PendingCount);
            _pendingIndices.Clear();
            PendingCount = 0;
            DroppedCount = 0;
            RequiresResync = false;
        }

        public void Clear()
        {
            Visible.Clear();
            AcknowledgeResync();
        }

        private void RemovePendingAt(int index)
        {
            int lastIndex = --PendingCount;
            VisibilityDelta removed = _pending[index];
            _pendingIndices.Remove(removed.Entry.Entity);
            if (index != lastIndex)
            {
                VisibilityDelta moved = _pending[lastIndex];
                _pending[index] = moved;
                _pendingIndices[moved.Entry.Entity] = index;
            }

            _pending[lastIndex] = default;
        }
    }
}
