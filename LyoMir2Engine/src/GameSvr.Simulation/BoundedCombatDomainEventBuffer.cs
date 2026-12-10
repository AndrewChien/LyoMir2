namespace GameSvr.Simulation;

public enum CombatDomainEventKind : byte
{
    Death = 0
}

public enum CombatDomainEventStage : byte
{
    DeathState = 0,
    OwnedSlaveScript = 1,
    DeathFinalize = 2,
    DeathScript = 3,
    KillProgressionQuestAndNotice = 4,
    PlayerConsequences = 5,
    Drop = 6,
    WorldAndNetwork = 7
}

public readonly record struct CombatDomainEvent(
    EntityId Target,
    EntityId Source,
    uint Sequence,
    CombatDomainEventKind Kind,
    int Data0,
    int Data1,
    uint Flags);

public interface ICombatDomainEventConsumer
{
    bool TryBegin(in CombatDomainEvent combatEvent);
    bool ProcessStage(in CombatDomainEvent combatEvent, CombatDomainEventStage stage);
    void End(in CombatDomainEvent combatEvent, bool completed);
}

public readonly record struct CombatDomainEventDrainResult(
    int Processed,
    int Rejected,
    bool BudgetExhausted);

public readonly record struct BoundedCombatDomainEventMetrics(
    long Accepted,
    long CapacityRejected,
    long Processed,
    long ConsumerRejected,
    long StageAborted,
    long BudgetExhaustions);

/// <summary>
/// Single-writer, fixed-capacity combat domain event buffer. Events carry generation-safe handles only
/// and are consumed through a fixed stage chain. A complete event is the smallest drain budget unit,
/// so budget exhaustion can never leave one death half-consumed.
/// </summary>
public sealed class BoundedCombatDomainEventBuffer
{
    public const int StageCount = (int)CombatDomainEventStage.WorldAndNetwork + 1;

    private readonly CombatDomainEvent[] _events;
    private int _head;
    private int _tail;
    private int _pendingCount;
    private int _activeCount;
    private long _accepted;
    private long _capacityRejected;
    private long _processed;
    private long _consumerRejected;
    private long _stageAborted;
    private long _budgetExhaustions;

    public BoundedCombatDomainEventBuffer(int capacity)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        _events = new CombatDomainEvent[capacity];
    }

    public int Capacity => _events.Length;
    public int PendingCount => _pendingCount;
    public int ActiveCount => _activeCount;
    public int ReservedCount => _pendingCount + _activeCount;

    public BoundedCombatDomainEventMetrics Metrics => new(
        Interlocked.Read(ref _accepted),
        Interlocked.Read(ref _capacityRejected),
        Interlocked.Read(ref _processed),
        Interlocked.Read(ref _consumerRejected),
        Interlocked.Read(ref _stageAborted),
        Interlocked.Read(ref _budgetExhaustions));

    public bool TryEnqueue(in CombatDomainEvent combatEvent)
    {
        if (combatEvent.Kind != CombatDomainEventKind.Death || ReservedCount >= _events.Length)
        {
            Interlocked.Increment(ref _capacityRejected);
            return false;
        }

        _events[_tail] = combatEvent;
        _tail++;
        if (_tail == _events.Length) _tail = 0;
        _pendingCount++;
        Interlocked.Increment(ref _accepted);
        return true;
    }

    public CombatDomainEventDrainResult Drain(ICombatDomainEventConsumer consumer, int maxEvents)
    {
        ArgumentNullException.ThrowIfNull(consumer);
        if (maxEvents <= 0) throw new ArgumentOutOfRangeException(nameof(maxEvents));

        int processed = 0;
        int rejected = 0;
        while (processed + rejected < maxEvents && TryTake(out CombatDomainEvent combatEvent))
        {
            bool began = false;
            bool completed = false;
            try
            {
                began = consumer.TryBegin(combatEvent);
                if (!began)
                {
                    rejected++;
                    Interlocked.Increment(ref _consumerRejected);
                    continue;
                }

                completed = true;
                for (int i = 0; i < StageCount; i++)
                {
                    if (!consumer.ProcessStage(combatEvent, (CombatDomainEventStage)i))
                    {
                        completed = false;
                        Interlocked.Increment(ref _stageAborted);
                        break;
                    }
                }
                processed++;
                Interlocked.Increment(ref _processed);
            }
            finally
            {
                if (began)
                {
                    consumer.End(combatEvent, completed);
                }
                ReleaseActive();
            }
        }

        bool budgetExhausted = _pendingCount != 0;
        if (budgetExhausted)
        {
            Interlocked.Increment(ref _budgetExhaustions);
        }
        return new CombatDomainEventDrainResult(processed, rejected, budgetExhausted);
    }

    public void Clear()
    {
        if (_activeCount != 0)
        {
            throw new InvalidOperationException("Cannot clear the combat event buffer while events are active.");
        }
        Array.Clear(_events);
        _head = 0;
        _tail = 0;
        _pendingCount = 0;
    }

    private bool TryTake(out CombatDomainEvent combatEvent)
    {
        if (_pendingCount == 0)
        {
            combatEvent = default;
            return false;
        }

        combatEvent = _events[_head];
        _events[_head] = default;
        _head++;
        if (_head == _events.Length) _head = 0;
        _pendingCount--;
        _activeCount++;
        return true;
    }

    private void ReleaseActive()
    {
        if (_activeCount <= 0)
        {
            throw new InvalidOperationException("Combat event active reservation underflow.");
        }
        _activeCount--;
    }
}