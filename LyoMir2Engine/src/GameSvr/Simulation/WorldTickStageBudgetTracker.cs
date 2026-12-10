using System.Diagnostics;
using GameSvr.Simulation;

namespace GameSvr;

internal readonly record struct WorldTickStageBudgetEvent(
    WorldTickStage Stage,
    long TickIndex,
    TimeSpan Duration,
    TimeSpan Budget,
    int ConsecutiveBreaches);

internal sealed class WorldTickStageBudgetOptions
{
    internal const int StageCount = 10;
    private readonly TimeSpan[] _budgets;

    public WorldTickStageBudgetOptions(
        bool enabled,
        IReadOnlyList<TimeSpan> budgets,
        int sustainedBreachTicks,
        TimeSpan warningCooldown)
    {
        ArgumentNullException.ThrowIfNull(budgets);
        if (budgets.Count != StageCount)
        {
            throw new ArgumentException($"必须为 {StageCount} 个世界阶段分别配置预算。", nameof(budgets));
        }

        _budgets = new TimeSpan[StageCount];
        for (int i = 0; i < _budgets.Length; i++)
        {
            if (budgets[i] <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(budgets), "阶段预算必须大于零。");
            }
            _budgets[i] = budgets[i];
        }

        if (sustainedBreachTicks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sustainedBreachTicks));
        }
        if (warningCooldown < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(warningCooldown));
        }

        Enabled = enabled;
        SustainedBreachTicks = sustainedBreachTicks;
        WarningCooldown = warningCooldown;
    }

    public bool Enabled { get; }

    public int SustainedBreachTicks { get; }

    public TimeSpan WarningCooldown { get; }

    public TimeSpan GetBudget(WorldTickStage stage) => _budgets[(int)stage];

    public static WorldTickStageBudgetOptions FromEnvironment()
    {
        TimeSpan[] budgets =
        {
            ReadBudget("LYOMIR2_WORLD_STAGE_INPUTS_BUDGET_US", 2000),
            ReadBudget("LYOMIR2_WORLD_STAGE_MOVEMENT_BUDGET_US", 4000),
            ReadBudget("LYOMIR2_WORLD_STAGE_AI_BUDGET_US", 4000),
            ReadBudget("LYOMIR2_WORLD_STAGE_COMBAT_BUDGET_US", 3000),
            ReadBudget("LYOMIR2_WORLD_STAGE_BUFF_BUDGET_US", 1000),
            ReadBudget("LYOMIR2_WORLD_STAGE_SCRIPTS_BUDGET_US", 2000),
            ReadBudget("LYOMIR2_WORLD_STAGE_STRUCTURAL_CHANGES_BUDGET_US", 1000),
            ReadBudget("LYOMIR2_WORLD_STAGE_INTEREST_MANAGEMENT_BUDGET_US", 1000),
            ReadBudget("LYOMIR2_WORLD_STAGE_OUTPUTS_BUDGET_US", 1000),
            ReadBudget("LYOMIR2_WORLD_STAGE_SNAPSHOTS_BUDGET_US", 1000)
        };

        return new WorldTickStageBudgetOptions(
            ReadEnabled("LYOMIR2_WORLD_STAGE_BUDGETS", true),
            budgets,
            ReadPositiveInt("LYOMIR2_WORLD_STAGE_SUSTAINED_BREACH_TICKS", 5),
            TimeSpan.FromMilliseconds(ReadNonNegativeInt("LYOMIR2_WORLD_STAGE_WARNING_COOLDOWN_MS", 5000)));
    }

    private static TimeSpan ReadBudget(string name, int fallbackMicroseconds)
    {
        int microseconds = ReadPositiveInt(name, fallbackMicroseconds);
        return TimeSpan.FromTicks(checked(microseconds * (TimeSpan.TicksPerMillisecond / 1000)));
    }

    private static int ReadPositiveInt(string name, int fallback)
    {
        return int.TryParse(Environment.GetEnvironmentVariable(name), out int value) && value > 0
            ? value
            : fallback;
    }

    private static int ReadNonNegativeInt(string name, int fallback)
    {
        return int.TryParse(Environment.GetEnvironmentVariable(name), out int value) && value >= 0
            ? value
            : fallback;
    }

    private static bool ReadEnabled(string name, bool fallback)
    {
        string value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }

        return !string.Equals(value, "0", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase);
    }
}

internal sealed class WorldTickStageBudgetTracker
{
    private readonly WorldTickStageBudgetOptions _options;
    private readonly Action<WorldTickStageBudgetEvent> _eventObserver;
    private readonly IMonotonicClock _clock;
    private readonly double[] _durationMilliseconds = new double[10];
    private readonly int[] _consecutiveBreaches = new int[10];
    private readonly long[] _nextWarningTimestamps = new long[10];
    private readonly long _warningCooldownTimestampTicks;
    private long _tickIndex;
    private bool _tickActive;

    public WorldTickStageBudgetTracker(
        WorldTickStageBudgetOptions options,
        Action<WorldTickStageBudgetEvent> eventObserver = null,
        IMonotonicClock clock = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _eventObserver = eventObserver ?? (_ => { });
        _clock = clock ?? StopwatchMonotonicClock.Instance;
        _warningCooldownTimestampTicks = ToTimestampTicks(options.WarningCooldown, _clock.Frequency);
        GameServerMetrics.ConfigureTickStageBudgets(options);
    }

    public TickScope BeginTick(long tickIndex)
    {
        if (!_options.Enabled)
        {
            return default;
        }
        if (_tickActive)
        {
            throw new InvalidOperationException("世界阶段预算 Tick 不允许重入。");
        }

        Array.Clear(_durationMilliseconds);
        _tickIndex = tickIndex;
        _tickActive = true;
        return new TickScope(this);
    }

    public void RecordStage(WorldTickStage stage, double durationMilliseconds)
    {
        if (!_tickActive || durationMilliseconds < 0)
        {
            return;
        }

        _durationMilliseconds[(int)stage] += durationMilliseconds;
    }

    private void CompleteTick()
    {
        if (!_tickActive)
        {
            return;
        }

        _tickActive = false;
        long now = _clock.GetTimestamp();
        for (int index = 0; index < WorldTickStageBudgetOptions.StageCount; index++)
        {
            WorldTickStage stage = (WorldTickStage)index;
            double durationMilliseconds = _durationMilliseconds[index];
            TimeSpan budget = _options.GetBudget(stage);
            bool overBudget = durationMilliseconds > budget.TotalMilliseconds;
            int consecutiveBreaches = overBudget
                ? checked(_consecutiveBreaches[index] + 1)
                : 0;
            _consecutiveBreaches[index] = consecutiveBreaches;

            bool sustained = consecutiveBreaches >= _options.SustainedBreachTicks;
            GameServerMetrics.RecordTickStageBudget(
                stage,
                durationMilliseconds,
                budget.TotalMilliseconds,
                overBudget,
                sustained);

            if (!sustained || now < _nextWarningTimestamps[index])
            {
                continue;
            }

            _nextWarningTimestamps[index] = checked(now + _warningCooldownTimestampTicks);
            _eventObserver(new WorldTickStageBudgetEvent(
                stage,
                _tickIndex,
                TimeSpan.FromMilliseconds(durationMilliseconds),
                budget,
                consecutiveBreaches));
        }
    }

    private static long ToTimestampTicks(TimeSpan duration, long frequency)
    {
        return Math.Max(0, (long)Math.Ceiling(duration.TotalSeconds * frequency));
    }

    internal readonly struct TickScope : IDisposable
    {
        private readonly WorldTickStageBudgetTracker _owner;

        public TickScope(WorldTickStageBudgetTracker owner)
        {
            _owner = owner;
        }

        public void Dispose()
        {
            _owner?.CompleteTick();
        }
    }
}