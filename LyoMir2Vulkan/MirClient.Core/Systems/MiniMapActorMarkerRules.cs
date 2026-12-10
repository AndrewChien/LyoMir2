using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public static class MiniMapActorMarkerRules
{
    public const int LocalActorRange = 10;

    public static bool ShouldDrawLocalActor(ActorMarker actor, int selfX, int selfY)
    {
        if (actor.IsMyself)
            return false;

        if (actor.HideMode)
            return false;

        if (actor.IsDead || IsDeathAction(actor.Action))
            return false;

        if (!LegacyActorOccupancyRules.IsVisibleAndHoldingPlace(actor))
            return false;

        return Math.Abs(actor.X - selfX) <= LocalActorRange &&
               Math.Abs(actor.Y - selfY) <= LocalActorRange;
    }

    public static byte GetLegacyPointColor(ActorMarker actor)
    {
        byte race = FeatureCodec.Race(actor.Feature);
        byte colorIndex = race switch
        {
            12 or 24 or 50 => 250,
            54 or 55 or 81 => 0,
            Grobal2.RCC_USERHUMAN => actor.NameColor == 255 ? (byte)251 : actor.NameColor,
            _ => 249
        };

        return actor.NameColor == 253 ? (byte)253 : colorIndex;
    }

    public static bool IsDeathAction(ushort action) =>
        action is Grobal2.SM_DEATH or Grobal2.SM_NOWDEATH or Grobal2.SM_SKELETON;
}
