using System.Buffers.Binary;
using GameSvr.Simulation;
using Robot.Core;
using SystemModule;
using SystemModule.Packages;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class WorldCommandBufferTests
{
    [Fact]
    public void InputBufferIsBoundedAndDrainsInSequenceOrder()
    {
        using var buffer = new WorldCommandBuffer(inputCapacity: 2, outputCapacity: 2, maxOutputBytes: 16);
        var player = new TPlayObject { m_nSessionID = 17 };
        var firstPacket = new ClientPacket { Ident = 101 };
        var secondPacket = new ClientPacket { Ident = 102 };

        Assert.True(buffer.TryEnqueueInput(3, player, firstPacket, "first"));
        Assert.True(buffer.TryEnqueueInput(3, player, secondPacket, "second"));
        Assert.False(buffer.TryEnqueueInput(3, player, new ClientPacket { Ident = 103 }, "overflow"));

        var drained = new List<PlayerInputCommand>();
        Assert.Equal(2, buffer.DrainInputs(8, drained.Add));
        Assert.Equal(new long[] { 1, 2 }, drained.Select(item => item.Sequence));
        Assert.Equal(new[] { "first", "second" }, drained.Select(item => item.Payload));
        Assert.All(drained, item => Assert.Equal(17, item.SessionId));
        Assert.Equal(0, buffer.InputCount);
    }

    [Fact]
    public void ClientRobotCommandAndLifecycleInputsShareSequenceCapacityAndDrainBudget()
    {
        using var buffer = new WorldCommandBuffer(inputCapacity: 4, outputCapacity: 2, maxOutputBytes: 16);
        var player = new TPlayObject { m_nSessionID = 17 };
        var robot = new RobotPlayObject { m_nSessionID = 18 };
        RobotCommand robotCommand = RobotCommand.CastSkill(7, 9, 33, 44, 55, 66);

        Assert.True(buffer.TryEnqueueInput(3, player, new ClientPacket { Ident = 101 }, "first"));
        Assert.True(buffer.TryEnqueueRobotInput(3, robot, robotCommand));
        Assert.True(buffer.TryEnqueueRobotLifecycleTick(3, robot));
        Assert.True(buffer.TryEnqueueInput(3, player, new ClientPacket { Ident = 102 }, "fourth"));
        Assert.False(buffer.TryEnqueueRobotInput(3, robot, RobotCommand.Attack(7, 10, 45)));

        var drained = new List<PlayerInputCommand>();
        Assert.Equal(3, buffer.DrainInputs(3, drained.Add));
        Assert.Equal(new long[] { 1, 2, 3 }, drained.Select(item => item.Sequence));
        Assert.Equal(PlayerInputKind.ClientPacket, drained[0].Kind);
        Assert.Equal(PlayerInputKind.RobotCommand, drained[1].Kind);
        Assert.Equal(PlayerInputKind.RobotLifecycleTick, drained[2].Kind);
        Assert.Same(robot, drained[1].Player);
        Assert.Same(robot, drained[2].Player);
        Assert.Equal(18, drained[1].SessionId);
        Assert.Equal(18, drained[2].SessionId);
        Assert.Equal(robotCommand, drained[1].RobotCommand);
        Assert.Equal(default, drained[2].RobotCommand);
        Assert.Equal(1, buffer.InputCount);

        Assert.Equal(1, buffer.DrainInputs(2, drained.Add));
        Assert.Equal(4, drained[3].Sequence);
    }

    [Fact]
    public void RobotInputRunsOnlyWhenDrainedAndIsRejectedAfterStop()
    {
        var buffer = new WorldCommandBuffer(inputCapacity: 2, outputCapacity: 2, maxOutputBytes: 16);
        var robot = new RobotPlayObject { m_nSessionID = 19 };
        RobotCommand command = RobotCommand.Move(8, 1, 20, 21);
        int executions = 0;

        Assert.True(buffer.TryEnqueueRobotInput(4, robot, command));
        Assert.Equal(0, executions);
        Assert.Equal(1, buffer.DrainInputs(1, _ => executions++));
        Assert.Equal(1, executions);

        buffer.Stop();
        Assert.False(buffer.TryEnqueueRobotInput(4, robot, command));
        Assert.False(buffer.TryEnqueueRobotLifecycleTick(4, robot));
    }

    [Fact]
    public void ConcurrentInputProducersReceiveDeterministicMonotonicSequence()
    {
        using var buffer = new WorldCommandBuffer(inputCapacity: 128, outputCapacity: 2, maxOutputBytes: 16);
        var player = new TPlayObject { m_nSessionID = 23 };

        Parallel.For(0, 100, index =>
        {
            Assert.True(buffer.TryEnqueueInput(9, player, new ClientPacket { Ident = (ushort)index }, index.ToString()));
        });

        var drained = new List<PlayerInputCommand>();
        Assert.Equal(100, buffer.DrainInputs(128, drained.Add));
        Assert.Equal(Enumerable.Range(1, 100).Select(value => (long)value), drained.Select(item => item.Sequence));
    }

    [Fact]
    public void OutputBufferEnforcesCommandAndByteLimitsAndTransfersOwnership()
    {
        using var buffer = new WorldCommandBuffer(inputCapacity: 2, outputCapacity: 2, maxOutputBytes: 10);
        var first = new byte[] { 1, 2, 3, 4, 5, 6 };
        var second = new byte[] { 7, 8, 9, 10 };

        Assert.True(buffer.TryEnqueueOutput(4, 11, first));
        Assert.True(buffer.TryEnqueueOutput(4, 12, second));
        Assert.False(buffer.TryEnqueueOutput(4, 13, new byte[] { 11 }));
        Assert.Equal(10, buffer.QueuedOutputBytes);

        var drained = new List<WorldOutputCommand>();
        Assert.Equal(1, buffer.DrainOutputs(1, drained.Add));
        Assert.Same(first, drained[0].Buffer);
        Assert.Equal(4, buffer.QueuedOutputBytes);
        Assert.Equal(1, buffer.OutputCount);

        Assert.Equal(1, buffer.DrainOutputs(8, drained.Add));
        Assert.Same(second, drained[1].Buffer);
        Assert.Equal(0, buffer.QueuedOutputBytes);
        Assert.Equal(0, buffer.OutputCount);
    }

    [Fact]
    public void StopRejectsNewCommandsAndReleasesAllReservations()
    {
        var buffer = new WorldCommandBuffer(inputCapacity: 2, outputCapacity: 2, maxOutputBytes: 16);
        var player = new TPlayObject();
        Assert.True(buffer.TryEnqueueInput(0, player, new ClientPacket(), string.Empty));
        Assert.True(buffer.TryEnqueueOutput(0, 1, new byte[8]));

        buffer.Stop();

        Assert.Equal(0, buffer.InputCount);
        Assert.Equal(0, buffer.OutputCount);
        Assert.Equal(0, buffer.QueuedOutputBytes);
        Assert.False(buffer.TryEnqueueInput(0, player, new ClientPacket(), string.Empty));
        Assert.False(buffer.TryEnqueueOutput(0, 1, new byte[1]));
    }

    [Fact]
    public void TickPayloadCacheSerializesOnceAndReusesSharedBody()
    {
        var cache = new TickBroadcastPayloadCache(capacity: 1);
        var packet = new ClientPacket
        {
            Recog = 17,
            Ident = 101,
            Param = 23,
            Tag = 29,
            Series = 31
        };

        SharedWorldOutputPayload first = cache.GetOrCreate(7, packet, "广播", out bool firstReused);
        SharedWorldOutputPayload second = cache.GetOrCreate(7, packet, "广播", out bool secondReused);

        Assert.False(firstReused);
        Assert.True(secondReused);
        Assert.Same(first, second);
        Assert.Equal(packet.Recog, first.SubjectId);
        Assert.Equal(packet.GetBuffer().Concat(HUtil32.GetBytes("广播")), first.Body.ToArray());

        SharedWorldOutputPayload uncached = cache.GetOrCreate(
            7,
            new ClientPacket { Ident = 102 },
            "容量溢出",
            out bool overflowReused);
        Assert.False(overflowReused);
        Assert.NotNull(uncached);

        BroadcastPayloadCacheSnapshot sameTick = cache.Snapshot();
        Assert.Equal(7, sameTick.Tick);
        Assert.Equal(1, sameTick.Count);
        Assert.Equal(2, sameTick.Serialized);
        Assert.Equal(1, sameTick.Reused);
        Assert.Equal(1, sameTick.Rejected);

        SharedWorldOutputPayload nextTick = cache.GetOrCreate(8, packet, "广播", out bool nextTickReused);
        Assert.False(nextTickReused);
        Assert.NotSame(first, nextTick);
        Assert.Equal(1, cache.Snapshot().Count);

        SharedWorldOutputPayload staleTick = cache.GetOrCreate(7, packet, "广播", out bool staleTickReused);
        Assert.False(staleTickReused);
        Assert.NotSame(nextTick, staleTick);
        Assert.Equal(8, cache.Snapshot().Tick);
        SharedWorldOutputPayload currentAgain = cache.GetOrCreate(8, packet, "广播", out bool currentAgainReused);
        Assert.True(currentAgainReused);
        Assert.Same(nextTick, currentAgain);
    }

    [Fact]
    public void ClientOutputsReserveCompleteWireBytesEvenWhenPayloadIsShared()
    {
        var shared = new SharedWorldOutputPayload(201, new byte[ClientPacket.PackSize]);
        var output = new WorldClientOutput(11, 1, shared);
        int reservedPerOutput = sizeof(int) + output.WireLength;
        using var buffer = new WorldCommandBuffer(
            inputCapacity: 2,
            outputCapacity: 3,
            maxOutputBytes: reservedPerOutput * 2);

        Assert.True(buffer.TryEnqueueClientOutput(9, 4, output));
        Assert.True(buffer.TryEnqueueClientOutput(9, 4, new WorldClientOutput(12, 2, shared)));
        Assert.False(buffer.TryEnqueueClientOutput(9, 4, new WorldClientOutput(13, 3, shared)));
        Assert.Equal(reservedPerOutput * 2, buffer.QueuedOutputBytes);

        var drained = new List<WorldOutputCommand>();
        Assert.Equal(2, buffer.DrainOutputs(3, drained.Add));
        Assert.Equal(new long[] { 1, 2 }, drained.Select(command => command.Sequence));
        Assert.All(drained, command => Assert.True(command.IsClientOutput));
        Assert.All(drained, command => Assert.Same(shared, command.ClientOutput.Payload));
        Assert.Equal(0, buffer.QueuedOutputBytes);
    }

    [Fact]
    public void BatcherCombinesSameTickGateAndMessageTypeIntoOneWireBuffer()
    {
        var cache = new TickBroadcastPayloadCache(capacity: 8);
        var packet = new ClientPacket
        {
            Recog = 41,
            Ident = 301,
            Param = 43,
            Tag = 47,
            Series = 53
        };
        SharedWorldOutputPayload payload = cache.GetOrCreate(12, packet, "共享正文", out _);
        using var commands = new WorldCommandBuffer(inputCapacity: 2, outputCapacity: 8, maxOutputBytes: 4096);
        Assert.True(commands.TryEnqueueClientOutput(12, 5, new WorldClientOutput(1001, 11, payload)));
        Assert.True(commands.TryEnqueueClientOutput(12, 5, new WorldClientOutput(1002, 12, payload)));
        Assert.True(commands.TryEnqueueClientOutput(12, 5, new WorldClientOutput(1003, 13, payload)));

        using var batcher = new WorldOutputBatcher(maxBatchBytes: 4096, maxBatchMessages: 8);
        var batches = new List<(int GateIndex, byte[] Buffer)>();
        Assert.Equal(3, batcher.Drain(
            commands,
            8,
            (gateIndex, buffer) => batches.Add((gateIndex, buffer.ToArray())),
            (gateIndex, batch) =>
            {
                batches.Add((gateIndex, ConsumeSharedBatch(batch)));
                return true;
            }));

        (int gateIndex, byte[] batch) = Assert.Single(batches);
        Assert.Equal(5, gateIndex);
        Assert.Equal(batch.Length - sizeof(int), BinaryPrimitives.ReadInt32LittleEndian(batch));

        int offset = sizeof(int);
        for (int index = 0; index < 3; index++)
        {
            PacketHeader header = GateService.ReadPacketHeader(batch.AsSpan(offset, PacketHeader.PacketSize));
            Assert.Equal(Grobal2.RUNGATECODE, header.PacketCode);
            Assert.Equal(1001 + index, header.Socket);
            Assert.Equal((ushort)(11 + index), header.SocketIdx);
            Assert.Equal(Grobal2.GM_DATA, header.Ident);
            Assert.Equal(payload.Body.Length, header.PackLength);
            offset += PacketHeader.PacketSize;
            Assert.Equal(payload.Body.ToArray(), batch.AsSpan(offset, header.PackLength).ToArray());
            offset += header.PackLength;
        }
        Assert.Equal(batch.Length, offset);
    }

    [Fact]
    public void BatcherFlushesBeforeMessageTypeOrTickChangesAndPreservesGateOrder()
    {
        var cache = new TickBroadcastPayloadCache(capacity: 8);
        SharedWorldOutputPayload typeOne = cache.GetOrCreate(
            21,
            new ClientPacket { Ident = 401 },
            "first",
            out _);
        SharedWorldOutputPayload typeTwo = cache.GetOrCreate(
            21,
            new ClientPacket { Ident = 402 },
            "second",
            out _);
        SharedWorldOutputPayload nextTick = cache.GetOrCreate(
            22,
            new ClientPacket { Ident = 402 },
            "third",
            out _);
        using var commands = new WorldCommandBuffer(inputCapacity: 2, outputCapacity: 8, maxOutputBytes: 4096);
        Assert.True(commands.TryEnqueueClientOutput(21, 6, new WorldClientOutput(1, 1, typeOne)));
        Assert.True(commands.TryEnqueueClientOutput(21, 6, new WorldClientOutput(2, 2, typeTwo)));
        Assert.True(commands.TryEnqueueClientOutput(22, 6, new WorldClientOutput(3, 3, nextTick)));

        using var batcher = new WorldOutputBatcher(maxBatchBytes: 4096, maxBatchMessages: 8);
        var batches = new List<byte[]>();
        Assert.Equal(3, batcher.Drain(
            commands,
            8,
            (_, buffer) => batches.Add(buffer.ToArray()),
            (_, batch) =>
            {
                batches.Add(ConsumeSharedBatch(batch));
                return true;
            }));

        Assert.Equal(3, batches.Count);
        Assert.Equal(
            new ushort[] { 401, 402, 402 },
            batches.Select(batch => BinaryPrimitives.ReadUInt16LittleEndian(
                batch.AsSpan(sizeof(int) + PacketHeader.PacketSize + sizeof(int), sizeof(ushort)))).ToArray());
        Assert.Equal(
            new[] { 1, 2, 3 },
            batches.Select(batch => GateService.ReadPacketHeader(
                batch.AsSpan(sizeof(int), PacketHeader.PacketSize)).Socket).ToArray());
    }

    [Fact]
    public void BatcherSplitsAtConfiguredMessageLimitWithoutDroppingOutputs()
    {
        var payload = new SharedWorldOutputPayload(501, new ClientPacket { Ident = 501 }.GetBuffer());
        using var commands = new WorldCommandBuffer(inputCapacity: 2, outputCapacity: 8, maxOutputBytes: 4096);
        for (int index = 0; index < 5; index++)
        {
            Assert.True(commands.TryEnqueueClientOutput(
                31,
                7,
                new WorldClientOutput(200 + index, (ushort)index, payload)));
        }

        using var batcher = new WorldOutputBatcher(maxBatchBytes: 4096, maxBatchMessages: 2);
        var batches = new List<byte[]>();
        Assert.Equal(5, batcher.Drain(
            commands,
            8,
            (_, buffer) => batches.Add(buffer.ToArray()),
            (_, batch) =>
            {
                batches.Add(ConsumeSharedBatch(batch));
                return true;
            }));

        Assert.Equal(3, batches.Count);
        Assert.Equal(new[] { 2, 2, 1 }, batches.Select(batch =>
        {
            int frameLength = PacketHeader.PacketSize + payload.Body.Length;
            return (batch.Length - sizeof(int)) / frameLength;
        }).ToArray());
        Assert.Equal(0, commands.OutputCount);
        Assert.Equal(0, commands.QueuedOutputBytes);
    }

    private static byte[] ConsumeSharedBatch(SharedGateSendBatch batch)
    {
        using (batch)
        {
            var wire = new byte[batch.SendLength];
            batch.CopyTo(wire);
            return wire;
        }
    }

}
