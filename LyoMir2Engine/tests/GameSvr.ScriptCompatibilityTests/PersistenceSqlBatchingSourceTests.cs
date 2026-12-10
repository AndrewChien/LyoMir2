using System.Text;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class PersistenceSqlBatchingSourceTests
{
    [Fact]
    public void CharacterAggregateSaveUsesMultiRowPreparedCommandsAndExplicitTransaction()
    {
        string root = FindRepositoryRoot();
        string executor = File.ReadAllText(Path.Combine(root, "src", "DBSvr", "DB", "PlayDataSaveExecutor.cs"), Encoding.UTF8);
        string batching = File.ReadAllText(Path.Combine(root, "src", "DBSvr", "DB", "PlayDataSaveBatching.cs"), Encoding.UTF8);

        Assert.Contains("connection.BeginTransaction()", executor, StringComparison.Ordinal);
        Assert.Equal(2, CountOccurrences(executor, "PlayDataSaveBatchSizeRuntime.CaptureForTransaction()"));
        Assert.True(CountOccurrences(executor, "maxBatchSize);") >= 4);
        Assert.Contains("transaction.Commit()", executor, StringComparison.Ordinal);
        Assert.Contains("transaction.Rollback()", executor, StringComparison.Ordinal);
        Assert.True(CountOccurrences(executor, "SqlBatchInsertExecutor.Execute(") >= 4);
        Assert.Contains("TBL_ITEM", executor, StringComparison.Ordinal);
        Assert.Contains("TBL_Storages", executor, StringComparison.Ordinal);
        Assert.Contains("TBL_CHARACTER_MAGIC", executor, StringComparison.Ordinal);
        Assert.Contains("TBL_LIMITED_HERO", executor, StringComparison.Ordinal);

        Assert.Contains("DefaultBatchSize = 16", batching, StringComparison.Ordinal);
        Assert.Contains("VALUES ", batching, StringComparison.Ordinal);
        Assert.Contains("command.Prepare()", batching, StringComparison.Ordinal);
        Assert.Contains("commands.TryGetValue(count", batching, StringComparison.Ordinal);
        Assert.Contains("SetParameter", batching, StringComparison.Ordinal);
        Assert.Contains("ParameterReuseCount", batching, StringComparison.Ordinal);
        Assert.Contains("SqlDurationMilliseconds", batching, StringComparison.Ordinal);
        Assert.Contains("TransactionDurationMilliseconds", batching, StringComparison.Ordinal);
        Assert.Contains("ConnectionPoolingEnabled", batching, StringComparison.Ordinal);
        Assert.Contains("BatchSummary", batching, StringComparison.Ordinal);
    }

    [Fact]
    public void MySqlSaveConnectionsUseNormalizedPoolConfigurationAndAreDisposedByExecutor()
    {
        string root = FindRepositoryRoot();
        string executor = File.ReadAllText(Path.Combine(root, "src", "DBSvr", "DB", "PlayDataSaveExecutor.cs"), Encoding.UTF8);
        string mySqlService = File.ReadAllText(Path.Combine(root, "src", "DBSvr", "DB", "impl", "MySqlPlayDataService.cs"), Encoding.UTF8);
        string databaseConfig = File.ReadAllText(Path.Combine(root, "src", "SystemModule", "Common", "DatabaseConfig.cs"), Encoding.UTF8);

        Assert.Contains("using var connection = openConnection();", executor, StringComparison.Ordinal);
        Assert.Contains("new MySqlConnection(DBShare.DBConnection)", mySqlService, StringComparison.Ordinal);
        Assert.Contains("NormalizeMySqlConnectionString", databaseConfig, StringComparison.Ordinal);
        Assert.Contains("Pooling", databaseConfig, StringComparison.Ordinal);
        Assert.Contains("Minimum Pool Size", databaseConfig, StringComparison.Ordinal);
        Assert.Contains("Maximum Pool Size", databaseConfig, StringComparison.Ordinal);
    }

    private static int CountOccurrences(string source, string value)
    {
        int count = 0;
        int offset = 0;
        while ((offset = source.IndexOf(value, offset, StringComparison.Ordinal)) >= 0)
        {
            count++;
            offset += value.Length;
        }

        return count;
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
