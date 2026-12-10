using System.Reflection;
using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class MonsterPathfindingProductionTests
{
    [Fact]
    public void AuthorityBatchesThenAppliesRouteAroundWall()
    {
        using VisibilityGridShadowHost host = CreateHost(MonsterPathfindingRolloutMode.Authority);
        Install(host);
        Envirnoment environment = CreateEnvironment("path-authority", 6, 5);
        SetTerrain(environment, 2, 1, SpatialTerrainKind.HighWall);
        AnimalObject monster = CreateMonster(environment, 1, 1);
        AddActor(environment, monster);

        Assert.True(host.TryMoveMonsterWithPathfinding(monster, 4, 1));
        Assert.Equal((short)1, monster.m_nCurrX);
        Assert.Equal(1, host.ProcessPathfindingBatchForTests());
        Assert.True(host.TryMoveMonsterWithPathfinding(monster, 4, 1));

        Assert.NotEqual(((short)1, (short)1), (monster.m_nCurrX, monster.m_nCurrY));
        Assert.NotEqual(((short)2, (short)1), (monster.m_nCurrX, monster.m_nCurrY));
        Assert.Equal(1, host.PathfindingMetrics.AuthorityApplied);
        Assert.Equal(1, host.PathfindingMetrics.BatchesProcessed);
        Assert.Equal(0, host.PathfindingMetrics.LegacyFallbacks);
    }

    [Fact]
    public void AsyncCommitRejectsStaleGenerationBeforeApplyingResult()
    {
        using VisibilityGridShadowHost host = CreateHost(MonsterPathfindingRolloutMode.Authority);
        Install(host);
        Envirnoment environment = CreateEnvironment("path-generation", 6, 5);
        AnimalObject monster = CreateMonster(environment, 1, 1);
        AddActor(environment, monster);

        Assert.True(host.TryMoveMonsterWithPathfinding(monster, 4, 1));
        Assert.Equal(1, host.ProcessPathfindingBatchForTests());
        Assert.Equal(1, environment.DeleteFromMap(1, 1, CellType.OS_MOVINGOBJECT, monster));
        host.CompareLegacy(monster, includeItems: false, includeEvents: false, excludeDeath: false);
        AddActor(environment, monster);

        Assert.True(host.TryMoveMonsterWithPathfinding(monster, 4, 1));
        Assert.Equal((short)1, monster.m_nCurrX);
        Assert.True(host.PathfindingMetrics.GenerationRejects >= 1);
    }

    [Fact]
    public void AsyncCommitRejectsChangedMapVersionAndQueuesFreshRequest()
    {
        using VisibilityGridShadowHost host = CreateHost(MonsterPathfindingRolloutMode.Authority);
        Install(host);
        Envirnoment environment = CreateEnvironment("path-map-version", 6, 5);
        AnimalObject monster = CreateMonster(environment, 1, 1);
        AddActor(environment, monster);

        Assert.True(host.TryMoveMonsterWithPathfinding(monster, 4, 1));
        Assert.Equal(1, host.ProcessPathfindingBatchForTests());
        Assert.True(environment.SpatialLayers.TrySetLayer(5, 4, SpatialCellLayer.ClosedDoor, true));

        Assert.True(host.TryMoveMonsterWithPathfinding(monster, 4, 1));
        Assert.Equal((short)1, monster.m_nCurrX);
        Assert.Equal(1, host.PathfindingMetrics.MapVersionRejects);
        Assert.Equal(2, host.PathfindingMetrics.RequestsAccepted);
        Assert.Equal(2, host.PathfindingMetrics.SnapshotRebuilds);
    }

    [Fact]
    public void ShadowSubmitsValidationWorkButNeverConsumesMovementAuthority()
    {
        using VisibilityGridShadowHost host = CreateHost(MonsterPathfindingRolloutMode.Shadow);
        Install(host);
        Envirnoment environment = CreateEnvironment("path-shadow", 6, 5);
        AnimalObject monster = CreateMonster(environment, 1, 1);
        AddActor(environment, monster);

        Assert.False(host.TryMoveMonsterWithPathfinding(monster, 4, 1));
        Assert.Equal(1, host.ProcessPathfindingBatchForTests());
        Assert.False(host.TryMoveMonsterWithPathfinding(monster, 4, 1));
        Assert.Equal(0, host.PathfindingMetrics.AuthorityApplied);
        Assert.Equal((short)1, monster.m_nCurrX);
    }

    [Fact]
    public void SnapshotCapacityAndRequestCapacityFallBackWithoutDroppingLegacyMovement()
    {
        var options = new MonsterPathfindingOptions(
            MonsterPathfindingRolloutMode.Authority,
            RequestCapacity: 1,
            ResultCapacity: 1,
            BatchSize: 1,
            CacheCapacity: 16,
            MaxExpandedNodes: 64,
            MaxMapSnapshots: 1,
            RequestTimeoutMilliseconds: 1_000,
            StartWorker: false);
        using var host = new VisibilityGridShadowHost(
            new VisibilityGridOptions(VisibilityGridRolloutMode.Disabled, 8, 8),
            MonsterTargetSearchOptions.Disabled,
            options);
        Install(host);
        Envirnoment first = CreateEnvironment("path-cap-one", 4, 4);
        Envirnoment second = CreateEnvironment("path-cap-two", 4, 4);
        AnimalObject firstMonster = CreateMonster(first, 1, 1);
        AnimalObject secondMonster = CreateMonster(second, 1, 1);
        AddActor(first, firstMonster);
        AddActor(second, secondMonster);

        Assert.True(host.TryMoveMonsterWithPathfinding(firstMonster, 3, 3));
        Assert.False(host.TryMoveMonsterWithPathfinding(secondMonster, 3, 3));
        Assert.Equal(1, host.PathfindingMetrics.SnapshotRejections);
        Assert.True(host.PathfindingMetrics.LegacyFallbacks >= 1);
    }

    [Fact]
    public void EnvironmentOptionsAreExplicitAndBounded()
    {
        string[] names =
        {
            "LYOMIR_MONSTER_PATHFINDING_MODE",
            "LYOMIR_MONSTER_PATH_REQUEST_CAPACITY",
            "LYOMIR_MONSTER_PATH_BATCH_SIZE"
        };
        string?[] previous = names.Select(Environment.GetEnvironmentVariable).ToArray();
        try
        {
            Environment.SetEnvironmentVariable(names[0], "authority");
            Environment.SetEnvironmentVariable(names[1], "128");
            Environment.SetEnvironmentVariable(names[2], "32");
            MonsterPathfindingOptions options = MonsterPathfindingOptions.FromEnvironment();
            Assert.Equal(MonsterPathfindingRolloutMode.Authority, options.Mode);
            Assert.Equal(128, options.RequestCapacity);
            Assert.Equal(32, options.BatchSize);

            Environment.SetEnvironmentVariable(names[1], "1");
            Environment.SetEnvironmentVariable(names[2], "999999");
            options = MonsterPathfindingOptions.FromEnvironment();
            Assert.Equal(2_048, options.RequestCapacity);
            Assert.Equal(64, options.BatchSize);
        }
        finally
        {
            for (int i = 0; i < names.Length; i++)
            {
                Environment.SetEnvironmentVariable(names[i], previous[i]);
            }
        }
    }

    private static VisibilityGridShadowHost CreateHost(MonsterPathfindingRolloutMode mode) =>
        new(
            new VisibilityGridOptions(VisibilityGridRolloutMode.Disabled, 32, 8),
            MonsterTargetSearchOptions.Disabled,
            new MonsterPathfindingOptions(mode, 16, 16, 4, 32, 256, 8, 1_000, StartWorker: false));

    private static void Install(VisibilityGridShadowHost host)
    {
        VisibilityGridBridge.Install(host);
        MonsterPathfindingBridge.Install(host);
    }

    private static AnimalObject CreateMonster(Envirnoment environment, short x, short y) => new()
    {
        m_PEnvir = environment,
        m_sMapName = environment.sMapName,
        m_nCurrX = x,
        m_nCurrY = y,
        m_btRaceServer = Grobal2.RC_ANIMAL,
        m_nTargetX = 4,
        m_nTargetY = 1
    };

    private static void AddActor(Envirnoment environment, TBaseObject actor) =>
        Assert.Same(actor, environment.AddToMap(actor.m_nCurrX, actor.m_nCurrY, CellType.OS_MOVINGOBJECT, actor));

    private static Envirnoment CreateEnvironment(string name, short width, short height)
    {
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

    private static void SetTerrain(Envirnoment environment, int x, int y, SpatialTerrainKind terrain)
    {
        Assert.True(environment.SpatialLayers.TrySetTerrain(x, y, terrain));
        FieldInfo field = typeof(Envirnoment).GetField("MapCellArray", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var cells = (MapCellinfo[])field.GetValue(environment)!;
        cells[x * environment.wHeight + y].Attribute = terrain switch
        {
            SpatialTerrainKind.HighWall => CellAttribute.HighWall,
            SpatialTerrainKind.LowWall => CellAttribute.LowWall,
            _ => CellAttribute.Walk
        };
    }
}
