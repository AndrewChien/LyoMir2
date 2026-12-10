namespace GameSvr.Simulation;

public enum MonsterAiSchedulerMode : byte
{
    Disabled = 0,
    Shadow = 1,
    Authority = 2
}

public readonly record struct MonsterAiSchedulerRollout(
    MonsterAiSchedulerMode Mode,
    int MaxMonsters,
    int MaxDispatchesPerTick,
    int WorldTickMilliseconds)
{
    public const string ModeEnvironmentVariable = "LYOMIR_MONSTER_AI_SCHEDULER_MODE";
    public const string MaxMonstersEnvironmentVariable = "LYOMIR_MONSTER_AI_SCHEDULER_MAX_MONSTERS";
    public const string MaxDispatchesEnvironmentVariable = "LYOMIR_MONSTER_AI_SCHEDULER_MAX_DISPATCHES_PER_TICK";
    public const string WorldTickEnvironmentVariable = "LYOMIR2_WORLD_TICK_MS";

    public static MonsterAiSchedulerRollout FromEnvironment(Func<string, string?>? readVariable = null)
    {
        readVariable ??= Environment.GetEnvironmentVariable;
        string modeText = readVariable(ModeEnvironmentVariable) ?? string.Empty;
        MonsterAiSchedulerMode mode = Enum.TryParse(modeText, true, out MonsterAiSchedulerMode parsed)
            ? parsed
            : MonsterAiSchedulerMode.Disabled;
        return new MonsterAiSchedulerRollout(
            mode,
            ReadBoundedInt(readVariable, MaxMonstersEnvironmentVariable, 131_072, 1_024, 1_048_576),
            ReadBoundedInt(readVariable, MaxDispatchesEnvironmentVariable, 8_192, 64, 131_072),
            ReadBoundedInt(readVariable, WorldTickEnvironmentVariable, 20, 1, 1_000));
    }

    private static int ReadBoundedInt(
        Func<string, string?> readVariable,
        string name,
        int fallback,
        int minimum,
        int maximum)
    {
        return int.TryParse(readVariable(name), out int value)
            ? Math.Clamp(value, minimum, maximum)
            : fallback;
    }
}
