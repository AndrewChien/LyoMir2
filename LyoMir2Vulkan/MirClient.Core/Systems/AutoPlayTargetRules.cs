using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public static class AutoPlayTargetRules
{
    public const long SearchAllIntervalMs = 4000;
    public const long SearchWhenMissingIntervalMs = 300;
    public const int InitialSearchDistanceSquared = 10000;

    public static bool IsProperTarget(
        AutoPlayActorTarget actor,
        bool customMonsterFilterEnabled,
        IReadOnlySet<string>? monsterFilterNames)
    {
        if (actor.Id == 0)
            return false;

        if (actor.Race == 0 || actor.Race is 12 or Grobal2.RCC_MERCHANT)
            return false;

        if (string.IsNullOrWhiteSpace(actor.Name))
            return false;

        if (actor.Dead || !actor.Visible || actor.Deleted || actor.ActorFilter)
            return false;

        if ((actor.State & Grobal2.STATE_STONE_MODE) != 0)
            return false;

        if (actor.Name.Contains('(', StringComparison.Ordinal))
            return false;

        return customMonsterFilterEnabled &&
               (monsterFilterNames == null || !monsterFilterNames.Contains(actor.Name));
    }

    public static bool IsCurrentTargetReusable(AutoPlayActorTarget actor, int selfRecogId)
    {
        return actor.Id != 0 &&
               !actor.Dead &&
               actor.Visible &&
               !actor.Deleted &&
               actor.HiterCode == selfRecogId;
    }

    public static bool IsCurrentTargetAlive(AutoPlayActorTarget actor)
    {
        return actor.Id != 0 &&
               !actor.Dead &&
               actor.Visible &&
               !actor.Deleted;
    }

    public static bool ShouldClearCurrentTarget(bool hasCurrentTargetId, bool actorExists, AutoPlayActorTarget currentTarget)
    {
        if (!hasCurrentTargetId)
            return false;

        return !actorExists || !IsCurrentTargetAlive(currentTarget);
    }

    public static bool ShouldRefreshTarget(long nowMs, long lastSearchMs, bool hasTarget)
    {
        long elapsed = nowMs - lastSearchMs;
        return elapsed > SearchAllIntervalMs ||
               (!hasTarget && elapsed > SearchWhenMissingIntervalMs);
    }

    public static bool TrySelectTarget(
        IEnumerable<AutoPlayActorTarget> actors,
        int selfX,
        int selfY,
        int selfRecogId,
        AutoPlayActorTarget? currentTarget,
        bool customMonsterFilterEnabled,
        IReadOnlySet<string>? monsterFilterNames,
        out AutoPlayTargetSelection selection)
    {
        AutoPlayActorTarget best = default;
        int bestDistance = InitialSearchDistanceSquared;

        if (currentTarget is { } current && IsCurrentTargetReusable(current, selfRecogId))
        {
            best = current;
            bestDistance = AutoPlayPickupRules.GetSquaredDistance(current.X, current.Y, selfX, selfY);
        }

        foreach (AutoPlayActorTarget actor in actors)
        {
            if (!IsProperTarget(actor, customMonsterFilterEnabled, monsterFilterNames))
                continue;

            int distance = AutoPlayPickupRules.GetSquaredDistance(actor.X, actor.Y, selfX, selfY);
            if (distance >= bestDistance)
                continue;

            best = actor;
            bestDistance = distance;
        }

        if (best.Id == 0)
        {
            selection = default;
            return false;
        }

        selection = new AutoPlayTargetSelection(best, bestDistance);
        return true;
    }

    public static AutoPlayActorTarget FromActorMarker(int recogId, ActorMarker actor, int hiterCode = 0)
    {
        return new AutoPlayActorTarget(
            Id: recogId,
            Name: actor.UserName,
            Race: FeatureCodec.Race(actor.Feature),
            X: actor.X,
            Y: actor.Y,
            Dead: LegacyActorTargetRules.IsDeadForLiveTargeting(actor),
            Visible: !actor.HideMode && LegacyActorOccupancyRules.IsVisibleAndHoldingPlace(actor),
            Deleted: actor.DeleteAfterActionFinished,
            ActorFilter: false,
            State: actor.Status,
            HiterCode: hiterCode);
    }
}

public readonly record struct AutoPlayActorTarget(
    int Id,
    string Name,
    byte Race,
    int X,
    int Y,
    bool Dead,
    bool Visible,
    bool Deleted,
    bool ActorFilter,
    int State,
    int HiterCode);

public readonly record struct AutoPlayTargetSelection(AutoPlayActorTarget Target, int DistanceSquared);
