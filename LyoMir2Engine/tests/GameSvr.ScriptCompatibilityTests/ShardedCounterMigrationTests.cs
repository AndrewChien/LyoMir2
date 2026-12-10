using System.Text;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class ShardedCounterMigrationTests
{
    private static readonly string[] SqlDiagnosticsFiles =
    {
        Path.Combine("GameSvr", "DataStores", "GameSqlCommandDiagnostics.cs"),
        Path.Combine("DBSvr", "DB", "SqlCommandDiagnostics.cs"),
        Path.Combine("LoginSvr", "DB", "LoginSqlCommandDiagnostics.cs")
    };

    [Fact]
    public void MultiProducerTelemetryUsesBoundedStripedCounters()
    {
        string root = FindRepositoryRoot();
        string cacheSource = Read(root, Path.Combine("GameSvr", "Scripting", "ScriptCacheMetrics.cs"));
        string runtimeSource = Read(root, Path.Combine("GameSvr", "Scripting", "ScriptRuntimeMetrics.cs"));

        Assert.Contains("StripedLongCounterSet Counters", cacheSource, StringComparison.Ordinal);
        Assert.DoesNotContain("Interlocked.", cacheSource, StringComparison.Ordinal);
        Assert.Contains("StripedLongCounterSet Counters", runtimeSource, StringComparison.Ordinal);
        Assert.Contains("private const int EntryShardCount = 8;", runtimeSource, StringComparison.Ordinal);
        Assert.DoesNotContain("Interlocked.Increment(ref entry.", runtimeSource, StringComparison.Ordinal);
        Assert.DoesNotContain("Interlocked.Add(ref entry.", runtimeSource, StringComparison.Ordinal);

        foreach (string relativePath in SqlDiagnosticsFiles)
        {
            string source = Read(root, relativePath);
            Assert.Contains("StripedLongCounterSet _counters", source, StringComparison.Ordinal);
            Assert.DoesNotContain("Interlocked.", source, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ExactOccupancyMetricsRemainSingleAtomicValues()
    {
        string root = FindRepositoryRoot();
        string source = Read(root, Path.Combine("GameSvr", "Diagnostics", "GameServerMetrics.cs"));

        Assert.Contains("private static int _networkSendQueueDepth;", source, StringComparison.Ordinal);
        Assert.Contains("private static long _networkSendQueueBytes;", source, StringComparison.Ordinal);
        Assert.Contains("Interlocked.Increment(ref _networkSendQueueDepth);", source, StringComparison.Ordinal);
        Assert.Contains("Interlocked.Decrement(ref _networkSendQueueDepth);", source, StringComparison.Ordinal);
        Assert.Contains("Interlocked.Add(ref _networkSendQueueBytes, bytes);", source, StringComparison.Ordinal);
        Assert.Contains("Interlocked.Add(ref _networkSendQueueBytes, -bytes);", source, StringComparison.Ordinal);
        Assert.DoesNotContain("StripedLongCounterSet", source, StringComparison.Ordinal);
    }

    [Fact]
    public void CounterImplementationForbidsUnboundedThreadRegistration()
    {
        string root = FindRepositoryRoot();
        string source = Read(root, Path.Combine("SystemModule", "Common", "StripedLongCounterSet.cs"));

        Assert.Contains("public const int MaximumShardCount = 64;", source, StringComparison.Ordinal);
        Assert.Contains("Thread.GetCurrentProcessorId()", source, StringComparison.Ordinal);
        Assert.Contains("Interlocked.Add", source, StringComparison.Ordinal);
        Assert.Contains("不是跨分片线性化快照", source, StringComparison.Ordinal);
        Assert.DoesNotContain("new ThreadLocal<", source, StringComparison.Ordinal);
        Assert.DoesNotContain("ConcurrentDictionary", source, StringComparison.Ordinal);
    }

    private static string Read(string root, string relativePath)
    {
        return File.ReadAllText(Path.Combine(root, relativePath), Encoding.UTF8);
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Unable to locate repository root.");
    }
}
