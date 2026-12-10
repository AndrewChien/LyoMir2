using System.Runtime.CompilerServices;
using System.Text.Json;
using GameSvr.Simulation;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class TargetArchitectureEcsDomainBoundaryAcceptanceTests
{
    [Fact]
    public void InventoryCoversEveryCurrentHighFrequencyAuthorityAndPlayerOwnershipCategory()
    {
        using JsonDocument inventory = JsonDocument.Parse(Read(
            "docs", "Architecture", "Inventories", "TargetEcsDomainBoundary.json"));
        JsonElement root = inventory.RootElement;

        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.True(root.GetProperty("complete").GetBoolean());
        Assert.Equal(
            ["monster-and-summon", "ground-item-and-magic-effect", "buff-and-dot", "projectile"],
            ReadStrings(root.GetProperty("highFrequencyAuthorities"), "id"));
        Assert.Equal(
            ["Identity", "Transform", "VisibilitySummary", "Movement", "Vitals", "CombatHotState", "RuntimeFlags"],
            ReadStrings(root.GetProperty("playerHotProjection")));
        Assert.Equal(
            ["Inventory", "Storage", "UnlimitedStorage", "Equipment", "Trade", "MailAndParcels",
             "Quests", "Guild", "ShopAndEconomy", "NetworkSession", "ScriptContext"],
            ReadStrings(root.GetProperty("playerDomainOwned")));

        foreach (JsonElement authority in root.GetProperty("highFrequencyAuthorities").EnumerateArray())
        {
            Assert.Equal("Authority", authority.GetProperty("authorityValue").GetString());
            Assert.Equal(["Shadow", "Disabled"], ReadStrings(authority.GetProperty("rollbackValues")));
            Assert.False(string.IsNullOrWhiteSpace(authority.GetProperty("featureFlag").GetString()));
            Assert.False(string.IsNullOrWhiteSpace(authority.GetProperty("crossTickOwner").GetString()));
        }
    }

    [Fact]
    public void ProductionWiringContainsAllFourBoundedAuthorityGroups()
    {
        string engine = Read("src", "GameSvr", "UsrSystem", "UsrEngn.cs");
        string monsterIntegration = Read("src", "GameSvr", "UsrSystem", "UsrEngn.MonsterEcsShadow.cs");
        string monsterHost = Read("src", "GameSvr", "Simulation", "MonsterEcsShadowHost.cs");
        string worldObjectIntegration = Read("src", "GameSvr", "UsrSystem", "UsrEngn.WorldObjectEcsShadow.cs");
        string worldObjectHost = Read("src", "GameSvr", "Simulation", "WorldObjectEcsShadowHost.cs");
        string buffIntegration = Read("src", "GameSvr", "UsrSystem", "UsrEngn.BuffScheduler.cs");
        string buffHost = Read("src", "GameSvr", "Simulation", "CompactBuffSchedulerHost.cs");
        string visibilityIntegration = Read("src", "GameSvr", "UsrSystem", "UsrEngn.VisibilityGrid.cs");
        string projectileWorld = Read("src", "GameSvr.Simulation", "DefaultEcsProjectileWorld.cs");
        string actor = Read("src", "GameSvr", "Actors", "TBaseObject.cs");

        Assert.Contains("BeginMonsterEcsAuthority();", engine, StringComparison.Ordinal);
        Assert.Contains("CompleteMonsterEcsAuthority();", engine, StringComparison.Ordinal);
        Assert.Contains("new MonsterEcsShadowHost", monsterIntegration, StringComparison.Ordinal);
        Assert.Contains("MasterExternalObjectId", monsterHost, StringComparison.Ordinal);
        Assert.Contains("m_btSlaveMakeLevel", monsterHost, StringComparison.Ordinal);

        Assert.Contains("new WorldObjectEcsShadowHost", worldObjectIntegration, StringComparison.Ordinal);
        Assert.Contains("HighVolumeEntityKind.GroundItem", worldObjectHost, StringComparison.Ordinal);
        Assert.Contains("HighVolumeEntityKind.MagicEffect", worldObjectHost, StringComparison.Ordinal);

        Assert.Contains("new CompactBuffSchedulerHost", buffIntegration, StringComparison.Ordinal);
        Assert.Contains("new CompactBuffStateStore", buffHost, StringComparison.Ordinal);
        Assert.Contains("CompleteAuthorityTick", buffIntegration, StringComparison.Ordinal);

        Assert.Contains("ProjectileAuthorityOptions.FromEnvironment", visibilityIntegration, StringComparison.Ordinal);
        Assert.Contains("AdvanceProjectileAuthority", engine, StringComparison.Ordinal);
        Assert.Contains("new ProjectileChunkedSoaStore", projectileWorld, StringComparison.Ordinal);
        Assert.Contains("ProjectileAuthorityBridge.TrySubmit", actor, StringComparison.Ordinal);
    }

    [Fact]
    public void PlayerProjectionIsUnmanagedAndComplexStateRemainsDomainOwned()
    {
        Assert.Equal(7, PlayerComponentizationPolicy.GetApprovedProjectionComponents().Length);
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<PlayerIdentityComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<TransformComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<PlayerVisibilityComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<PlayerMovementComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<PlayerVitalsComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<PlayerCombatHotComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<PlayerRuntimeFlagsComponent>());

        PlayerStateCategory[] domainOwned =
        [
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
        ];
        Assert.All(domainOwned, category =>
        {
            PlayerComponentizationAssessment assessment = PlayerComponentizationPolicy.AssessCurrent(category);
            Assert.Equal(PlayerComponentizationDisposition.KeepDomainOwned, assessment.Disposition);
            Assert.NotEqual(PlayerComponentizationEvidence.None, assessment.BlockingEvidence);
        });
    }

    [Fact]
    public void AcceptanceEvidenceKeepsPerformanceRollbackAndFutureExpansionRule()
    {
        string todo = Read("\u6781\u81f4\u6027\u80fd\u4e0e\u7edf\u4e00\u5047\u4eba\u67b6\u6784\u6539\u9020TODO.md");
        string adr = Read("docs", "Architecture", "ADR", "ADR-0163-target-ecs-domain-boundary.md");
        string report = Read("tests", "Performance", "Baselines", "target-ecs-domain-boundary-20260716.md");

        Assert.Contains(
            "- [x] \u9ad8\u9891\u540c\u6784\u5b9e\u4f53\u8fdb\u5165 ECS\uff1b\u73a9\u5bb6\u4ea4\u6613\u3001\u80cc\u5305\u3001\u884c\u4f1a\u7b49\u590d\u6742\u4f4e\u9891\u9886\u57df\u4fdd\u7559\u5bf9\u8c61/\u670d\u52a1\u6a21\u578b\u3002",
            todo,
            StringComparison.Ordinal);
        Assert.Contains("55.35%", report, StringComparison.Ordinal);
        Assert.Contains("76.66%", report, StringComparison.Ordinal);
        Assert.Contains("\u65b0\u7684\u9ad8\u9891\u540c\u6784\u5b9e\u4f53", adr, StringComparison.Ordinal);
        Assert.Contains("Shadow/Disabled", adr, StringComparison.Ordinal);
    }

    private static string[] ReadStrings(JsonElement array, string? property = null) =>
        array.EnumerateArray()
            .Select(element => property is null ? element.GetString()! : element.GetProperty(property).GetString()!)
            .ToArray();

    private static string Read(params string[] segments) =>
        File.ReadAllText(Path.Combine([FindRepositoryRoot(), .. segments]));

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln"))) return directory.FullName;
        }
        throw new DirectoryNotFoundException("LyoMir2.sln was not found.");
    }
}
