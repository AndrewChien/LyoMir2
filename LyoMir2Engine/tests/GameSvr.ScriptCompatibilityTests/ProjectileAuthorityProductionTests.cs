using System.Reflection;
using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class ProjectileAuthorityProductionTests
{
    [Fact]
    public void AuthorityReplacesActorDelayListAndAppliesGenerationSafeImpact()
    {
        ObjectManager previous = M2Share.ObjectManager;
        using VisibilityGridShadowHost host = CreateHost(ProjectileAuthorityMode.Authority, 8, 8);
        try
        {
            Install(host);
            M2Share.ObjectManager = new ObjectManager();
            Envirnoment environment = CreateEnvironment("projectile-authority");
            AnimalObject caster = CreateActor(environment, 1, 1);
            AnimalObject target = CreateActor(environment, 5, 1);
            target.m_WAbil.MAC = 0;
            AddActor(environment, caster);
            AddActor(environment, target);
            M2Share.ObjectManager.Add(caster.ObjectId, caster);
            M2Share.ObjectManager.Add(target.ObjectId, target);
            int start = HUtil32.GetTickCount();

            caster.SendDelayMsg(
                caster,
                Grobal2.RM_DELAYMAGIC,
                24,
                HUtil32.MakeLong(target.m_nCurrX, target.m_nCurrY),
                2,
                target.ObjectId,
                string.Empty,
                200);

            Assert.DoesNotContain(caster.m_MsgList, message => message.wIdent == Grobal2.RM_DELAYMAGIC);
            Assert.Equal(1, host.ProjectileMetrics.Pending);
            host.AdvanceProjectileAuthority(ProjectileExecutionPhase.Monster, unchecked(start + 100));
            Assert.Equal(1, host.ProjectileMetrics.Alive);
            Assert.DoesNotContain(target.m_MsgList, message => message.wIdent == Grobal2.RM_MAGSTRUCK);

            host.AdvanceProjectileAuthority(ProjectileExecutionPhase.Monster, unchecked(start + 300));

            SendMessage impact = Assert.Single(target.m_MsgList, message => message.wIdent == Grobal2.RM_MAGSTRUCK);
            Assert.Equal(20, impact.nParam1);
            Assert.Same(caster, impact.BaseObject);
            Assert.Equal(0, host.ProjectileMetrics.Alive);
            Assert.Equal(1, host.ProjectileMetrics.AuthorityApplied);
            Assert.Equal(0, host.ProjectileMetrics.CapacityFallbacks);
            Assert.Equal(0, host.ProjectileMetrics.IdentityRejections);
        }
        finally
        {
            ProjectileAuthorityBridge.Uninstall(host);
            VisibilityGridBridge.Uninstall(host);
            M2Share.ObjectManager = previous;
        }
    }

    [Fact]
    public void ShadowProjectsLifecycleButKeepsLegacyDelayMessageAuthoritative()
    {
        ObjectManager previous = M2Share.ObjectManager;
        using VisibilityGridShadowHost host = CreateHost(ProjectileAuthorityMode.Shadow, 8, 8);
        try
        {
            Install(host);
            M2Share.ObjectManager = new ObjectManager();
            Envirnoment environment = CreateEnvironment("projectile-shadow");
            AnimalObject caster = CreateActor(environment, 1, 1);
            AnimalObject target = CreateActor(environment, 4, 1);
            AddActor(environment, caster);
            AddActor(environment, target);
            M2Share.ObjectManager.Add(caster.ObjectId, caster);
            M2Share.ObjectManager.Add(target.ObjectId, target);
            int start = HUtil32.GetTickCount();

            caster.SendDelayMsg(
                caster,
                Grobal2.RM_DELAYMAGIC,
                12,
                HUtil32.MakeLong(4, 1),
                2,
                target.ObjectId,
                string.Empty,
                200);

            Assert.Contains(caster.m_MsgList, message => message.wIdent == Grobal2.RM_DELAYMAGIC);
            host.AdvanceProjectileAuthority(ProjectileExecutionPhase.Monster, unchecked(start + 300));
            Assert.Equal(1, host.ProjectileMetrics.ShadowProjected);
            Assert.Equal(0, host.ProjectileMetrics.AuthorityApplied);
            Assert.DoesNotContain(target.m_MsgList, message => message.wIdent == Grobal2.RM_MAGSTRUCK);
        }
        finally
        {
            ProjectileAuthorityBridge.Uninstall(host);
            VisibilityGridBridge.Uninstall(host);
            M2Share.ObjectManager = previous;
        }
    }

    [Fact]
    public void DestroyedTargetGenerationIsRejectedWithoutHittingReplacement()
    {
        ObjectManager previous = M2Share.ObjectManager;
        using VisibilityGridShadowHost host = CreateHost(ProjectileAuthorityMode.Authority, 8, 8);
        try
        {
            Install(host);
            M2Share.ObjectManager = new ObjectManager();
            Envirnoment environment = CreateEnvironment("projectile-generation");
            AnimalObject caster = CreateActor(environment, 1, 1);
            AnimalObject target = CreateActor(environment, 4, 1);
            AddActor(environment, caster);
            AddActor(environment, target);
            M2Share.ObjectManager.Add(caster.ObjectId, caster);
            M2Share.ObjectManager.Add(target.ObjectId, target);
            int start = HUtil32.GetTickCount();
            caster.SendDelayMsg(
                caster,
                Grobal2.RM_DELAYMAGIC,
                12,
                HUtil32.MakeLong(4, 1),
                2,
                target.ObjectId,
                string.Empty,
                200);
            host.AdvanceProjectileAuthority(ProjectileExecutionPhase.Monster, start);

            Assert.Equal(1, environment.DeleteFromMap(4, 1, CellType.OS_MOVINGOBJECT, target));
            host.CompareLegacy(caster, includeItems: false, includeEvents: false, excludeDeath: false);
            host.AdvanceProjectileAuthority(ProjectileExecutionPhase.Monster, unchecked(start + 300));

            Assert.DoesNotContain(target.m_MsgList, message => message.wIdent == Grobal2.RM_MAGSTRUCK);
            Assert.Equal(1, host.ProjectileMetrics.IdentityRejections);
            Assert.Equal(0, host.ProjectileMetrics.AuthorityApplied);
        }
        finally
        {
            ProjectileAuthorityBridge.Uninstall(host);
            VisibilityGridBridge.Uninstall(host);
            M2Share.ObjectManager = previous;
        }
    }

    [Fact]
    public void CapacityFailureFallsBackCurrentAndFutureSubmissionsToLegacy()
    {
        ObjectManager previous = M2Share.ObjectManager;
        using VisibilityGridShadowHost host = CreateHost(ProjectileAuthorityMode.Authority, 1, 1);
        try
        {
            Install(host);
            M2Share.ObjectManager = new ObjectManager();
            Envirnoment environment = CreateEnvironment("projectile-capacity");
            AnimalObject caster = CreateActor(environment, 1, 1);
            AnimalObject target = CreateActor(environment, 4, 1);
            AddActor(environment, caster);
            AddActor(environment, target);
            M2Share.ObjectManager.Add(caster.ObjectId, caster);
            M2Share.ObjectManager.Add(target.ObjectId, target);

            Submit(caster, target);
            Submit(caster, target);
            Submit(caster, target);

            Assert.Equal(2, caster.m_MsgList.Count(message => message.wIdent == Grobal2.RM_DELAYMAGIC));
            Assert.True(host.ProjectileMetrics.Degraded);
            Assert.Equal(1, host.ProjectileMetrics.CapacityFallbacks);
            Assert.Equal(1, host.ProjectileMetrics.IdentityRejections);
        }
        finally
        {
            ProjectileAuthorityBridge.Uninstall(host);
            VisibilityGridBridge.Uninstall(host);
            M2Share.ObjectManager = previous;
        }
    }

    [Fact]
    public void EnvironmentOptionsAreExplicitAndBounded()
    {
        string[] names =
        {
            "LYOMIR_PROJECTILE_MODE",
            "LYOMIR_PROJECTILE_MAX_ENTITIES",
            "LYOMIR_PROJECTILE_SUBMISSION_CAPACITY",
            "LYOMIR_PROJECTILE_MAX_SPAWNS_PER_STAGE"
        };
        string?[] previous = names.Select(Environment.GetEnvironmentVariable).ToArray();
        try
        {
            Environment.SetEnvironmentVariable(names[0], "authority");
            Environment.SetEnvironmentVariable(names[1], "128");
            Environment.SetEnvironmentVariable(names[2], "96");
            Environment.SetEnvironmentVariable(names[3], "80");
            ProjectileAuthorityOptions options = ProjectileAuthorityOptions.FromEnvironment();
            Assert.Equal(ProjectileAuthorityMode.Authority, options.Mode);
            Assert.Equal(128, options.MaxProjectiles);
            Assert.Equal(96, options.SubmissionCapacity);
            Assert.Equal(80, options.MaxSpawnsPerStage);

            Environment.SetEnvironmentVariable(names[1], "1");
            Environment.SetEnvironmentVariable(names[2], "9999999");
            options = ProjectileAuthorityOptions.FromEnvironment();
            Assert.Equal(65_536, options.MaxProjectiles);
            Assert.Equal(16_384, options.SubmissionCapacity);
        }
        finally
        {
            for (var index = 0; index < names.Length; index++)
            {
                Environment.SetEnvironmentVariable(names[index], previous[index]);
            }
        }
    }

    private static void Submit(TBaseObject caster, TBaseObject target) =>
        caster.SendDelayMsg(
            caster,
            Grobal2.RM_DELAYMAGIC,
            12,
            HUtil32.MakeLong(target.m_nCurrX, target.m_nCurrY),
            2,
            target.ObjectId,
            string.Empty,
            200);

    private static VisibilityGridShadowHost CreateHost(
        ProjectileAuthorityMode mode,
        int maxProjectiles,
        int submissionCapacity) => new(
        new VisibilityGridOptions(VisibilityGridRolloutMode.Disabled, 32, 8),
        MonsterTargetSearchOptions.Disabled,
        MonsterPathfindingOptions.Disabled,
        CombatPipelineOptions.Disabled,
        AoeSpatialOptions.Disabled,
        CombatDomainEventOptions.Disabled,
        new ProjectileAuthorityOptions(mode, maxProjectiles, submissionCapacity, submissionCapacity));

    private static void Install(VisibilityGridShadowHost host)
    {
        VisibilityGridBridge.Install(host);
        ProjectileAuthorityBridge.Install(host);
    }

    private static AnimalObject CreateActor(
        Envirnoment environment,
        short x,
        short y) => new()
    {
        m_PEnvir = environment,
        m_sMapName = environment.sMapName,
        m_nCurrX = x,
        m_nCurrY = y,
        m_btRaceServer = Grobal2.RC_ANIMAL
    };

    private static void AddActor(Envirnoment environment, TBaseObject actor) =>
        Assert.Same(actor, environment.AddToMap(
            actor.m_nCurrX,
            actor.m_nCurrY,
            CellType.OS_MOVINGOBJECT,
            actor));

    private static Envirnoment CreateEnvironment(string name)
    {
        const short width = 8;
        const short height = 8;
        var environment = new Envirnoment
        {
            sMapName = name,
            wWidth = width,
            wHeight = height
        };
        var layers = new LayeredSpatialCellIndex(width, height);
        var cells = new MapCellinfo[width * height];
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                int offset = x * height + y;
                cells[offset] = new MapCellinfo();
                cells[offset].BindSpatialIndex(layers, x, y);
            }
        }
        typeof(Envirnoment).GetField("MapCellArray", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(environment, cells);
        typeof(Envirnoment).GetProperty(nameof(Envirnoment.SpatialLayers), BindingFlags.Instance | BindingFlags.Public)!
            .SetValue(environment, layers);
        return environment;
    }
}
