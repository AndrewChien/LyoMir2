using System.Reflection;
using System.Text;
using GameSvr.Scripting;
using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class ScriptEcsCommandBoundaryTests
{
    private static readonly string[] ForbiddenScriptTokens =
    {
        "GameSvr.Simulation",
        "DefaultEcs",
        "EntityId",
        "TransformComponent",
        "MovementComponent",
        "HealthComponent",
        "CombatComponent",
        "TargetComponent",
        "MonsterAiStateComponent",
        "CooldownComponent",
        "MonsterStatusComponent",
        "IMonsterEcsWorld",
        "MonsterEcsShadowHost"
    };

    [Fact]
    public void AuthorityFacadeDefersMutationUntilWorldPlaybackAndNextTickHydration()
    {
        using var host = CreateHost(MonsterEcsRolloutMode.Authority, enabled: true, capacity: 8, maxPerTick: 8);
        (List<MonGenInfo> spawns, AnimalObject monster) = CreateSpawnGraph();
        Assert.True(host.BeginAuthorityTick(spawns, 100));
        Assert.True(host.CompleteAuthorityTick(spawns, 100).Matched);
        MonsterScriptCommandBridge.Install(host);
        var context = new ScriptContext();

        Assert.True(context.EcsCommands.IsAvailable);
        Assert.True(context.EcsCommands.ChangeMonsterHealth(monster.ObjectId, -25));
        Assert.Equal((ushort)100, monster.m_WAbil.HP);
        Assert.Equal(1, host.ScriptEcsCommandMetrics.Pending);

        Assert.True(host.BeginAuthorityTick(spawns, 200));
        Assert.Equal((ushort)100, monster.m_WAbil.HP);
        Assert.True(host.CompleteAuthorityTick(spawns, 200).Matched);
        Assert.Equal((ushort)100, monster.m_WAbil.HP);
        Assert.Equal(0, host.ScriptEcsCommandMetrics.Pending);
        Assert.Equal(1, host.ScriptEcsCommandMetrics.Applied);

        Assert.True(host.BeginAuthorityTick(spawns, 300));
        Assert.Equal((ushort)75, monster.m_WAbil.HP);
        Assert.True(host.CompleteAuthorityTick(spawns, 300).Matched);
    }

    [Fact]
    public void AuthorityPlaybackHonorsGlobalFifoAndPerTickBudget()
    {
        using var host = CreateHost(MonsterEcsRolloutMode.Authority, enabled: true, capacity: 4, maxPerTick: 1);
        (List<MonGenInfo> spawns, AnimalObject monster) = CreateSpawnGraph();
        Assert.True(host.BeginAuthorityTick(spawns, 100));
        Assert.True(host.CompleteAuthorityTick(spawns, 100).Matched);
        MonsterScriptCommandBridge.Install(host);
        var commands = new ScriptContext().EcsCommands;

        Assert.True(commands.SetMonsterHealth(monster.ObjectId, 10, 100));
        Assert.True(commands.ChangeMonsterHealth(monster.ObjectId, 5));
        Assert.True(host.BeginAuthorityTick(spawns, 200));
        Assert.True(host.CompleteAuthorityTick(spawns, 200).Matched);
        Assert.Equal(1, host.ScriptEcsCommandMetrics.Pending);

        Assert.True(host.BeginAuthorityTick(spawns, 300));
        Assert.Equal((ushort)10, monster.m_WAbil.HP);
        Assert.True(host.CompleteAuthorityTick(spawns, 300).Matched);
        Assert.Equal(0, host.ScriptEcsCommandMetrics.Pending);

        Assert.True(host.BeginAuthorityTick(spawns, 400));
        Assert.Equal((ushort)15, monster.m_WAbil.HP);
        Assert.True(host.CompleteAuthorityTick(spawns, 400).Matched);
        ScriptEcsCommandMetrics metrics = host.ScriptEcsCommandMetrics;
        Assert.Equal(2, metrics.Submitted);
        Assert.Equal(2, metrics.Applied);
        Assert.Equal(0, metrics.Invalid);
        Assert.Equal(0, metrics.Stale);
    }

    [Fact]
    public void FacadeSynchronouslyRejectsCommandsWhenBoundedQueueIsFull()
    {
        using var host = CreateHost(MonsterEcsRolloutMode.Authority, enabled: true, capacity: 1, maxPerTick: 1);
        (List<MonGenInfo> spawns, AnimalObject monster) = CreateSpawnGraph();
        Assert.True(host.BeginAuthorityTick(spawns, 100));
        Assert.True(host.CompleteAuthorityTick(spawns, 100).Matched);
        MonsterScriptCommandBridge.Install(host);
        var commands = new ScriptContext().EcsCommands;

        Assert.True(commands.SetMonsterStatus(monster.ObjectId, 1));
        Assert.False(commands.SetMonsterStatus(monster.ObjectId, 2));
        ScriptEcsCommandMetrics metrics = host.ScriptEcsCommandMetrics;
        Assert.Equal(1, metrics.Pending);
        Assert.Equal(1, metrics.Submitted);
        Assert.Equal(1, metrics.Rejected);
    }

    [Fact]
    public void RemovedMonsterTurnsQueuedCommandIntoStaleHandle()
    {
        using var host = CreateHost(MonsterEcsRolloutMode.Authority, enabled: true, capacity: 4, maxPerTick: 4);
        (List<MonGenInfo> spawns, AnimalObject monster) = CreateSpawnGraph();
        Assert.True(host.BeginAuthorityTick(spawns, 100));
        Assert.True(host.CompleteAuthorityTick(spawns, 100).Matched);
        MonsterScriptCommandBridge.Install(host);
        Assert.True(new ScriptContext().EcsCommands.ChangeMonsterHealth(monster.ObjectId, -25));

        spawns[0].CertList.Clear();
        Assert.True(host.BeginAuthorityTick(spawns, 200));
        Assert.True(host.CompleteAuthorityTick(spawns, 200).Matched);
        ScriptEcsCommandMetrics metrics = host.ScriptEcsCommandMetrics;
        Assert.Equal(0, metrics.Applied);
        Assert.Equal(1, metrics.Stale);
        Assert.Equal(0, metrics.Pending);
        Assert.Equal((ushort)100, monster.m_WAbil.HP);
    }

    [Theory]
    [InlineData(MonsterEcsRolloutMode.Authority, false)]
    [InlineData(MonsterEcsRolloutMode.Shadow, true)]
    public void DisabledOrShadowHostCannotAcceptGameplayCommands(MonsterEcsRolloutMode mode, bool enabled)
    {
        using var host = CreateHost(mode, enabled, capacity: 4, maxPerTick: 4);
        MonsterScriptCommandBridge.Install(host);
        var commands = new ScriptContext().EcsCommands;

        Assert.False(commands.IsAvailable);
        Assert.False(commands.ChangeMonsterHealth(1, -1));
        Assert.Equal(1, host.ScriptEcsCommandMetrics.Rejected);
        Assert.Equal(0, host.ScriptEcsCommandMetrics.Pending);
    }

    [Fact]
    public void AuthorityFallbackAtomicallyDiscardsPendingCommandsAndClosesFacade()
    {
        using var host = CreateHost(MonsterEcsRolloutMode.Authority, enabled: true, capacity: 4, maxPerTick: 4);
        (List<MonGenInfo> spawns, AnimalObject monster) = CreateSpawnGraph();
        Assert.True(host.BeginAuthorityTick(spawns, 100));
        Assert.True(host.CompleteAuthorityTick(spawns, 100).Matched);
        MonsterScriptCommandBridge.Install(host);
        var commands = new ScriptContext().EcsCommands;
        Assert.True(commands.ChangeMonsterHealth(monster.ObjectId, -25));

        spawns[0].nX = 12;
        Assert.False(host.BeginAuthorityTick(spawns, 200));
        Assert.False(host.IsAuthorityActive);
        Assert.False(commands.IsAvailable);
        Assert.False(commands.ChangeMonsterHealth(monster.ObjectId, -1));
        Assert.Equal(0, host.ScriptEcsCommandMetrics.Pending);
        Assert.Equal(1, host.ScriptEcsCommandMetrics.Discarded);
        Assert.Equal((ushort)100, monster.m_WAbil.HP);
        host.CompleteAuthorityTick(spawns, 200);
    }

    [Fact]
    public void DisposeIsIdempotentAndUninstallsTheOnlyScriptBridge()
    {
        var host = CreateHost(MonsterEcsRolloutMode.Authority, enabled: true, capacity: 4, maxPerTick: 4);
        MonsterScriptCommandBridge.Install(host);
        var commands = new ScriptContext().EcsCommands;
        Assert.True(commands.IsAvailable);

        host.Dispose();
        host.Dispose();

        Assert.False(commands.IsAvailable);
        Assert.False(commands.ChangeMonsterHealth(1, -1));
    }

    [Fact]
    public void PublicFacadeSurfaceContainsOnlyScalarValuesAndNoEcsOrDomainReferences()
    {
        Type facade = typeof(ScriptEcsCommandFacade);
        Assert.Empty(facade.GetConstructors(BindingFlags.Instance | BindingFlags.Public));
        Assert.Equal(facade, typeof(ScriptContext).GetProperty(nameof(ScriptContext.EcsCommands))!.PropertyType);

        IEnumerable<Type> exposedTypes = facade
            .GetMembers(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .SelectMany(member => member switch
            {
                MethodInfo method => method.GetParameters().Select(parameter => parameter.ParameterType).Append(method.ReturnType),
                PropertyInfo property => new[] { property.PropertyType },
                _ => Array.Empty<Type>()
            });

        foreach (Type exposed in exposedTypes)
        {
            Assert.False(exposed.IsByRef);
            Assert.False(typeof(Delegate).IsAssignableFrom(exposed));
            Assert.DoesNotContain("GameSvr.Simulation", exposed.Namespace ?? string.Empty, StringComparison.Ordinal);
            Assert.DoesNotContain("DefaultEcs", exposed.Namespace ?? string.Empty, StringComparison.Ordinal);
            Assert.DoesNotContain("Component", exposed.Name, StringComparison.Ordinal);
            Assert.NotEqual(typeof(TBaseObject), exposed);
            Assert.NotEqual(typeof(AnimalObject), exposed);
            Assert.False(exposed.IsGenericType &&
                         (exposed.GetGenericTypeDefinition() == typeof(Span<>) ||
                          exposed.GetGenericTypeDefinition() == typeof(ReadOnlySpan<>)));
        }
    }

    [Fact]
    public void DynamicScriptsCanSubmitThroughFacadeButCannotReferenceSimulationAssembly()
    {
        string root = CreateTemporaryDirectory();
        try
        {
            var compiler = new ScriptCompiler { CacheEnabled = false };
            string allowedPath = Path.Combine(root, "Allowed.cs");
            File.WriteAllText(
                allowedPath,
                "public static class Allowed { public static bool Run(ScriptContext context) => context.EcsCommands.ChangeMonsterHealth(1, -1); }",
                new UTF8Encoding(false));
            ScriptCompileResult allowed = compiler.CompileFromFiles(root, new[] { allowedPath }, "ScriptEcsAllowed", debugBuild: false);
            Assert.True(allowed.Success, string.Join(Environment.NewLine, allowed.Diagnostics));

            File.Delete(allowedPath);
            string forbiddenPath = Path.Combine(root, "Forbidden.cs");
            File.WriteAllText(
                forbiddenPath,
                "using E = GameSvr.Simulation.EntityId; public static class Forbidden { public static E Read() => default; public static global::GameSvr.Simulation.EntityId ReadQualified() => default; }",
                new UTF8Encoding(false));
            ScriptCompileResult forbidden = compiler.CompileFromFiles(root, new[] { forbiddenPath }, "ScriptEcsForbidden", debugBuild: false);
            Assert.False(forbidden.Success);
            Assert.Contains(forbidden.Diagnostics, diagnostic => diagnostic.Id == "LYOSCRIPT001");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void ProductionCSharpScriptsDoNotReferenceEcsWorldEntitiesOrComponents()
    {
        string repositoryRoot = FindRepositoryRoot();
        string[] scriptRoots =
        {
            Path.Combine(repositoryRoot, "src", "GameSvr", "CSharpScripts"),
            Path.Combine(repositoryRoot, "src", "GameSvr", "DataAssets", "Envir", "CSharpScripts")
        };
        var violations = new List<string>();
        foreach (string scriptRoot in scriptRoots)
        {
            foreach (string path in Directory.EnumerateFiles(scriptRoot, "*.cs", SearchOption.AllDirectories))
            {
                string source = File.ReadAllText(path);
                foreach (string token in ForbiddenScriptTokens)
                {
                    if (source.Contains(token, StringComparison.Ordinal))
                    {
                        violations.Add(Path.GetRelativePath(repositoryRoot, path) + ": " + token);
                    }
                }
            }
        }

        Assert.Empty(violations);
    }

    private static MonsterEcsShadowHost CreateHost(
        MonsterEcsRolloutMode mode,
        bool enabled,
        int capacity,
        int maxPerTick) =>
        new(
            Definitions(),
            new MonsterEcsRolloutOptions(mode, 8, 8),
            new ScriptEcsCommandOptions(enabled, capacity, maxPerTick));

    private static (List<MonGenInfo> Spawns, AnimalObject Monster) CreateSpawnGraph()
    {
        var monster = new AnimalObject
        {
            m_sCharName = "???",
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
        var spawn = new MonGenInfo
        {
            nX = 10,
            nY = 20,
            nRange = 8,
            CertList = new List<TBaseObject> { monster }
        };
        return (new List<MonGenInfo> { spawn }, monster);
    }

    private static List<TMonInfo> Definitions() => new()
    {
        new TMonInfo
        {
            sName = "???",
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

    private static string CreateTemporaryDirectory()
    {
        string path = Path.Combine(Path.GetTempPath(), "LyoMir2", "ScriptEcsBoundary", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }
            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate repository root containing LyoMir2.sln.");
    }
}
