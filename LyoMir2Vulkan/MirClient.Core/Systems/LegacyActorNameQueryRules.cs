using MirClient.Protocol;

namespace MirClient.Core.Systems;

public static class LegacyActorNameQueryRules
{
    public const long QueryIntervalMs = 15_000;

    public static bool ShouldRequestNameImmediatelyOnCreate(int feature)
    {
        int race = FeatureCodec.Race(feature);
        return race is 54 or 94;
    }

    public static long GetInitialLastQueryUserNameMs(int feature, long nowMs) =>
        ShouldRequestNameImmediatelyOnCreate(feature)
            ? nowMs - QueryIntervalMs - 1
            : nowMs;

    public static bool IsQueryDue(long nowMs, long lastQueryUserNameMs) =>
        nowMs - lastQueryUserNameMs > QueryIntervalMs;
}
