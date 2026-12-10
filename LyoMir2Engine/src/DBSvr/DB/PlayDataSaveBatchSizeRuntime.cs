using System;
using System.Threading;
using AdminContracts;

namespace DBSvr
{
    internal static class PlayDataSaveBatchSizeRuntime
    {
        internal const int MinimumBatchSize = 1;
        internal const int MaximumBatchSize = 32;
        internal const string EnvironmentVariable = "LYOMIR2_SAVE_BATCH_SIZE";

        private static RuntimeState _state = RuntimeState.Startup(ResolveEnvironmentValue());

        internal static void InitializeFromEnvironment()
        {
            _ = Volatile.Read(ref _state);
        }

        internal static int CaptureForTransaction()
        {
            InitializeFromEnvironment();
            return Volatile.Read(ref _state).Value;
        }

        internal static DatabaseServerRuntimeTuningSnapshotDto GetSnapshot()
        {
            InitializeFromEnvironment();
            return CreateSnapshot(Volatile.Read(ref _state));
        }

        internal static DatabaseServerRuntimeTuningPreviewDto Preview(
            DatabaseServerRuntimeTuningUpdateRequestDto request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            InitializeFromEnvironment();
            return PreviewCore(request, Volatile.Read(ref _state));
        }

        internal static DatabaseServerRuntimeTuningUpdateResultDto Update(
            DatabaseServerRuntimeTuningUpdateRequestDto request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            InitializeFromEnvironment();
            while (true)
            {
                RuntimeState current = Volatile.Read(ref _state);
                DatabaseServerRuntimeTuningPreviewDto preview = PreviewCore(request, current);
                if (!preview.Valid)
                {
                    return new DatabaseServerRuntimeTuningUpdateResultDto
                    {
                        Success = false,
                        VersionConflict = preview.VersionConflict,
                        Message = preview.Message,
                        Snapshot = CreateSnapshot(current)
                    };
                }

                if (preview.Changes.Count == 0)
                {
                    return new DatabaseServerRuntimeTuningUpdateResultDto
                    {
                        Success = true,
                        Message = "存档批大小没有变化。",
                        Snapshot = CreateSnapshot(current)
                    };
                }

                var next = current with
                {
                    Version = checked(current.Version + 1),
                    Value = preview.Target.SaveBatchSize,
                    AppliedAtUtc = DateTimeOffset.UtcNow,
                    Actor = NormalizeActor(request.Actor),
                    Reason = NormalizeReason(request.Reason)
                };
                if (!ReferenceEquals(Interlocked.CompareExchange(ref _state, next, current), current))
                {
                    continue;
                }

                DBShare.MainOutMessage(
                    "[RUNTIME-TUNING] service=DBSvr"
                    + " version=" + next.Version
                    + " actor=" + next.Actor
                    + " reason=" + next.Reason
                    + " saveBatchSize=" + next.Value);
                return new DatabaseServerRuntimeTuningUpdateResultDto
                {
                    Success = true,
                    Message = "存档批大小已发布，将由后续新建的保存事务使用。",
                    Snapshot = CreateSnapshot(next)
                };
            }
        }

        internal static void ResetForValidation(int startupDefault = SqlBatchInsertExecutor.DefaultBatchSize)
        {
            if (startupDefault < MinimumBatchSize || startupDefault > MaximumBatchSize)
            {
                throw new ArgumentOutOfRangeException(nameof(startupDefault));
            }

            Volatile.Write(ref _state, RuntimeState.Startup(startupDefault));
        }

        private static DatabaseServerRuntimeTuningPreviewDto PreviewCore(
            DatabaseServerRuntimeTuningUpdateRequestDto request,
            RuntimeState current)
        {
            int target = request.RestoreStartupDefaults
                ? current.StartupDefault
                : request.Values.SaveBatchSize;
            bool outOfRange = target < MinimumBatchSize || target > MaximumBatchSize;
            bool conflict = request.ExpectedVersion != current.Version;
            var errors = outOfRange
                ? new[]
                {
                    new RuntimeTuningValidationErrorDto
                    {
                        Key = "saveBatchSize",
                        Message = $"存档批大小必须在 {MinimumBatchSize} 到 {MaximumBatchSize} 之间。"
                    }
                }
                : Array.Empty<RuntimeTuningValidationErrorDto>();
            var changes = target == current.Value
                ? Array.Empty<RuntimeTuningChangeDto>()
                : new[]
                {
                    new RuntimeTuningChangeDto
                    {
                        Key = "saveBatchSize",
                        DisplayName = "存档批大小",
                        Before = current.Value,
                        After = target,
                        Unit = "rows/command"
                    }
                };

            return new DatabaseServerRuntimeTuningPreviewDto
            {
                Valid = !outOfRange && !conflict,
                VersionConflict = conflict,
                Message = conflict
                    ? $"存档批大小版本冲突，当前版本为 {current.Version}。"
                    : outOfRange
                        ? "存档批大小校验失败。"
                        : "存档批大小预览有效。",
                CurrentVersion = current.Version,
                Target = new DatabaseServerRuntimeTuningValuesDto { SaveBatchSize = target },
                Changes = changes,
                Errors = errors
            };
        }

        private static DatabaseServerRuntimeTuningSnapshotDto CreateSnapshot(RuntimeState state) => new DatabaseServerRuntimeTuningSnapshotDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            AppliedVersion = state.Version,
            StartupDefaults = new DatabaseServerRuntimeTuningValuesDto { SaveBatchSize = state.StartupDefault },
            Applied = new DatabaseServerRuntimeTuningValuesDto { SaveBatchSize = state.Value },
            SaveBatchSizeLimit = new RuntimeTuningIntRangeDto
            {
                Minimum = MinimumBatchSize,
                Maximum = MaximumBatchSize,
                Unit = "rows/command"
            },
            AppliedAtUtc = state.AppliedAtUtc,
            AppliedBy = state.Actor,
            Reason = state.Reason
        };

        private static int ResolveEnvironmentValue()
        {
            string value = Environment.GetEnvironmentVariable(EnvironmentVariable);
            return int.TryParse(value, out int parsed)
                && parsed >= MinimumBatchSize
                && parsed <= MaximumBatchSize
                    ? parsed
                    : SqlBatchInsertExecutor.DefaultBatchSize;
        }

        private static string NormalizeActor(string value) =>
            string.IsNullOrWhiteSpace(value) ? "unknown" : value.Trim();

        private static string NormalizeReason(string value) =>
            string.IsNullOrWhiteSpace(value) ? "未填写原因" : value.Trim();

        private sealed record RuntimeState(
            long Version,
            int StartupDefault,
            int Value,
            DateTimeOffset AppliedAtUtc,
            string Actor,
            string Reason)
        {
            public static RuntimeState Startup(int value) =>
                new RuntimeState(0, value, value, DateTimeOffset.UtcNow, "Startup", "启动默认值");
        }
    }
}
