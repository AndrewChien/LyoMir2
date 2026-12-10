namespace GameSvr.Simulation;

public enum CombatPipelineStage : byte
{
    Hit = 0,
    Damage = 1,
    Death = 2
}

public readonly record struct CombatPipelineCommand(
    EntityId Target,
    EntityId Source,
    uint Sequence,
    CombatPipelineStage Stage,
    int Value,
    int Data0,
    int Data1,
    uint Flags);

public interface ICombatPipelineConsumer
{
    void ProcessHit(in CombatPipelineCommand command);
    void ProcessDamage(in CombatPipelineCommand command);
    void ProcessDeath(in CombatPipelineCommand command);
}

public readonly record struct CombatPipelineDrainResult(
    int Hits,
    int Damages,
    int Deaths,
    bool BudgetExhausted)
{
    public int Processed => Hits + Damages + Deaths;
}

public readonly record struct BoundedCombatPipelineMetrics(
    long HitsAccepted,
    long DamagesAccepted,
    long DeathsAccepted,
    long Rejected,
    long HitsProcessed,
    long DamagesProcessed,
    long DeathsProcessed,
    long BudgetExhaustions);

/// <summary>
/// Single-writer, fixed-capacity combat phase pipeline. Hit reactions, damage applications and deaths
/// are stored separately and consumed in deterministic stage order without growing collections.
/// </summary>
public sealed class BoundedCombatPipeline
{
    private readonly CombatPipelineCommand[] _hits;
    private readonly CombatPipelineCommand[] _damages;
    private readonly CombatPipelineCommand[] _deaths;
    private int _hitHead;
    private int _hitTail;
    private int _hitCount;
    private int _damageHead;
    private int _damageTail;
    private int _damageCount;
    private int _deathHead;
    private int _deathTail;
    private int _deathCount;
    private long _hitsAccepted;
    private long _damagesAccepted;
    private long _deathsAccepted;
    private long _rejected;
    private long _hitsProcessed;
    private long _damagesProcessed;
    private long _deathsProcessed;
    private long _budgetExhaustions;

    public BoundedCombatPipeline(int hitCapacity, int damageCapacity, int deathCapacity)
    {
        if (hitCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(hitCapacity));
        if (damageCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(damageCapacity));
        if (deathCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(deathCapacity));
        _hits = new CombatPipelineCommand[hitCapacity];
        _damages = new CombatPipelineCommand[damageCapacity];
        _deaths = new CombatPipelineCommand[deathCapacity];
    }

    public int HitCapacity => _hits.Length;
    public int DamageCapacity => _damages.Length;
    public int DeathCapacity => _deaths.Length;
    public int PendingHits => _hitCount;
    public int PendingDamages => _damageCount;
    public int PendingDeaths => _deathCount;
    public int PendingCount => _hitCount + _damageCount + _deathCount;

    public BoundedCombatPipelineMetrics Metrics => new(
        Interlocked.Read(ref _hitsAccepted),
        Interlocked.Read(ref _damagesAccepted),
        Interlocked.Read(ref _deathsAccepted),
        Interlocked.Read(ref _rejected),
        Interlocked.Read(ref _hitsProcessed),
        Interlocked.Read(ref _damagesProcessed),
        Interlocked.Read(ref _deathsProcessed),
        Interlocked.Read(ref _budgetExhaustions));

    public bool TryEnqueue(in CombatPipelineCommand command)
    {
        return command.Stage switch
        {
            CombatPipelineStage.Hit => TryEnqueueHit(command),
            CombatPipelineStage.Damage => TryEnqueueDamage(command),
            CombatPipelineStage.Death => TryEnqueueDeath(command),
            _ => Reject()
        };
    }

    public CombatPipelineDrainResult Drain(ICombatPipelineConsumer consumer, int maxCommands)
    {
        ArgumentNullException.ThrowIfNull(consumer);
        if (maxCommands <= 0) throw new ArgumentOutOfRangeException(nameof(maxCommands));

        int hits = 0;
        int damages = 0;
        int deaths = 0;
        int remaining = maxCommands;
        while (remaining > 0)
        {
            bool progressed = false;
            while (remaining > 0 && TryDequeueHit(out CombatPipelineCommand command))
            {
                consumer.ProcessHit(command);
                hits++;
                remaining--;
                progressed = true;
            }
            while (remaining > 0 && TryDequeueDamage(out CombatPipelineCommand command))
            {
                consumer.ProcessDamage(command);
                damages++;
                remaining--;
                progressed = true;
            }
            while (remaining > 0 && TryDequeueDeath(out CombatPipelineCommand command))
            {
                consumer.ProcessDeath(command);
                deaths++;
                remaining--;
                progressed = true;
            }
            if (!progressed || PendingCount == 0)
            {
                break;
            }
        }

        Interlocked.Add(ref _hitsProcessed, hits);
        Interlocked.Add(ref _damagesProcessed, damages);
        Interlocked.Add(ref _deathsProcessed, deaths);
        bool exhausted = PendingCount > 0;
        if (exhausted)
        {
            Interlocked.Increment(ref _budgetExhaustions);
        }
        return new CombatPipelineDrainResult(hits, damages, deaths, exhausted);
    }

    public void Clear()
    {
        _hits.AsSpan().Clear();
        _damages.AsSpan().Clear();
        _deaths.AsSpan().Clear();
        _hitHead = _hitTail = _hitCount = 0;
        _damageHead = _damageTail = _damageCount = 0;
        _deathHead = _deathTail = _deathCount = 0;
    }

    private bool TryEnqueueHit(in CombatPipelineCommand command)
    {
        if (_hitCount == _hits.Length) return Reject();
        _hits[_hitTail] = command;
        _hitTail = Next(_hitTail, _hits.Length);
        _hitCount++;
        Interlocked.Increment(ref _hitsAccepted);
        return true;
    }

    private bool TryEnqueueDamage(in CombatPipelineCommand command)
    {
        if (_damageCount == _damages.Length) return Reject();
        _damages[_damageTail] = command;
        _damageTail = Next(_damageTail, _damages.Length);
        _damageCount++;
        Interlocked.Increment(ref _damagesAccepted);
        return true;
    }

    private bool TryEnqueueDeath(in CombatPipelineCommand command)
    {
        if (_deathCount == _deaths.Length) return Reject();
        _deaths[_deathTail] = command;
        _deathTail = Next(_deathTail, _deaths.Length);
        _deathCount++;
        Interlocked.Increment(ref _deathsAccepted);
        return true;
    }

    private bool TryDequeueHit(out CombatPipelineCommand command)
    {
        if (_hitCount == 0)
        {
            command = default;
            return false;
        }
        command = _hits[_hitHead];
        _hits[_hitHead] = default;
        _hitHead = Next(_hitHead, _hits.Length);
        _hitCount--;
        return true;
    }

    private bool TryDequeueDamage(out CombatPipelineCommand command)
    {
        if (_damageCount == 0)
        {
            command = default;
            return false;
        }
        command = _damages[_damageHead];
        _damages[_damageHead] = default;
        _damageHead = Next(_damageHead, _damages.Length);
        _damageCount--;
        return true;
    }

    private bool TryDequeueDeath(out CombatPipelineCommand command)
    {
        if (_deathCount == 0)
        {
            command = default;
            return false;
        }
        command = _deaths[_deathHead];
        _deaths[_deathHead] = default;
        _deathHead = Next(_deathHead, _deaths.Length);
        _deathCount--;
        return true;
    }

    private bool Reject()
    {
        Interlocked.Increment(ref _rejected);
        return false;
    }

    private static int Next(int index, int length) => ++index == length ? 0 : index;
}
