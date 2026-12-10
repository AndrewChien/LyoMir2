using MirClient.Protocol;

namespace MirClient.Core.Systems;

public static class LegacyMonsterSimpleDressRules
{
    public const bool DefaultEnabled = false;
    public const int SimplifiedRace = 18;
    public const int SimplifiedAppearance = 27;

    public static bool ShouldUseSimplifiedMonsterDress(bool enabled, int race) =>
        enabled && race != 0 && race != Grobal2.RCC_MERCHANT && race != 50;

    public static int ResolveActionRace(bool enabled, int race) =>
        ShouldUseSimplifiedMonsterDress(enabled, race) ? SimplifiedRace : race;

    public static int ResolveAppearance(bool enabled, int race, int appearance) =>
        ShouldUseSimplifiedMonsterDress(enabled, race) ? SimplifiedAppearance : appearance;
}
