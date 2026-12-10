namespace MirClient.Core.LegacyUi;

public static class LegacyLoginUiFallbackRules
{
    public static bool ShouldSuppressGenericFallback(bool isClassicScreen, bool hasTextPrompt) =>
        isClassicScreen && !hasTextPrompt;

    public static bool ShouldSuppressGenericFallback(bool hasScreen, bool isClassicScreen, bool hasTextPrompt, bool hasModal) =>
        hasScreen && isClassicScreen && !hasTextPrompt && !hasModal;

    public static bool ShouldSkipGenericScreenFallback(bool hasScreen) =>
        hasScreen;

    public static bool ShouldConsumeGenericInputFallback(bool isClassicScreen, bool hasTextPrompt, bool hasModal) =>
        isClassicScreen && !hasTextPrompt && !hasModal;

    public static bool ShouldPromoteDefaultTextPromptToLegacyDMessage(bool hasScreen, bool isDefaultLayout) =>
        hasScreen && isDefaultLayout;

    public static bool ShouldPromoteDefaultModalToLegacyDMessage(bool hasScreen, bool isDefaultLayout) =>
        hasScreen && isDefaultLayout;
}
