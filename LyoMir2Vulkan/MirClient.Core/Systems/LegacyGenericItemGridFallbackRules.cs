namespace MirClient.Core.Systems;

public static class LegacyGenericItemGridFallbackRules
{
    public const bool ModernBagDealStallGridFallbackEnabled = false;

    public static bool ShouldDrawModernBagDealStallGridFallback() =>
        ModernBagDealStallGridFallbackEnabled;

    public static bool ShouldHitTestModernBagDealStallGridFallback() =>
        ModernBagDealStallGridFallbackEnabled;
}
