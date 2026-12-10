using AdminContracts;

namespace GameSvr.Runtime;

internal readonly record struct GameRuntimeTuningValues(
    int NonCriticalAiDecisionsPerTick,
    int BroadcastMaxBatchBytes,
    int BroadcastMaxBatchMessages,
    int MaxMonsterSpawnsPerTick)
{
    public GameServerRuntimeTuningValuesDto ToDto() => new()
    {
        NonCriticalAiDecisionsPerTick = NonCriticalAiDecisionsPerTick,
        BroadcastMaxBatchBytes = BroadcastMaxBatchBytes,
        BroadcastMaxBatchMessages = BroadcastMaxBatchMessages,
        MaxMonsterSpawnsPerTick = MaxMonsterSpawnsPerTick
    };

    public static GameRuntimeTuningValues FromDto(GameServerRuntimeTuningValuesDto value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new GameRuntimeTuningValues(
            value.NonCriticalAiDecisionsPerTick,
            value.BroadcastMaxBatchBytes,
            value.BroadcastMaxBatchMessages,
            value.MaxMonsterSpawnsPerTick);
    }
}

internal sealed class GameRuntimeTuningCoordinator
{
    internal const int MinimumAiDecisionsPerTick = 1;
    internal const int MaximumAiDecisionsPerTick = 10_000;
    internal const int MinimumBroadcastBatchBytes = 512;
    internal const int MaximumBroadcastBatchBytes = 1024 * 1024;
    internal const int MinimumBroadcastBatchMessages = 2;
    internal const int MaximumBroadcastBatchMessages = 4096;
    internal const int MinimumMonsterSpawnsPerTick = 0;
    internal const int MaximumMonsterSpawnsPerTick = 100_000;
    internal const string MonsterSpawnLimitEnvironmentVariable = "LYOMIR2_MONSTER_SPAWN_MAX_PER_TICK";

    private readonly GameRuntimeTuningValues _startupDefaults;
    private RequestState _requested;
    private AppliedState _applied;

    public GameRuntimeTuningCoordinator(GameRuntimeTuningValues startupDefaults)
    {
        IReadOnlyList<RuntimeTuningValidationErrorDto> errors = Validate(startupDefaults);
        if (errors.Count != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(startupDefaults), errors[0].Message);
        }

        _startupDefaults = startupDefaults;
        DateTimeOffset now = DateTimeOffset.UtcNow;
        _requested = new RequestState(0, startupDefaults, now, "Startup", "启动默认值");
        _applied = new AppliedState(0, startupDefaults, now, 0, "Startup", "启动默认值");
    }

    public static int MonsterSpawnLimitFromEnvironment()
    {
        string value = Environment.GetEnvironmentVariable(MonsterSpawnLimitEnvironmentVariable);
        return int.TryParse(value, out int parsed)
            && parsed >= MinimumMonsterSpawnsPerTick
            && parsed <= MaximumMonsterSpawnsPerTick
                ? parsed
                : MinimumMonsterSpawnsPerTick;
    }

    public GameServerRuntimeTuningSnapshotDto GetSnapshot()
    {
        RequestState requested = Volatile.Read(ref _requested);
        AppliedState applied = Volatile.Read(ref _applied);
        return CreateSnapshot(requested, applied);
    }

    public GameServerRuntimeTuningPreviewDto Preview(GameServerRuntimeTuningUpdateRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return PreviewCore(request, Volatile.Read(ref _requested));
    }

    public GameServerRuntimeTuningUpdateResultDto RequestUpdate(GameServerRuntimeTuningUpdateRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        while (true)
        {
            RequestState current = Volatile.Read(ref _requested);
            GameServerRuntimeTuningPreviewDto preview = PreviewCore(request, current);
            if (!preview.Valid)
            {
                return new GameServerRuntimeTuningUpdateResultDto
                {
                    Success = false,
                    VersionConflict = preview.VersionConflict,
                    Message = preview.Message,
                    Snapshot = CreateSnapshot(current, Volatile.Read(ref _applied))
                };
            }

            if (preview.Changes.Count == 0)
            {
                return new GameServerRuntimeTuningUpdateResultDto
                {
                    Success = true,
                    Accepted = false,
                    Message = "运行参数没有变化。",
                    Snapshot = CreateSnapshot(current, Volatile.Read(ref _applied))
                };
            }

            var next = new RequestState(
                checked(current.Version + 1),
                GameRuntimeTuningValues.FromDto(preview.Target),
                DateTimeOffset.UtcNow,
                NormalizeActor(request.Actor),
                NormalizeReason(request.Reason));
            if (!ReferenceEquals(Interlocked.CompareExchange(ref _requested, next, current), current))
            {
                continue;
            }

            return new GameServerRuntimeTuningUpdateResultDto
            {
                Success = true,
                Accepted = true,
                Message = "运行参数已排队，将在下一个世界 Tick 边界应用。",
                Snapshot = CreateSnapshot(next, Volatile.Read(ref _applied))
            };
        }
    }

    public bool TryApplyPending(
        long worldTick,
        Action<GameRuntimeTuningValues> apply,
        out GameServerRuntimeTuningSnapshotDto snapshot)
    {
        ArgumentNullException.ThrowIfNull(apply);
        RequestState pending = Volatile.Read(ref _requested);
        AppliedState applied = Volatile.Read(ref _applied);
        if (pending.Version <= applied.Version)
        {
            snapshot = CreateSnapshot(Volatile.Read(ref _requested), applied);
            return false;
        }

        apply(pending.Values);
        var nextApplied = new AppliedState(
            pending.Version,
            pending.Values,
            DateTimeOffset.UtcNow,
            worldTick,
            pending.Actor,
            pending.Reason);
        Volatile.Write(ref _applied, nextApplied);
        snapshot = CreateSnapshot(Volatile.Read(ref _requested), nextApplied);
        return true;
    }

    private GameServerRuntimeTuningPreviewDto PreviewCore(
        GameServerRuntimeTuningUpdateRequestDto request,
        RequestState current)
    {
        GameRuntimeTuningValues target = request.RestoreStartupDefaults
            ? _startupDefaults
            : GameRuntimeTuningValues.FromDto(request.Values);
        IReadOnlyList<RuntimeTuningValidationErrorDto> errors = Validate(target);
        bool conflict = request.ExpectedVersion != current.Version;
        bool valid = errors.Count == 0 && !conflict;
        string message = conflict
            ? $"运行参数版本冲突，当前版本为 {current.Version}。"
            : errors.Count != 0
                ? "运行参数校验失败。"
                : "运行参数预览有效。";

        return new GameServerRuntimeTuningPreviewDto
        {
            Valid = valid,
            VersionConflict = conflict,
            Message = message,
            CurrentVersion = current.Version,
            Target = target.ToDto(),
            Changes = BuildChanges(current.Values, target),
            Errors = errors
        };
    }

    private GameServerRuntimeTuningSnapshotDto CreateSnapshot(RequestState requested, AppliedState applied) => new()
    {
        GeneratedAtUtc = DateTimeOffset.UtcNow,
        RequestedVersion = requested.Version,
        AppliedVersion = applied.Version,
        Pending = requested.Version > applied.Version,
        StartupDefaults = _startupDefaults.ToDto(),
        Requested = requested.Values.ToDto(),
        Applied = applied.Values.ToDto(),
        Limits = CreateLimits(),
        RequestedAtUtc = requested.RequestedAtUtc,
        AppliedAtUtc = applied.AppliedAtUtc,
        AppliedAtWorldTick = applied.WorldTick,
        RequestedBy = requested.Actor,
        Reason = requested.Reason
    };

    private static GameServerRuntimeTuningLimitsDto CreateLimits() => new()
    {
        NonCriticalAiDecisionsPerTick = new RuntimeTuningIntRangeDto
        {
            Minimum = MinimumAiDecisionsPerTick,
            Maximum = MaximumAiDecisionsPerTick,
            Unit = "decisions/tick"
        },
        BroadcastMaxBatchBytes = new RuntimeTuningIntRangeDto
        {
            Minimum = MinimumBroadcastBatchBytes,
            Maximum = MaximumBroadcastBatchBytes,
            Unit = "bytes"
        },
        BroadcastMaxBatchMessages = new RuntimeTuningIntRangeDto
        {
            Minimum = MinimumBroadcastBatchMessages,
            Maximum = MaximumBroadcastBatchMessages,
            Unit = "messages/batch"
        },
        MaxMonsterSpawnsPerTick = new RuntimeTuningIntRangeDto
        {
            Minimum = MinimumMonsterSpawnsPerTick,
            Maximum = MaximumMonsterSpawnsPerTick,
            Unit = "spawns/tick"
        }
    };

    private static IReadOnlyList<RuntimeTuningValidationErrorDto> Validate(GameRuntimeTuningValues values)
    {
        var errors = new List<RuntimeTuningValidationErrorDto>(4);
        AddRangeError(errors, "nonCriticalAiDecisionsPerTick", "非关键 AI 决策预算", values.NonCriticalAiDecisionsPerTick, MinimumAiDecisionsPerTick, MaximumAiDecisionsPerTick);
        AddRangeError(errors, "broadcastMaxBatchBytes", "广播批次字节上限", values.BroadcastMaxBatchBytes, MinimumBroadcastBatchBytes, MaximumBroadcastBatchBytes);
        AddRangeError(errors, "broadcastMaxBatchMessages", "广播批次消息上限", values.BroadcastMaxBatchMessages, MinimumBroadcastBatchMessages, MaximumBroadcastBatchMessages);
        AddRangeError(errors, "maxMonsterSpawnsPerTick", "单 Tick 刷怪上限", values.MaxMonsterSpawnsPerTick, MinimumMonsterSpawnsPerTick, MaximumMonsterSpawnsPerTick);
        return errors;
    }

    private static void AddRangeError(
        ICollection<RuntimeTuningValidationErrorDto> errors,
        string key,
        string displayName,
        int value,
        int minimum,
        int maximum)
    {
        if (value < minimum || value > maximum)
        {
            errors.Add(new RuntimeTuningValidationErrorDto
            {
                Key = key,
                Message = $"{displayName}必须在 {minimum} 到 {maximum} 之间。"
            });
        }
    }

    private static IReadOnlyList<RuntimeTuningChangeDto> BuildChanges(
        GameRuntimeTuningValues before,
        GameRuntimeTuningValues after)
    {
        var changes = new List<RuntimeTuningChangeDto>(4);
        AddChange(changes, "nonCriticalAiDecisionsPerTick", "非关键 AI 决策预算", before.NonCriticalAiDecisionsPerTick, after.NonCriticalAiDecisionsPerTick, "decisions/tick");
        AddChange(changes, "broadcastMaxBatchBytes", "广播批次字节上限", before.BroadcastMaxBatchBytes, after.BroadcastMaxBatchBytes, "bytes");
        AddChange(changes, "broadcastMaxBatchMessages", "广播批次消息上限", before.BroadcastMaxBatchMessages, after.BroadcastMaxBatchMessages, "messages/batch");
        AddChange(changes, "maxMonsterSpawnsPerTick", "单 Tick 刷怪上限", before.MaxMonsterSpawnsPerTick, after.MaxMonsterSpawnsPerTick, "spawns/tick");
        return changes;
    }

    private static void AddChange(
        ICollection<RuntimeTuningChangeDto> changes,
        string key,
        string displayName,
        int before,
        int after,
        string unit)
    {
        if (before != after)
        {
            changes.Add(new RuntimeTuningChangeDto
            {
                Key = key,
                DisplayName = displayName,
                Before = before,
                After = after,
                Unit = unit
            });
        }
    }

    private static string NormalizeActor(string value) =>
        string.IsNullOrWhiteSpace(value) ? "unknown" : value.Trim();

    private static string NormalizeReason(string value) =>
        string.IsNullOrWhiteSpace(value) ? "未填写原因" : value.Trim();

    private sealed record RequestState(
        long Version,
        GameRuntimeTuningValues Values,
        DateTimeOffset RequestedAtUtc,
        string Actor,
        string Reason);

    private sealed record AppliedState(
        long Version,
        GameRuntimeTuningValues Values,
        DateTimeOffset AppliedAtUtc,
        long WorldTick,
        string Actor,
        string Reason);
}
