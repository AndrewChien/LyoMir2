using System.Text;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class WorldPersistenceBoundaryCollection
{
    public const string Name = "World persistence boundary";
}

[Collection(WorldPersistenceBoundaryCollection.Name)]
public sealed class WorldPersistenceBoundaryTests
{
    [Fact]
    public void CharacterSnapshotIsCapturedAndDetachedBeforeLeavingWorldThread()
    {
        var player = new TPlayObject
        {
            m_sUserID = "snapshot-account",
            m_sCharName = "snapshot-character",
            m_nSessionID = 7301,
            m_nGold = 12345
        };
        player.m_wStatusTimeArr[0] = 17;

        int captureThreadId = Environment.CurrentManagedThreadId;
        TSaveRcd snapshot = CharacterSaveSnapshotFactory.Capture(player);

        player.m_sUserID = "mutated-account";
        player.m_sCharName = "mutated-character";
        player.m_nGold = 54321;
        player.m_wStatusTimeArr[0] = 99;

        Assert.Equal(captureThreadId, snapshot.CaptureThreadId);
        Assert.NotEqual(default, snapshot.CapturedAtUtc);
        Assert.Equal("snapshot-account", snapshot.sAccount);
        Assert.Equal("snapshot-character", snapshot.sChrName);
        Assert.Equal(7301, snapshot.nSessionID);
        Assert.Equal("snapshot-account", snapshot.HumanRcd.Header.sAccount);
        Assert.Equal("snapshot-character", snapshot.HumanRcd.Header.sName);
        Assert.Equal(12345, snapshot.HumanRcd.Data.nGold);
        Assert.Equal((ushort)17, snapshot.HumanRcd.Data.wStatusTimeArr[0]);
        Assert.NotSame(player.m_wStatusTimeArr, snapshot.HumanRcd.Data.wStatusTimeArr);
    }

    [Fact]
    public async Task SubmitOnlyQueuesSnapshotAndJournalIoRunsOnPersistenceWorker()
    {
        string directory = Path.Combine(Path.GetTempPath(), "lyomir-world-persistence-" + Guid.NewGuid().ToString("N"));
        string? oldOverride = PendingSaveJournal.DirectoryOverrideForValidation;
        try
        {
            PendingSaveJournal.DirectoryOverrideForValidation = directory;
            var engine = new TFrontEngine();
            var snapshotPlayer = new TPlayObject
            {
                m_sUserID = "queue-account",
                m_sCharName = "queue-character",
                m_nSessionID = 7302
            };
            TSaveRcd snapshot = CharacterSaveSnapshotFactory.Capture(snapshotPlayer);
            int submitThreadId = Environment.CurrentManagedThreadId;
            engine.AddToSaveRcdList(snapshot);

            Assert.Equal(1, engine.PendingDbWriteCountForValidation());
            Assert.Equal(0, PendingSaveJournal.PendingFileCountForValidation());
            Assert.Equal(0, engine.LastPersistenceIoThreadIdForValidation);

            await Task.Run(engine.ProcessPendingDbWritesForValidation);

            Assert.Equal(1, PendingSaveJournal.PendingFileCountForValidation());
            Assert.NotEqual(0, engine.LastPersistenceIoThreadIdForValidation);
            Assert.NotEqual(submitThreadId, engine.LastPersistenceIoThreadIdForValidation);
        }
        finally
        {
            PendingSaveJournal.DirectoryOverrideForValidation = oldOverride;
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task GoldChangeSubmissionAlsoDefersJournalIoToPersistenceWorker()
    {
        string directory = Path.Combine(Path.GetTempPath(), "lyomir-world-gold-persistence-" + Guid.NewGuid().ToString("N"));
        string? oldOverride = PendingGoldChangeJournal.DirectoryOverrideForValidation;
        try
        {
            PendingGoldChangeJournal.DirectoryOverrideForValidation = directory;
            var engine = new TFrontEngine();
            int submitThreadId = Environment.CurrentManagedThreadId;

            engine.AddChangeGoldList("queue-gm", "queue-gold-character", 77);

            Assert.Equal(1, engine.PendingDbWriteCountForValidation());
            Assert.Equal(0, PendingGoldChangeJournal.PendingFileCountForValidation());

            await Task.Run(engine.ProcessPendingDbWritesForValidation);

            Assert.Equal(1, PendingGoldChangeJournal.PendingFileCountForValidation());
            Assert.NotEqual(0, engine.LastPersistenceIoThreadIdForValidation);
            Assert.NotEqual(submitThreadId, engine.LastPersistenceIoThreadIdForValidation);
        }
        finally
        {
            PendingGoldChangeJournal.DirectoryOverrideForValidation = oldOverride;
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }
    [Fact]
    public void ProductionSubmissionPathContainsNoJournalSocketOrDatabaseIo()
    {
        string repositoryRoot = FindRepositoryRoot();
        string userEngineSource = File.ReadAllText(Path.Combine(repositoryRoot, "src", "GameSvr", "UsrSystem", "UsrEngn.cs"), Encoding.UTF8);
        string frontEngineSource = File.ReadAllText(Path.Combine(repositoryRoot, "src", "GameSvr", "Services", "FrnEngn.cs"), Encoding.UTF8);

        string saveSubmission = Slice(
            userEngineSource,
            "public void SaveHumanRcd(TPlayObject PlayObject)",
            "internal int SubmitActiveAIHumanRcdSavesForShutdown()");
        string queueSubmission = Slice(
            frontEngineSource,
            "public void AddToSaveRcdList(TSaveRcd SaveRcd)",
            "private int RecoverPendingSaveJournalIfDue(bool force)");
        string goldSubmission = Slice(
            frontEngineSource,
            "public void AddChangeGoldList(string sGameMasterName, string sGetGoldUserName, int nGold)",
            "public void AddToSaveRcdList(TSaveRcd SaveRcd)");

        Assert.Contains("CharacterSaveSnapshotFactory.Capture", userEngineSource, StringComparison.Ordinal);
        Assert.DoesNotContain("HumDataService", saveSubmission, StringComparison.Ordinal);
        Assert.DoesNotContain("PendingSaveJournal", saveSubmission, StringComparison.Ordinal);
        Assert.DoesNotContain("PendingSaveJournal.TryPersist", queueSubmission, StringComparison.Ordinal);
        Assert.DoesNotContain("PendingGoldChangeJournal.TryPersist", goldSubmission, StringComparison.Ordinal);
        Assert.Contains("PersistSaveSnapshot(SaveRcd);", frontEngineSource, StringComparison.Ordinal);
        Assert.Contains("PendingGoldChangeJournal.TryPersist(goldChangeInfo", frontEngineSource, StringComparison.Ordinal);
    }

    private static string Slice(string source, string startMarker, string endMarker)
    {
        int start = source.IndexOf(startMarker, StringComparison.Ordinal);
        int end = source.IndexOf(endMarker, start, StringComparison.Ordinal);
        Assert.True(start >= 0, $"未找到起始标记：{startMarker}");
        Assert.True(end > start, $"未找到结束标记：{endMarker}");
        return source[start..end];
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

        throw new DirectoryNotFoundException("未找到 LyoMir2.sln 所在仓库根目录。");
    }
}
