using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public static class LegacyActorOccupancyRules
{
    public const byte CastleDoorRace = 99;

    public static bool IsVisibleAndHoldingPlace(ActorMarker actor) =>
        actor.Visible && actor.HoldPlace;

    public static bool ResolveInitialHoldPlace(ushort action, int feature, byte dir)
    {
        if (FeatureCodec.Race(feature) != CastleDoorRace)
            return true;

        return ResolveCastleDoorHoldPlace(previousHoldPlace: true, action, dir);
    }

    public static bool ResolveHoldPlaceOnAction(ActorMarker previous, ushort action, int feature, byte dir)
    {
        if (FeatureCodec.Race(feature) != CastleDoorRace)
            return previous.HoldPlace;

        return ResolveCastleDoorHoldPlace(previous.HoldPlace, action, dir);
    }

    public static bool ShouldReleaseHoldPlaceAfterActionFinished(ActorMarker actor, bool isIdle)
    {
        return isIdle &&
               actor.HoldPlace &&
               actor.Action == Grobal2.SM_DIGUP &&
               FeatureCodec.Race(actor.Feature) == CastleDoorRace;
    }

    private static bool ResolveCastleDoorHoldPlace(bool previousHoldPlace, ushort action, byte dir) =>
        action switch
        {
            Grobal2.SM_DIGDOWN => true,
            Grobal2.SM_DIGUP => previousHoldPlace,
            Grobal2.SM_DEATH or Grobal2.SM_NOWDEATH => previousHoldPlace,
            _ => (dir & 7) < 3
        };
}
