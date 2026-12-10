using System.Collections;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class HotPathAllocationTests
{
    [Fact]
    public void ValueSetPredicatesMatchLegacyArrayListMembership()
    {
        var projectile = new ArrayList(new int[]
        {
            SpellsDef.SKILL_FIREBALL,
            SpellsDef.SKILL_FIREBALL2,
            SpellsDef.SKILL_FIRECHARM
        });
        var fireball = new ArrayList(new int[]
        {
            SpellsDef.SKILL_FIREBALL,
            SpellsDef.SKILL_FIREBALL2
        });
        var longRange = new ArrayList(new int[] { 60, 61, 62 });
        var equipmentModes = new ArrayList(new int[] { 15, 19, 20, 21, 22, 23, 24, 26 });
        var accessoryModes = new ArrayList(new int[] { 19, 20, 21, 22, 23, 24, 26 });
        var weaponVisuals = new ArrayList(new int[] { 114, 160, 161, 162 });
        var obstacleRaces = new ArrayList(new int[] { 91, 92, 97, 101, 102, 104 });
        var excludedRaces = new ArrayList(new int[] { 55, 79, 109, 110, 111, 128, 143, 145, 147, 151, 153, 156 });

        for (var value = 0; value <= 255; value++)
        {
            Assert.Equal(projectile.Contains(value), HotPathValueSets.IsProjectileMagic(value));
            Assert.Equal(fireball.Contains(value), HotPathValueSets.IsFireballMagic(value));
            Assert.Equal(longRange.Contains(value), HotPathValueSets.IsLongRangeRobotMagic(value));
            Assert.Equal(equipmentModes.Contains(value), HotPathValueSets.IsEquipmentValueMode(value));
            Assert.Equal(accessoryModes.Contains(value), HotPathValueSets.IsAccessoryMode(value));
            Assert.Equal(weaponVisuals.Contains(value), HotPathValueSets.IsSpecialWeaponVisual(value));
            Assert.Equal(obstacleRaces.Contains(value), HotPathValueSets.IsRobotObstacleRace(value));
            Assert.Equal(excludedRaces.Contains(value), HotPathValueSets.IsRobotExcludedTargetRace(value));
        }
    }

    [Fact]
    public void DirectMembershipAvoidsLegacyArrayListAllocations()
    {
        const int iterations = 10_000;
        _ = LegacyContains(60);
        _ = HotPathValueSets.IsLongRangeRobotMagic(60);

        var legacyStart = GC.GetAllocatedBytesForCurrentThread();
        var legacyMatches = 0;
        for (var i = 0; i < iterations; i++)
        {
            if (LegacyContains(i & 63))
            {
                legacyMatches++;
            }
        }
        var legacyAllocated = GC.GetAllocatedBytesForCurrentThread() - legacyStart;

        var optimizedStart = GC.GetAllocatedBytesForCurrentThread();
        var optimizedMatches = 0;
        for (var i = 0; i < iterations; i++)
        {
            if (HotPathValueSets.IsLongRangeRobotMagic(i & 63))
            {
                optimizedMatches++;
            }
        }
        var optimizedAllocated = GC.GetAllocatedBytesForCurrentThread() - optimizedStart;

        Assert.Equal(legacyMatches, optimizedMatches);
        Assert.True(legacyAllocated > 0, $"旧路径应产生分配，实际为 {legacyAllocated} 字节。");
        Assert.Equal(0, optimizedAllocated);
    }

    private static bool LegacyContains(int magicId)
    {
        return new ArrayList(new short[] { 60, 61, 62 }).Contains((short)magicId);
    }
}

public sealed class MirLogQueueTests
{
    [Fact]
    public void BoundedQueueDropsNonCriticalConsoleEntryButPreservesAdminBuffer()
    {
        var admin = new GameAdminLogBuffer(100);
        var sink = new CapturingLogSink();
        using var log = new MirLog(admin, sink, queueCapacity: 2, batchSize: 2, flushInterval: Timeout.InfiniteTimeSpan);

        log.LogInfo("one", MessageType.Success, MessageLevel.None, ConsoleColor.Black);
        log.LogInfo("two", MessageType.Success, MessageLevel.None, ConsoleColor.Black);
        log.LogInfo("three", MessageType.Success, MessageLevel.None, ConsoleColor.Black);

        Assert.Equal(2, log.QueuedCount);
        Assert.Equal(1, log.DroppedCount);
        Assert.Equal(3, admin.GetRecent(10).Count);

        Assert.Equal(2, log.DrainForValidation());
        Assert.Equal(new[] { "one", "two" }, sink.Messages);
        Assert.Equal(0, log.QueuedCount);
        Assert.Equal(new[] { 2 }, sink.BatchSizes);
    }

    [Fact]
    public void CriticalEntryFallsBackSynchronouslyWhenQueueIsFull()
    {
        var sink = new CapturingLogSink();
        using var log = new MirLog(
            new GameAdminLogBuffer(100),
            sink,
            queueCapacity: 1,
            batchSize: 1,
            flushInterval: Timeout.InfiniteTimeSpan);

        log.LogInfo("queued", MessageType.Success, MessageLevel.None, ConsoleColor.Black);
        log.Error("critical", MessageType.Error);

        Assert.Contains("critical", sink.Messages);
        Assert.Equal(1, log.QueuedCount);
        Assert.Equal(1, log.DroppedCount);

        log.DrainForValidation();
        Assert.Contains("queued", sink.Messages);
    }

    [Fact]
    public void LowLevelSamplingIsDeterministicAndAdminEntriesRemainComplete()
    {
        var admin = new GameAdminLogBuffer(100);
        var sink = new CapturingLogSink();
        using var log = new MirLog(
            admin,
            sink,
            queueCapacity: 4,
            batchSize: 4,
            lowLevelSampleRate: 2,
            flushInterval: Timeout.InfiniteTimeSpan);

        log.LogInfo("sampled-out", MessageType.Success, MessageLevel.Low);
        log.LogInfo("kept", MessageType.Success, MessageLevel.Low);

        Assert.Equal(1, log.QueuedCount);
        Assert.Equal(1, log.DroppedCount);
        Assert.Equal(2, admin.GetRecent(10).Count);

        log.DrainForValidation();
        Assert.Equal(new[] { "kept" }, sink.Messages);
    }

    private sealed class CapturingLogSink : ILogBatchSink
    {
        private readonly List<string> _messages = new();
        private readonly List<int> _batchSizes = new();

        public IReadOnlyList<string> Messages => _messages;
        public IReadOnlyList<int> BatchSizes => _batchSizes;

        public void Write(ReadOnlySpan<LogRecord> records)
        {
            _batchSizes.Add(records.Length);
            for (var i = 0; i < records.Length; i++)
            {
                _messages.Add(records[i].Message);
            }
        }
    }
}
