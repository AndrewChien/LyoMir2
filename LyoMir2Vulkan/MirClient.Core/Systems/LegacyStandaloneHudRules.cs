using MirClient.Core.Scenes;

namespace MirClient.Core.Systems;

public static class LegacyStandaloneHudRules
{
    public const bool ModernStatusBarFallbackEnabled = false;

    public static bool ShouldDrawModernStatusBarFallback(MirSceneId sceneId, bool abilitySet) =>
        ModernStatusBarFallbackEnabled &&
        abilitySet &&
        sceneId != MirSceneId.Play;
}
