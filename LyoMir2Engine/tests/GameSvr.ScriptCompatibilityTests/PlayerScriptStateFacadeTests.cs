using System.Reflection;
using GameSvr.Scripting;
using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class PlayerScriptStateFacadeTests
{
    [Fact]
    public void BoundContextReadsLiveAuthorityAndReusesPrimaryFacade()
    {
        TPlayObject player = CreatePlayer();
        var context = new ScriptContext(player);

        PlayerScriptStateFacade facade = Assert.IsType<PlayerScriptStateFacade>(context.PlayerState);
        Assert.Same(facade, context.ForPlayer(player));
        Assert.True(facade.TryRead(out PlayerScriptHotState first));
        Assert.Equal(150, first.Health);
        Assert.Equal(70, first.Mana);
        Assert.Equal(11, first.X);
        Assert.Equal(4, first.Level);

        player.m_WAbil.HP = 125;
        player.m_nCurrX = 19;
        Assert.Equal(150, first.Health);
        Assert.Equal(11, first.X);

        PlayerScriptHotState second = facade.Read();
        Assert.Equal(125, second.Health);
        Assert.Equal(19, second.X);
    }

    [Fact]
    public void HealthAndManaWritesChangeAuthorityBeforeProjectionRefresh()
    {
        TPlayObject player = CreatePlayer();
        using var host = new PlayerEcsProjectionHost(
            new PlayerEcsProjectionOptions(PlayerEcsProjectionMode.Projection, MaxPlayers: 2));
        var players = new List<TPlayObject> { player };
        host.ProcessTick(players);
        Assert.True(host.TryGetSnapshot(player, out PlayerProjectionSnapshot before));

        var context = new ScriptContext(player);
        Assert.True(context.PlayerState.ChangeHealth('+', 25));
        Assert.True(context.PlayerState.ChangeMana('-', 20));
        Assert.Equal(175, player.m_WAbil.HP);
        Assert.Equal(50, player.m_WAbil.MP);

        Assert.True(host.TryGetSnapshot(player, out PlayerProjectionSnapshot stale));
        Assert.Equal(before.Vitals, stale.Vitals);
        Assert.Equal(150, stale.Vitals.Health);
        Assert.Equal(70, stale.Vitals.Mana);

        host.ProcessTick(players);
        Assert.True(host.TryGetSnapshot(player, out PlayerProjectionSnapshot refreshed));
        Assert.Equal(175, refreshed.Vitals.Health);
        Assert.Equal(50, refreshed.Vitals.Mana);
    }

    [Fact]
    public void PublicFacadeContractDoesNotExposeDomainOrEcsStorageReferences()
    {
        Type facadeType = typeof(PlayerScriptStateFacade);
        Type snapshotType = typeof(PlayerScriptHotState);
        const BindingFlags publicMembers = BindingFlags.Instance | BindingFlags.Public;

        Assert.Empty(facadeType.GetConstructors(publicMembers));
        Assert.DoesNotContain(facadeType.GetProperties(publicMembers), property => IsForbidden(property.PropertyType));
        Assert.DoesNotContain(facadeType.GetMethods(publicMembers), method =>
            IsForbidden(method.ReturnType) || method.ReturnType.IsByRef ||
            method.GetParameters().Any(parameter => IsForbidden(parameter.ParameterType)));
        Assert.DoesNotContain(snapshotType.GetProperties(publicMembers), property => IsForbidden(property.PropertyType));
    }

    [Fact]
    public void ProductionScriptsDoNotReadPlayerEcsHotFieldsDirectly()
    {
        string root = FindRepositoryRoot();
        string[] scriptRoots =
        {
            Path.Combine(root, "src", "GameSvr", "CSharpScripts"),
            Path.Combine(root, "src", "GameSvr", "DataAssets", "Envir", "CSharpScripts")
        };
        string[] forbiddenTokens =
        {
            ".m_WAbil",
            ".m_Abil",
            ".m_nCurrX",
            ".m_nCurrY",
            ".m_nTargetX",
            ".m_nTargetY",
            ".m_dwHitTick",
            ".m_nNextHitTime",
            ".m_btDirection",
            ".m_nViewRange",
            ".m_nWalkSpeed",
            ".m_nWalkStep",
            ".m_nWalkCount",
            ".m_dwWalkTick",
            ".m_btHitPoint",
            ".m_btSpeedPoint",
            ".m_boDeath",
            ".m_boGhost",
            ".m_TargetCret",
            ".m_sMapName",
            ".m_sMapFileName"
        };

        var violations = new List<string>();
        foreach (string scriptRoot in scriptRoots)
        {
            foreach (string file in Directory.EnumerateFiles(scriptRoot, "*.cs", SearchOption.AllDirectories))
            {
                string source = File.ReadAllText(file);
                foreach (string token in forbiddenTokens)
                {
                    if (source.Contains(token, StringComparison.Ordinal))
                    {
                        violations.Add(Path.GetRelativePath(root, file) + ": " + token);
                    }
                }
            }
        }

        Assert.Empty(violations);
    }

    private static bool IsForbidden(Type type)
    {
        Type candidate = type.IsByRef || type.IsArray ? type.GetElementType()! : type;
        string name = candidate.FullName ?? candidate.Name;
        return typeof(TBaseObject).IsAssignableFrom(candidate) ||
               name.StartsWith("DefaultEcs.", StringComparison.Ordinal) ||
               name.Contains("Chunk", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("EntitySet", StringComparison.Ordinal) ||
               name.Contains("PlayerProjection", StringComparison.Ordinal) ||
               name.EndsWith("Component", StringComparison.Ordinal);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("无法定位 LyoMir2.sln。");
    }

    private static TPlayObject CreatePlayer()
    {
        return new TPlayObject
        {
            m_sMapName = "facade-map",
            m_sMapFileName = "facade-map-file",
            m_nCurrX = 11,
            m_nCurrY = 12,
            m_btDirection = 3,
            m_nTargetX = 21,
            m_nTargetY = 22,
            m_Abil = new TAbility { Level = 4 },
            m_WAbil = new TAbility
            {
                HP = 150,
                MaxHP = 200,
                MP = 70,
                MaxMP = 100,
                DC = 0x00140008,
                MC = 0x00120007,
                SC = 0x00100006,
                AC = 0x000F0005,
                MAC = 0x000E0004
            }
        };
    }
}
