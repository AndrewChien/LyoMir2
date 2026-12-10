using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class TBaseObjectEcsFacadeProductionTests
{
    [Fact]
    public void PlayerFacadeKeepsDomainObjectAsOnlyWriteAuthority()
    {
        using var host = new PlayerEcsProjectionHost(
            new PlayerEcsProjectionOptions(PlayerEcsProjectionMode.Projection, 2));
        var player = new TPlayObject
        {
            m_nCurrX = 11,
            m_nCurrY = 12,
            m_WAbil = new TAbility { HP = 100, MaxHP = 120, MP = 30, MaxMP = 40 }
        };
        var players = new List<TPlayObject> { player };
        host.ProcessTick(players);
        TBaseObjectEcsFacadeBridge.InstallPlayer(host);

        Assert.True(player.TryGetEcsFacadeHandle(out TBaseObjectEcsHandle handle));
        Assert.True(TBaseObject.TryGetEcsFacadeSnapshot(handle, out TBaseObjectEcsSnapshot before));
        Assert.Equal(TBaseObjectAuthorityOwner.DomainObject, before.AuthorityOwner);
        Assert.Equal(TBaseObjectWriteRoute.DomainApi, before.WriteRoute);
        Assert.Equal(100, before.CurrentHealth);

        player.m_WAbil.HP = 75;
        Assert.True(TBaseObject.TryGetEcsFacadeSnapshot(handle, out TBaseObjectEcsSnapshot staleProjection));
        Assert.Equal(100, staleProjection.CurrentHealth);
        host.ProcessTick(players);
        Assert.True(TBaseObject.TryGetEcsFacadeSnapshot(handle, out TBaseObjectEcsSnapshot refreshed));
        Assert.Equal(75, refreshed.CurrentHealth);
    }

    [Fact]
    public void MonsterFacadeKeepsEcsAsCrossTickAuthorityAndRejectsShadowMode()
    {
        var monster = Monster();
        var spawn = new MonGenInfo
        {
            nX = 10,
            nY = 20,
            nRange = 8,
            CertList = new List<TBaseObject> { monster }
        };
        var spawns = new List<MonGenInfo> { spawn };
        using var host = new MonsterEcsShadowHost(
            Definitions(),
            new MonsterEcsRolloutOptions(MonsterEcsRolloutMode.Authority, 4, 4));
        Assert.True(host.BeginAuthorityTick(spawns, 100));
        Assert.True(host.CompleteAuthorityTick(spawns, 100).Matched);
        TBaseObjectEcsFacadeBridge.InstallMonster(host);

        Assert.True(monster.TryGetEcsFacadeHandle(out TBaseObjectEcsHandle handle));
        Assert.True(TBaseObject.TryGetEcsFacadeSnapshot(handle, out TBaseObjectEcsSnapshot snapshot));
        Assert.Equal(TBaseObjectAuthorityOwner.EcsWorld, snapshot.AuthorityOwner);
        Assert.Equal(TBaseObjectWriteRoute.EcsCommandBuffer, snapshot.WriteRoute);
        Assert.Equal(100, snapshot.CurrentHealth);

        monster.m_WAbil.HP = 1;
        Assert.True(TBaseObject.TryGetEcsFacadeSnapshot(handle, out snapshot));
        Assert.Equal(100, snapshot.CurrentHealth);
        Assert.True(host.BeginAuthorityTick(spawns, 120));
        Assert.Equal((ushort)100, monster.m_WAbil.HP);
        Assert.True(host.CompleteAuthorityTick(spawns, 120).Matched);

        using var shadow = new MonsterEcsShadowHost(
            Definitions(),
            new MonsterEcsRolloutOptions(MonsterEcsRolloutMode.Shadow, 4, 4));
        shadow.BeginTick();
        Assert.True(shadow.Observe(monster, spawn, 1));
        Assert.True(shadow.CompleteTick().Matched);
        Assert.False(shadow.TryGetFacadeHandle(monster, out _));
    }

    [Fact]
    public void FacadeReadsAllocateZeroBytesAndDoNotExposeDefaultEcsStorage()
    {
        using var host = new PlayerEcsProjectionHost(
            new PlayerEcsProjectionOptions(PlayerEcsProjectionMode.Projection, 2));
        var player = new TPlayObject { m_WAbil = new TAbility { HP = 100, MaxHP = 100 } };
        host.ProcessTick(new List<TPlayObject> { player });
        Assert.True(host.TryGetFacadeHandle(player, out TBaseObjectEcsHandle handle));
        for (var index = 0; index < 64; index++) Assert.True(host.TryGetFacadeSnapshot(handle, out _));

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < 10_000; index++)
        {
            if (!host.TryGetFacadeSnapshot(handle, out _)) throw new InvalidOperationException();
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        foreach (System.Reflection.MethodInfo method in typeof(TBaseObjectEcsFacadePolicy).GetMethods())
        {
            string signature = $"{method.ReturnType.FullName} {string.Join(',', method.GetParameters().Select(parameter => parameter.ParameterType.FullName))}";
            Assert.DoesNotContain("DefaultEcs", signature, StringComparison.Ordinal);
            Assert.False(method.ReturnType.IsByRef);
        }
    }

    [Fact]
    public void ProductionUserEngineInstallsBothFacadeRoutesAndLegacyApiStaysStorageOpaque()
    {
        string playerIntegration = File.ReadAllText(RepositoryPath(
            "GameSvr", "UsrSystem", "UsrEngn.PlayerEcsProjection.cs"));
        string monsterIntegration = File.ReadAllText(RepositoryPath(
            "GameSvr", "UsrSystem", "UsrEngn.MonsterEcsShadow.cs"));

        Assert.Contains("TBaseObjectEcsFacadeBridge.InstallPlayer", playerIntegration, StringComparison.Ordinal);
        Assert.Contains("TBaseObjectEcsFacadeBridge.InstallMonster", monsterIntegration, StringComparison.Ordinal);
        System.Reflection.MethodInfo handleMethod = typeof(TBaseObject).GetMethod(
            "TryGetEcsFacadeHandle",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        System.Reflection.MethodInfo snapshotMethod = typeof(TBaseObject).GetMethod(
            "TryGetEcsFacadeSnapshot",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
        Assert.NotNull(handleMethod);
        Assert.NotNull(snapshotMethod);
        string signatures = $"{handleMethod} {snapshotMethod}";
        Assert.DoesNotContain("DefaultEcs", signatures, StringComparison.Ordinal);
        Assert.DoesNotContain("EntitySet", signatures, StringComparison.Ordinal);
        Assert.DoesNotContain("World", signatures, StringComparison.Ordinal);
    }

    private static List<TMonInfo> Definitions() => new()
    {
        new TMonInfo
        {
            sName = "稻草人",
            wLevel = 1,
            wHP = 100,
            wDC = 10,
            wAC = 5,
            wWalkWait = 500,
            wWalkSpeed = 250,
            wAttackSpeed = 1000,
            wCoolEye = 12
        }
    };

    private static AnimalObject Monster() => new()
    {
        m_sCharName = "稻草人",
        m_sMapName = "0",
        m_nCurrX = 11,
        m_nCurrY = 21,
        m_nTargetX = 11,
        m_nTargetY = 21,
        m_nRunTime = 250,
        m_dwSearchTime = 500,
        m_nNextHitTime = 500,
        m_WAbil = new TAbility { HP = 100, MaxHP = 100, DC = 10, AC = 5, MAC = 4 }
    };

    private static string RepositoryPath(params string[] segments) =>
        Path.Combine(new[] { FindRepositoryRoot() }.Concat(segments).ToArray());

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln"))) return directory.FullName;
        }

        throw new DirectoryNotFoundException("Unable to locate the repository root.");
    }
}
