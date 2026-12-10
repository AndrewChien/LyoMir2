using MirClient.Core.Scenes;

namespace MirClient.Core.Systems;

public enum LegacySceneTickBehavior
{
    RequiresAudit = -1,
    EmptyBasePlayScene = 0,
    NoDedicatedSceneAssignment = 1,
    StaticDialogOnLoginScene = 2,
    FrameDrivenPlayScene = 3
}

public static class LegacySceneTickRules
{
    public static LegacySceneTickBehavior ResolveTickBehavior(MirSceneId sceneId) =>
        sceneId switch
        {
            MirSceneId.Loading => LegacySceneTickBehavior.NoDedicatedSceneAssignment,
            MirSceneId.SelectCountry => LegacySceneTickBehavior.NoDedicatedSceneAssignment,
            MirSceneId.LoginNotice => LegacySceneTickBehavior.EmptyBasePlayScene,
            MirSceneId.SelectServer => LegacySceneTickBehavior.StaticDialogOnLoginScene,
            MirSceneId.Intro => LegacySceneTickBehavior.FrameDrivenPlayScene,
            MirSceneId.Login => LegacySceneTickBehavior.FrameDrivenPlayScene,
            MirSceneId.SelectCharacter => LegacySceneTickBehavior.FrameDrivenPlayScene,
            MirSceneId.Play => LegacySceneTickBehavior.FrameDrivenPlayScene,
            _ => LegacySceneTickBehavior.RequiresAudit
        };

    public static bool ShouldRunSceneTick(MirSceneId sceneId) =>
        ResolveTickBehavior(sceneId) == LegacySceneTickBehavior.FrameDrivenPlayScene;
}
