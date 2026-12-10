namespace GameSvr.ScriptCompatibilityTests;

public sealed class TargetArchitectureTickBoundaryAcceptanceTests
{
    [Fact]
    public void ProductionTickUsesBoundedInputDeferredStructuralAndBatchedOutputBoundaries()
    {
        string root = FindRepositoryRoot();
        string engine = Read(root, "GameSvr", "UsrSystem", "UsrEngn.cs");
        string worldBuffer = Read(root, "GameSvr", "Simulation", "WorldCommandBuffer.cs");
        string outputPipeline = Read(root, "GameSvr", "Simulation", "BroadcastOutputPipeline.cs");
        string monsterBuffer = Read(root, "GameSvr.Simulation", "MonsterEntityCommandBuffer.cs");
        string worldObjectBuffer = Read(root, "GameSvr.Simulation", "HighVolumeEntityCommandBuffer.cs");
        string monsterRunner = Read(root, "GameSvr.Simulation", "MonsterEcsShadowRunner.cs");
        string worldObjectRunner = Read(root, "GameSvr.Simulation", "HighVolumeEntityShadowRunner.cs");

        Assert.Contains("Channel.CreateBounded<PlayerInputCommand>", worldBuffer, StringComparison.Ordinal);
        Assert.Contains("Channel.CreateBounded<WorldDomainCommand>", worldBuffer, StringComparison.Ordinal);
        Assert.Contains("_outputEntries = new WorldOutputQueueEntry[outputCapacity]", worldBuffer, StringComparison.Ordinal);
        Assert.Contains("LYOMIR2_WORLD_COMMAND_BUFFERS", worldBuffer, StringComparison.Ordinal);
        Assert.Contains("LYOMIR2_BROADCAST_BATCHING", outputPipeline, StringComparison.Ordinal);

        AssertOrderedOccurrences(
            engine,
            "BeginWorldObjectEcsAuthority();",
            "BeginMonsterEcsAuthority();",
            "DrainWorldDomainCommands();",
            "DrainWorldInputs();",
            "ProcessHumans();",
            "DrainCombatPipeline();",
            "ProcessMonsters();",
            "ProcessWorldObjectEcsShadow();",
            "ProcessVisibilityMapMaintenance();",
            "DrainWorldOutputs();",
            "CompleteBuffSchedulerAuthority();",
            "CompleteWorldObjectEcsAuthority();",
            "CompleteMonsterEcsAuthority();");

        Assert.Contains("private readonly MonsterStructuralCommand[] _commands;", monsterBuffer, StringComparison.Ordinal);
        Assert.Contains("private readonly HighVolumeStructuralCommand[] _commands;", worldObjectBuffer, StringComparison.Ordinal);
        AssertOrderedOccurrences(monsterRunner, "StructuralChanges.TrySpawn", "ApplyStructuralChanges();");
        AssertOrderedOccurrences(worldObjectRunner, "StructuralChanges.TryUpsert", "ApplyStructuralChanges();");
        AssertOrderedOccurrences(outputPipeline, "commandBuffer.DrainOutputs", "FlushAll();");
    }

    [Fact]
    public void AcceptanceEvidenceKeepsScopeAndRollbackExplicit()
    {
        string root = FindRepositoryRoot();
        string todo = Read(root, "\u6781\u81f4\u6027\u80fd\u4e0e\u7edf\u4e00\u5047\u4eba\u67b6\u6784\u6539\u9020TODO.md");
        string adr = Read(root, "Architecture", "ADR", "ADR-0162-target-tick-boundary-pipeline.md");
        string report = Read(root, "Performance", "Baselines", "target-tick-boundary-acceptance-20260716.md");

        Assert.Contains(
            "- [x] \u8f93\u5165\u5728 Tick \u8fb9\u754c\u6279\u91cf\u5438\u6536\uff0cSystem \u5206\u9636\u6bb5\u6267\u884c\uff0c\u7ed3\u6784\u53d8\u5316\u5ef6\u8fdf\u6279\u91cf\u63d0\u4ea4\uff0c\u8f93\u51fa\u6279\u91cf\u751f\u6210\u3002",
            todo,
            StringComparison.Ordinal);
        Assert.Contains("LYOMIR2_WORLD_COMMAND_BUFFERS=0", adr, StringComparison.Ordinal);
        Assert.Contains("\u4e0d\u628a\u5730\u56fe\u5206\u7247 PoC \u8ba1\u5165\u672c\u9879", adr, StringComparison.Ordinal);
        Assert.Contains("752.4 ns/Tick", report, StringComparison.Ordinal);
        Assert.Contains("1.390 us", report, StringComparison.Ordinal);
        Assert.Contains("0 B", report, StringComparison.Ordinal);
    }

    private static void AssertOrderedOccurrences(string source, params string[] values)
    {
        int offset = 0;
        foreach (string value in values)
        {
            int index = source.IndexOf(value, offset, StringComparison.Ordinal);
            Assert.True(index >= 0, $"Missing ordered production contract: {value}");
            offset = index + value.Length;
        }
    }

    private static string Read(string root, params string[] segments) =>
        File.ReadAllText(Path.Combine([root, .. segments]));

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LyoMir2.sln")))
            {
                return current.FullName;
            }
            current = current.Parent;
        }
        throw new DirectoryNotFoundException("LyoMir2.sln was not found.");
    }
}
