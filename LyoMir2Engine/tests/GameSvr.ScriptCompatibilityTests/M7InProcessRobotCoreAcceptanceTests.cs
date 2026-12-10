using Robot.GameSvrAdapter;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class M7InProcessRobotCoreAcceptanceTests
{
    [Fact]
    public void InProcessHostingIsDefaultAndProtocolHostingRequiresExplicitOptIn()
    {
        RobotHostSelection defaults = RobotHostingPolicy.Resolve(null);
        RobotHostSelection invalid = RobotHostingPolicy.Resolve("unexpected");
        RobotHostSelection protocol = RobotHostingPolicy.Resolve("protocol");

        Assert.True(defaults.UsesInProcessAdapter);
        Assert.True(invalid.UsesInProcessAdapter);
        Assert.False(invalid.IsValid);
        Assert.True(protocol.UsesProtocolAdapter);
        Assert.True(protocol.IsExplicit);
    }

    [Fact]
    public void RobotLifecycleCallsSharedCoreFromTheProductionThinkCycle()
    {
        string lifecycle = Read("src", "GameSvr", "RobotPlay", "RobotPlayObject.Base.cs");
        string shared = Read("src", "GameSvr", "RobotPlay", "RobotPlayObject.SharedCore.cs");
        int runStart = lifecycle.IndexOf("public override void Run()", StringComparison.Ordinal);
        int runEnd = lifecycle.IndexOf("private void ClearInvalidSharedRobotCoreTarget", runStart, StringComparison.Ordinal);
        string run = lifecycle[runStart..runEnd];
        Assert.Contains("RunSharedRobotCoreDecision();", run, StringComparison.Ordinal);
        Assert.Contains("GameSvrRobotPerceptionSnapshot", shared, StringComparison.Ordinal);
        Assert.Contains("_sharedRobotCoreAdapter.Decide(perception)", shared, StringComparison.Ordinal);
        Assert.DoesNotContain("Rollout", shared, StringComparison.Ordinal);
        Assert.DoesNotContain("Thinking()", run, StringComparison.Ordinal);
        Assert.DoesNotContain("SearchTarget()", run, StringComparison.Ordinal);
    }

    [Fact]
    public void AuthoritativeCommandsUseTheSharedWorldInputQueueAndWorldThreadExecutor()
    {
        string shared = Read("src", "GameSvr", "RobotPlay", "RobotPlayObject.SharedCore.cs");
        string engine = Read("src", "GameSvr", "UsrSystem", "UsrEngn.cs");
        string buffer = Read("src", "GameSvr", "Simulation", "WorldCommandBuffer.cs");

        Assert.Contains("_sharedRobotCoreCommandSink.TrySubmit", shared, StringComparison.Ordinal);
        Assert.Contains("M2Share.UserEngine.EnqueueRobotCommand", shared, StringComparison.Ordinal);
        Assert.Contains("_worldCommandBuffer.TryEnqueueRobotInput", engine, StringComparison.Ordinal);
        Assert.Contains("PlayerInputKind.RobotCommand", engine, StringComparison.Ordinal);
        Assert.Contains("robot.ApplySharedRobotCoreCommand", engine, StringComparison.Ordinal);
        Assert.Contains("Channel.CreateBounded<PlayerInputCommand>", buffer, StringComparison.Ordinal);
        Assert.Contains("PlayerInputCommand.FromRobotCommand", buffer, StringComparison.Ordinal);
    }

    [Fact]
    public void AuthoritativeDecisionSliceCannotDirectlyMutateWorldState()
    {
        string source = Read("src", "GameSvr", "RobotPlay", "RobotPlayObject.SharedCore.cs");
        int start = source.IndexOf("private void RunSharedRobotCoreDecision", StringComparison.Ordinal);
        int end = source.IndexOf("internal bool ApplySharedRobotCoreCommand", start, StringComparison.Ordinal);
        string decisionSlice = source[start..end];

        Assert.DoesNotContain("Rollout", decisionSlice, StringComparison.Ordinal);
        Assert.DoesNotContain("SetTargetCreat(", decisionSlice, StringComparison.Ordinal);
        Assert.DoesNotContain("AttackTarget(", decisionSlice, StringComparison.Ordinal);
        Assert.DoesNotContain("WalkTo(", decisionSlice, StringComparison.Ordinal);
        Assert.DoesNotContain("SearchPickUpItem_PickUpItem(", decisionSlice, StringComparison.Ordinal);
    }

    [Fact]
    public void M7AcceptanceKeepsLegacyRetirementSeparate()
    {
        string todo = Read("极致性能与统一假人架构改造TODO.md");

        Assert.Contains("- [x] M7：接入 `Robot.Core`，先迁移 GameSvr 进程内假人。", todo,
            StringComparison.Ordinal);
        Assert.Contains("旧兼容行为的最终删除保留到 M11", todo, StringComparison.Ordinal);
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
