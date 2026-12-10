using System.Text;
using AdminContracts;

namespace GameSvr.Scripting
{
    public sealed class AutoLoginRobotQueueOptions
    {
        public bool StartAiThread { get; set; } = true;
        public bool RequireMapExists { get; set; } = true;
        public bool ValidateMapCoordinates { get; set; } = true;
        public bool SkipExistingOnlineCharacters { get; set; } = true;
        public bool SuppressExistingRobotWarnings { get; set; }
        public int MaxTotalRobots { get; set; }
        public int MaxQueueAdds { get; set; }
    }

    public sealed class AutoLoginRobotQueueResult
    {
        private readonly List<string> _warnings = new List<string>();
        private readonly List<string> _errors = new List<string>();
        private readonly List<GameServerAdminRobotOperationItemResultDto> _items = new List<GameServerAdminRobotOperationItemResultDto>();

        public int ConfiguredCount { get; set; }
        public int QueuedCount { get; set; }
        public int SkippedCount { get; set; }
        public int DuplicateCount { get; set; }
        public int ExistingOnlineCount { get; set; }
        public int MapInvalidCount { get; set; }
        public int LimitSkippedCount { get; set; }
        public IReadOnlyList<string> Warnings => _warnings;
        public IReadOnlyList<string> Errors => _errors;
        public IReadOnlyList<GameServerAdminRobotOperationItemResultDto> Items => _items;
        public bool Success => _errors.Count == 0;

        public void AddWarning(string message)
        {
            if (!string.IsNullOrWhiteSpace(message))
            {
                _warnings.Add(message);
            }
        }

        public void AddError(string message)
        {
            if (!string.IsNullOrWhiteSpace(message))
            {
                _errors.Add(message);
            }
        }

        public void AddItem(string characterName, string result, string detail, string mapName = "", string configFileName = "")
        {
            var normalizedCharacterName = string.IsNullOrWhiteSpace(characterName) ? "-" : characterName.Trim();
            var normalizedResult = result ?? string.Empty;
            var normalizedDetail = detail ?? string.Empty;
            _items.Add(new GameServerAdminRobotOperationItemResultDto
            {
                CharacterName = normalizedCharacterName,
                Source = "AutoLogin",
                Result = normalizedResult,
                Detail = normalizedDetail,
                MapName = mapName ?? string.Empty,
                ConfigFileName = configFileName ?? string.Empty
            });

            GameSvr.GameAdminRobotEventBuffer.Record(
                "服务端上线队列日志",
                "AutoLogin",
                normalizedResult,
                normalizedCharacterName,
                string.IsNullOrWhiteSpace(normalizedDetail) ? normalizedResult : normalizedDetail,
                normalizedDetail,
                source: "GameSvr",
                severity: ResolveEventSeverity(normalizedResult, normalizedDetail),
                mapName: mapName ?? string.Empty,
                configFileName: configFileName ?? string.Empty);
        }

        private static string ResolveEventSeverity(string result, string detail)
        {
            var text = string.Join(" ", result, detail);
            if (text.Contains("失败", StringComparison.OrdinalIgnoreCase)
                || text.Contains("错误", StringComparison.OrdinalIgnoreCase)
                || text.Contains("Fail", StringComparison.OrdinalIgnoreCase)
                || text.Contains("Error", StringComparison.OrdinalIgnoreCase))
            {
                return "错误";
            }

            if (text.Contains("跳过", StringComparison.OrdinalIgnoreCase)
                || text.Contains("Skipped", StringComparison.OrdinalIgnoreCase)
                || text.Contains("Warning", StringComparison.OrdinalIgnoreCase))
            {
                return "警告";
            }

            return "正常";
        }

        public string GetSummary()
        {
            var builder = new StringBuilder();
            builder.Append("configured=").Append(ConfiguredCount)
                .Append(", queued=").Append(QueuedCount)
                .Append(", skipped=").Append(SkippedCount)
                .Append(", duplicates=").Append(DuplicateCount)
                .Append(", existingOnline=").Append(ExistingOnlineCount)
                .Append(", mapInvalid=").Append(MapInvalidCount)
                .Append(", limitSkipped=").Append(LimitSkippedCount);

            if (_errors.Count > 0)
            {
                builder.Append(", errors=").Append(string.Join(" | ", _errors));
            }

            if (_warnings.Count > 0)
            {
                builder.Append(", warnings=").Append(string.Join(" | ", _warnings));
            }

            return builder.ToString();
        }
    }

    public sealed class RobotPlayerRuntimeStateOptions
    {
        public bool StartAiThread { get; set; } = true;
        public bool RequireMapExists { get; set; } = true;
        public bool ValidateMapCoordinates { get; set; } = true;
        public bool SkipExistingOnlineCharacters { get; set; } = true;
    }

    public sealed class RobotPlayerRuntimeStateResult
    {
        private readonly List<string> _warnings = new List<string>();
        private readonly List<string> _errors = new List<string>();
        private readonly List<GameServerAdminRobotOperationItemResultDto> _items = new List<GameServerAdminRobotOperationItemResultDto>();

        public string StateFilePath { get; set; } = string.Empty;
        public bool StateFileExists { get; set; }
        public int CapturedActiveCount { get; set; }
        public int CapturedQueuedCount { get; set; }
        public int FileEntryCount { get; set; }
        public int QueuedCount { get; set; }
        public int SkippedCount { get; set; }
        public int DuplicateCount { get; set; }
        public int ExistingOnlineCount { get; set; }
        public int MapInvalidCount { get; set; }
        public IReadOnlyList<string> Warnings => _warnings;
        public IReadOnlyList<string> Errors => _errors;
        public IReadOnlyList<GameServerAdminRobotOperationItemResultDto> Items => _items;
        public bool Success => _errors.Count == 0;

        public void AddWarning(string message)
        {
            if (!string.IsNullOrWhiteSpace(message))
            {
                _warnings.Add(message);
            }
        }

        public void AddError(string message)
        {
            if (!string.IsNullOrWhiteSpace(message))
            {
                _errors.Add(message);
            }
        }

        public void AddItem(string characterName, string source, string operationResult, string detail, string mapName = "", string configFileName = "")
        {
            var normalizedCharacterName = string.IsNullOrWhiteSpace(characterName) ? "-" : characterName.Trim();
            var normalizedSource = string.IsNullOrWhiteSpace(source) ? "RuntimeState" : source.Trim();
            var normalizedResult = operationResult ?? string.Empty;
            var normalizedDetail = detail ?? string.Empty;
            _items.Add(new GameServerAdminRobotOperationItemResultDto
            {
                CharacterName = normalizedCharacterName,
                Source = normalizedSource,
                Result = normalizedResult,
                Detail = normalizedDetail,
                MapName = mapName ?? string.Empty,
                ConfigFileName = configFileName ?? string.Empty
            });

            if (!string.Equals(normalizedResult, "Captured", StringComparison.OrdinalIgnoreCase))
            {
                GameSvr.GameAdminRobotEventBuffer.Record(
                    "服务端运行态恢复日志",
                    normalizedSource,
                    normalizedResult,
                    normalizedCharacterName,
                    string.IsNullOrWhiteSpace(normalizedDetail) ? normalizedResult : normalizedDetail,
                    normalizedDetail,
                    source: "GameSvr",
                    severity: ResolveEventSeverity(normalizedResult, normalizedDetail),
                    mapName: mapName ?? string.Empty,
                    configFileName: configFileName ?? string.Empty);
            }
        }

        private static string ResolveEventSeverity(string result, string detail)
        {
            var text = string.Join(" ", result, detail);
            if (text.Contains("失败", StringComparison.OrdinalIgnoreCase)
                || text.Contains("错误", StringComparison.OrdinalIgnoreCase)
                || text.Contains("Fail", StringComparison.OrdinalIgnoreCase)
                || text.Contains("Error", StringComparison.OrdinalIgnoreCase))
            {
                return "错误";
            }

            if (text.Contains("跳过", StringComparison.OrdinalIgnoreCase)
                || text.Contains("Skipped", StringComparison.OrdinalIgnoreCase)
                || text.Contains("Warning", StringComparison.OrdinalIgnoreCase))
            {
                return "警告";
            }

            return "正常";
        }

        public string GetSummary()
        {
            var builder = new StringBuilder();
            builder.Append("file=").Append(StateFilePath)
                .Append(", exists=").Append(StateFileExists)
                .Append(", capturedActive=").Append(CapturedActiveCount)
                .Append(", capturedQueued=").Append(CapturedQueuedCount)
                .Append(", fileEntries=").Append(FileEntryCount)
                .Append(", queued=").Append(QueuedCount)
                .Append(", skipped=").Append(SkippedCount)
                .Append(", duplicates=").Append(DuplicateCount)
                .Append(", existingOnline=").Append(ExistingOnlineCount)
                .Append(", mapInvalid=").Append(MapInvalidCount);

            if (_errors.Count > 0)
            {
                builder.Append(", errors=").Append(string.Join(" | ", _errors));
            }

            if (_warnings.Count > 0)
            {
                builder.Append(", warnings=").Append(string.Join(" | ", _warnings));
            }

            return builder.ToString();
        }
    }

    public sealed class RobotPlayerCharacterStateResult
    {
        private readonly List<string> _warnings = new List<string>();
        private readonly List<string> _errors = new List<string>();

        public string StateFilePath { get; set; } = string.Empty;
        public bool StateFileExists { get; set; }
        public int CapturedCount { get; set; }
        public int FileEntryCount { get; set; }
        public bool Found { get; set; }
        public string CharacterName { get; set; } = string.Empty;
        public IReadOnlyList<string> Warnings => _warnings;
        public IReadOnlyList<string> Errors => _errors;
        public bool Success => _errors.Count == 0;

        public void AddWarning(string message)
        {
            if (!string.IsNullOrWhiteSpace(message))
            {
                _warnings.Add(message);
            }
        }

        public void AddError(string message)
        {
            if (!string.IsNullOrWhiteSpace(message))
            {
                _errors.Add(message);
            }
        }

        public string GetSummary()
        {
            var builder = new StringBuilder();
            builder.Append("file=").Append(StateFilePath)
                .Append(", exists=").Append(StateFileExists)
                .Append(", captured=").Append(CapturedCount)
                .Append(", fileEntries=").Append(FileEntryCount);

            if (!string.IsNullOrWhiteSpace(CharacterName))
            {
                builder.Append(", character=").Append(CharacterName)
                    .Append(", found=").Append(Found);
            }

            if (_errors.Count > 0)
            {
                builder.Append(", errors=").Append(string.Join(" | ", _errors));
            }

            if (_warnings.Count > 0)
            {
                builder.Append(", warnings=").Append(string.Join(" | ", _warnings));
            }

            return builder.ToString();
        }
    }

    internal sealed class RobotPlayerConfigHotReloadStatus
    {
        public bool Running { get; set; }
        public int WatchedFileCount { get; set; }
        public int WatchedDirectoryCount { get; set; }
        public int ChangeEventCount { get; set; }
        public int ReloadCount { get; set; }
        public int LastReloadTotal { get; set; }
        public int LastReloadSucceeded { get; set; }
        public int LastReloadFailed { get; set; }
        public string LastChangedPath { get; set; } = string.Empty;
        public IReadOnlyList<string> WatchedFiles { get; set; } = Array.Empty<string>();
    }
}
