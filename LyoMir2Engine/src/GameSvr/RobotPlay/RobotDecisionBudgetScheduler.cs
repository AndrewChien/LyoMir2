namespace GameSvr;

internal enum RobotDecisionBudgetBucket
{
    Lifecycle = 0,
    Fast = 1,
    Normal = 2,
    Slow = 3
}

internal sealed record RobotDecisionBudgetOptions(
    int MaxDecisionsPerTick,
    int FastIntervalThresholdMilliseconds,
    int NormalIntervalThresholdMilliseconds,
    int LifecycleWeight,
    int FastWeight,
    int NormalWeight,
    int SlowWeight)
{
    public const string MaxDecisionsEnvironmentVariable = "LYOMIR2_ROBOT_MAX_DECISIONS_PER_TICK";
    public const string FastThresholdEnvironmentVariable = "LYOMIR2_ROBOT_FAST_DECISION_MS";
    public const string NormalThresholdEnvironmentVariable = "LYOMIR2_ROBOT_NORMAL_DECISION_MS";
    public const string LifecycleWeightEnvironmentVariable = "LYOMIR2_ROBOT_LIFECYCLE_WEIGHT";
    public const string FastWeightEnvironmentVariable = "LYOMIR2_ROBOT_FAST_WEIGHT";
    public const string NormalWeightEnvironmentVariable = "LYOMIR2_ROBOT_NORMAL_WEIGHT";
    public const string SlowWeightEnvironmentVariable = "LYOMIR2_ROBOT_SLOW_WEIGHT";

    public static RobotDecisionBudgetOptions FromEnvironment()
    {
        int fastThreshold = ReadBoundedInt(FastThresholdEnvironmentVariable, 100, 10, 60_000);
        int normalThreshold = ReadBoundedInt(NormalThresholdEnvironmentVariable, 300, fastThreshold, 60_000);
        return new RobotDecisionBudgetOptions(
            ReadBoundedInt(MaxDecisionsEnvironmentVariable, 256, 1, 10_000),
            fastThreshold,
            normalThreshold,
            ReadBoundedInt(LifecycleWeightEnvironmentVariable, 4, 1, 100),
            ReadBoundedInt(FastWeightEnvironmentVariable, 3, 1, 100),
            ReadBoundedInt(NormalWeightEnvironmentVariable, 2, 1, 100),
            ReadBoundedInt(SlowWeightEnvironmentVariable, 1, 1, 100));
    }

    public void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(MaxDecisionsPerTick, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(MaxDecisionsPerTick, 10_000);
        ArgumentOutOfRangeException.ThrowIfLessThan(FastIntervalThresholdMilliseconds, 10);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(FastIntervalThresholdMilliseconds, 60_000);
        ArgumentOutOfRangeException.ThrowIfLessThan(NormalIntervalThresholdMilliseconds, FastIntervalThresholdMilliseconds);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(NormalIntervalThresholdMilliseconds, 60_000);
        ArgumentOutOfRangeException.ThrowIfLessThan(LifecycleWeight, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(FastWeight, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(NormalWeight, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(SlowWeight, 1);
    }

    public int Weight(RobotDecisionBudgetBucket bucket) => bucket switch
    {
        RobotDecisionBudgetBucket.Lifecycle => LifecycleWeight,
        RobotDecisionBudgetBucket.Fast => FastWeight,
        RobotDecisionBudgetBucket.Normal => NormalWeight,
        RobotDecisionBudgetBucket.Slow => SlowWeight,
        _ => throw new ArgumentOutOfRangeException(nameof(bucket))
    };

    private static int ReadBoundedInt(string name, int fallback, int minimum, int maximum)
    {
        return int.TryParse(Environment.GetEnvironmentVariable(name), out int value)
            ? Math.Clamp(value, minimum, maximum)
            : fallback;
    }
}

internal readonly record struct RobotDecisionBudgetSnapshot(
    long WorldTick,
    int MaxDecisionsPerTick,
    int ScheduledThisTick,
    int RemainingThisTick,
    int LifecycleScheduledThisTick,
    int FastScheduledThisTick,
    int NormalScheduledThisTick,
    int SlowScheduledThisTick,
    long TotalScheduled,
    long TotalBudgetDeferred,
    long TotalCadenceDeferred,
    long TotalScheduleRejected);

/// <summary>
/// 以世界 Tick 为硬上限的活动假人决策调度器。四类预算先按权重保留，未使用份额在本轮末尾
/// 归还共享池；每类保留独立游标，避免大规模列表总从头部消耗预算。
/// </summary>
internal sealed class RobotDecisionBudgetScheduler
{
    private const int BucketCount = 4;
    private readonly RobotDecisionBudgetOptions _options;
    private int _configuredMaxDecisionsPerTick;
    private int _maxDecisionsPerTick;
    private readonly int[] _bucketCursors = new int[BucketCount];
    private readonly int[] _remainingByBucket = new int[BucketCount];
    private readonly int[] _scheduledByBucket = new int[BucketCount];
    private readonly HashSet<RobotPlayObject> _scheduledRobotsThisTick = new(ReferenceEqualityComparer.Instance);
    private long _worldTick = long.MinValue;
    private int _remainingTotal;
    private int _sharedBorrowBudget;
    private long _totalScheduled;
    private long _totalBudgetDeferred;
    private long _totalCadenceDeferred;
    private long _totalScheduleRejected;
    private int _writerThreadId;
    private int _writerActive;
    private readonly SnapshotPublication _publishedSnapshot = new();

    public RobotDecisionBudgetScheduler(RobotDecisionBudgetOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();
        _options = options;
        _configuredMaxDecisionsPerTick = options.MaxDecisionsPerTick;
        _maxDecisionsPerTick = options.MaxDecisionsPerTick;
        PublishSnapshot();
    }

    internal void PublishMaxDecisionsPerTick(int value)
    {
        if (value is < 1 or > 10_000)
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        Volatile.Write(ref _configuredMaxDecisionsPerTick, value);
    }

    public int Schedule(
        long worldTick,
        int currentMilliseconds,
        IReadOnlyList<RobotPlayObject> robots,
        Func<RobotPlayObject, bool> trySchedule)
    {
        ArgumentNullException.ThrowIfNull(robots);
        ArgumentNullException.ThrowIfNull(trySchedule);
        EnsureSingleWriter();

        try
        {
            ResetBudgetIfNeeded(worldTick);
            if (_remainingTotal <= 0 || robots.Count == 0)
            {
                if (_remainingTotal <= 0 && HasDueRobot(robots, currentMilliseconds))
                {
                    _totalBudgetDeferred++;
                }

                return 0;
            }

            int scheduled = 0;
            for (int bucketIndex = 0; bucketIndex < BucketCount && _remainingTotal > 0; bucketIndex++)
            {
                var bucket = (RobotDecisionBudgetBucket)bucketIndex;
                int budget = _remainingByBucket[bucketIndex];
                if (budget <= 0)
                {
                    continue;
                }

                int used = ScheduleBucket(bucket, budget, currentMilliseconds, robots, trySchedule);
                _remainingByBucket[bucketIndex] -= used;
                _remainingTotal -= used;
                _scheduledByBucket[bucketIndex] += used;
                scheduled += used;
            }

            if (_sharedBorrowBudget == 0)
            {
                for (int bucketIndex = 0; bucketIndex < BucketCount; bucketIndex++)
                {
                    _sharedBorrowBudget += _remainingByBucket[bucketIndex];
                    _remainingByBucket[bucketIndex] = 0;
                }
            }

            bool madeProgress = true;
            while (_remainingTotal > 0 && _sharedBorrowBudget > 0 && madeProgress)
            {
                madeProgress = false;
                for (int bucketIndex = 0; bucketIndex < BucketCount && _remainingTotal > 0 && _sharedBorrowBudget > 0; bucketIndex++)
                {
                    var bucket = (RobotDecisionBudgetBucket)bucketIndex;
                    int used = ScheduleBucket(bucket, 1, currentMilliseconds, robots, trySchedule);
                    if (used == 0)
                    {
                        continue;
                    }

                    _remainingTotal--;
                    _sharedBorrowBudget--;
                    _scheduledByBucket[bucketIndex]++;
                    scheduled++;
                    madeProgress = true;
                }
            }

            _totalScheduled += scheduled;
            if (_remainingTotal == 0 && HasDueRobot(robots, currentMilliseconds))
            {
                _totalBudgetDeferred++;
            }

            return scheduled;
        }
        finally
        {
            PublishSnapshot();
            Volatile.Write(ref _writerActive, 0);
        }
    }

    public RobotDecisionBudgetSnapshot Snapshot() =>
        _publishedSnapshot.Read();

    private void EnsureSingleWriter()
    {
        EnsureWriterThread();
        if (Interlocked.CompareExchange(ref _writerActive, 1, 0) != 0)
        {
            throw new InvalidOperationException("Robot decision budget scheduling cannot be re-entered.");
        }
    }

    private void EnsureWriterThread()
    {
        int currentThreadId = Environment.CurrentManagedThreadId;
        int ownerThreadId = Volatile.Read(ref _writerThreadId);
        if (ownerThreadId == 0)
        {
            ownerThreadId = Interlocked.CompareExchange(ref _writerThreadId, currentThreadId, 0);
            if (ownerThreadId == 0)
            {
                ownerThreadId = currentThreadId;
            }
        }

        if (ownerThreadId != currentThreadId)
        {
            throw new InvalidOperationException(
                $"Robot decision budgets are owned by writer thread {ownerThreadId}; current thread is {currentThreadId}.");
        }
    }

    private RobotDecisionBudgetSnapshot CreateSnapshot() => new(
        _worldTick,
        _maxDecisionsPerTick,
        _maxDecisionsPerTick - _remainingTotal,
        _remainingTotal,
        _scheduledByBucket[(int)RobotDecisionBudgetBucket.Lifecycle],
        _scheduledByBucket[(int)RobotDecisionBudgetBucket.Fast],
        _scheduledByBucket[(int)RobotDecisionBudgetBucket.Normal],
        _scheduledByBucket[(int)RobotDecisionBudgetBucket.Slow],
        _totalScheduled,
        _totalBudgetDeferred,
        _totalCadenceDeferred,
        _totalScheduleRejected);

    private void PublishSnapshot() =>
        _publishedSnapshot.Publish(CreateSnapshot());

    private sealed class SnapshotPublication
    {
        private int _sequence;
        private long _worldTick;
        private int _maxDecisionsPerTick;
        private int _scheduledThisTick;
        private int _remainingThisTick;
        private int _lifecycleScheduledThisTick;
        private int _fastScheduledThisTick;
        private int _normalScheduledThisTick;
        private int _slowScheduledThisTick;
        private long _totalScheduled;
        private long _totalBudgetDeferred;
        private long _totalCadenceDeferred;
        private long _totalScheduleRejected;

        public void Publish(in RobotDecisionBudgetSnapshot value)
        {
            Interlocked.Increment(ref _sequence);
            Volatile.Write(ref _worldTick, value.WorldTick);
            Volatile.Write(ref _maxDecisionsPerTick, value.MaxDecisionsPerTick);
            Volatile.Write(ref _scheduledThisTick, value.ScheduledThisTick);
            Volatile.Write(ref _remainingThisTick, value.RemainingThisTick);
            Volatile.Write(ref _lifecycleScheduledThisTick, value.LifecycleScheduledThisTick);
            Volatile.Write(ref _fastScheduledThisTick, value.FastScheduledThisTick);
            Volatile.Write(ref _normalScheduledThisTick, value.NormalScheduledThisTick);
            Volatile.Write(ref _slowScheduledThisTick, value.SlowScheduledThisTick);
            Volatile.Write(ref _totalScheduled, value.TotalScheduled);
            Volatile.Write(ref _totalBudgetDeferred, value.TotalBudgetDeferred);
            Volatile.Write(ref _totalCadenceDeferred, value.TotalCadenceDeferred);
            Volatile.Write(ref _totalScheduleRejected, value.TotalScheduleRejected);
            Interlocked.Increment(ref _sequence);
        }

        public RobotDecisionBudgetSnapshot Read()
        {
            while (true)
            {
                int before = Volatile.Read(ref _sequence);
                if ((before & 1) != 0)
                {
                    Thread.SpinWait(1);
                    continue;
                }

                var snapshot = new RobotDecisionBudgetSnapshot(
                    Volatile.Read(ref _worldTick),
                    Volatile.Read(ref _maxDecisionsPerTick),
                    Volatile.Read(ref _scheduledThisTick),
                    Volatile.Read(ref _remainingThisTick),
                    Volatile.Read(ref _lifecycleScheduledThisTick),
                    Volatile.Read(ref _fastScheduledThisTick),
                    Volatile.Read(ref _normalScheduledThisTick),
                    Volatile.Read(ref _slowScheduledThisTick),
                    Volatile.Read(ref _totalScheduled),
                    Volatile.Read(ref _totalBudgetDeferred),
                    Volatile.Read(ref _totalCadenceDeferred),
                    Volatile.Read(ref _totalScheduleRejected));
                int after = Volatile.Read(ref _sequence);
                if (before == after)
                {
                    return snapshot;
                }
            }
        }
    }

    public RobotDecisionBudgetBucket Classify(RobotPlayObject robot)
    {
        ArgumentNullException.ThrowIfNull(robot);
        if (robot.m_boGhost || !robot.m_boReadyRun)
        {
            return RobotDecisionBudgetBucket.Lifecycle;
        }

        int interval = Math.Max(0, robot.m_nRunTime);
        if (interval <= _options.FastIntervalThresholdMilliseconds)
        {
            return RobotDecisionBudgetBucket.Fast;
        }

        return interval <= _options.NormalIntervalThresholdMilliseconds
            ? RobotDecisionBudgetBucket.Normal
            : RobotDecisionBudgetBucket.Slow;
    }

    private int ScheduleBucket(
        RobotDecisionBudgetBucket bucket,
        int budget,
        int currentMilliseconds,
        IReadOnlyList<RobotPlayObject> robots,
        Func<RobotPlayObject, bool> trySchedule)
    {
        if (budget <= 0 || robots.Count == 0)
        {
            return 0;
        }

        int bucketIndex = (int)bucket;
        int index = Math.Clamp(_bucketCursors[bucketIndex], 0, robots.Count - 1);
        int scanned = 0;
        int scheduled = 0;
        while (scanned < robots.Count && scheduled < budget)
        {
            RobotPlayObject robot = robots[index];
            index = index + 1 == robots.Count ? 0 : index + 1;
            scanned++;
            if (robot == null
                || _scheduledRobotsThisTick.Contains(robot)
                || Classify(robot) != bucket)
            {
                continue;
            }

            if (!IsDue(robot, currentMilliseconds))
            {
                _totalCadenceDeferred++;
                continue;
            }

            if (!trySchedule(robot))
            {
                _totalScheduleRejected++;
                continue;
            }

            _scheduledRobotsThisTick.Add(robot);
            scheduled++;
        }

        _bucketCursors[bucketIndex] = index;
        return scheduled;
    }

    private void ResetBudgetIfNeeded(long worldTick)
    {
        if (_worldTick == worldTick)
        {
            return;
        }

        _worldTick = worldTick;
        _maxDecisionsPerTick = Volatile.Read(ref _configuredMaxDecisionsPerTick);
        _remainingTotal = _maxDecisionsPerTick;
        _sharedBorrowBudget = 0;
        Array.Clear(_remainingByBucket);
        Array.Clear(_scheduledByBucket);
        _scheduledRobotsThisTick.Clear();

        int totalWeight = 0;
        for (int bucketIndex = 0; bucketIndex < BucketCount; bucketIndex++)
        {
            totalWeight += _options.Weight((RobotDecisionBudgetBucket)bucketIndex);
        }

        int assigned = 0;
        for (int bucketIndex = 0; bucketIndex < BucketCount; bucketIndex++)
        {
            int quota = _maxDecisionsPerTick
                * _options.Weight((RobotDecisionBudgetBucket)bucketIndex)
                / totalWeight;
            _remainingByBucket[bucketIndex] = quota;
            assigned += quota;
        }

        for (int bucketIndex = 0; assigned < _maxDecisionsPerTick; bucketIndex = (bucketIndex + 1) % BucketCount)
        {
            _remainingByBucket[bucketIndex]++;
            assigned++;
        }
    }

    private bool HasDueRobot(IReadOnlyList<RobotPlayObject> robots, int currentMilliseconds)
    {
        for (int index = 0; index < robots.Count; index++)
        {
            if (robots[index] != null
                && !_scheduledRobotsThisTick.Contains(robots[index])
                && IsDue(robots[index], currentMilliseconds))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsDue(RobotPlayObject robot, int currentMilliseconds)
    {
        int elapsed = unchecked(currentMilliseconds - robot.m_dwRunTick);
        return elapsed > Math.Max(0, robot.m_nRunTime);
    }
}
