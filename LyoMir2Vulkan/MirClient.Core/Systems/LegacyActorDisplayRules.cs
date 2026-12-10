using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public static class LegacyActorDisplayRules
{
    public static bool IsDeathBodyHidden(ActorMarker actor, bool hideDeathBody)
    {
        if (!hideDeathBody)
            return false;

        if (!IsLegacyDead(actor) || actor.ItemExplore)
            return false;

        return FeatureCodec.Race(actor.Feature) != 0;
    }

    public static bool ShouldDrawFocusedActorName(ActorMarker actor, bool hideDeathBody) =>
        !IsDeathBodyHidden(actor, hideDeathBody);

    public static bool ShouldDrawNormalActorName(ActorMarker actor) =>
        !IsLegacyDead(actor);

    public static bool ShouldSkipDeathBodySurface(ActorMarker actor, bool hideDeathBody) =>
        IsDeathBodyHidden(actor, hideDeathBody);

    public static bool ShouldSkipCorpseMarkerOnHide(ActorMarker actor, bool hideDeathBody) =>
        IsDeathBodyHidden(actor, hideDeathBody);

    public static bool ShouldCreateCorpseMarkerOnHide(ActorMarker actor, bool hideDeathBody)
    {
        if (ShouldSkipCorpseMarkerOnHide(actor, hideDeathBody))
            return false;

        if (!IsLegacyDead(actor) && !(actor.MaxHp > 0 && actor.Hp <= 0))
            return false;

        return FeatureCodec.Race(actor.Feature) != Grobal2.RCC_MERCHANT;
    }

    public static bool ShouldQueueCorpseMarkerForDraw(bool activeActorExists, ActorMarker actor, bool hideDeathBody) =>
        !activeActorExists && !ShouldSkipCorpseMarkerOnHide(actor, hideDeathBody);

    public static bool ShouldUseExploreFocusNamePrefix(ActorMarker actor) =>
        actor.ItemExplore &&
        !IsSkeleton(actor) &&
        IsLegacyDead(actor);

    private static bool IsLegacyDead(ActorMarker actor) =>
        actor.IsDead || actor.Action is Grobal2.SM_DEATH or Grobal2.SM_NOWDEATH or Grobal2.SM_SKELETON;

    private static bool IsSkeleton(ActorMarker actor) =>
        actor.Action == Grobal2.SM_SKELETON;
}
