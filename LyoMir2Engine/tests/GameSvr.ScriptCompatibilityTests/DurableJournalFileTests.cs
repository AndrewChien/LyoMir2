using System.Text;
using SystemModule.Common;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class DurableJournalFileTests
{
    [Fact]
    public void CriticalTransactionUsesWriteThroughFlushAndAtomicReplacement()
    {
        string directory = CreateTempDirectory();
        try
        {
            DurableJournalFile.ResetMetricsForValidation();
            string filePath = Path.Combine(directory, "critical.json");
            DurableJournalWriteResult first = DurableJournalFile.WriteAtomically(
                filePath, "{\"version\":1}", Encoding.UTF8, JournalDurability.CriticalTransaction);
            DurableJournalWriteResult second = DurableJournalFile.WriteAtomically(
                filePath, "{\"version\":2}", Encoding.UTF8, JournalDurability.CriticalTransaction);

            Assert.Equal(JournalDurability.CriticalTransaction, first.Durability);
            Assert.Equal(JournalDurability.CriticalTransaction, second.Durability);
            Assert.Equal("{\"version\":2}", File.ReadAllText(filePath, Encoding.UTF8));
            Assert.False(File.Exists(filePath + ".tmp"));
            DurableJournalMetricsSnapshot metrics = DurableJournalFile.GetMetrics();
            Assert.Equal(2, metrics.Writes);
            Assert.Equal(2, metrics.CriticalWrites);
            Assert.Equal(0, metrics.Failures);
            Assert.True(metrics.Bytes > 0);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
            DurableJournalFile.ResetMetricsForValidation();
        }
    }

    [Fact]
    public void BufferedSnapshotIsSeparatedFromCriticalWriteMetrics()
    {
        string directory = CreateTempDirectory();
        try
        {
            DurableJournalFile.ResetMetricsForValidation();
            string filePath = Path.Combine(directory, "snapshot.json");
            DurableJournalFile.WriteAtomically(filePath, "snapshot", Encoding.UTF8, JournalDurability.BufferedSnapshot);

            DurableJournalMetricsSnapshot metrics = DurableJournalFile.GetMetrics();
            Assert.Equal(1, metrics.Writes);
            Assert.Equal(0, metrics.CriticalWrites);
            Assert.Equal("snapshot", File.ReadAllText(filePath, Encoding.UTF8));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
            DurableJournalFile.ResetMetricsForValidation();
        }
    }

    [Fact]
    public void FailedWriteIsCountedAndDoesNotLeaveTemporaryFile()
    {
        string directory = CreateTempDirectory();
        try
        {
            DurableJournalFile.ResetMetricsForValidation();
            string blocker = Path.Combine(directory, "blocker");
            File.WriteAllText(blocker, "not-a-directory", Encoding.UTF8);
            string invalidPath = Path.Combine(blocker, "entry.json");

            Assert.ThrowsAny<Exception>(() => DurableJournalFile.WriteAtomically(
                invalidPath, "payload", Encoding.UTF8, JournalDurability.CriticalTransaction));
            DurableJournalMetricsSnapshot metrics = DurableJournalFile.GetMetrics();
            Assert.Equal(0, metrics.Writes);
            Assert.Equal(1, metrics.Failures);
            Assert.False(File.Exists(invalidPath + ".tmp"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
            DurableJournalFile.ResetMetricsForValidation();
        }
    }

    [Fact]
    public void CriticalDomainsPersistBeforeAcceptanceAndSnapshotsUseExplicitPolicy()
    {
        string root = FindRepositoryRoot();
        string frontEngine = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Services", "FrnEngn.cs"), Encoding.UTF8);
        string gold = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Services", "PendingGoldChangeJournal.cs"), Encoding.UTF8);
        string sellOff = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Services", "PendingSellOffSnapshotJournal.cs"), Encoding.UTF8);
        string account = File.ReadAllText(Path.Combine(root, "src", "LoginSvr", "DB", "PendingAccountSaveJournal.cs"), Encoding.UTF8);
        string character = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Services", "PendingSaveJournal.cs"), Encoding.UTF8);
        string writer = File.ReadAllText(Path.Combine(root, "src", "SystemModule", "Common", "DurableJournalFile.cs"), Encoding.UTF8);

        int workerStart = frontEngine.IndexOf("private void ProcessGoldChangeWrite", StringComparison.Ordinal);
        int persist = frontEngine.IndexOf("PendingGoldChangeJournal.TryPersist", workerStart, StringComparison.Ordinal);
        int databaseWrite = frontEngine.IndexOf("ChangeUserGoldInDB", workerStart, StringComparison.Ordinal);
        Assert.True(workerStart >= 0 && persist > workerStart && databaseWrite > persist, "金币关键交易必须在持久化 worker 中先强持久化再写数据库。");
        Assert.Contains("CriticalJournalMaxAcceptableDelayMs = 1000", frontEngine, StringComparison.Ordinal);
        Assert.Contains("[JOURNAL-DURABILITY-SLO]", frontEngine, StringComparison.Ordinal);
        Assert.Contains("JournalDurability.CriticalTransaction", gold, StringComparison.Ordinal);
        Assert.Contains("JournalDurability.CriticalTransaction", sellOff, StringComparison.Ordinal);
        Assert.Contains("JournalDurability.CriticalTransaction", account, StringComparison.Ordinal);
        Assert.Contains("JournalDurability.BufferedSnapshot", character, StringComparison.Ordinal);
        Assert.Contains("FileOptions.WriteThrough", writer, StringComparison.Ordinal);
        Assert.Contains("Flush(flushToDisk: true)", writer, StringComparison.Ordinal);
        Assert.Contains("File.Replace", writer, StringComparison.Ordinal);
        Assert.Contains("[JOURNAL-DURABILITY]", gold, StringComparison.Ordinal);
    }

    private static string CreateTempDirectory()
    {
        string directory = Path.Combine(Path.GetTempPath(), "LyoMir2_DurableJournal_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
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
        throw new DirectoryNotFoundException("无法定位 LyoMir2 仓库根目录。");
    }
}
