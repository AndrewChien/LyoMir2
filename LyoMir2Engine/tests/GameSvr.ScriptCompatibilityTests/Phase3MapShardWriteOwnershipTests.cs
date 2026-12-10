using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using GameSvr.Simulation;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3MapShardWriteOwnershipTests
{
    [Fact]
    public async Task ActiveMapShardLeaseRejectsConcurrentExternalMutatorAndReleasesAtTickEnd()
    {
        using var pool = CreatePool();
        var map = new Envirnoment { sMapName = "OWNED" };
        using var entered = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);

        Task tick = Task.Run(() => pool.ExecuteTick(42, new[]
        {
            MapShardWorkItem.ForMap(map, ownedMap =>
            {
                ownedMap.AssertMapShardWriteAccess();
                entered.Set();
                Assert.True(release.Wait(TimeSpan.FromSeconds(5)));
            })
        }));

        Assert.True(entered.Wait(TimeSpan.FromSeconds(2)));
        InvalidOperationException violation = Assert.Throws<InvalidOperationException>(
            () => map.SetMapXYFlag(1, 1, true));
        Assert.Contains("shard=map:0:OWNED", violation.Message, StringComparison.Ordinal);
        Assert.Contains("SetMapXYFlag", violation.Message, StringComparison.Ordinal);
        Assert.Contains("sourceTick=42", violation.Message, StringComparison.Ordinal);

        release.Set();
        await tick;
        map.AssertMapShardWriteAccess("AfterTick");
    }

    [Fact]
    public async Task NestedLeaseOnOwnerThreadIsAllowedAndFinalDisposeReleasesOwnership()
    {
        var map = new Envirnoment { sMapName = "REENTRANT" };
        var context = new MapShardTickContext(7, "map:0:REENTRANT", 0);

        using (Envirnoment.MapShardWriteScope outer = map.EnterMapShardWrite(context))
        {
            map.AssertMapShardWriteAccess();
            using (Envirnoment.MapShardWriteScope inner = map.EnterMapShardWrite(context))
            {
                map.AssertMapShardWriteAccess();
            }
            map.AssertMapShardWriteAccess();
        }

        await Task.Run(() => map.AssertMapShardWriteAccess("OtherThreadAfterRelease"));
    }

    [Fact]
    public void WorkerFailureStillReleasesMapOwnershipForFollowingTick()
    {
        using var pool = CreatePool();
        var map = new Envirnoment { sMapName = "FAIL-RELEASE" };

        AggregateException exception = Assert.Throws<AggregateException>(() => pool.ExecuteTick(1, new[]
        {
            MapShardWorkItem.ForMap(map, _ => throw new InvalidOperationException("boom"))
        }));
        Assert.Contains(exception.InnerExceptions, item => item.Message == "boom");

        bool ran = false;
        pool.ExecuteTick(2, new[]
        {
            MapShardWorkItem.ForMap(map, ownedMap =>
            {
                ownedMap.AssertMapShardWriteAccess();
                ran = true;
            })
        });
        Assert.True(ran);
    }

    [Fact]
    public async Task OwnershipMetricsRecordLeaseAndViolationWithoutThreadIdTags()
    {
        var measurements = new ConcurrentQueue<(string Name, long Value, string Shard, string Operation)>();
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, activeListener) =>
            {
                if (instrument.Meter.Name == GameServerMetrics.MeterName
                    && instrument.Name.StartsWith("lyomir2.world.shards.write_", StringComparison.Ordinal))
                {
                    activeListener.EnableMeasurementEvents(instrument);
                }
            }
        };
        listener.SetMeasurementEventCallback<long>((instrument, value, tags, _) =>
        {
            string shard = string.Empty;
            string operation = string.Empty;
            foreach (KeyValuePair<string, object?> tag in tags)
            {
                if (tag.Key == "shard")
                {
                    shard = tag.Value as string ?? string.Empty;
                }
                else if (tag.Key == "operation")
                {
                    operation = tag.Value as string ?? string.Empty;
                }
                Assert.DoesNotContain("thread", tag.Key, StringComparison.OrdinalIgnoreCase);
            }
            measurements.Enqueue((instrument.Name, value, shard, operation));
        });
        listener.Start();

        using var pool = CreatePool();
        var map = new Envirnoment { sMapName = "METRICS" };
        using var entered = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);
        Task tick = Task.Run(() => pool.ExecuteTick(9, new[]
        {
            MapShardWorkItem.ForMap(map, _ =>
            {
                entered.Set();
                Assert.True(release.Wait(TimeSpan.FromSeconds(5)));
            })
        }));
        Assert.True(entered.Wait(TimeSpan.FromSeconds(2)));
        Assert.Throws<InvalidOperationException>(() => map.AssertMapShardWriteAccess("MetricsProbe"));
        release.Set();
        await tick;

        Assert.Contains(measurements, item =>
            item.Name == "lyomir2.world.shards.write_leases"
            && item.Value == 1
            && item.Shard == "map:0:METRICS");
        Assert.Contains(measurements, item =>
            item.Name == "lyomir2.world.shards.write_ownership.violations"
            && item.Value == 1
            && item.Shard == "map:0:METRICS"
            && item.Operation == "MetricsProbe");
    }

    [Fact]
    public void ProductionMapWriteEntrypointsAreGuardedAndMapDomainHasNoLocks()
    {
        string root = FindRepositoryRoot();
        string map = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Maps", "Envirnoment.cs"));
        string ownership = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Maps", "Envirnoment.ShardOwnership.cs"));
        string worker = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Simulation", "MapShardWorkerPool.cs"));
        string engine = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.cs"));
        string scripts = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Scripting", "ScriptApi.cs"));
        string metrics = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Diagnostics", "GameServerMetrics.cs"));

        Assert.True(CountOccurrences(map, "AssertMapShardWriteAccess();") >= 16);
        Assert.Contains("shardIdentity is Envirnoment map", worker, StringComparison.Ordinal);
        Assert.Contains("map.EnterMapShardWrite(context)", worker, StringComparison.Ordinal);
        Assert.Contains("Interlocked.CompareExchange", ownership, StringComparison.Ordinal);
        Assert.Contains("Envir.AssertMapShardWriteAccess();", engine, StringComparison.Ordinal);
        Assert.Contains("envir.AssertMapShardWriteAccess();", scripts, StringComparison.Ordinal);
        Assert.Contains("lyomir2.world.shards.write_leases", metrics, StringComparison.Ordinal);
        Assert.Contains("lyomir2.world.shards.write_ownership.violations", metrics, StringComparison.Ordinal);

        string mapDomain = string.Join('\n', Directory
            .EnumerateFiles(Path.Combine(root, "src", "GameSvr", "Maps"), "*.cs", SearchOption.AllDirectories)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .Select(File.ReadAllText));
        Assert.DoesNotContain("lock (", mapDomain, StringComparison.Ordinal);
        Assert.DoesNotContain("Monitor.", mapDomain, StringComparison.Ordinal);
        Assert.DoesNotContain("ReaderWriterLock", mapDomain, StringComparison.Ordinal);
    }

    [Fact]
    public void LegacyRobotSchedulerRunsOnlyInsideTheFixedWorldTick()
    {
        string root = FindRepositoryRoot();
        string serviceLoop = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "GameServer.cs"));
        string worldTick = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.cs"));

        Assert.DoesNotContain("M2Share.RobotManage.Run()", serviceLoop, StringComparison.Ordinal);
        Assert.Contains("M2Share.RobotManage?.Run()", worldTick, StringComparison.Ordinal);
        Assert.Contains("WorldTickStage.Scripts", worldTick, StringComparison.Ordinal);
    }

    private static MapShardWorkerPool CreatePool() => new(new MapShardWorkerPoolOptions(
        2,
        64,
        TimeSpan.FromSeconds(10)));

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
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LyoMir2.sln")))
            {
                return current.FullName;
            }
            current = current.Parent;
        }
        throw new DirectoryNotFoundException("找不到 LyoMir2.sln。");
    }
}
