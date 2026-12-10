using MirClient.Core.LocalConfig;
using MirClient.Core.World;

namespace MirClient.Core.Systems;

public static class LegacyAutoPickupRules
{
    public const long PickupIntervalMs = 100;

    public const int PickUpAllLeft = 219;
    public const int PickUpAllTop = 217;
    public const int PickUpAllRight = 299;
    public const int PickUpAllBottom = 233;

    public const int AutoPickUpLeft = 292;
    public const int AutoPickUpTop = 217;
    public const int AutoPickUpRight = 372;
    public const int AutoPickUpBottom = 233;

    public static bool ShouldTick(bool autoPickUpEnabled, long nowMs, long lastPickupTickMs)
    {
        if (!autoPickUpEnabled)
            return false;

        return lastPickupTickMs <= 0 || nowMs - lastPickupTickMs > PickupIntervalMs;
    }

    public static bool TrySelectCurrentCellDrop(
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
        ArgumentNullException.ThrowIfNull(drops);

        target = default;
        foreach (DropItemMarker drop in drops)
        {
            if (drop.X != selfX || drop.Y != selfY)
                continue;

            AutoPlayDropItemDecision decision = AutoPlayPickupRules.EvaluateDropItem(
                drop.Name,
                pickUpAll,
                customItemFilterEnabled,
                customRules,
                defaultRules,
                hiddenNames);

            if (!decision.PickUp)
                continue;

            target = new AutoPlayPickupTarget(drop, decision.Name, DistanceSquared: 0, decision.Rare);
            return true;
        }

        return false;
    }
}
