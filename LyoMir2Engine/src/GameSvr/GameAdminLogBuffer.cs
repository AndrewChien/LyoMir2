using AdminContracts;
using System.Collections.Concurrent;
using SystemModule;
using SystemModule.Common;

namespace GameSvr;

public sealed class GameAdminLogBuffer
{
    private readonly ConcurrentQueue<GameServerAdminLogEntryDto> entries = new();
    private readonly object trimSync = new();
    private long sequence;

    public int Capacity { get; }

    public GameAdminLogBuffer(int capacity = 2000)
    {
        Capacity = Math.Max(100, capacity);
    }

    public void Append(string message, MessageType messageType, MessageLevel messageLevel)
    {
        var entry = new GameServerAdminLogEntryDto
        {
            Sequence = Interlocked.Increment(ref sequence),
            Timestamp = DateTimeOffset.UtcNow,
            Message = message ?? string.Empty,
            MessageType = messageType.ToString(),
            MessageLevel = messageLevel.ToString(),
            Severity = messageType == MessageType.Error ? "Error" : "Information",
            Source = "GameSvr",
            Category = "Legacy",
            EventName = "Legacy.Message"
        };

        AppendCore(entry);
    }

    internal void Append(
        in StructuredLogEntry structuredEntry,
        MessageType messageType,
        MessageLevel messageLevel)
    {
        GameServerAdminLogFieldDto[] fields = structuredEntry.Fields.Count == 0
            ? Array.Empty<GameServerAdminLogFieldDto>()
            : new GameServerAdminLogFieldDto[structuredEntry.Fields.Count];
        for (var index = 0; index < fields.Length; index++)
        {
            StructuredLogField field = structuredEntry.Fields[index];
            fields[index] = new GameServerAdminLogFieldDto
            {
                Key = field.Key,
                Value = field.ToInvariantString(),
                ValueKind = field.Kind.ToString(),
                TextValue = field.Kind == StructuredLogValueKind.Text ? field.TextValue : string.Empty,
                IntegerValue = field.Kind == StructuredLogValueKind.Integer ? field.IntegerValue : null,
                FloatingPointValue = field.Kind == StructuredLogValueKind.FloatingPoint
                    ? field.FloatingPointValue
                    : null,
                BooleanValue = field.Kind == StructuredLogValueKind.Boolean ? field.BooleanValue : null
            };
        }

        var entry = new GameServerAdminLogEntryDto
        {
            Sequence = Interlocked.Increment(ref sequence),
            Timestamp = structuredEntry.TimestampUtc,
            Message = structuredEntry.Message,
            MessageType = messageType.ToString(),
            MessageLevel = messageLevel.ToString(),
            Severity = structuredEntry.Severity.ToString(),
            Source = structuredEntry.Source,
            Category = structuredEntry.Category,
            EventName = structuredEntry.EventName,
            Fields = fields
        };

        AppendCore(entry);
    }

    private void AppendCore(GameServerAdminLogEntryDto entry)
    {

        entries.Enqueue(entry);
        TrimIfNeeded();
    }

    public IReadOnlyList<GameServerAdminLogEntryDto> GetRecent(int take = 200, long? afterSequence = null)
    {
        var snapshot = entries.ToArray();
        IEnumerable<GameServerAdminLogEntryDto> query = snapshot;
        if (afterSequence.HasValue)
        {
            query = query.Where(x => x.Sequence > afterSequence.Value);
        }

        return query
            .OrderByDescending(x => x.Sequence)
            .Take(Math.Clamp(take, 1, Capacity))
            .OrderBy(x => x.Sequence)
            .ToArray();
    }

    private void TrimIfNeeded()
    {
        if (entries.Count <= Capacity)
        {
            return;
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(trimSync, 16, "GameSvr/GameAdminLogBuffer.cs :: trimSync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                while (entries.Count > Capacity && entries.TryDequeue(out _))
                {
                }
            }
        }
    }
}
