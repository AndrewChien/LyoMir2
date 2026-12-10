using System.Buffers.Binary;
using Robot.Core;
using Robot.ProtocolAdapter;
using SystemModule;

namespace RobotSvr.Host;

public sealed class ProtocolRobotPerceptionState
{
    private const int MaximumVisibleActors = 256;

    private static readonly RobotMapSummary UnknownMap = new(
        MapId: -1,
        InstanceId: -1,
        Width: 0,
        Height: 0,
        RobotMapCapabilities.None);

    private readonly object _sync = new();
    private readonly int _selfObjectId;
    private readonly Dictionary<int, RobotVisibleActor> _visibleActors = [];
    private long _tick;
    private RobotSelfState _self;

    public ProtocolRobotPerceptionState(int selfObjectId, int x, int y)
    {
        _selfObjectId = selfObjectId;
        _self = new RobotSelfState(x, y, 100, 100, 0, -1, true, true);
    }

    public RobotPerceptionSnapshot CaptureNext()
    {
        using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_sync, 85, "RobotSvr/Host/ProtocolRobotPerceptionState.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                _tick++;
                RobotVisibleActor[] actors = _visibleActors.Values
                    .OrderBy(static actor => actor.Id)
                    .ToArray();
                return new RobotPerceptionSnapshot(
                    _tick,
                    _self,
                    UnknownMap,
                    actors,
                    ReadOnlyMemory<RobotVisibleItem>.Empty,
                    ReadOnlyMemory<RobotSkillSummary>.Empty,
                    ReadOnlyMemory<RobotInventoryItemSummary>.Empty,
                    ReadOnlyMemory<RobotTaskSummary>.Empty);
            }
        }
    }

    public void ApplyServerMessage(in ProtocolGatewayMessage message)
    {
        ClientPacket packet = message.Packet;
        if (packet.Ident == Grobal2.SM_LOGON)
        {
            UpdatePosition(packet.Param, packet.Tag);
            return;
        }

        if (packet.Recog == _selfObjectId)
        {
            if (packet.Ident is Grobal2.SM_TURN or Grobal2.SM_WALK or Grobal2.SM_RUN)
            {
                UpdatePosition(packet.Param, packet.Tag);
            }

            return;
        }

        if (packet.Ident == Grobal2.SM_DISAPPEAR)
        {
            using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_sync, 85, "RobotSvr/Host/ProtocolRobotPerceptionState.cs :: _sync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _visibleActors.Remove(packet.Recog);
                }
            }

            return;
        }

        if (packet.Ident == Grobal2.SM_DEATH)
        {
            using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_sync, 85, "RobotSvr/Host/ProtocolRobotPerceptionState.cs :: _sync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (_visibleActors.TryGetValue(packet.Recog, out RobotVisibleActor actor))
                    {
                        _visibleActors[packet.Recog] = actor with
                        {
                            X = packet.Param,
                            Y = packet.Tag,
                            IsAlive = false
                        };
                    }
                }
            }

            return;
        }

        if (packet.Ident is not (Grobal2.SM_TURN or Grobal2.SM_WALK or Grobal2.SM_RUN))
        {
            return;
        }

        bool? hostile = TryDecodeHostility(message.EncodedBody);
        using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_sync, 85, "RobotSvr/Host/ProtocolRobotPerceptionState.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_visibleActors.TryGetValue(packet.Recog, out RobotVisibleActor actor))
                {
                    _visibleActors[packet.Recog] = actor with
                    {
                        X = packet.Param,
                        Y = packet.Tag,
                        IsAlive = true,
                        IsAttackable = hostile ?? actor.IsAttackable
                    };
                    return;
                }

                if (hostile is null || _visibleActors.Count >= MaximumVisibleActors)
                {
                    return;
                }

                _visibleActors.Add(
                    packet.Recog,
                    new RobotVisibleActor(
                        packet.Recog,
                        packet.Param,
                        packet.Tag,
                        IsAlive: true,
                        IsAttackable: hostile.Value));
            }
        }
    }

    public void ApplySubmittedPrediction(in RobotCommand command, in ProtocolWireMessage wireMessage)
    {
        if (command.Kind != RobotCommandKind.Move || wireMessage.Ident != Grobal2.CM_WALK)
        {
            return;
        }

        int x = wireMessage.Recog & ushort.MaxValue;
        int y = (int)((uint)wireMessage.Recog >> 16);
        UpdatePosition(x, y);
    }

    private static bool? TryDecodeHostility(ReadOnlyMemory<char> encodedBody)
    {
        if (encodedBody.IsEmpty)
        {
            return null;
        }

        byte[] descriptor;
        try
        {
            descriptor = EDcode.DecodeBuffer(encodedBody.Span);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException)
        {
            return null;
        }

        if (descriptor.Length < sizeof(int))
        {
            return null;
        }

        int feature = BinaryPrimitives.ReadInt32LittleEndian(descriptor);
        int race = feature & byte.MaxValue;
        return race is not (Grobal2.RCC_USERHUMAN or Grobal2.RCC_GUARD or Grobal2.RCC_MERCHANT);
    }

    private void UpdatePosition(int x, int y)
    {
        using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_sync, 85, "RobotSvr/Host/ProtocolRobotPerceptionState.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                _self = _self with { X = x, Y = y };
            }
        }
    }
}
