using System.Text;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class PersistenceResilienceSourceTests
{
    [Theory]
    [InlineData("DBSvr", "DB", "SqlSaveResilience.cs")]
    [InlineData("LoginSvr", "DB", "LoginSqlSaveResilience.cs")]
    public void SavePathsUseTransientOnlyBackoffSingleProbeCircuitAndQuarantine(params string[] pathParts)
    {
        string root = FindRepositoryRoot();
        string source = File.ReadAllText(Path.Combine(new[] { root }.Concat(pathParts).ToArray()), Encoding.UTF8);

        Assert.Contains("IsTransient(provider, ex)", source, StringComparison.Ordinal);
        Assert.Contains("GetRetryDelayMs", source, StringComparison.Ordinal);
        Assert.Contains("DelayForValidation(delayMs)", source, StringComparison.Ordinal);
        Assert.Contains("CircuitState.HalfOpen", source, StringComparison.Ordinal);
        Assert.Contains("HalfOpenProbeInFlight", source, StringComparison.Ordinal);
        Assert.Contains("DatabaseSaveQuarantineQueue", source, StringComparison.Ordinal);
        Assert.Contains("if (!transient)", source, StringComparison.Ordinal);
        Assert.Contains("Quarantine.Enqueue", source, StringComparison.Ordinal);
        Assert.Contains("Save.Quarantined", source, StringComparison.Ordinal);
        Assert.Contains("StructuredLogField", source, StringComparison.Ordinal);
        Assert.DoesNotContain("[SAVE-QUARANTINE]", source, StringComparison.Ordinal);
        Assert.Contains("_circuitRejected", source, StringComparison.Ordinal);
        Assert.Contains("_halfOpenRecovered", source, StringComparison.Ordinal);
    }

    [Fact]
    public void QuarantineQueueIsBoundedCoalescingAndObservable()
    {
        string root = FindRepositoryRoot();
        string source = File.ReadAllText(Path.Combine(root, "src", "SystemModule", "Common", "DatabaseSaveQuarantineQueue.cs"), Encoding.UTF8);

        Assert.Contains("if (_entries.Count >= _capacity)", source, StringComparison.Ordinal);
        Assert.Contains("_entries.RemoveFirst()", source, StringComparison.Ordinal);
        Assert.Contains("_entriesByKey.TryGetValue", source, StringComparison.Ordinal);
        Assert.Contains("Occurrences + 1", source, StringComparison.Ordinal);
        Assert.Contains("DatabaseSaveQuarantineMetrics", source, StringComparison.Ordinal);
        Assert.Contains("Evicted", source, StringComparison.Ordinal);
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
