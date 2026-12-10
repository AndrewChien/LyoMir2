using GameSvr.Runtime;
using System.Reflection;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class M9PersistenceGlobalServiceAcceptanceTests
{
    private static readonly string[] LegacyRuntimeRoots =
    {
        "ShooterRuntime",
        "AreaFlagRuntime",
        "GmeRuntime",
        "EventMapRuntime",
        "ItemEventRuntime",
        "DuelChallengeRuntime",
        "NationRuntime",
        "EctypeRuntime"
    };

    [Fact]
    public void WorldSavePathCapturesDetachedSnapshotsBeforeBoundedSubmission()
    {
        string engine = Read("src", "GameSvr", "UsrSystem", "UsrEngn.cs");
        string factory = Read("src", "GameSvr", "Persistence", "CharacterSaveSnapshotFactory.cs");
        string frontEngine = Read("src", "GameSvr", "Services", "FrnEngn.cs");
        string submission = Slice(
            frontEngine,
            "public void AddToSaveRcdList(TSaveRcd SaveRcd)",
            "internal bool TryEnqueueDeferredPersistenceWrite(");

        Assert.Contains("return CharacterSaveSnapshotFactory.Capture(PlayObject);", engine,
            StringComparison.Ordinal);
        Assert.Contains("ProtoBufDecoder.Serialize", factory, StringComparison.Ordinal);
        Assert.Contains("ProtoBufDecoder.DeSerialize", factory, StringComparison.Ordinal);
        Assert.Contains("_persistenceWrites.TryEnqueueOrCoalesce", submission, StringComparison.Ordinal);
        Assert.Contains("PersistenceWriteDomain.Character", submission, StringComparison.Ordinal);
        Assert.DoesNotContain("PendingSaveJournal", submission, StringComparison.Ordinal);
        Assert.DoesNotContain("HumDataService", submission, StringComparison.Ordinal);
        Assert.DoesNotContain("File.", submission, StringComparison.Ordinal);
    }

    [Fact]
    public void SevenBoundedDomainsUseIndependentCriticalAndBestEffortWorkers()
    {
        var queues = new PersistenceWriteQueueSet(new PersistenceWriteQueueOptions());
        PersistenceWriteQueueMetrics[] metrics = queues.GetAllMetrics();
        string frontEngine = Read("src", "GameSvr", "Services", "FrnEngn.cs");

        Assert.Equal(Enum.GetValues<PersistenceWriteDomain>().Length, metrics.Length);
        Assert.Equal(7, metrics.Length);
        Assert.All(metrics, metric =>
        {
            Assert.True(metric.Capacity > 0);
            Assert.Equal(0, metric.Depth);
            Assert.True(metric.Accepting);
        });
        Assert.Contains("Name = \"GameSvr-CriticalPersistence\"", frontEngine, StringComparison.Ordinal);
        Assert.Contains("Name = \"GameSvr-BestEffortPersistence\"", frontEngine, StringComparison.Ordinal);
        Assert.Contains("domain == PersistenceWriteDomain.Character || domain == PersistenceWriteDomain.Account",
            frontEngine, StringComparison.Ordinal);
        Assert.DoesNotContain(
            "ProcessBestEffortWriteQueues();",
            Slice(frontEngine, "private void ProcessGameDate()", "public bool IsFull()"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void SameKeyLeasesAndSafeCoalescingPreserveMonotonicOrder()
    {
        var queues = new PersistenceWriteQueueSet(new PersistenceWriteQueueOptions());
        Assert.True(queues.TryEnqueue(
            PersistenceWriteDomain.Character,
            "stable-account",
            "SaveCharacterSnapshot",
            new object(),
            out PersistenceWriteEnvelope first,
            out _));
        Assert.True(queues.TryEnqueueOrCoalesce(
            PersistenceWriteDomain.Character,
            "STABLE-ACCOUNT",
            "SaveCharacterSnapshot",
            new object(),
            _ => true,
            out PersistenceWriteEnvelope coalesced,
            out PersistenceWriteEnvelope superseded,
            out _));

        Assert.Same(first, superseded);
        Assert.Equal(first.Sequence, coalesced.Sequence);
        Assert.Equal(first.Revision + 1, coalesced.Revision);
        Assert.Equal(1, queues.GetMetrics(PersistenceWriteDomain.Character).Depth);
        Assert.Equal(1, queues.GetMetrics(PersistenceWriteDomain.Character).Coalesced);

        Assert.True(queues.TryLeaseNext(PersistenceWriteDomain.Character, out PersistenceWriteEnvelope leased));
        Assert.Same(coalesced, leased);
        Assert.True(queues.TryEnqueue(
            PersistenceWriteDomain.Character,
            "stable-account",
            "SaveCharacterSnapshot",
            new object(),
            out PersistenceWriteEnvelope following,
            out _));
        Assert.False(queues.TryLeaseNext(PersistenceWriteDomain.Character, out _));
        Assert.True(queues.Complete(leased));
        Assert.True(queues.TryLeaseNext(PersistenceWriteDomain.Character, out PersistenceWriteEnvelope next));
        Assert.Same(following, next);
        Assert.True(next.Sequence > leased.Sequence);
    }

    [Fact]
    public void SqlDurabilityAndFailureIsolationRemainExplicitProductionBoundaries()
    {
        string executor = Read("src", "DBSvr", "DB", "PlayDataSaveExecutor.cs");
        string batching = Read("src", "DBSvr", "DB", "PlayDataSaveBatching.cs");
        string resilience = Read("src", "DBSvr", "DB", "SqlSaveResilience.cs");
        string accountJournal = Read("src", "LoginSvr", "DB", "PendingAccountSaveJournal.cs");
        string goldJournal = Read("src", "GameSvr", "Services", "PendingGoldChangeJournal.cs");
        string sellOffJournal = Read("src", "GameSvr", "Services", "PendingSellOffSnapshotJournal.cs");
        string characterJournal = Read("src", "GameSvr", "Services", "PendingSaveJournal.cs");

        Assert.Contains("SqlSaveResilience.Execute", executor, StringComparison.Ordinal);
        Assert.Contains("BeginTransaction()", executor, StringComparison.Ordinal);
        Assert.Contains("command.Prepare();", batching, StringComparison.Ordinal);
        Assert.Contains("CircuitState.HalfOpen", resilience, StringComparison.Ordinal);
        Assert.Contains("DatabaseSaveQuarantineQueue", resilience, StringComparison.Ordinal);
        Assert.Contains("JournalDurability.CriticalTransaction", accountJournal, StringComparison.Ordinal);
        Assert.Contains("JournalDurability.CriticalTransaction", goldJournal, StringComparison.Ordinal);
        Assert.Contains("JournalDurability.CriticalTransaction", sellOffJournal, StringComparison.Ordinal);
        Assert.Contains("JournalDurability.BufferedSnapshot", characterJournal, StringComparison.Ordinal);
    }

    [Fact]
    public void WorldTickCannotWaitForDatabaseAndRuntimeServicesHaveOneReadOnlyRoot()
    {
        string engine = Read("src", "GameSvr", "UsrSystem", "UsrEngn.cs");
        string worldTick = Slice(engine, "private void ProcessWorldTick()", "private void DrainWorldInputs()");
        string program = Read("src", "GameSvr", "Program.cs");
        string gameApp = Read("src", "GameSvr", "GameApp.cs");
        PropertyInfo[] properties = typeof(GameRuntimeServices)
            .GetProperties(BindingFlags.Instance | BindingFlags.Public);

        Assert.DoesNotContain("HumDataService", worldTick, StringComparison.Ordinal);
        Assert.DoesNotContain("DBSocketConnected", worldTick, StringComparison.Ordinal);
        Assert.DoesNotContain("SaveHumRcdToDB", worldTick, StringComparison.Ordinal);
        Assert.Equal(9, properties.Length);
        Assert.All(properties, property => Assert.False(property.CanWrite));
        Assert.NotNull(properties.SingleOrDefault(property => property.Name == nameof(GameRuntimeServices.GlobalDomains)));
        Assert.Contains("services.AddSingleton<GameRuntimeServices>(_ => M2Share.RuntimeServices);", program,
            StringComparison.Ordinal);
        Assert.Contains("private readonly GameRuntimeServices _runtimeServices;", gameApp,
            StringComparison.Ordinal);
        Assert.Contains("public GameApp(GameRuntimeServices runtimeServices)", gameApp,
            StringComparison.Ordinal);
        Assert.All(LegacyRuntimeRoots, member =>
        {
            Assert.Null(typeof(M2Share).GetField(member, BindingFlags.Public | BindingFlags.Static));
            Assert.Null(typeof(M2Share).GetProperty(member, BindingFlags.Public | BindingFlags.Static));
        });
    }

    [Fact]
    public void M9CompletionRecordsPermanentOwnershipBoundaries()
    {
        string todo = Read("极致性能与统一假人架构改造TODO.md");

        Assert.Contains("- [x] M9：持久化流水线与全局服务解耦。", todo,
            StringComparison.Ordinal);
        Assert.Contains("世界线程只生成脱离对象图的角色快照", todo, StringComparison.Ordinal);
        Assert.Contains("首批八个脚本运行时可写根", todo, StringComparison.Ordinal);
    }

    private static string Slice(string source, string startMarker, string endMarker)
    {
        int start = source.IndexOf(startMarker, StringComparison.Ordinal);
        int end = source.IndexOf(endMarker, start + startMarker.Length, StringComparison.Ordinal);
        Assert.True(start >= 0, $"找不到开始标记：{startMarker}");
        Assert.True(end > start, $"找不到结束标记：{endMarker}");
        return source[start..end];
    }

    private static string Read(params string[] segments) => File.ReadAllText(
        Path.Combine(new[] { FindRepositoryRoot() }.Concat(segments).ToArray()));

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
