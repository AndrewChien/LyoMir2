using MirClient.Protocol;

namespace MirClient.Core.Systems;

public readonly record struct LegacySafeZoneRunThroughContext(
    bool CanRunHuman,
    bool CanRunMon,
    bool CanRunNpc,
    bool CanRunSafeZone,
    bool SelfHasTagTarget = false);

public static class LegacySafeZoneRunRules
{
    public const bool DefaultCanRunSafeZone = true;

    public static bool DecodeSafeZoneFlag(int recog) => recog != 0;

    public static bool CanRunThroughActor(int actorRace, LegacySafeZoneRunThroughContext context)
    {
        if (context.SelfHasTagTarget)
            return false;

        if (actorRace == Grobal2.RCC_USERHUMAN)
            return context.CanRunHuman || context.CanRunSafeZone;

        if (actorRace == Grobal2.RCC_MERCHANT)
            return context.CanRunNpc;

        return actorRace > Grobal2.RCC_USERHUMAN && (context.CanRunMon || context.CanRunSafeZone);
    }
}
