using System.Reflection;
using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

[Collection(Phase3FixedMapShardWorkerCollection.Name)]
public sealed class Phase3ProductionCrossMapTransferTests
{
    [Fact]
    public void ProductionEndpointCommitsFiveStageTransferAndBalancesMapMembership()
    {
        using var pool = CreatePool();
        var source = CreateEnvironment("TX-SOURCE");
        var target = CreateEnvironment("TX-TARGET");
        AnimalObject actor = CreateActor(source, 5, 5);
        AddActor(source, actor);
        var service = new ProductionCrossMapTransferService(pool);
        var routeCalls = 0;

        bool moved = service.TryTransfer(actor, target, 7, 8, 10, () =>
        {
            routeCalls++;
            return true;
        });

        Assert.True(moved);
        Assert.Equal(1, routeCalls);
        Assert.False(ContainsActor(source, 5, 5, actor));
        Assert.True(ContainsActor(target, 7, 8, actor));
        Assert.Same(target, actor.m_PEnvir);
        Assert.Equal(target.sMapName, actor.m_sMapName);
        Assert.Equal(target.m_sMapFileName, actor.m_sMapFileName);
        Assert.Equal((short)7, actor.m_nCurrX);
        Assert.Equal((short)8, actor.m_nCurrY);
        Assert.Equal(0, source.MonCount);
        Assert.Equal(1, target.MonCount);
        Assert.True(actor.m_boAddToMaped);
        Assert.False(actor.m_boDelFormMaped);
        Assert.Equal(0, Volatile.Read(ref actor.m_nCrossMapTransferFrozen));
        Assert.Equal(0, service.ActiveContextCount);
        Assert.Equal(0, service.RetainedExecutionCount);
    }

    [Fact]
    public void RouteRejectionRollsBackSourceTargetRouteCountsAndFreeze()
    {
        using var pool = CreatePool();
        var source = CreateEnvironment("TX-ROLLBACK-SOURCE");
        var target = CreateEnvironment("TX-ROLLBACK-TARGET");
        AnimalObject actor = CreateActor(source, 3, 4);
        AddActor(source, actor);
        var service = new ProductionCrossMapTransferService(pool);

        bool moved = service.TryTransfer(actor, target, 9, 10, 20, () => false);

        Assert.False(moved);
        Assert.True(ContainsActor(source, 3, 4, actor));
        Assert.False(ContainsActor(target, 9, 10, actor));
        Assert.Same(source, actor.m_PEnvir);
        Assert.Equal(source.sMapName, actor.m_sMapName);
        Assert.Equal(source.m_sMapFileName, actor.m_sMapFileName);
        Assert.Equal((short)3, actor.m_nCurrX);
        Assert.Equal((short)4, actor.m_nCurrY);
        Assert.Equal(1, source.MonCount);
        Assert.Equal(0, target.MonCount);
        Assert.True(actor.m_boAddToMaped);
        Assert.False(actor.m_boDelFormMaped);
        Assert.Equal(0, Volatile.Read(ref actor.m_nCrossMapTransferFrozen));
        Assert.Equal(0, service.ActiveContextCount);
        Assert.Equal(0, service.RetainedExecutionCount);
    }

    [Fact]
    public void TargetImportFailureUnfreezesAndLeavesSourceUntouched()
    {
        using var pool = CreatePool();
        var source = CreateEnvironment("TX-IMPORT-SOURCE");
        var target = CreateEnvironment("TX-IMPORT-TARGET");
        AnimalObject actor = CreateActor(source, 2, 2);
        AddActor(source, actor);
        var service = new ProductionCrossMapTransferService(pool);
        var routeCalls = 0;

        bool moved = service.TryTransfer(actor, target, -1, 1, 30, () =>
        {
            routeCalls++;
            return true;
        });

        Assert.False(moved);
        Assert.Equal(0, routeCalls);
        Assert.True(ContainsActor(source, 2, 2, actor));
        Assert.Same(source, actor.m_PEnvir);
        Assert.Equal(1, source.MonCount);
        Assert.Equal(0, target.MonCount);
        Assert.True(actor.m_boAddToMaped);
        Assert.False(actor.m_boDelFormMaped);
        Assert.Equal(0, Volatile.Read(ref actor.m_nCrossMapTransferFrozen));
        Assert.Equal(0, service.ActiveContextCount);
        Assert.Equal(0, service.RetainedExecutionCount);
    }

    [Fact]
    public void RepeatedTransfersKeepSequenceMonotonicWithoutRetainingTransactions()
    {
        using var pool = CreatePool();
        var mapA = CreateEnvironment("TX-LOOP-A");
        var mapB = CreateEnvironment("TX-LOOP-B");
        AnimalObject actor = CreateActor(mapA, 4, 4);
        AddActor(mapA, actor);
        var service = new ProductionCrossMapTransferService(pool);

        for (int index = 1; index <= 64; index++)
        {
            Envirnoment target = ReferenceEquals(actor.m_PEnvir, mapA) ? mapB : mapA;
            Assert.True(service.TryTransfer(actor, target, 4, 4, index, () => true));
            Assert.Equal(0, service.ActiveContextCount);
            Assert.Equal(0, service.RetainedExecutionCount);
        }

        Assert.Equal(64, service.LastSequence);
        Assert.Same(mapA, actor.m_PEnvir);
        Assert.True(ContainsActor(mapA, 4, 4, actor));
        Assert.False(ContainsActor(mapB, 4, 4, actor));
        Assert.Equal(1, mapA.MonCount);
        Assert.Equal(0, mapB.MonCount);
    }

    [Fact]
    public void FrozenActorRejectsTransactionExternalMapWrites()
    {
        var source = CreateEnvironment("TX-FROZEN-SOURCE");
        var target = CreateEnvironment("TX-FROZEN-TARGET");
        AnimalObject actor = CreateActor(source, 6, 6);
        AddActor(source, actor);
        Volatile.Write(ref actor.m_nCrossMapTransferFrozen, 1);
        try
        {
            Assert.Throws<InvalidOperationException>(() =>
                source.MoveToMovingObject(6, 6, actor, 7, 6, false));
            Assert.Throws<InvalidOperationException>(() =>
                source.DeleteFromMap(6, 6, CellType.OS_MOVINGOBJECT, actor));
            Assert.Throws<InvalidOperationException>(() =>
                target.AddToMap(8, 8, CellType.OS_MOVINGOBJECT, actor));
        }
        finally
        {
            Volatile.Write(ref actor.m_nCrossMapTransferFrozen, 0);
        }

        Assert.True(ContainsActor(source, 6, 6, actor));
        Assert.False(ContainsActor(source, 7, 6, actor));
        Assert.False(ContainsActor(target, 8, 8, actor));
        Assert.Equal(1, source.MonCount);
        Assert.Equal(0, target.MonCount);
    }

    [Fact]
    public void FeatureFlagDefaultsOffAndAcceptsDocumentedTrueValues()
    {
        string name = CrossMapTransactionFeature.EnvironmentVariable;
        string? previous = Environment.GetEnvironmentVariable(name);
        try
        {
            Environment.SetEnvironmentVariable(name, null);
            Assert.False(CrossMapTransactionFeature.IsEnabled);
            foreach (string enabled in new[] { "1", "true", "TRUE", "on", "ON" })
            {
                Environment.SetEnvironmentVariable(name, enabled);
                Assert.True(CrossMapTransactionFeature.IsEnabled);
            }
            foreach (string disabled in new[] { "0", "false", "FALSE", "off", "OFF", "invalid" })
            {
                Environment.SetEnvironmentVariable(name, disabled);
                Assert.False(CrossMapTransactionFeature.IsEnabled);
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, previous);
        }
    }

    [Fact]
    public void SpaceMoveProductionPathIsFeatureGatedAndDoesNotRepeatRouteHookAfterAttempt()
    {
        string root = FindRepositoryRoot();
        string source = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Actors", "TBaseObject.cs"));
        string engine = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.CrossMapTransfers.cs"));

        Assert.Contains("CrossMapTransactionsEnabled == true", source, StringComparison.Ordinal);
        Assert.Contains("TryExecuteCrossMapTransfer(", source, StringComparison.Ordinal);
        Assert.Contains("transactionRouteValidationAttempted = true", source, StringComparison.Ordinal);
        Assert.Contains("!transactionAttempted || !transactionRouteValidationAttempted", source, StringComparison.Ordinal);
        Assert.Contains("Volatile.Read(ref m_nCrossMapTransferFrozen)", source, StringComparison.Ordinal);
        Assert.Contains("ProductionCrossMapTransferService", engine, StringComparison.Ordinal);
    }

    private static MapShardWorkerPool CreatePool() => new(new MapShardWorkerPoolOptions(
        2,
        64,
        TimeSpan.FromSeconds(5)));

    private static AnimalObject CreateActor(Envirnoment environment, short x, short y) => new()
    {
        m_PEnvir = environment,
        m_sMapName = environment.sMapName,
        m_sMapFileName = environment.m_sMapFileName,
        m_nCurrX = x,
        m_nCurrY = y,
        m_btRaceServer = Grobal2.RC_ANIMAL
    };

    private static void AddActor(Envirnoment environment, TBaseObject actor)
    {
        // TBaseObject 构造器沿用旧代码，初始成员位为 true；首次实际入图前必须按生产注册路径复位。
        actor.m_boAddToMaped = false;
        actor.m_boDelFormMaped = true;
        Assert.Same(actor, environment.AddToMap(
            actor.m_nCurrX,
            actor.m_nCurrY,
            CellType.OS_MOVINGOBJECT,
            actor));
    }

    private static bool ContainsActor(
        Envirnoment environment,
        short x,
        short y,
        TBaseObject actor)
    {
        var success = false;
        MapCellinfo cell = environment.GetMapCellInfo(x, y, ref success);
        return success
               && cell?.ObjList != null
               && cell.ObjList.Any(entry => entry.CellType == CellType.OS_MOVINGOBJECT
                                            && ReferenceEquals(entry.CellObj, actor));
    }

    private static Envirnoment CreateEnvironment(string name, short width = 16, short height = 16)
    {
        var environment = new Envirnoment
        {
            sMapName = name,
            m_sMapFileName = name + ".map",
            nServerIndex = 0,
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
        typeof(Envirnoment).GetProperty(
                nameof(Envirnoment.SpatialLayers),
                BindingFlags.Instance | BindingFlags.Public)!
            .SetValue(environment, layers);
        return environment;
    }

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

        throw new DirectoryNotFoundException("找不到 LyoMir2.sln。");
    }
}
