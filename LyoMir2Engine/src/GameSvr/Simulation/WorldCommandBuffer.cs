using System.Threading.Channels;
using Robot.Core;
using SystemModule;
using SystemModule.Packages;

namespace GameSvr.Simulation;

internal enum PlayerInputKind
{
    ClientPacket = 0,
    RobotCommand = 1,
    RobotLifecycleTick = 2
}

internal readonly record struct WorldDomainCommand(
    long Sequence,
    long EnqueuedAfterTick,
    string Domain,
    string Reason,
    Action Action);

internal readonly record struct PlayerInputCommand
{
    private PlayerInputCommand(
        long sequence,
        long enqueuedAfterTick,
        TPlayObject player,
        int sessionId,
        PlayerInputKind kind,
        ClientPacket packet,
        string payload,
        RobotCommand robotCommand)
    {
        Sequence = sequence;
        EnqueuedAfterTick = enqueuedAfterTick;
        Player = player;
        SessionId = sessionId;
        Kind = kind;
        Packet = packet;
        Payload = payload;
        RobotCommand = robotCommand;
    }

    public long Sequence { get; }

    public long EnqueuedAfterTick { get; }

    public TPlayObject Player { get; }

    public int SessionId { get; }

    public PlayerInputKind Kind { get; }

    public ClientPacket Packet { get; }

    public string Payload { get; }

    public RobotCommand RobotCommand { get; }

    public static PlayerInputCommand FromClientPacket(
        long sequence,
        long enqueuedAfterTick,
        TPlayObject player,
        ClientPacket packet,
        string payload)
    {
        return new PlayerInputCommand(
            sequence,
            enqueuedAfterTick,
            player,
            player.m_nSessionID,
            PlayerInputKind.ClientPacket,
            packet,
            payload ?? string.Empty,
            default);
    }

    public static PlayerInputCommand FromRobotCommand(
        long sequence,
        long enqueuedAfterTick,
        RobotPlayObject player,
        in RobotCommand command)
    {
        return new PlayerInputCommand(
            sequence,
            enqueuedAfterTick,
            player,
            player.m_nSessionID,
            PlayerInputKind.RobotCommand,
            null,
            string.Empty,
            command);
    }

    public static PlayerInputCommand FromRobotLifecycleTick(
        long sequence,
        long enqueuedAfterTick,
        RobotPlayObject player)
    {
        return new PlayerInputCommand(
            sequence,
            enqueuedAfterTick,
            player,
            player.m_nSessionID,
            PlayerInputKind.RobotLifecycleTick,
            null,
            string.Empty,
            default);
    }
}

internal readonly record struct WorldOutputCommand
{
    public WorldOutputCommand(
        long sequence,
        long producedAtTick,
        int gateIndex,
        byte[] buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        Sequence = sequence;
        ProducedAtTick = producedAtTick;
        GateIndex = gateIndex;
        Buffer = buffer;
        ClientOutput = default;
        ReservedBytes = buffer.Length;
    }

    public WorldOutputCommand(
        long sequence,
        long producedAtTick,
        int gateIndex,
        WorldClientOutput clientOutput)
    {
        ArgumentNullException.ThrowIfNull(clientOutput.Payload);
        Sequence = sequence;
        ProducedAtTick = producedAtTick;
        GateIndex = gateIndex;
        Buffer = null;
        ClientOutput = clientOutput;
        ReservedBytes = sizeof(int) + clientOutput.WireLength;
    }

    public long Sequence { get; }

    public long ProducedAtTick { get; }

    public int GateIndex { get; }

    public byte[] Buffer { get; }

    public WorldClientOutput ClientOutput { get; }

    public int ReservedBytes { get; }

    public bool IsClientOutput => ClientOutput.Payload != null;
}

internal enum WorldOutputCoalesceFamily : byte
{
    None = 0,
    Movement = 1,
    Feature = 2,
    AppearanceColor = 3
}

internal static class WorldOutputCoalescingPolicy
{
    public static bool TryGetFamily(ushort messageType, out WorldOutputCoalesceFamily family)
    {
        family = messageType switch
        {
            (ushort)Grobal2.SM_TURN or
            (ushort)Grobal2.SM_WALK or
            (ushort)Grobal2.SM_RUN => WorldOutputCoalesceFamily.Movement,
            (ushort)Grobal2.SM_FEATURECHANGED => WorldOutputCoalesceFamily.Feature,
            (ushort)Grobal2.SM_APPEARANCECOLORCHANGED => WorldOutputCoalesceFamily.AppearanceColor,
            _ => WorldOutputCoalesceFamily.None
        };
        return family != WorldOutputCoalesceFamily.None;
    }
}

internal sealed class WorldCommandBuffer : IDisposable
{
    internal const int DefaultInputCapacity = 65536;
    internal const int DefaultOutputCapacity = 65536;
    internal const long DefaultOutputByteCapacity = 64L * 1024 * 1024;
    internal const int DefaultMaxInputsPerTick = 8192;
    internal const int DefaultMaxDomainCommandsPerTick = 1024;
    internal const int DefaultMaxOutputsPerTick = 16384;

    private readonly Channel<PlayerInputCommand> _inputs;
    private readonly Channel<WorldDomainCommand> _domainCommands;
    private readonly WorldOutputQueueEntry[] _outputEntries;
    private readonly Dictionary<WorldOutputCoalesceKey, OutputChain> _outputCoalesceChains;
    private readonly Dictionary<WorldOutputSubjectKey, OutputChain> _outputSubjectChains;
    private readonly long _maxOutputBytes;
    private readonly int _outputCapacity;
    private readonly int _outputCoalesceHighWatermark;
    private readonly bool _outputCoalescingEnabled;
    private readonly object _inputWriteLock = new();
    private readonly object _domainWriteLock = new();
    private readonly object _outputWriteLock = new();
    private long _inputSequence;
    private long _domainSequence;
    private long _outputSequence;
    private long _queuedOutputBytes;
    private long _coalescedOutputCount;
    private long _supersededOutputCount;
    private long _coalescedOutputBytes;
    private int _inputCount;
    private int _domainCount;
    private int _outputCount;
    private int _outputHead = -1;
    private int _outputTail = -1;
    private int _outputFreeHead;
    private int _stopped;

    public WorldCommandBuffer(
        int inputCapacity,
        int outputCapacity,
        long maxOutputBytes,
        bool? outputCoalescingEnabled = null,
        int? outputCoalescePercent = null,
        int? domainCommandCapacity = null)
    {
        if (inputCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(inputCapacity));
        if (outputCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(outputCapacity));
        if (maxOutputBytes <= 0) throw new ArgumentOutOfRangeException(nameof(maxOutputBytes));
        int resolvedDomainCapacity = domainCommandCapacity ?? inputCapacity;
        if (resolvedDomainCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(domainCommandCapacity));

        _maxOutputBytes = maxOutputBytes;
        _outputCapacity = outputCapacity;
        _outputCoalescingEnabled = outputCoalescingEnabled ?? WorldOutputCoalescingFeature.IsEnabled;
        int coalescePercent = outputCoalescePercent ?? WorldOutputCoalescingFeature.HighWatermarkPercent;
        if (coalescePercent is < 50 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(outputCoalescePercent));
        }
        _outputCoalesceHighWatermark = Math.Max(
            1,
            checked((outputCapacity * coalescePercent + 99) / 100));
        _inputs = Channel.CreateBounded<PlayerInputCommand>(CreateOptions(inputCapacity));
        _domainCommands = Channel.CreateBounded<WorldDomainCommand>(CreateOptions(resolvedDomainCapacity));
        _outputEntries = new WorldOutputQueueEntry[outputCapacity];
        _outputCoalesceChains = new Dictionary<WorldOutputCoalesceKey, OutputChain>(outputCapacity);
        _outputSubjectChains = new Dictionary<WorldOutputSubjectKey, OutputChain>(outputCapacity);
        for (int index = 0; index < _outputEntries.Length; index++)
        {
            _outputEntries[index].Next = index + 1 < _outputEntries.Length ? index + 1 : -1;
        }
    }

    public static WorldCommandBuffer CreateFromEnvironment()
    {
        return new WorldCommandBuffer(
            ReadPositiveInt("LYOMIR2_WORLD_INPUT_CAPACITY", DefaultInputCapacity),
            ReadPositiveInt("LYOMIR2_WORLD_OUTPUT_CAPACITY", DefaultOutputCapacity),
            ReadPositiveLong("LYOMIR2_WORLD_OUTPUT_BYTES", DefaultOutputByteCapacity),
            domainCommandCapacity: ReadPositiveInt(
                "LYOMIR2_WORLD_DOMAIN_COMMAND_CAPACITY",
                DefaultInputCapacity));
    }

    public static int MaxInputsPerTickFromEnvironment()
    {
        return ReadPositiveInt("LYOMIR2_WORLD_MAX_INPUTS_PER_TICK", DefaultMaxInputsPerTick);
    }

    public static int MaxDomainCommandsPerTickFromEnvironment()
    {
        return ReadPositiveInt(
            "LYOMIR2_WORLD_MAX_DOMAIN_COMMANDS_PER_TICK",
            DefaultMaxDomainCommandsPerTick);
    }

    public static int MaxOutputsPerTickFromEnvironment()
    {
        return ReadPositiveInt("LYOMIR2_WORLD_MAX_OUTPUTS_PER_TICK", DefaultMaxOutputsPerTick);
    }

    public int InputCount => Volatile.Read(ref _inputCount);

    public int DomainCommandCount => Volatile.Read(ref _domainCount);

    internal bool IsStopped => Volatile.Read(ref _stopped) != 0;

    public int OutputCount => Volatile.Read(ref _outputCount);

    public long QueuedOutputBytes => Interlocked.Read(ref _queuedOutputBytes);

    internal long CoalescedOutputCount => Interlocked.Read(ref _coalescedOutputCount);

    internal long SupersededOutputCount => Interlocked.Read(ref _supersededOutputCount);

    internal long CoalescedOutputBytes => Interlocked.Read(ref _coalescedOutputBytes);

    internal int OutputCoalesceKeyCount => _outputCoalesceChains.Count;

    internal int OutputSubjectKeyCount => _outputSubjectChains.Count;

    internal int RetainedOutputSlotCount
    {
        get
        {
            int retained = 0;
            for (int index = 0; index < _outputEntries.Length; index++)
            {
                if (_outputEntries[index].Command.IsClientOutput
                    || _outputEntries[index].Command.Buffer != null)
                {
                    retained++;
                }
            }
            return retained;
        }
    }

    public bool TryEnqueueInput(long worldTick, TPlayObject player, ClientPacket packet, string payload)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(packet);
        return TryEnqueueInput(
            worldTick,
            player,
            PlayerInputKind.ClientPacket,
            packet,
            payload,
            default);
    }

    public bool TryEnqueueRobotInput(long worldTick, RobotPlayObject player, in RobotCommand robotCommand)
    {
        ArgumentNullException.ThrowIfNull(player);
        return TryEnqueueInput(
            worldTick,
            player,
            PlayerInputKind.RobotCommand,
            null,
            string.Empty,
            robotCommand);
    }

    public bool TryEnqueueRobotLifecycleTick(long worldTick, RobotPlayObject player)
    {
        ArgumentNullException.ThrowIfNull(player);
        return TryEnqueueInput(
            worldTick,
            player,
            PlayerInputKind.RobotLifecycleTick,
            null,
            string.Empty,
            default);
    }

    public bool TryEnqueueDomainCommand(
        long worldTick,
        string domain,
        string reason,
        Action action)
    {
        if (string.IsNullOrWhiteSpace(domain))
        {
            throw new ArgumentException("World domain cannot be empty.", nameof(domain));
        }
        ArgumentNullException.ThrowIfNull(action);
        if (Volatile.Read(ref _stopped) != 0)
        {
            GameServerMetrics.WorldInputRejected();
            return false;
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_domainWriteLock, 99, "GameSvr/Simulation/WorldCommandBuffer.cs :: _domainWriteLock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (Volatile.Read(ref _stopped) != 0)
                {
                    GameServerMetrics.WorldInputRejected();
                    return false;
                }

                var command = new WorldDomainCommand(
                    ++_domainSequence,
                    worldTick,
                    domain,
                    reason ?? string.Empty,
                    action);
                if (!_domainCommands.Writer.TryWrite(command))
                {
                    GameServerMetrics.WorldInputRejected();
                    return false;
                }

                Interlocked.Increment(ref _domainCount);
                GameServerMetrics.WorldInputEnqueued(InputCount + DomainCommandCount);
                return true;
            }
        }
    }

    public bool TryEnqueueOutput(long worldTick, int gateIndex, byte[] buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        if (buffer.Length == 0)
        {
            return true;
        }

        return TryEnqueueOutput(new WorldOutputCommand(0, worldTick, gateIndex, buffer));
    }

    public bool TryEnqueueClientOutput(long worldTick, int gateIndex, WorldClientOutput output)
    {
        ArgumentNullException.ThrowIfNull(output.Payload);
        return TryEnqueueOutput(new WorldOutputCommand(0, worldTick, gateIndex, output));
    }

    private bool TryEnqueueOutput(WorldOutputCommand pending)
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_outputWriteLock, 70, "GameSvr/Simulation/WorldCommandBuffer.cs :: _outputWriteLock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (Volatile.Read(ref _stopped) != 0)
                {
                    GameServerMetrics.WorldOutputRejected(pending.ReservedBytes);
                    return false;
                }

                bool hasCoalesceKey = TryCreateOutputKeys(
                    pending,
                    out WorldOutputCoalesceKey coalesceKey,
                    out WorldOutputSubjectKey subjectKey);
                bool congested = _outputCount >= _outputCoalesceHighWatermark
                    || !CanAppendOutput(pending.ReservedBytes);
                if (hasCoalesceKey
                    && congested
                    && _outputCoalesceChains.TryGetValue(coalesceKey, out OutputChain chain)
                    && TryReplaceCoalescableOutput(chain.Tail, pending))
                {
                    GameServerMetrics.WorldOutputEnqueued(_outputCount, _queuedOutputBytes);
                    return true;
                }

                if (TryAppendOutput(pending, hasCoalesceKey, coalesceKey, subjectKey))
                {
                    GameServerMetrics.WorldOutputEnqueued(_outputCount, _queuedOutputBytes);
                    return true;
                }

                if (_outputCoalescingEnabled
                    && pending.IsClientOutput
                    && pending.ReservedBytes <= _maxOutputBytes)
                {
                    int superseded = hasCoalesceKey
                        ? RemoveCoalescableOutputsForKey(coalesceKey, out long supersededBytes)
                        : RemoveCoalescableOutputsForSubject(subjectKey, out supersededBytes);
                    if (superseded > 0)
                    {
                        RecordSupersededOutputs(0, superseded, supersededBytes);
                        if (TryAppendOutput(pending, hasCoalesceKey, coalesceKey, subjectKey))
                        {
                            GameServerMetrics.WorldOutputEnqueued(_outputCount, _queuedOutputBytes);
                            return true;
                        }
                    }
                }

                GameServerMetrics.WorldOutputDepthChanged(_outputCount, _queuedOutputBytes);
                GameServerMetrics.WorldOutputRejected(pending.ReservedBytes);
                return false;
            }
        }
    }

    public int DrainInputs(int maxCommands, Action<PlayerInputCommand> execute)
    {
        ArgumentNullException.ThrowIfNull(execute);
        if (maxCommands <= 0) throw new ArgumentOutOfRangeException(nameof(maxCommands));

        var processed = 0;
        while (processed < maxCommands && _inputs.Reader.TryRead(out var command))
        {
            Interlocked.Decrement(ref _inputCount);
            GameServerMetrics.WorldInputDepthChanged(InputCount + DomainCommandCount);
            execute(command);
            processed++;
        }

        return processed;
    }

    public int DrainDomainCommands(int maxCommands, Action<WorldDomainCommand> execute)
    {
        ArgumentNullException.ThrowIfNull(execute);
        if (maxCommands <= 0) throw new ArgumentOutOfRangeException(nameof(maxCommands));

        var processed = 0;
        while (processed < maxCommands && _domainCommands.Reader.TryRead(out var command))
        {
            Interlocked.Decrement(ref _domainCount);
            GameServerMetrics.WorldInputDepthChanged(InputCount + DomainCommandCount);
            execute(command);
            processed++;
        }

        return processed;
    }

    public int DrainOutputs(int maxCommands, Action<WorldOutputCommand> execute)
    {
        ArgumentNullException.ThrowIfNull(execute);
        if (maxCommands <= 0) throw new ArgumentOutOfRangeException(nameof(maxCommands));

        var processed = 0;
        while (processed < maxCommands && TryDequeueOutput(out var command))
        {
            execute(command);
            processed++;
        }

        return processed;
    }

    public void Stop()
    {
        if (Interlocked.Exchange(ref _stopped, 1) != 0)
        {
            return;
        }

        _inputs.Writer.TryComplete();
        _domainCommands.Writer.TryComplete();
        while (_inputs.Reader.TryRead(out _))
        {
            Interlocked.Decrement(ref _inputCount);
        }
        while (_domainCommands.Reader.TryRead(out _))
        {
            Interlocked.Decrement(ref _domainCount);
        }
        while (TryDequeueOutput(out _))
        {
        }
        GameServerMetrics.WorldInputDepthChanged(0);
        GameServerMetrics.WorldOutputDepthChanged(0, 0);
    }

    public void Dispose() => Stop();

    private bool TryEnqueueInput(
        long worldTick,
        TPlayObject player,
        PlayerInputKind kind,
        ClientPacket packet,
        string payload,
        in RobotCommand robotCommand)
    {
        if (Volatile.Read(ref _stopped) != 0)
        {
            GameServerMetrics.WorldInputRejected();
            return false;
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_inputWriteLock, 69, "GameSvr/Simulation/WorldCommandBuffer.cs :: _inputWriteLock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (Volatile.Read(ref _stopped) != 0)
                {
                    GameServerMetrics.WorldInputRejected();
                    return false;
                }

                long sequence = ++_inputSequence;
                PlayerInputCommand command = kind switch
                {
                    PlayerInputKind.RobotCommand => PlayerInputCommand.FromRobotCommand(
                        sequence,
                        worldTick,
                        (RobotPlayObject)player,
                        robotCommand),
                    PlayerInputKind.RobotLifecycleTick => PlayerInputCommand.FromRobotLifecycleTick(
                        sequence,
                        worldTick,
                        (RobotPlayObject)player),
                    _ => PlayerInputCommand.FromClientPacket(
                        sequence,
                        worldTick,
                        player,
                        packet,
                        payload)
                };
                Interlocked.Increment(ref _inputCount);
                if (!_inputs.Writer.TryWrite(command))
                {
                    Interlocked.Decrement(ref _inputCount);
                    GameServerMetrics.WorldInputRejected();
                    return false;
                }

                GameServerMetrics.WorldInputEnqueued(InputCount + DomainCommandCount);
                return true;
            }
        }
    }
    private bool TryDequeueOutput(out WorldOutputCommand command)
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_outputWriteLock, 70, "GameSvr/Simulation/WorldCommandBuffer.cs :: _outputWriteLock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_outputHead < 0)
                {
                    command = default;
                    return false;
                }

                int index = _outputHead;
                command = _outputEntries[index].Command;
                RemoveOutputEntry(index);
                GameServerMetrics.WorldOutputDepthChanged(_outputCount, _queuedOutputBytes);
                return true;
            }
        }
    }

    private bool TryCreateOutputKeys(
        in WorldOutputCommand pending,
        out WorldOutputCoalesceKey coalesceKey,
        out WorldOutputSubjectKey subjectKey)
    {
        coalesceKey = default;
        subjectKey = default;
        if (!_outputCoalescingEnabled || !pending.IsClientOutput)
        {
            return false;
        }

        WorldClientOutput output = pending.ClientOutput;
        subjectKey = new WorldOutputSubjectKey(
            pending.GateIndex,
            output.Socket,
            output.SocketIndex,
            output.Payload.SubjectId);
        if (!WorldOutputCoalescingPolicy.TryGetFamily(output.Payload.MessageType, out var family))
        {
            return false;
        }

        coalesceKey = new WorldOutputCoalesceKey(subjectKey, family);
        return true;
    }

    private bool CanAppendOutput(int reservedBytes)
    {
        return _outputCount < _outputCapacity
            && reservedBytes <= _maxOutputBytes
            && _queuedOutputBytes <= _maxOutputBytes - reservedBytes;
    }

    private bool TryAppendOutput(
        in WorldOutputCommand pending,
        bool hasCoalesceKey,
        in WorldOutputCoalesceKey coalesceKey,
        in WorldOutputSubjectKey subjectKey)
    {
        if (!CanAppendOutput(pending.ReservedBytes) || _outputFreeHead < 0)
        {
            return false;
        }

        int index = _outputFreeHead;
        ref WorldOutputQueueEntry entry = ref _outputEntries[index];
        _outputFreeHead = entry.Next;
        entry.Command = WithNextOutputSequence(pending);
        entry.Previous = _outputTail;
        entry.Next = -1;
        entry.PreviousSameKey = -1;
        entry.NextSameKey = -1;
        entry.PreviousSameSubject = -1;
        entry.NextSameSubject = -1;
        entry.CoalesceKey = coalesceKey;
        entry.SubjectKey = subjectKey;
        entry.HasCoalesceKey = hasCoalesceKey;

        if (_outputTail >= 0)
        {
            _outputEntries[_outputTail].Next = index;
        }
        else
        {
            _outputHead = index;
        }
        _outputTail = index;

        if (hasCoalesceKey)
        {
            AppendCoalesceChain(index, coalesceKey);
            AppendSubjectChain(index, subjectKey);
        }

        _outputCount++;
        Interlocked.Add(ref _queuedOutputBytes, pending.ReservedBytes);
        return true;
    }

    private bool TryReplaceCoalescableOutput(int index, in WorldOutputCommand pending)
    {
        if ((uint)index >= (uint)_outputEntries.Length
            || !_outputEntries[index].HasCoalesceKey)
        {
            return false;
        }

        int previousBytes = _outputEntries[index].Command.ReservedBytes;
        long bytesWithoutPrevious = _queuedOutputBytes - previousBytes;
        if (pending.ReservedBytes > _maxOutputBytes
            || bytesWithoutPrevious > _maxOutputBytes - pending.ReservedBytes)
        {
            return false;
        }

        _outputEntries[index].Command = WithNextOutputSequence(pending);
        Interlocked.Add(ref _queuedOutputBytes, pending.ReservedBytes - previousBytes);
        MoveOutputToTail(index);
        RecordSupersededOutputs(1, 1, previousBytes);
        return true;
    }

    private WorldOutputCommand WithNextOutputSequence(in WorldOutputCommand pending)
    {
        return pending.IsClientOutput
            ? new WorldOutputCommand(
                ++_outputSequence,
                pending.ProducedAtTick,
                pending.GateIndex,
                pending.ClientOutput)
            : new WorldOutputCommand(
                ++_outputSequence,
                pending.ProducedAtTick,
                pending.GateIndex,
                pending.Buffer);
    }

    private void MoveOutputToTail(int index)
    {
        if (index == _outputTail)
        {
            return;
        }

        ref WorldOutputQueueEntry entry = ref _outputEntries[index];
        int previous = entry.Previous;
        int next = entry.Next;
        if (previous >= 0)
        {
            _outputEntries[previous].Next = next;
        }
        else
        {
            _outputHead = next;
        }
        _outputEntries[next].Previous = previous;

        entry.Previous = _outputTail;
        entry.Next = -1;
        _outputEntries[_outputTail].Next = index;
        _outputTail = index;
    }

    private int RemoveCoalescableOutputsForSubject(
        in WorldOutputSubjectKey subjectKey,
        out long supersededBytes)
    {
        supersededBytes = 0;
        if (!_outputSubjectChains.TryGetValue(subjectKey, out OutputChain chain))
        {
            return 0;
        }

        int removed = 0;
        int index = chain.Head;
        while (index >= 0)
        {
            int next = _outputEntries[index].NextSameSubject;
            supersededBytes += _outputEntries[index].Command.ReservedBytes;
            RemoveOutputEntry(index);
            removed++;
            index = next;
        }
        return removed;
    }

    private int RemoveCoalescableOutputsForKey(
        in WorldOutputCoalesceKey coalesceKey,
        out long supersededBytes)
    {
        supersededBytes = 0;
        if (!_outputCoalesceChains.TryGetValue(coalesceKey, out OutputChain chain))
        {
            return 0;
        }

        int removed = 0;
        int index = chain.Head;
        while (index >= 0)
        {
            int next = _outputEntries[index].NextSameKey;
            supersededBytes += _outputEntries[index].Command.ReservedBytes;
            RemoveOutputEntry(index);
            removed++;
            index = next;
        }
        return removed;
    }

    private void RemoveOutputEntry(int index)
    {
        ref WorldOutputQueueEntry entry = ref _outputEntries[index];
        int previous = entry.Previous;
        int next = entry.Next;
        if (previous >= 0)
        {
            _outputEntries[previous].Next = next;
        }
        else
        {
            _outputHead = next;
        }
        if (next >= 0)
        {
            _outputEntries[next].Previous = previous;
        }
        else
        {
            _outputTail = previous;
        }

        if (entry.HasCoalesceKey)
        {
            RemoveFromCoalesceChain(index, ref entry);
            RemoveFromSubjectChain(index, ref entry);
        }

        int reservedBytes = entry.Command.ReservedBytes;
        entry.Command = default;
        entry.Previous = -1;
        entry.Next = _outputFreeHead;
        entry.PreviousSameKey = -1;
        entry.NextSameKey = -1;
        entry.PreviousSameSubject = -1;
        entry.NextSameSubject = -1;
        entry.CoalesceKey = default;
        entry.SubjectKey = default;
        entry.HasCoalesceKey = false;
        _outputFreeHead = index;
        _outputCount--;
        Interlocked.Add(ref _queuedOutputBytes, -reservedBytes);
    }

    private void AppendCoalesceChain(int index, in WorldOutputCoalesceKey key)
    {
        if (_outputCoalesceChains.TryGetValue(key, out OutputChain chain))
        {
            _outputEntries[index].PreviousSameKey = chain.Tail;
            _outputEntries[chain.Tail].NextSameKey = index;
            chain.Tail = index;
            _outputCoalesceChains[key] = chain;
            return;
        }

        _outputCoalesceChains.Add(key, new OutputChain(index, index));
    }

    private void AppendSubjectChain(int index, in WorldOutputSubjectKey key)
    {
        if (_outputSubjectChains.TryGetValue(key, out OutputChain chain))
        {
            _outputEntries[index].PreviousSameSubject = chain.Tail;
            _outputEntries[chain.Tail].NextSameSubject = index;
            chain.Tail = index;
            _outputSubjectChains[key] = chain;
            return;
        }

        _outputSubjectChains.Add(key, new OutputChain(index, index));
    }

    private void RemoveFromCoalesceChain(int index, ref WorldOutputQueueEntry entry)
    {
        WorldOutputCoalesceKey key = entry.CoalesceKey;
        OutputChain chain = _outputCoalesceChains[key];
        if (entry.PreviousSameKey >= 0)
        {
            _outputEntries[entry.PreviousSameKey].NextSameKey = entry.NextSameKey;
        }
        else
        {
            chain.Head = entry.NextSameKey;
        }
        if (entry.NextSameKey >= 0)
        {
            _outputEntries[entry.NextSameKey].PreviousSameKey = entry.PreviousSameKey;
        }
        else
        {
            chain.Tail = entry.PreviousSameKey;
        }

        if (chain.Head < 0)
        {
            _outputCoalesceChains.Remove(key);
        }
        else
        {
            _outputCoalesceChains[key] = chain;
        }
    }

    private void RemoveFromSubjectChain(int index, ref WorldOutputQueueEntry entry)
    {
        WorldOutputSubjectKey key = entry.SubjectKey;
        OutputChain chain = _outputSubjectChains[key];
        if (entry.PreviousSameSubject >= 0)
        {
            _outputEntries[entry.PreviousSameSubject].NextSameSubject = entry.NextSameSubject;
        }
        else
        {
            chain.Head = entry.NextSameSubject;
        }
        if (entry.NextSameSubject >= 0)
        {
            _outputEntries[entry.NextSameSubject].PreviousSameSubject = entry.PreviousSameSubject;
        }
        else
        {
            chain.Tail = entry.PreviousSameSubject;
        }

        if (chain.Head < 0)
        {
            _outputSubjectChains.Remove(key);
        }
        else
        {
            _outputSubjectChains[key] = chain;
        }
    }

    private void RecordSupersededOutputs(long coalesced, long superseded, long bytes)
    {
        if (coalesced > 0)
        {
            Interlocked.Add(ref _coalescedOutputCount, coalesced);
        }
        if (superseded > 0)
        {
            Interlocked.Add(ref _supersededOutputCount, superseded);
        }
        if (bytes > 0)
        {
            Interlocked.Add(ref _coalescedOutputBytes, bytes);
        }
        GameServerMetrics.WorldOutputCoalesced(coalesced, superseded, bytes);
    }

    private static BoundedChannelOptions CreateOptions(int capacity)
    {
        return new BoundedChannelOptions(capacity)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.Wait,
            AllowSynchronousContinuations = false
        };
    }

    private static int ReadPositiveInt(string name, int fallback)
    {
        return int.TryParse(Environment.GetEnvironmentVariable(name), out var value) && value > 0
            ? value
            : fallback;
    }

    private static long ReadPositiveLong(string name, long fallback)
    {
        return long.TryParse(Environment.GetEnvironmentVariable(name), out var value) && value > 0
            ? value
            : fallback;
    }

    private readonly record struct WorldOutputSubjectKey(
        int GateIndex,
        int Socket,
        ushort SocketIndex,
        int SubjectId);

    private readonly record struct WorldOutputCoalesceKey(
        WorldOutputSubjectKey Subject,
        WorldOutputCoalesceFamily Family);

    private struct OutputChain
    {
        public OutputChain(int head, int tail)
        {
            Head = head;
            Tail = tail;
        }

        public int Head;
        public int Tail;
    }

    private struct WorldOutputQueueEntry
    {
        public WorldOutputCommand Command;
        public int Previous;
        public int Next;
        public int PreviousSameKey;
        public int NextSameKey;
        public int PreviousSameSubject;
        public int NextSameSubject;
        public WorldOutputCoalesceKey CoalesceKey;
        public WorldOutputSubjectKey SubjectKey;
        public bool HasCoalesceKey;
    }
}

internal static class WorldCommandBufferFeature
{
    public static bool IsEnabled
    {
        get
        {
            var value = Environment.GetEnvironmentVariable("LYOMIR2_WORLD_COMMAND_BUFFERS");
            return !string.Equals(value, "0", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase);
        }
    }
}

internal static class WorldOutputCoalescingFeature
{
    internal const int DefaultHighWatermarkPercent = 75;

    public static bool IsEnabled
    {
        get
        {
            var value = Environment.GetEnvironmentVariable("LYOMIR2_OUTPUT_COALESCING");
            return !string.Equals(value, "0", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase);
        }
    }

    public static int HighWatermarkPercent
    {
        get
        {
            return int.TryParse(
                    Environment.GetEnvironmentVariable("LYOMIR2_OUTPUT_COALESCE_PERCENT"),
                    out int value)
                && value is >= 50 and <= 100
                    ? value
                    : DefaultHighWatermarkPercent;
        }
    }
}
