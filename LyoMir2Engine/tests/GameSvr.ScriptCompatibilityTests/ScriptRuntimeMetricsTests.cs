using System.Diagnostics;
using System.Text;
using System.Text.Json;
using GameSvr.Scripting;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class ScriptRuntimeMetricsTests
{
    [Fact]
    public void SnapshotAggregatesCallsLatencyAllocationAndExceptions()
    {
        GameSvrConfig previousConfig = M2Share.g_Config;
        try
        {
            M2Share.g_Config = CreateMetricsConfig(maxKeys: 2_000);
            ScriptRuntimeMetrics.Clear();

            long frequency = Stopwatch.Frequency;
            ScriptRuntimeMetrics.RecordCSharpHandler("Hooks/Metrics/Test", frequency, 100, exception: false);
            ScriptRuntimeMetrics.RecordCSharpHandler("Hooks/Metrics/Test", frequency * 2, 200, exception: true);
            ScriptRuntimeMetrics.RecordCSharpHandler("Hooks/Metrics/Test", frequency * 3, 300, exception: false);

            ScriptRuntimeMetrics.Snapshot snapshot = ScriptRuntimeMetrics.CreateSnapshot();
            ScriptRuntimeMetrics.EntrySnapshot entry = Assert.Single(snapshot.Entries);

            Assert.Equal("csharp/hooks/metrics/test", entry.Key);
            Assert.Equal(3, entry.Count);
            Assert.Equal(1, entry.ExceptionCount);
            Assert.InRange(entry.ExceptionRate, (1.0 / 3.0) - 0.000001, (1.0 / 3.0) + 0.000001);
            Assert.Equal(6_000, entry.TotalMilliseconds, 6);
            Assert.Equal(2_000, entry.AverageMilliseconds, 6);
            Assert.Equal(3_000, entry.MaxMilliseconds, 6);
            Assert.True(entry.P99Milliseconds >= entry.MaxMilliseconds);
            Assert.Equal(600, entry.TotalAllocatedBytes);
            Assert.Equal(200, entry.AverageAllocatedBytes, 6);

            Assert.Equal(entry.Count, snapshot.Summary.Count);
            Assert.Equal(entry.ExceptionCount, snapshot.Summary.ExceptionCount);
            Assert.Equal(entry.ExceptionRate, snapshot.Summary.ExceptionRate, 12);
            Assert.Equal(entry.TotalMilliseconds, snapshot.Summary.TotalMilliseconds, 6);
            Assert.Equal(entry.P99Milliseconds, snapshot.Summary.P99Milliseconds, 6);
            Assert.Equal(entry.MaxMilliseconds, snapshot.Summary.MaxMilliseconds, 6);
            Assert.Equal(entry.TotalAllocatedBytes, snapshot.Summary.TotalAllocatedBytes);
            Assert.Equal(entry.AverageAllocatedBytes, snapshot.Summary.AverageAllocatedBytes, 6);

            string json = JsonSerializer.Serialize(snapshot, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
            Assert.Contains("\"summary\"", json, StringComparison.Ordinal);
            Assert.Contains("\"p99Milliseconds\"", json, StringComparison.Ordinal);
            Assert.Contains("\"totalAllocatedBytes\"", json, StringComparison.Ordinal);
            Assert.Contains("\"exceptionCount\"", json, StringComparison.Ordinal);
            Assert.Contains("\"exceptionRate\"", json, StringComparison.Ordinal);
        }
        finally
        {
            ScriptRuntimeMetrics.Clear();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void NegativeElapsedAndAllocationAreClampedToZero()
    {
        GameSvrConfig previousConfig = M2Share.g_Config;
        try
        {
            M2Share.g_Config = CreateMetricsConfig(maxKeys: 2_000);
            ScriptRuntimeMetrics.Clear();

            ScriptRuntimeMetrics.RecordLegacyNpcPage("TestNpc", "@main", -1, -100, exception: true);

            ScriptRuntimeMetrics.EntrySnapshot entry = Assert.Single(ScriptRuntimeMetrics.CreateSnapshot().Entries);
            Assert.Equal(1, entry.Count);
            Assert.Equal(1, entry.ExceptionCount);
            Assert.Equal(0, entry.TotalMilliseconds);
            Assert.Equal(0, entry.P99Milliseconds);
            Assert.Equal(0, entry.MaxMilliseconds);
            Assert.Equal(0, entry.TotalAllocatedBytes);
            Assert.Equal(0, entry.AverageAllocatedBytes);
        }
        finally
        {
            ScriptRuntimeMetrics.Clear();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void MaxKeysRedirectsAdditionalKeysToSingleOverflowEntry()
    {
        GameSvrConfig previousConfig = M2Share.g_Config;
        try
        {
            M2Share.g_Config = CreateMetricsConfig(maxKeys: 1);
            ScriptRuntimeMetrics.Clear();

            ScriptRuntimeMetrics.RecordCSharpHandler("Hooks/Metrics/A", 1, 10, exception: false);
            ScriptRuntimeMetrics.RecordCSharpHandler("Hooks/Metrics/B", 2, 20, exception: false);
            ScriptRuntimeMetrics.RecordCSharpHandler("Hooks/Metrics/C", 3, 30, exception: true);

            ScriptRuntimeMetrics.Snapshot snapshot = ScriptRuntimeMetrics.CreateSnapshot();
            Assert.Equal(2, snapshot.Entries.Count);
            Assert.Contains(snapshot.Entries, entry => entry.Key == "csharp/hooks/metrics/a" && entry.Count == 1);
            Assert.Contains(snapshot.Entries, entry => entry.Key == "overflow" && entry.Count == 2);
            Assert.Equal(3, snapshot.Summary.Count);
            Assert.Equal(1, snapshot.Summary.ExceptionCount);
            Assert.Equal(60, snapshot.Summary.TotalAllocatedBytes);
        }
        finally
        {
            ScriptRuntimeMetrics.Clear();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void ConcurrentNewKeysCannotExceedConfiguredHardLimit()
    {
        GameSvrConfig previousConfig = M2Share.g_Config;
        try
        {
            M2Share.g_Config = CreateMetricsConfig(maxKeys: 8);
            ScriptRuntimeMetrics.Clear();

            Parallel.For(0, 128, index =>
            {
                ScriptRuntimeMetrics.RecordCSharpHandler(
                    "Hooks/Metrics/Concurrent/" + index,
                    index + 1,
                    1,
                    exception: false);
            });

            ScriptRuntimeMetrics.Snapshot snapshot = ScriptRuntimeMetrics.CreateSnapshot();
            Assert.Equal(9, snapshot.Entries.Count);
            Assert.Equal(8, snapshot.Entries.Count(entry => entry.Key != "overflow"));
            Assert.Contains(snapshot.Entries, entry => entry.Key == "overflow" && entry.Count == 120);
            Assert.Equal(128, snapshot.Summary.Count);
            Assert.Equal(128, snapshot.Summary.TotalAllocatedBytes);
        }
        finally
        {
            ScriptRuntimeMetrics.Clear();
            M2Share.g_Config = previousConfig;
        }
    }
    [Fact]
    public void ProductionScriptEntrypointsRecordAllocationAndExceptionOutcome()
    {
        string root = FindRepositoryRoot();
        string metricsSource = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Scripting", "ScriptRuntimeMetrics.cs"), Encoding.UTF8);
        string engineSource = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "ScriptSystem", "ScriptEngine.cs"), Encoding.UTF8);
        string managerSource = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Scripting", "ScriptManager.cs"), Encoding.UTF8);
        string legacyNpcSource = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Npcs", "NormNpc.GotoLable.cs"), Encoding.UTF8);

        Assert.Contains("private const int LatencyBucketCount = 96;", metricsSource, StringComparison.Ordinal);
        Assert.Contains("P99Milliseconds", metricsSource, StringComparison.Ordinal);
        Assert.Contains("TotalAllocatedBytes", metricsSource, StringComparison.Ordinal);
        Assert.Contains("ExceptionCount", metricsSource, StringComparison.Ordinal);
        Assert.Contains("GC.GetAllocatedBytesForCurrentThread()", metricsSource, StringComparison.Ordinal);

        AssertEntrypointInstrumentation(engineSource);
        AssertEntrypointInstrumentation(managerSource);
        AssertEntrypointInstrumentation(legacyNpcSource);
        Assert.Contains("RecordLegacyNpcPage(", legacyNpcSource, StringComparison.Ordinal);
        Assert.Contains("scriptException);", legacyNpcSource, StringComparison.Ordinal);
        Assert.Contains("catch\n                {\n                    scriptException = true;\n                    throw;", legacyNpcSource, StringComparison.Ordinal);
    }

    private static void AssertEntrypointInstrumentation(string source)
    {
        Assert.Contains("GetAllocatedBytesForCurrentThread()", source, StringComparison.Ordinal);
        Assert.Contains("scriptException = true;", source, StringComparison.Ordinal);
        Assert.Contains("scriptException);", source, StringComparison.Ordinal);
    }

    private static GameSvrConfig CreateMetricsConfig(int maxKeys)
    {
        return new GameSvrConfig
        {
            ScriptsRuntimeMetricsEnabled = true,
            ScriptsRuntimeMetricsAutoDumpSeconds = 0,
            ScriptsRuntimeMetricsMaxKeys = maxKeys
        };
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

        throw new DirectoryNotFoundException("Repository root was not found.");
    }
}
