namespace GameSvr.ScriptCompatibilityTests;

public sealed class M5AuthorityAcceptanceTests
{
    [Fact]
    public void WorldObjectAuthorityHydratesBeforeInputsAndCommitsAfterOutputs()
    {
        string engine = Read("src", "GameSvr", "UsrSystem", "UsrEngn.cs");
        string integration = Read("src", "GameSvr", "UsrSystem", "UsrEngn.WorldObjectEcsShadow.cs");

        int begin = engine.IndexOf("BeginWorldObjectEcsAuthority();", StringComparison.Ordinal);
        int inputs = engine.IndexOf("WorldStage.Inputs", StringComparison.Ordinal);
        int outputs = engine.IndexOf("WorldStage.Outputs", StringComparison.Ordinal);
        int complete = engine.IndexOf("CompleteWorldObjectEcsAuthority();", StringComparison.Ordinal);
        Assert.True(begin >= 0 && begin < inputs);
        Assert.True(outputs >= 0 && outputs < complete);
        Assert.Contains("EffectiveWorldObjectEcsMode", integration, StringComparison.Ordinal);
        Assert.Contains("IsAuthorityActive", integration, StringComparison.Ordinal);
        Assert.Contains("MonsterEcsRolloutMode.Disabled", integration, StringComparison.Ordinal);
    }

    [Fact]
    public void MonsterMovementAndAiHaveIndependentAuthorityRollbacks()
    {
        string engine = Read("src", "GameSvr", "UsrSystem", "UsrEngn.cs");
        string monsterAuthority = Read("src", "GameSvr", "UsrSystem", "UsrEngn.MonsterEcsShadow.cs");
        string scheduler = Read("src", "GameSvr", "UsrSystem", "UsrEngn.MonsterAiScheduler.cs");
        string animal = Read("src", "GameSvr", "Actors", "TAnimalObject.cs");
        string pathfinding = Read("src", "GameSvr", "Simulation", "MonsterPathfindingBridge.cs");

        Assert.Contains("BeginMonsterEcsAuthority();", engine, StringComparison.Ordinal);
        Assert.Contains("CompleteMonsterEcsAuthority();", engine, StringComparison.Ordinal);
        Assert.Contains("BeginAuthorityTick", monsterAuthority, StringComparison.Ordinal);
        Assert.Contains("CompleteAuthorityTick", monsterAuthority, StringComparison.Ordinal);
        Assert.Contains("TryProcessScheduledMonsters", scheduler, StringComparison.Ordinal);
        Assert.Contains("MonsterAiSchedulerMode.Authority", scheduler, StringComparison.Ordinal);
        Assert.Contains("MonsterPathfindingBridge.TryMove", animal, StringComparison.Ordinal);
        Assert.Contains("MonsterPathfindingRolloutMode.Authority", pathfinding, StringComparison.Ordinal);
    }

    [Fact]
    public void M5AcceptanceRecordsItsHistoricalMigrationBoundary()
    {
        string todo = Read("极致性能与统一假人架构改造TODO.md");

        Assert.Contains("- [x] M5：切地面物/效果，再切怪物移动与 AI。", todo, StringComparison.Ordinal);
        Assert.Contains("召唤物/投射物等全量首批实体仍属后续项", todo, StringComparison.Ordinal);
    }

    private static string Read(params string[] segments) => File.ReadAllText(RepositoryPath(segments));

    private static string RepositoryPath(params string[] segments) =>
        Path.Combine(new[] { FindRepositoryRoot() }.Concat(segments).ToArray());

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }
        }
        throw new DirectoryNotFoundException("Unable to locate the repository root.");
    }
}
