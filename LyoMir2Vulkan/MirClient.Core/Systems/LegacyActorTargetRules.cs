using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public static class LegacyActorTargetRules
{
    public static bool IsLiveTargetCandidate(int recogId, ActorMarker actor, bool rejectMerchant = false)
    {
        if (recogId == 0 || actor.IsMyself || actor.HideMode || IsDeadForLiveTargeting(actor))
            return false;

        if (!LegacyActorOccupancyRules.IsVisibleAndHoldingPlace(actor))
            return false;

        if (rejectMerchant && FeatureCodec.Race(actor.Feature) == Grobal2.RCC_MERCHANT)
            return false;

        return true;
    }

    public static bool HasLiveTargetAt(IEnumerable<KeyValuePair<int, ActorMarker>> actors, int x, int y)
    {
        foreach ((int recogId, ActorMarker actor) in actors)
        {
            if (!IsLiveTargetCandidate(recogId, actor))
                continue;

            if (actor.X == x && actor.Y == y)
                return true;
        }

        return false;
    }

    public static bool IsHoverFocusCandidate(int recogId, ActorMarker actor)
    {
        if (recogId == 0 || actor.IsMyself || actor.HideMode)
            return false;

        return LegacyActorOccupancyRules.IsVisibleAndHoldingPlace(actor);
    }

    public static bool IsButchCorpseCandidate(int recogId, ActorMarker actor) =>
        recogId != 0 &&
        !actor.IsMyself &&
        (actor.IsDead || actor.Action is Grobal2.SM_DEATH or Grobal2.SM_NOWDEATH or Grobal2.SM_SKELETON);

    public static int ResolveButchTargetRecogId(
        IEnumerable<KeyValuePair<int, ActorMarker>> actors,
        int x,
        int y,
        int detectItemMineId)
    {
        foreach ((int recogId, ActorMarker actor) in actors)
        {
            if (!IsButchCorpseCandidate(recogId, actor))
                continue;

            int dx = actor.X - x;
            int dy = actor.Y - y;
            if (dx is >= -1 and <= 1 && dy is >= -1 and <= 1)
                return recogId;
        }

        return detectItemMineId;
    }

    public static bool IsSpellTargetCandidate(
        int recogId,
        ActorMarker actor,
        IReadOnlyDictionary<int, StallActorMarker>? stalls = null)
    {
        if (!IsLiveTargetCandidate(recogId, actor, rejectMerchant: true))
            return false;

        return FeatureCodec.Race(actor.Feature) != 0 ||
               stalls == null ||
               !stalls.TryGetValue(recogId, out StallActorMarker stall) ||
               !stall.Open;
    }

    public static bool IsDeadForLiveTargeting(ActorMarker actor) =>
        actor.Action != Grobal2.SM_ALIVE &&
        (actor.IsDead ||
         MiniMapActorMarkerRules.IsDeathAction(actor.Action) ||
         (actor.MaxHp > 0 && actor.Hp <= 0));
}
