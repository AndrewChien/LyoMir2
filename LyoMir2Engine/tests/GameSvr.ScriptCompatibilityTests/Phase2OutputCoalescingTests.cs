using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase2OutputCoalescingTests
{
    [Fact]
    public void PolicyAllowsOnlyProvenMovementAndAppearanceMessages()
    {
        AssertFamily(Grobal2.SM_TURN, WorldOutputCoalesceFamily.Movement);
        AssertFamily(Grobal2.SM_WALK, WorldOutputCoalesceFamily.Movement);
        AssertFamily(Grobal2.SM_RUN, WorldOutputCoalesceFamily.Movement);
        AssertFamily(Grobal2.SM_FEATURECHANGED, WorldOutputCoalesceFamily.Feature);
        AssertFamily(Grobal2.SM_APPEARANCECOLORCHANGED, WorldOutputCoalesceFamily.AppearanceColor);

        int[] criticalMessages =
        {
            Grobal2.SM_RUSH,
            Grobal2.SM_BACKSTEP,
            Grobal2.SM_HIT,
            Grobal2.SM_STRUCK,
            Grobal2.SM_DEATH,
            Grobal2.SM_DISAPPEAR,
            Grobal2.SM_ADDITEM,
            Grobal2.SM_DELITEM,
            Grobal2.SM_UPDATEITEM,
            Grobal2.SM_BUYITEM_SUCCESS,
            Grobal2.SM_BUYITEM_FAIL
        };
        Assert.All(criticalMessages, messageType =>
            Assert.False(WorldOutputCoalescingPolicy.TryGetFamily((ushort)messageType, out _)));
    }

    [Fact]
    public void ExplicitSubjectMustMatchCanonicalPacketBody()
    {
        byte[] body = new ClientPacket { Recog = 17, Ident = Grobal2.SM_WALK }.GetBuffer();

        Assert.Throws<ArgumentException>(() =>
            new SharedWorldOutputPayload(Grobal2.SM_WALK, 18, body));
    }

    [Fact]
    public void BelowHighWatermarkPreservesEveryMessageInFifoOrder()
    {
        using var buffer = CreateBuffer(outputCapacity: 4, coalescePercent: 75);

        Assert.True(buffer.TryEnqueueClientOutput(10, 1, Output(10, 1, Grobal2.SM_WALK, 100, 1)));
        Assert.True(buffer.TryEnqueueClientOutput(11, 1, Output(10, 1, Grobal2.SM_RUN, 100, 2)));

        List<WorldOutputCommand> drained = Drain(buffer);
        Assert.Equal(new ushort[] { 1, 2 }, drained.Select(Marker));
        Assert.Equal(new long[] { 1, 2 }, drained.Select(command => command.Sequence));
        Assert.Equal(0, buffer.CoalescedOutputCount);
        Assert.Equal(0, buffer.SupersededOutputCount);
    }

    [Fact]
    public void CongestionReplacesLatestMovementStateAndKeepsNewestTickAndBody()
    {
        using var buffer = CreateBuffer(outputCapacity: 4, coalescePercent: 50);

        Assert.True(buffer.TryEnqueueClientOutput(10, 1, Output(10, 1, Grobal2.SM_WALK, 100, 1)));
        Assert.True(buffer.TryEnqueueClientOutput(11, 1, Output(10, 1, Grobal2.SM_RUN, 100, 2)));
        Assert.True(buffer.TryEnqueueClientOutput(12, 1, Output(10, 1, Grobal2.SM_TURN, 100, 3)));

        List<WorldOutputCommand> drained = Drain(buffer);
        Assert.Equal(new ushort[] { 1, 3 }, drained.Select(Marker));
        Assert.Equal(new long[] { 10, 12 }, drained.Select(command => command.ProducedAtTick));
        Assert.Equal(new long[] { 1, 3 }, drained.Select(command => command.Sequence));
        Assert.Equal(1, buffer.CoalescedOutputCount);
        Assert.Equal(1, buffer.SupersededOutputCount);
    }

    [Fact]
    public void ReplacedStateMovesBehindInterveningCriticalMessage()
    {
        using var buffer = CreateBuffer(outputCapacity: 6, coalescePercent: 50);

        Assert.True(buffer.TryEnqueueClientOutput(10, 1, Output(10, 1, Grobal2.SM_WALK, 100, 1)));
        Assert.True(buffer.TryEnqueueClientOutput(11, 1, Output(10, 1, Grobal2.SM_RUN, 100, 2)));
        Assert.True(buffer.TryEnqueueClientOutput(12, 1, Output(10, 1, Grobal2.SM_HIT, 100, 90)));
        Assert.True(buffer.TryEnqueueClientOutput(13, 1, Output(10, 1, Grobal2.SM_TURN, 100, 3)));

        List<WorldOutputCommand> drained = Drain(buffer);
        Assert.Equal(new ushort[] { 1, 90, 3 }, drained.Select(Marker));
        Assert.Equal(
            new ushort[] { Grobal2.SM_WALK, Grobal2.SM_HIT, Grobal2.SM_TURN },
            drained.Select(command => command.ClientOutput.Payload.MessageType));
        Assert.True(drained.Select(command => command.Sequence).SequenceEqual(
            drained.Select(command => command.Sequence).OrderBy(sequence => sequence)));
    }

    [Fact]
    public void GateSocketGenerationAndSubjectAreIndependentCoalescingKeys()
    {
        using var buffer = CreateBuffer(outputCapacity: 10, coalescePercent: 50);

        Assert.True(buffer.TryEnqueueClientOutput(1, 1, Output(10, 1, Grobal2.SM_WALK, 100, 1)));
        Assert.True(buffer.TryEnqueueClientOutput(1, 2, Output(10, 1, Grobal2.SM_WALK, 100, 2)));
        Assert.True(buffer.TryEnqueueClientOutput(1, 1, Output(20, 1, Grobal2.SM_WALK, 100, 3)));
        Assert.True(buffer.TryEnqueueClientOutput(1, 1, Output(10, 2, Grobal2.SM_WALK, 100, 4)));
        Assert.True(buffer.TryEnqueueClientOutput(1, 1, Output(10, 1, Grobal2.SM_WALK, 200, 5)));
        Assert.True(buffer.TryEnqueueClientOutput(2, 1, Output(10, 1, Grobal2.SM_RUN, 100, 9)));

        List<WorldOutputCommand> drained = Drain(buffer);
        Assert.Equal(5, drained.Count);
        Assert.Equal(new ushort[] { 2, 3, 4, 5, 9 }, drained.Select(Marker));
        Assert.Equal(1, buffer.CoalescedOutputCount);
    }

    [Fact]
    public void MovementFeatureAndAppearanceColorUseIndependentFamilies()
    {
        using var buffer = CreateBuffer(outputCapacity: 6, coalescePercent: 50);

        Assert.True(buffer.TryEnqueueClientOutput(1, 1, Output(10, 1, Grobal2.SM_WALK, 100, 1)));
        Assert.True(buffer.TryEnqueueClientOutput(1, 1, Output(10, 1, Grobal2.SM_FEATURECHANGED, 100, 2)));
        Assert.True(buffer.TryEnqueueClientOutput(1, 1, Output(10, 1, Grobal2.SM_APPEARANCECOLORCHANGED, 100, 3)));
        Assert.True(buffer.TryEnqueueClientOutput(2, 1, Output(10, 1, Grobal2.SM_RUN, 100, 4)));

        List<WorldOutputCommand> drained = Drain(buffer);
        Assert.Equal(new ushort[] { 2, 3, 4 }, drained.Select(Marker));
        Assert.Equal(
            new ushort[]
            {
                Grobal2.SM_FEATURECHANGED,
                Grobal2.SM_APPEARANCECOLORCHANGED,
                Grobal2.SM_RUN
            },
            drained.Select(command => command.ClientOutput.Payload.MessageType));
    }

    [Fact]
    public void FullQueueDoesNotEvictAnotherFamilyForNewCoalescableState()
    {
        using var buffer = CreateBuffer(outputCapacity: 2, coalescePercent: 100);
        Assert.True(buffer.TryEnqueueClientOutput(
            1,
            1,
            Output(10, 1, Grobal2.SM_FEATURECHANGED, 100, 1)));
        Assert.True(buffer.TryEnqueueClientOutput(
            1,
            1,
            Output(10, 1, Grobal2.SM_APPEARANCECOLORCHANGED, 100, 2)));

        Assert.False(buffer.TryEnqueueClientOutput(
            2,
            1,
            Output(10, 1, Grobal2.SM_WALK, 100, 3)));

        List<WorldOutputCommand> drained = Drain(buffer);
        Assert.Equal(new ushort[] { 1, 2 }, drained.Select(Marker));
        Assert.Equal(0, buffer.SupersededOutputCount);
    }

    [Fact]
    public void CriticalMessageEvictsOnlySameSubjectCoalescableStatesWhenFull()
    {
        using var buffer = CreateBuffer(outputCapacity: 3, coalescePercent: 100);

        Assert.True(buffer.TryEnqueueClientOutput(1, 1, Output(10, 1, Grobal2.SM_WALK, 100, 1)));
        Assert.True(buffer.TryEnqueueClientOutput(1, 1, Output(10, 1, Grobal2.SM_FEATURECHANGED, 100, 2)));
        Assert.True(buffer.TryEnqueueClientOutput(1, 1, Output(10, 1, Grobal2.SM_WALK, 200, 3)));
        Assert.True(buffer.TryEnqueueClientOutput(2, 1, Output(10, 1, Grobal2.SM_HIT, 100, 90)));

        List<WorldOutputCommand> drained = Drain(buffer);
        Assert.Equal(new ushort[] { 3, 90 }, drained.Select(Marker));
        Assert.Equal(new ushort[] { Grobal2.SM_WALK, Grobal2.SM_HIT },
            drained.Select(command => command.ClientOutput.Payload.MessageType));
        Assert.Equal(2, buffer.SupersededOutputCount);
        Assert.Equal(0, buffer.CoalescedOutputCount);
    }

    [Fact]
    public void FullCriticalQueueRejectsWithoutOverwritingAnyCriticalMessage()
    {
        using var buffer = CreateBuffer(outputCapacity: 2, coalescePercent: 50);

        Assert.True(buffer.TryEnqueueClientOutput(1, 1, Output(10, 1, Grobal2.SM_HIT, 100, 1)));
        Assert.True(buffer.TryEnqueueClientOutput(1, 1, Output(10, 1, Grobal2.SM_ADDITEM, 100, 2)));
        Assert.False(buffer.TryEnqueueClientOutput(2, 1, Output(10, 1, Grobal2.SM_DEATH, 100, 3)));

        List<WorldOutputCommand> drained = Drain(buffer);
        Assert.Equal(new ushort[] { 1, 2 }, drained.Select(Marker));
        Assert.Equal(0, buffer.SupersededOutputCount);
    }

    [Fact]
    public void ReplacementUpdatesByteAccountingAndFailedLargerStateLeavesNoStaleState()
    {
        using (var replacement = CreateBuffer(outputCapacity: 2, maxOutputBytes: 100, coalescePercent: 50))
        {
            WorldClientOutput oldState = Output(10, 1, Grobal2.SM_WALK, 100, 1);
            WorldClientOutput newState = Output(10, 1, Grobal2.SM_RUN, 100, 2, extraBytes: 10);
            Assert.True(replacement.TryEnqueueClientOutput(1, 1, oldState));
            Assert.True(replacement.TryEnqueueClientOutput(2, 1, newState));
            Assert.Equal(sizeof(int) + newState.WireLength, replacement.QueuedOutputBytes);
            Assert.Equal(new ushort[] { 2 }, Drain(replacement).Select(Marker));
        }

        using var rejected = CreateBuffer(outputCapacity: 2, maxOutputBytes: 80, coalescePercent: 50);
        Assert.True(rejected.TryEnqueueClientOutput(1, 1, Output(10, 1, Grobal2.SM_WALK, 100, 1)));
        Assert.True(rejected.TryEnqueueClientOutput(1, 1, Output(10, 1, Grobal2.SM_HIT, 200, 2)));
        Assert.False(rejected.TryEnqueueClientOutput(
            2,
            1,
            Output(10, 1, Grobal2.SM_RUN, 100, 3, extraBytes: 20)));

        List<WorldOutputCommand> remaining = Drain(rejected);
        Assert.Equal(new ushort[] { 2 }, remaining.Select(Marker));
        Assert.Equal(1, rejected.SupersededOutputCount);
        Assert.Equal(0, rejected.QueuedOutputBytes);
    }

    [Fact]
    public void StopClearsAccountingIndexesAndAllRetainedPayloadReferences()
    {
        var buffer = CreateBuffer(outputCapacity: 4, coalescePercent: 100);
        Assert.True(buffer.TryEnqueueClientOutput(1, 1, Output(10, 1, Grobal2.SM_WALK, 100, 1)));
        Assert.True(buffer.TryEnqueueClientOutput(1, 1, Output(10, 1, Grobal2.SM_FEATURECHANGED, 100, 2)));
        Assert.Equal(2, buffer.RetainedOutputSlotCount);

        buffer.Stop();

        Assert.Equal(0, buffer.OutputCount);
        Assert.Equal(0, buffer.QueuedOutputBytes);
        Assert.Equal(0, buffer.OutputCoalesceKeyCount);
        Assert.Equal(0, buffer.OutputSubjectKeyCount);
        Assert.Equal(0, buffer.RetainedOutputSlotCount);
        Assert.False(buffer.TryEnqueueClientOutput(2, 1, Output(10, 1, Grobal2.SM_RUN, 100, 3)));
    }

    [Fact]
    public void DisabledFeatureRestoresStrictBoundedFifoAndRejection()
    {
        using var buffer = CreateBuffer(outputCapacity: 1, coalescingEnabled: false);

        Assert.True(buffer.TryEnqueueClientOutput(1, 1, Output(10, 1, Grobal2.SM_WALK, 100, 1)));
        Assert.False(buffer.TryEnqueueClientOutput(2, 1, Output(10, 1, Grobal2.SM_RUN, 100, 2)));

        Assert.Equal(new ushort[] { 1 }, Drain(buffer).Select(Marker));
        Assert.Equal(0, buffer.CoalescedOutputCount);
        Assert.Equal(0, buffer.SupersededOutputCount);
    }

    [Fact]
    public void ConcurrentCriticalProducersPreserveEveryMessageAndMonotonicQueueSequence()
    {
        using var buffer = CreateBuffer(outputCapacity: 128, coalescePercent: 100);

        Parallel.For(0, 100, index =>
        {
            Assert.True(buffer.TryEnqueueClientOutput(
                1,
                index & 3,
                Output(1000 + index, (ushort)index, Grobal2.SM_HIT, index, (ushort)index)));
        });

        List<WorldOutputCommand> drained = Drain(buffer);
        Assert.Equal(100, drained.Count);
        Assert.Equal(100, drained.Select(Marker).Distinct().Count());
        Assert.Equal(
            Enumerable.Range(1, 100).Select(value => (long)value),
            drained.Select(command => command.Sequence));
    }

    [Fact]
    public void RawControlOutputIsNeverCoalescedOrSilentlyAcceptedWhenFull()
    {
        using var buffer = CreateBuffer(outputCapacity: 1, coalescePercent: 50);
        Assert.True(buffer.TryEnqueueClientOutput(1, 1, Output(10, 1, Grobal2.SM_WALK, 100, 1)));

        Assert.False(buffer.TryEnqueueOutput(2, 1, new byte[] { 1, 2, 3, 4 }));
        Assert.Equal(1, buffer.OutputCount);
        Assert.Equal(0, buffer.CoalescedOutputCount);
    }

    [Fact]
    public void CoalescingPublishesLowCardinalityCounters()
    {
        var measurements = new ConcurrentDictionary<string, long>(StringComparer.Ordinal);
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, activeListener) =>
        {
            if (instrument.Meter.Name == GameServerMetrics.MeterName
                && instrument.Name is
                    "lyomir2.world.outputs.coalesced" or
                    "lyomir2.world.outputs.superseded" or
                    "lyomir2.world.outputs.coalesced.bytes")
            {
                activeListener.EnableMeasurementEvents(instrument);
            }
        };
        listener.SetMeasurementEventCallback<long>((instrument, value, _, _) =>
            measurements.AddOrUpdate(instrument.Name, value, (_, current) => current + value));
        listener.Start();

        using var buffer = CreateBuffer(outputCapacity: 1, coalescePercent: 50);
        Assert.True(buffer.TryEnqueueClientOutput(1, 1, Output(10, 1, Grobal2.SM_WALK, 100, 1)));
        Assert.True(buffer.TryEnqueueClientOutput(2, 1, Output(10, 1, Grobal2.SM_RUN, 100, 2)));
        Assert.True(buffer.TryEnqueueClientOutput(3, 1, Output(10, 1, Grobal2.SM_HIT, 100, 3)));

        Assert.True(measurements["lyomir2.world.outputs.coalesced"] >= 1);
        Assert.True(measurements["lyomir2.world.outputs.superseded"] >= 2);
        Assert.True(measurements["lyomir2.world.outputs.coalesced.bytes"] > 0);
    }

    [Fact]
    public void ProductionSourceInventoryAdrAndReportKeepTheSafetyBoundary()
    {
        string root = FindRepositoryRoot();
        string buffer = Read(root, "GameSvr", "Simulation", "WorldCommandBuffer.cs");
        string payload = Read(root, "GameSvr", "Simulation", "BroadcastOutputPipeline.cs");
        string metrics = Read(root, "GameSvr", "Diagnostics", "GameServerMetrics.cs");
        string engine = Read(root, "GameSvr", "UsrSystem", "UsrEngn.cs");
        string inventory = Read(root, "Architecture", "Inventories", "GameClientGateGameSvrNetworkFlow.json");
        string adr = Read(root, "Architecture", "ADR", "ADR-0109-phase2-congestion-output-coalescing.md");
        string report = Read(root, "Performance", "Baselines", "phase2-output-coalescing-20260715.md");
        string todo = Read(root, "极致性能与统一假人架构改造TODO.md");

        Assert.DoesNotContain("Channel<WorldOutputCommand>", buffer, StringComparison.Ordinal);
        Assert.Contains("WorldOutputQueueEntry[]", buffer, StringComparison.Ordinal);
        Assert.Contains("MoveOutputToTail", buffer, StringComparison.Ordinal);
        Assert.Contains("LYOMIR2_OUTPUT_COALESCING", buffer, StringComparison.Ordinal);
        Assert.Contains("LYOMIR2_OUTPUT_COALESCE_PERCENT", buffer, StringComparison.Ordinal);
        Assert.Contains("public int SubjectId", payload, StringComparison.Ordinal);
        Assert.Contains("lyomir2.world.outputs.coalesced", metrics, StringComparison.Ordinal);
        Assert.Contains("GameServerMetrics.WorldOutputFallback();", engine, StringComparison.Ordinal);
        Assert.Contains("\"schemaVersion\": 10", inventory, StringComparison.Ordinal);
        Assert.Contains("\"outputCoalescing\"", inventory, StringComparison.Ordinal);
        Assert.Contains("未列入白名单的协议一律按关键消息处理", adr, StringComparison.Ordinal);
        Assert.Contains("不能外推端到端吞吐", report, StringComparison.Ordinal);
        Assert.Contains("232.746 ns", report, StringComparison.Ordinal);
        Assert.Contains("302.142 ns", report, StringComparison.Ordinal);
        Assert.Contains("- [x] 可覆盖的移动/外观消息拥塞时合并", todo, StringComparison.Ordinal);
        Assert.Contains("- [x] 限制每连接入站命令、出站字节、最大帧和积压时间", todo, StringComparison.Ordinal);
        Assert.Contains("- [x] 网络线程只解析/入队", todo, StringComparison.Ordinal);
    }

    [Fact]
    public void RandomizedMixedTrafficKeepsDepthBytesAndSequenceBalanced()
    {
        var random = new Random(20260715);
        for (int round = 0; round < 64; round++)
        {
            using var buffer = CreateBuffer(
                outputCapacity: 16,
                maxOutputBytes: 512,
                coalescePercent: 63);
            long lastDrainedSequence = 0;
            for (int operation = 0; operation < 256; operation++)
            {
                if (random.Next(5) == 0)
                {
                    AssertDrainAccounting(
                        buffer,
                        random.Next(1, 6),
                        ref lastDrainedSequence);
                }
                else if (random.Next(12) == 0)
                {
                    buffer.TryEnqueueOutput(
                        operation,
                        random.Next(3),
                        new byte[random.Next(1, 80)]);
                }
                else
                {
                    int[] messageTypes =
                    {
                        Grobal2.SM_WALK,
                        Grobal2.SM_RUN,
                        Grobal2.SM_FEATURECHANGED,
                        Grobal2.SM_APPEARANCECOLORCHANGED,
                        Grobal2.SM_HIT,
                        Grobal2.SM_ADDITEM,
                        Grobal2.SM_DEATH
                    };
                    buffer.TryEnqueueClientOutput(
                        operation,
                        random.Next(3),
                        Output(
                            100 + random.Next(4),
                            (ushort)random.Next(2),
                            messageTypes[random.Next(messageTypes.Length)],
                            1000 + random.Next(6),
                            (ushort)operation,
                            random.Next(41)));
                }

                Assert.InRange(buffer.OutputCount, 0, 16);
                Assert.InRange(buffer.QueuedOutputBytes, 0, 512);
                Assert.InRange(buffer.RetainedOutputSlotCount, 0, 16);
                Assert.Equal(buffer.OutputCount, buffer.RetainedOutputSlotCount);
            }

            while (buffer.OutputCount > 0)
            {
                AssertDrainAccounting(buffer, random.Next(1, 6), ref lastDrainedSequence);
            }
            Assert.Equal(0, buffer.QueuedOutputBytes);
            Assert.Equal(0, buffer.OutputCoalesceKeyCount);
            Assert.Equal(0, buffer.OutputSubjectKeyCount);
            Assert.Equal(0, buffer.RetainedOutputSlotCount);
        }
    }

    private static WorldCommandBuffer CreateBuffer(
        int outputCapacity,
        long maxOutputBytes = 4096,
        int coalescePercent = 75,
        bool coalescingEnabled = true)
    {
        return new WorldCommandBuffer(
            inputCapacity: 2,
            outputCapacity,
            maxOutputBytes,
            coalescingEnabled,
            coalescePercent);
    }

    private static WorldClientOutput Output(
        int socket,
        ushort socketIndex,
        int messageType,
        int subjectId,
        ushort marker,
        int extraBytes = 0)
    {
        var body = new byte[ClientPacket.PackSize + extraBytes];
        new ClientPacket
        {
            Recog = subjectId,
            Ident = (ushort)messageType,
            Param = marker
        }.Write(body);
        return new WorldClientOutput(
            socket,
            socketIndex,
            new SharedWorldOutputPayload((ushort)messageType, subjectId, body));
    }

    private static List<WorldOutputCommand> Drain(WorldCommandBuffer buffer)
    {
        var commands = new List<WorldOutputCommand>();
        buffer.DrainOutputs(1024, commands.Add);
        return commands;
    }

    private static ushort Marker(WorldOutputCommand command)
    {
        return BinaryPrimitives.ReadUInt16LittleEndian(command.ClientOutput.Payload.Body.Span[6..]);
    }

    private static void AssertDrainAccounting(
        WorldCommandBuffer buffer,
        int maxCommands,
        ref long lastDrainedSequence)
    {
        int beforeCount = buffer.OutputCount;
        long beforeBytes = buffer.QueuedOutputBytes;
        var drained = new List<WorldOutputCommand>();
        int processed = buffer.DrainOutputs(maxCommands, drained.Add);

        Assert.Equal(processed, drained.Count);
        Assert.Equal(beforeCount - processed, buffer.OutputCount);
        Assert.Equal(
            beforeBytes - drained.Sum(command => (long)command.ReservedBytes),
            buffer.QueuedOutputBytes);
        foreach (WorldOutputCommand command in drained)
        {
            Assert.True(command.Sequence > lastDrainedSequence);
            lastDrainedSequence = command.Sequence;
        }
    }

    private static void AssertFamily(int messageType, WorldOutputCoalesceFamily expected)
    {
        Assert.True(WorldOutputCoalescingPolicy.TryGetFamily((ushort)messageType, out var actual));
        Assert.Equal(expected, actual);
    }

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

    private static string Read(string root, params string[] path) =>
        File.ReadAllText(Path.Combine(new[] { root }.Concat(path).ToArray()));
}
