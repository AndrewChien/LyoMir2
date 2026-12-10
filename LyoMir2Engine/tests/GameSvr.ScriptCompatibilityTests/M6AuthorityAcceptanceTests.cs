using GameSvr.Simulation;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class M6AuthorityAcceptanceTests
{
    [Fact]
    public void CombatAuthorityCoversDataStagesAndFixedDeathConsumers()
    {
        string engine = Read("src", "GameSvr", "UsrSystem", "UsrEngn.VisibilityGrid.cs");
        string actor = Read("src", "GameSvr", "Actors", "TBaseObject.cs");
        string actorBase = Read("src", "GameSvr", "Actors", "TBaseObject.Base.cs");
        string animal = Read("src", "GameSvr", "Actors", "TAnimalObject.cs");
        string pipeline = Read("src", "GameSvr", "Simulation", "CombatPipelineBridge.cs");
        string events = Read("src", "GameSvr", "Simulation", "CombatDomainEventBridge.cs");

        Assert.Contains("CombatPipelineBridge.Install", engine, StringComparison.Ordinal);
        Assert.Contains("CombatDomainEventBridge.Install", engine, StringComparison.Ordinal);
        Assert.Contains("CombatPipelineBridge.TryResolvePhysicalHit", actor, StringComparison.Ordinal);
        Assert.Contains("CombatPipelineBridge.TryResolveMagicHit", actor, StringComparison.Ordinal);
        Assert.Contains("CombatPipelineBridge.TryApplyDamage", actor, StringComparison.Ordinal);
        Assert.Contains("CombatPipelineBridge.TryApplyDeath", actorBase, StringComparison.Ordinal);
        Assert.Contains("CombatDomainEventBridge.TryApplyDeath", actorBase, StringComparison.Ordinal);
        Assert.Contains("CombatPipelineBridge.TryApplyHit", animal, StringComparison.Ordinal);
        Assert.Contains("CombatPipelineRolloutMode.Authority", pipeline, StringComparison.Ordinal);
        Assert.Contains("CombatDomainEventRolloutMode.Authority", events, StringComparison.Ordinal);
    }

    [Fact]
    public void BuffAuthorityUsesDueMasksAndPreservesArrayFacadeRollback()
    {
        string engine = Read("src", "GameSvr", "UsrSystem", "UsrEngn.BuffScheduler.cs");
        string actor = Read("src", "GameSvr", "Actors", "TBaseObject.BuffScheduler.cs");
        string host = Read("src", "GameSvr", "Simulation", "CompactBuffSchedulerHost.cs");

        Assert.Contains("BuffSchedulerBridge.Install", engine, StringComparison.Ordinal);
        Assert.Contains("AdvanceBuffScheduler", engine, StringComparison.Ordinal);
        Assert.Contains("CompleteBuffSchedulerAuthority", engine, StringComparison.Ordinal);
        Assert.Contains("BuffSchedulerBridge.TryTakeAuthorityDue", actor, StringComparison.Ordinal);
        Assert.Contains("ProcessAuthorityBuffDue", actor, StringComparison.Ordinal);
        Assert.Contains("ProcessLegacyTimedStatuses", actor, StringComparison.Ordinal);
        Assert.Contains("BuffSchedulerRolloutMode.Authority", host, StringComparison.Ordinal);
        Assert.Contains("BuffSchedulerRolloutMode.Disabled", host, StringComparison.Ordinal);
    }

    [Fact]
    public void VisibilityAuthorityIsWiredToAllThreeProductionObserverTypes()
    {
        string actor = Read("src", "GameSvr", "Actors", "TBaseObject.ViewRange.cs");
        string player = Read("src", "GameSvr", "Players", "TPlayObject.Base.cs");
        string robot = Read("src", "GameSvr", "RobotPlay", "RobotPlayObject.Base.cs");
        string host = Read("src", "GameSvr", "Simulation", "VisibilityGridShadowHost.cs");

        Assert.Contains("VisibilityGridBridge.TryApplyAuthority", actor, StringComparison.Ordinal);
        Assert.Contains("includeItems: true, includeEvents: true", player, StringComparison.Ordinal);
        Assert.Contains("includeItems: true, includeEvents: true", robot, StringComparison.Ordinal);
        Assert.Contains("VisibilityGridRolloutMode.Authority", host, StringComparison.Ordinal);
        Assert.Contains("RequiresResync", host, StringComparison.Ordinal);
    }

    [Fact]
    public void PlayerComplexStateRemainsDomainOwned()
    {
        PlayerStateCategory[] categories =
        {
            PlayerStateCategory.Inventory,
            PlayerStateCategory.Storage,
            PlayerStateCategory.UnlimitedStorage,
            PlayerStateCategory.Equipment,
            PlayerStateCategory.Trade,
            PlayerStateCategory.MailAndParcels,
            PlayerStateCategory.Quests,
            PlayerStateCategory.Guild,
            PlayerStateCategory.ShopAndEconomy,
            PlayerStateCategory.NetworkSession,
            PlayerStateCategory.ScriptContext
        };

        Assert.All(categories, category =>
        {
            PlayerComponentizationAssessment assessment = PlayerComponentizationPolicy.AssessCurrent(category);
            Assert.Equal(PlayerComponentizationDisposition.KeepDomainOwned, assessment.Disposition);
            Assert.NotEqual(PlayerComponentizationEvidence.None, assessment.BlockingEvidence);
        });
        Assert.Equal(7, PlayerComponentizationPolicy.GetApprovedProjectionComponents().Length);
    }

    [Fact]
    public void M6AcceptanceKeepsPlayerComplexDomainsSeparate()
    {
        string todo = Read("极致性能与统一假人架构改造TODO.md");

        Assert.Contains("- [x] M6：切战斗/Buff/视野；玩家复杂领域暂保留对象模型。", todo,
            StringComparison.Ordinal);
        Assert.Contains("玩家只保留七类热状态投影", todo, StringComparison.Ordinal);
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
