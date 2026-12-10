namespace Performance.LoadTests.Scenarios;

internal static class ScenarioCatalog
{
    public static IReadOnlyList<ILoadScenario> All { get; } =
    [
        new MovementVisibilityScenario(),
        new MonsterAiScenario(),
        new GroupBattleScriptScenario(),
        new LoginPersistenceScenario()
    ];
}
