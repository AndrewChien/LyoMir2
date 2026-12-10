using System.Globalization;

namespace GameSvr.Simulation;

public enum MonsterCooldownSchedulerMode : byte
{
    Disabled = 0,
    Shadow = 1,
    Authority = 2
}

public readonly record struct MonsterCooldownSchedulerMetrics(
    long Scheduled,
    long Rescheduled,
    long Cancelled,
    long Expired,
    long BucketsVisited,
    long EntriesInspected,
    long LegacyEntitiesScanned,
    long ShadowDivergences,
    long Fallbacks);

public readonly record struct MonsterCooldownSchedulerRollout(
    MonsterCooldownSchedulerMode Mode,
    int BucketCount,
    int ResolutionMilliseconds)
{
    public const string ModeEnvironmentVariable = "LYOMIR_ECS_MONSTER_COOLDOWN_SCHEDULER_MODE";
    public const string BucketCountEnvironmentVariable = "LYOMIR_ECS_MONSTER_COOLDOWN_BUCKETS";
    public const string ResolutionEnvironmentVariable = "LYOMIR_ECS_MONSTER_COOLDOWN_RESOLUTION_MS";

    public static MonsterCooldownSchedulerRollout Disabled => new(MonsterCooldownSchedulerMode.Disabled, 512, 20);

    public static MonsterCooldownSchedulerRollout FromEnvironment(Func<string, string?>? readVariable = null)
    {
        readVariable ??= Environment.GetEnvironmentVariable;
        return new MonsterCooldownSchedulerRollout(
            ParseMode(readVariable(ModeEnvironmentVariable)),
            ReadBoundedInt(readVariable, BucketCountEnvironmentVariable, 512, 16, 65_536),
            ReadBoundedInt(readVariable, ResolutionEnvironmentVariable, 20, 1, 1_000));
    }

    private static MonsterCooldownSchedulerMode ParseMode(string? value) => value?.Trim().ToUpperInvariant() switch
    {
        "SHADOW" or "OBSERVE" or "1" => MonsterCooldownSchedulerMode.Shadow,
        "AUTHORITY" or "AUTHORITATIVE" or "2" => MonsterCooldownSchedulerMode.Authority,
        _ => MonsterCooldownSchedulerMode.Disabled
    };

    private static int ReadBoundedInt(
        Func<string, string?> readVariable,
        string name,
        int fallback,
        int minimum,
        int maximum) =>
        int.TryParse(readVariable(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
            ? Math.Clamp(value, minimum, maximum)
            : fallback;
}
