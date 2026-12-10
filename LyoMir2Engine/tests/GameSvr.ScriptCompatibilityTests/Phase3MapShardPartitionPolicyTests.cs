using System.Buffers.Binary;
using System.Text.Json;
using GameSvr.Simulation;
using Performance.LoadTests.Sharding;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3MapShardPartitionPolicyTests : IDisposable
{
    private readonly Dictionary<string, string?> _environment = new(StringComparer.Ordinal);

    [Fact]
    public void DefaultsPreferMapInstancesAndKeepRegionEvaluationBounded()
    {
        foreach (string name in EnvironmentNames)
        {
            SetEnvironment(name, null);
        }

        MapShardPartitionOptions defaults = MapShardPartitionOptions.FromEnvironment();
        Assert.Equal(512L * 1024L, defaults.RegionEvaluationMinimumCells);
        Assert.Equal(10_000, defaults.RegionEvaluationMinimumEntities);
        Assert.Equal(TimeSpan.FromMilliseconds(20), defaults.RegionEvaluationMinimumTickP99);
        Assert.Equal(128, defaults.RegionSize);
        Assert.Equal(16, defaults.GhostMargin);
        defaults.Validate();

        SetEnvironment("LYOMIR2_REGION_SHARD_MIN_CELLS", "262144");
        SetEnvironment("LYOMIR2_REGION_SHARD_MIN_ENTITIES", "5000");
        SetEnvironment("LYOMIR2_REGION_SHARD_MIN_TICK_P99_US", "15000");
        SetEnvironment("LYOMIR2_REGION_SHARD_SIZE", "64");
        SetEnvironment("LYOMIR2_REGION_SHARD_GHOST_MARGIN", "8");
        MapShardPartitionOptions configured = MapShardPartitionOptions.FromEnvironment();
        Assert.Equal(262_144, configured.RegionEvaluationMinimumCells);
        Assert.Equal(5_000, configured.RegionEvaluationMinimumEntities);
        Assert.Equal(TimeSpan.FromMilliseconds(15), configured.RegionEvaluationMinimumTickP99);
        Assert.Equal(64, configured.RegionSize);
        Assert.Equal(8, configured.GhostMargin);
        configured.Validate();
    }

    [Fact]
    public void DescriptorIsStableAndSeparatesMapFromNamedInstances()
    {
        var map = new Envirnoment { sMapName = "3", nServerIndex = 0 };
        MapShardDescriptor first = MapShardPartitionPolicy.Describe(map);
        MapShardDescriptor second = MapShardPartitionPolicy.Describe(map);
        Assert.Equal(first, second);
        Assert.Same(map, first.Identity);
        Assert.Equal("map:0:3", first.ShardId);
        Assert.Equal(MapShardPartitionKind.MapOrInstance, first.PartitionKind);

        var instanceA = new Envirnoment { sMapName = "DUNGEON", nServerIndex = 1, ShardInstanceId = 1001 };
        var instanceB = new Envirnoment { sMapName = "DUNGEON", nServerIndex = 1, ShardInstanceId = 1002 };
        Assert.Equal("instance:1:DUNGEON:1001", MapShardPartitionPolicy.Describe(instanceA).ShardId);
        Assert.Equal("instance:1:DUNGEON:1002", MapShardPartitionPolicy.Describe(instanceB).ShardId);
        Assert.NotEqual(
            MapShardPartitionPolicy.Describe(instanceA).ShardId,
            MapShardPartitionPolicy.Describe(instanceB).ShardId);
        MapShardWorkItem workItem = MapShardWorkItem.ForMap(instanceA, _ => { });
        Assert.Same(instanceA, workItem.ShardIdentity);
        Assert.Equal("instance:1:DUNGEON:1001", workItem.ShardId);
        Assert.Throws<InvalidOperationException>(() => instanceA.ShardInstanceId = 2001);
    }

    [Fact]
    public void NormalMapsStayAsOneMapOrInstanceShard()
    {
        var map = new Envirnoment { sMapName = "NORMAL", wWidth = 500, wHeight = 500 };
        MapShardPartitionPlan plan = MapShardPartitionPolicy.Evaluate(
            map,
            new MapShardLoadSample(20_000, TimeSpan.FromMilliseconds(40)),
            Defaults());

        Assert.Equal(250_000, plan.CellCount);
        Assert.Equal(RegionShardEvaluationStatus.NotRequired, plan.RegionStatus);
        Assert.False(plan.RequiresRegionEvaluation);
        Assert.False(plan.RegionCandidate);
        Assert.False(plan.RegionExecutionReady);
        Assert.Equal(RegionGhostDataRequirement.None, plan.GhostRequirements);
    }

    [Fact]
    public void HugeMapsRequireSustainedLoadBeforeBecomingBlockedRegionCandidates()
    {
        var map = new Envirnoment { sMapName = "3", wWidth = 1_000, wHeight = 800 };
        MapShardPartitionOptions options = Defaults();

        MapShardPartitionPlan geometryOnly = MapShardPartitionPolicy.Evaluate(
            map,
            MapShardLoadSample.Empty,
            options);
        Assert.Equal(800_000, geometryOnly.CellCount);
        Assert.Equal(8, geometryOnly.RegionColumns);
        Assert.Equal(7, geometryOnly.RegionRows);
        Assert.Equal(RegionShardEvaluationStatus.AwaitingSustainedLoad, geometryOnly.RegionStatus);
        Assert.False(geometryOnly.RegionCandidate);
        Assert.False(geometryOnly.RegionExecutionReady);

        MapShardPartitionPlan loaded = MapShardPartitionPolicy.Evaluate(
            map,
            new MapShardLoadSample(10_000, TimeSpan.Zero),
            options);
        Assert.Equal(RegionShardEvaluationStatus.CandidateBlockedByGhostBoundary, loaded.RegionStatus);
        Assert.True(loaded.RegionCandidate);
        Assert.False(loaded.RegionExecutionReady);
        Assert.Equal(MapShardPartitionPolicy.RequiredGhostData, loaded.GhostRequirements);
        Assert.Contains("generation", loaded.Reason, StringComparison.Ordinal);
        Assert.Contains("来源 Tick", loaded.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void AuditCommandReadsOnlyMapHeadersAndReportsGeometryAndGhostBoundaries()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"lyomir2-map-audit-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            WriteMapHeader(Path.Combine(directory, "normal.map"), 500, 500);
            WriteMapHeader(Path.Combine(directory, "huge.map"), 1_000, 800);
            File.WriteAllBytes(Path.Combine(directory, "invalid.map"), new byte[] { 1, 2 });
            string output = Path.Combine(directory, "report.json");

            int exitCode = MapPartitionAuditCommand.Run(new[]
            {
                "--map-partition-audit",
                "--map-dir", directory,
                "--assumed-tick-p99-us", "25000",
                "--output", output
            });

            Assert.Equal(0, exitCode);
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(output));
            JsonElement root = document.RootElement;
            Assert.Equal(2, root.GetProperty("MapCount").GetInt32());
            Assert.Equal(1, root.GetProperty("InvalidFileCount").GetInt32());
            Assert.Equal(1, root.GetProperty("GeometryCandidateCount").GetInt32());
            Assert.Equal(1, root.GetProperty("RegionCandidateCount").GetInt32());
            JsonElement huge = root.GetProperty("Maps").EnumerateArray()
                .Single(item => item.GetProperty("FileName").GetString() == "huge.map");
            Assert.False(huge.GetProperty("RegionExecutionReady").GetBoolean());
            Assert.Contains("SourceTick", huge.GetProperty("GhostRequirements").GetString(), StringComparison.Ordinal);
            Assert.Contains("Sequence", huge.GetProperty("GhostRequirements").GetString(), StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    public void Dispose()
    {
        foreach ((string name, string? value) in _environment)
        {
            Environment.SetEnvironmentVariable(name, value);
        }
    }

    private static string[] EnvironmentNames =>
    [
        "LYOMIR2_REGION_SHARD_MIN_CELLS",
        "LYOMIR2_REGION_SHARD_MIN_ENTITIES",
        "LYOMIR2_REGION_SHARD_MIN_TICK_P99_US",
        "LYOMIR2_REGION_SHARD_SIZE",
        "LYOMIR2_REGION_SHARD_GHOST_MARGIN"
    ];

    private static MapShardPartitionOptions Defaults() => new(
        512L * 1024L,
        10_000,
        TimeSpan.FromMilliseconds(20),
        128,
        16);

    private void SetEnvironment(string name, string? value)
    {
        if (!_environment.ContainsKey(name))
        {
            _environment[name] = Environment.GetEnvironmentVariable(name);
        }
        Environment.SetEnvironmentVariable(name, value);
    }

    private static void WriteMapHeader(string path, short width, short height)
    {
        Span<byte> header = stackalloc byte[4];
        BinaryPrimitives.WriteInt16LittleEndian(header, width);
        BinaryPrimitives.WriteInt16LittleEndian(header[2..], height);
        File.WriteAllBytes(path, header.ToArray());
    }
}