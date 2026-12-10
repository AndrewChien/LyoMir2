using MirClient.Core.Scenes;
using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public static class LegacyDeathScreenRules
{
    public static bool IsSelfDeathScreenActive(ActorMarker self)
    {
        if (self.Action == Grobal2.SM_ALIVE)
            return false;

        return self.IsDead ||
               self.Action is Grobal2.SM_DEATH or Grobal2.SM_NOWDEATH or Grobal2.SM_SKELETON;
    }

    public static bool ShouldApplySceneGrayscale(MirSceneId sceneId, bool hasMyself, ActorMarker self) =>
        sceneId == MirSceneId.Play &&
        hasMyself &&
        IsSelfDeathScreenActive(self);

    public static bool ShouldDrawOverheadHealthBars(bool deathScreenActive) => !deathScreenActive;

    public static bool ShouldForceSceneSpriteGrayscale(bool deathScreenActive, bool drawingSceneLayer) =>
        deathScreenActive && drawingSceneLayer;

    public static bool ShouldForceSceneOverlaySpriteGrayscale(bool deathScreenActive) => false;

    public static bool ShouldForceUiSpriteGrayscale(bool deathScreenActive) => false;

    public static bool ShouldForceUiTextGrayscale(bool deathScreenActive) => false;
}
