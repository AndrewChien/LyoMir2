namespace GameSvr.Simulation;

internal enum MapSimulationActivity : byte
{
    Active = 0,
    Empty = 1,
    Overloaded = 2
}

internal readonly record struct MapSimulationThrottleOptions(
    bool Enabled,
    int OverloadedMonsterThreshold,
    int EmptyMapCadenceMilliseconds,
    int OverloadedMapCadenceMilliseconds)
{
    public const string EnabledEnvironmentVariable = "LYOMIR2_MAP_SIMULATION_THROTTLE";
    public const string OverloadedMonsterThresholdEnvironmentVariable = "LYOMIR2_MAP_OVERLOAD_MONSTERS";
    public const string EmptyMapCadenceEnvironmentVariable = "LYOMIR2_EMPTY_MAP_AI_CADENCE_MS";
    public const string OverloadedMapCadenceEnvironmentVariable = "LYOMIR2_OVERLOADED_MAP_AI_CADENCE_MS";

    public static MapSimulationThrottleOptions FromEnvironment(Func<string, string> readVariable = null)
    {
        readVariable ??= Environment.GetEnvironmentVariable;
        return new MapSimulationThrottleOptions(
            ReadEnabled(readVariable(EnabledEnvironmentVariable)),
            ReadBoundedInt(readVariable(OverloadedMonsterThresholdEnvironmentVariable), 512, 1, 1_048_576),
            ReadBoundedInt(readVariable(EmptyMapCadenceEnvironmentVariable), 1_000, 100, 60_000),
            ReadBoundedInt(readVariable(OverloadedMapCadenceEnvironmentVariable), 500, 50, 10_000));
    }

    private static bool ReadEnabled(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        return !value.Equals("0", StringComparison.OrdinalIgnoreCase)
               && !value.Equals("false", StringComparison.OrdinalIgnoreCase)
               && !value.Equals("disabled", StringComparison.OrdinalIgnoreCase)
               && !value.Equals("off", StringComparison.OrdinalIgnoreCase);
    }

    private static int ReadBoundedInt(string value, int fallback, int minimum, int maximum)
    {
        return int.TryParse(value, out int parsed) && parsed >= minimum && parsed <= maximum
            ? parsed
            : fallback;
    }
}

internal readonly record struct MapSimulationThrottleDecision(
    MapSimulationActivity Activity,
    int MinimumCadenceMilliseconds,
    bool CriticalBypass)
{
    public bool IsThrottled => MinimumCadenceMilliseconds > 0;
}

internal readonly record struct MapSimulationThrottleMetrics(
    long EmptyMapDeferrals,
    long OverloadedMapDeferrals,
    long EmptyMapRuns,
    long OverloadedMapRuns,
    long CriticalBypasses);

internal sealed class MapSimulationThrottlePolicy
{
    private readonly MapSimulationThrottleOptions _options;
    private long _emptyMapDeferrals;
    private long _overloadedMapDeferrals;
    private long _emptyMapRuns;
    private long _overloadedMapRuns;
    private long _criticalBypasses;

    public MapSimulationThrottlePolicy(MapSimulationThrottleOptions options)
    {
        if (options.OverloadedMonsterThreshold <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options));
        }
        if (options.EmptyMapCadenceMilliseconds <= 0 || options.OverloadedMapCadenceMilliseconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options));
        }

        _options = options;
    }

    public MapSimulationThrottleOptions Options => _options;

    public MapSimulationThrottleDecision Decide(int humanCount, int monsterCount, bool critical)
    {
        if (!_options.Enabled)
        {
            return default;
        }

        MapSimulationActivity activity;
        int cadence;
        if (humanCount <= 0)
        {
            activity = MapSimulationActivity.Empty;
            cadence = _options.EmptyMapCadenceMilliseconds;
        }
        else if (monsterCount >= _options.OverloadedMonsterThreshold)
        {
            activity = MapSimulationActivity.Overloaded;
            cadence = _options.OverloadedMapCadenceMilliseconds;
        }
        else
        {
            return default;
        }

        if (critical)
        {
            return new MapSimulationThrottleDecision(activity, 0, true);
        }

        return new MapSimulationThrottleDecision(activity, cadence, false);
    }

    public bool ShouldRun(
        int humanCount,
        int monsterCount,
        bool critical,
        int currentTick,
        ref int lastRunTick,
        out MapSimulationThrottleDecision decision)
    {
        decision = Decide(humanCount, monsterCount, critical);
        if (decision.CriticalBypass)
        {
            Interlocked.Increment(ref _criticalBypasses);
            return true;
        }
        if (!decision.IsThrottled)
        {
            return true;
        }

        bool due = lastRunTick == int.MinValue
                   || unchecked((uint)(currentTick - lastRunTick)) >= (uint)decision.MinimumCadenceMilliseconds;
        if (due)
        {
            lastRunTick = currentTick;
            if (decision.Activity == MapSimulationActivity.Empty)
            {
                Interlocked.Increment(ref _emptyMapRuns);
            }
            else
            {
                Interlocked.Increment(ref _overloadedMapRuns);
            }
            return true;
        }

        if (decision.Activity == MapSimulationActivity.Empty)
        {
            Interlocked.Increment(ref _emptyMapDeferrals);
        }
        else
        {
            Interlocked.Increment(ref _overloadedMapDeferrals);
        }
        return false;
    }

    public MapSimulationThrottleMetrics GetMetrics() => new(
        Interlocked.Read(ref _emptyMapDeferrals),
        Interlocked.Read(ref _overloadedMapDeferrals),
        Interlocked.Read(ref _emptyMapRuns),
        Interlocked.Read(ref _overloadedMapRuns),
        Interlocked.Read(ref _criticalBypasses));
}
