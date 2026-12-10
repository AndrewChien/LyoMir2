using AdminContracts;
using System.Collections.Concurrent;

namespace GameSvr;

public sealed class GameAdminRobotEventBuffer
{
    private readonly ConcurrentQueue<GameServerAdminRobotEventDto> entries = new();
    private readonly object trimSync = new();
    private long sequence;

    public static GameAdminRobotEventBuffer Shared { get; } = new();

    public int Capacity { get; }

    public GameAdminRobotEventBuffer(int capacity = 2000)
    {
        Capacity = Math.Max(100, capacity);
    }

    public static void Record(
        string typeName,
        string stage,
        string category,
        string characterName,
        string summary,
        string detail = "",
        string source = "GameSvr",
        string severity = "正常",
        string account = "",
        string mapName = "",
        int x = 0,
        int y = 0,
        string target = "",
        string configFileName = "",
        int sessionId = 0,
        int attemptNumber = 0,
        int attemptCount = 0,
        long elapsedMilliseconds = 0,
        string fieldSource = "",
        string beforeValue = "",
        string afterValue = "")
    {
        try
        {
            Shared.Append(
                typeName,
                stage,
                category,
                characterName,
                summary,
                detail,
                source,
                severity,
                account,
                mapName,
                x,
                y,
                target,
                configFileName,
                sessionId,
                attemptNumber,
                attemptCount,
                elapsedMilliseconds,
                fieldSource,
                beforeValue,
                afterValue);
        }
        catch
        {
        }
    }

    public void Append(
        string typeName,
        string stage,
        string category,
        string characterName,
        string summary,
        string detail = "",
        string source = "GameSvr",
        string severity = "正常",
        string account = "",
        string mapName = "",
        int x = 0,
        int y = 0,
        string target = "",
        string configFileName = "",
        int sessionId = 0,
        int attemptNumber = 0,
        int attemptCount = 0,
        long elapsedMilliseconds = 0,
        string fieldSource = "",
        string beforeValue = "",
        string afterValue = "")
    {
        var entry = new GameServerAdminRobotEventDto
        {
            Sequence = Interlocked.Increment(ref sequence),
            OccurredAtUtc = DateTimeOffset.UtcNow,
            TypeName = Normalize(typeName, 80),
            Stage = Normalize(stage, 80),
            Category = Normalize(category, 80),
            Source = Normalize(source, 80),
            CharacterName = Normalize(characterName, 120),
            Account = Normalize(account, 120),
            MapName = Normalize(mapName, 120),
            X = x,
            Y = y,
            Target = Normalize(target, 160),
            Severity = NormalizeSeverity(severity),
            Summary = Normalize(summary, 500),
            Detail = Normalize(detail, 1000),
            ConfigFileName = Normalize(configFileName, 180),
            SessionId = Math.Max(0, sessionId),
            AttemptNumber = Math.Max(0, attemptNumber),
            AttemptCount = Math.Max(0, attemptCount),
            ElapsedMilliseconds = Math.Max(0, elapsedMilliseconds),
            FieldSource = Normalize(fieldSource, 160),
            BeforeValue = Normalize(beforeValue, 700),
            AfterValue = Normalize(afterValue, 700)
        };

        entries.Enqueue(entry);
        TrimIfNeeded();
    }

    public GameServerAdminRobotEventListDto GetRecent(
        int take = 200,
        long? afterSequence = null,
        string characterName = null,
        string typeName = null)
    {
        var snapshot = entries.ToArray();
        IEnumerable<GameServerAdminRobotEventDto> query = snapshot;
        if (afterSequence.HasValue)
        {
            query = query.Where(item => item.Sequence > afterSequence.Value);
        }

        if (!string.IsNullOrWhiteSpace(characterName))
        {
            var normalizedCharacterName = characterName.Trim();
            query = query.Where(item => item.CharacterName.Contains(normalizedCharacterName, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(typeName))
        {
            var normalizedTypeName = typeName.Trim();
            query = query.Where(item => item.TypeName.Contains(normalizedTypeName, StringComparison.OrdinalIgnoreCase));
        }

        return new GameServerAdminRobotEventListDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            TotalBufferedCount = snapshot.Length,
            Items = query
                .OrderByDescending(item => item.Sequence)
                .Take(Math.Clamp(take, 1, Capacity))
                .OrderBy(item => item.Sequence)
                .ToArray()
        };
    }

    private void TrimIfNeeded()
    {
        if (entries.Count <= Capacity)
        {
            return;
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(trimSync, 17, "GameSvr/GameAdminRobotEventBuffer.cs :: trimSync"))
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

    private static string Normalize(string value, int maxLength)
    {
        var normalized = string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        return normalized.Length <= maxLength ? normalized : normalized[..maxLength];
    }

    private static string NormalizeSeverity(string value)
    {
        value ??= string.Empty;
        if (value.Contains("错误", StringComparison.OrdinalIgnoreCase)
            || value.Contains("失败", StringComparison.OrdinalIgnoreCase)
            || value.Contains("Error", StringComparison.OrdinalIgnoreCase)
            || value.Contains("Fail", StringComparison.OrdinalIgnoreCase))
        {
            return "错误";
        }

        if (value.Contains("警告", StringComparison.OrdinalIgnoreCase)
            || value.Contains("告警", StringComparison.OrdinalIgnoreCase)
            || value.Contains("Warning", StringComparison.OrdinalIgnoreCase)
            || value.Contains("Skip", StringComparison.OrdinalIgnoreCase))
        {
            return "警告";
        }

        return "正常";
    }
}
