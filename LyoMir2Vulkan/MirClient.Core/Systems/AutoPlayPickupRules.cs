using MirClient.Core.LocalConfig;
using MirClient.Core.World;

namespace MirClient.Core.Systems;

public static class AutoPlayPickupRules
{
    public const int NoTargetDistance = 100000;

    public static AutoPlayDropItemDecision EvaluateDropItem(
        string rawName,
        bool pickUpAll,
        bool customItemFilterEnabled,
        IReadOnlyDictionary<string, AutoPlayItemFilterStore.ItemFilterRule>? customRules,
        IReadOnlyDictionary<string, ItemFilterStore.ItemFilterRule>? defaultRules,
        IReadOnlySet<string>? hiddenNames = null)
    {
        string name = NormalizeDropName(rawName);
        if (name.Length == 0)
            return new AutoPlayDropItemDecision(string.Empty, Rare: false, PickUp: false, ShowName: false);

        bool rare = false;
        bool showName = hiddenNames == null || !hiddenNames.Contains(name);
        bool pickUp = showName;

        if (customItemFilterEnabled)
        {
            rare = false;
            pickUp = false;
            showName = false;

            if (customRules != null && customRules.TryGetValue(name, out AutoPlayItemFilterStore.ItemFilterRule custom))
            {
                rare = custom.Rare;
                pickUp = true;
                showName = !custom.Rare;
            }
        }
        else if (defaultRules != null && defaultRules.TryGetValue(name, out ItemFilterStore.ItemFilterRule rule))
        {
            rare = rule.Rare;
            pickUp = rule.Pick;
            showName = rule.Show;
        }

        if (pickUpAll)
            pickUp = true;

        return new AutoPlayDropItemDecision(name, rare, pickUp, showName);
    }

    public static bool TrySelectNearestPickableDrop(
        IEnumerable<DropItemMarker> drops,
        int selfX,
        int selfY,
        bool pickUpAll,
        bool customItemFilterEnabled,
        IReadOnlyDictionary<string, AutoPlayItemFilterStore.ItemFilterRule>? customRules,
        IReadOnlyDictionary<string, ItemFilterStore.ItemFilterRule>? defaultRules,
        IReadOnlySet<string>? hiddenNames,
        out AutoPlayPickupTarget target)
    {
        target = default;
        int bestDistance = NoTargetDistance;

        foreach (DropItemMarker drop in drops)
        {
            AutoPlayDropItemDecision decision = EvaluateDropItem(
                drop.Name,
                pickUpAll,
                customItemFilterEnabled,
                customRules,
                defaultRules,
                hiddenNames);

            if (!decision.PickUp)
                continue;

            int distance = GetSquaredDistance(drop.X, drop.Y, selfX, selfY);
            if (distance == 0 || distance >= bestDistance)
                continue;

            bestDistance = distance;
            target = new AutoPlayPickupTarget(drop, decision.Name, bestDistance, decision.Rare);
        }

        return bestDistance < NoTargetDistance;
    }

    public static AutoPlayStation SelectStation(int monsterDistanceSquared, int itemDistanceSquared)
    {
        bool hasItem = itemDistanceSquared > 0 && itemDistanceSquared < NoTargetDistance;
        bool hasMonster = monsterDistanceSquared >= 0 && monsterDistanceSquared < NoTargetDistance;

        if (!hasItem && !hasMonster)
            return AutoPlayStation.Wander;

        if (!hasItem && monsterDistanceSquared == 0)
            return AutoPlayStation.Wander;

        if (!hasItem)
            return AutoPlayStation.Monster;

        if (!hasMonster)
            return AutoPlayStation.Item;

        return itemDistanceSquared + 2 >= monsterDistanceSquared
            ? AutoPlayStation.Monster
            : AutoPlayStation.Item;
    }

    public static int GetSquaredDistance(int x1, int y1, int x2, int y2)
    {
        int dx = x1 - x2;
        int dy = y1 - y2;
        return (dx * dx) + (dy * dy);
    }

    public static string NormalizeDropName(string rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
            return string.Empty;

        int split = rawName.IndexOf('\\');
        string name = split >= 0 ? rawName[..split] : rawName;
        return name.Trim();
    }
}

public enum AutoPlayStation
{
    ReturnTown = 0,
    Monster = 1,
    Item = 2,
    Wander = 3,
    ReturnRoute = 4
}

public readonly record struct AutoPlayDropItemDecision(string Name, bool Rare, bool PickUp, bool ShowName);

public readonly record struct AutoPlayPickupTarget(DropItemMarker Drop, string Name, int DistanceSquared, bool Rare);
