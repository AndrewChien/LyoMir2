using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using AdminContracts;

namespace AdminCore;

public sealed class AdminConfigRestoreService : IAdminConfigRestoreService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly string[] AllowedConfigExtensions = [".txt", ".ini", ".conf"];
    private static readonly string[] EnvirTextSaveExtensions = [".cs", ".txt", ".json", ".md", ".ini", ".conf", ".csv", ".xml", ".log"];
    private static readonly string[] RuntimeConfigRestoreRelativePaths =
    [
        Path.Combine("Mir200", "Server.conf"),
        Path.Combine("Mir200", "Server1.conf"),
        Path.Combine("Mir200", "Command.conf"),
        Path.Combine("Mir200", "Exps.conf"),
        Path.Combine("Mir200", "Global.conf"),
        Path.Combine("Mir200", "QuestParams.ini"),
        Path.Combine("Mir200", "String.conf"),
        Path.Combine("DBServer", "dbsvr.conf"),
        Path.Combine("LoginSrv", "Logsrv.conf"),
        Path.Combine("LoginSrv", "config.conf"),
        Path.Combine("LoginSrv", "LogSrv.ini"),
        Path.Combine("RunGate", "config.conf"),
        Path.Combine("LoginGate", "config.conf"),
        Path.Combine("SelGate", "config.conf"),
        Path.Combine("SelGate", "Config.ini"),
        Path.Combine("CloudGate", "config.conf"),
        Path.Combine("MiniResSrv", "Config.json")
    ];
    private static readonly string[] RuntimeJsonConfigRestoreRelativePaths =
    [
        Path.Combine("MiniResSrv", "Config.json")
    ];
    private const int MaxBatchRestoreFileCount = 100;

    private readonly AdminProjectOptions options;
    private readonly IAdminBackupService backupService;
    private readonly IAdminAuditSink auditSink;
    private readonly IAdminRuntimeSnapshotService snapshotService;

    public AdminConfigRestoreService(
        AdminProjectOptions options,
        IAdminBackupService backupService,
        IAdminAuditSink auditSink,
        IAdminRuntimeSnapshotService snapshotService)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.backupService = backupService ?? throw new ArgumentNullException(nameof(backupService));
        this.auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
        this.snapshotService = snapshotService ?? throw new ArgumentNullException(nameof(snapshotService));
    }

    public async ValueTask<AdminConfigRestorePreviewDto> PreviewAsync(
        AdminConfigRestorePreviewRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var paths = ResolvePaths(request.BackupPath, request.SourcePath);
        var backupExists = File.Exists(paths.BackupPath);
        var sourceExists = File.Exists(paths.SourcePath);
        var backupMetadata = backupExists
            ? await ReadMetadataAsync(paths.BackupPath, cancellationToken).ConfigureAwait(false)
            : FileMetadata.Empty;
        var currentMetadata = sourceExists
            ? await ReadMetadataAsync(paths.SourcePath, cancellationToken).ConfigureAwait(false)
            : FileMetadata.Empty;
        var blockReason = BuildBlockReason(paths, backupExists);

        return new AdminConfigRestorePreviewDto
        {
            PreviewedAtUtc = DateTimeOffset.UtcNow,
            ModuleName = paths.ModuleName,
            SourcePath = paths.SourcePath,
            BackupPath = paths.BackupPath,
            SourceExists = sourceExists,
            BackupExists = backupExists,
            CurrentSizeBytes = currentMetadata.SizeBytes,
            BackupSizeBytes = backupMetadata.SizeBytes,
            CurrentSha256 = currentMetadata.Sha256,
            BackupSha256 = backupMetadata.Sha256,
            CurrentLineCount = currentMetadata.LineCount,
            BackupLineCount = backupMetadata.LineCount,
            DiffSummary = BuildDiffSummary(sourceExists, currentMetadata, backupMetadata),
            Impact = BuildImpact(paths),
            CanRestore = blockReason is null,
            BlockReason = blockReason
        };
    }

    public async ValueTask<AdminConfigRestoreResultDto> RestoreAsync(
        string actor,
        string? clientIp,
        AdminConfigRestoreApplyRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var preview = await PreviewAsync(new AdminConfigRestorePreviewRequestDto
        {
            BackupPath = request.BackupPath,
            SourcePath = request.SourcePath
        }, cancellationToken).ConfigureAwait(false);
        if (!preview.CanRestore)
        {
            throw new InvalidOperationException(preview.BlockReason ?? "当前备份不能恢复。");
        }

        if (!string.IsNullOrWhiteSpace(request.ExpectedBackupSha256)
            && !string.Equals(request.ExpectedBackupSha256, preview.BackupSha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("备份文件校验值已变化，请重新预览后再恢复。");
        }

        AdminBackupRecordDto? preRestoreBackup = null;
        if (File.Exists(preview.SourcePath))
        {
            preRestoreBackup = await backupService.BackupFileAsync(
                preview.SourcePath,
                "config-restore-before",
                cancellationToken).ConfigureAwait(false);
        }

        var snapshot = await snapshotService.CreateSnapshotAsync(
            actor,
            clientIp,
            "BackupRestore",
            "ConfigFileRestore",
            BuildSnapshotTarget(preview.ModuleName, preview.SourcePath),
            "RestoreConfigurationFileFromBackup",
            new
            {
                Request = new
                {
                    request.BackupPath,
                    request.SourcePath,
                    request.ExpectedBackupSha256
                },
                Preview = preview,
                PreRestoreBackup = preRestoreBackup
            },
            cancellationToken).ConfigureAwait(false);

        Directory.CreateDirectory(Path.GetDirectoryName(preview.SourcePath) ?? options.BuildRoot);
        await using (var source = File.OpenRead(preview.BackupPath))
        await using (var target = File.Create(preview.SourcePath))
        {
            await source.CopyToAsync(target, cancellationToken).ConfigureAwait(false);
        }

        var restoredInfo = new FileInfo(preview.SourcePath);
        var afterSha256 = await ComputeSha256Async(preview.SourcePath, cancellationToken).ConfigureAwait(false);
        var result = new AdminConfigRestoreResultDto
        {
            RestoredAtUtc = DateTimeOffset.UtcNow,
            ModuleName = preview.ModuleName,
            SourcePath = preview.SourcePath,
            BackupPath = preview.BackupPath,
            PreRestoreBackup = preRestoreBackup,
            BeforeSha256 = preview.CurrentSha256,
            AfterSha256 = afterSha256,
            RestoredSizeBytes = restoredInfo.Length,
            DiffSummary = preview.DiffSummary
        };

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.RestoredAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "RestoreConfigurationFileFromBackup",
            Target = preview.SourcePath,
            Result = "Success",
            Detail = JsonSerializer.Serialize(new
            {
                Summary = "已从备份恢复 " + preview.ModuleName + " 文件。",
                Request = new
                {
                    request.BackupPath,
                    request.SourcePath,
                    request.ExpectedBackupSha256
                },
                Snapshot = snapshot,
                Result = new
                {
                    Summary = "已从备份恢复 "
                        + preview.ModuleName
                        + " 文件。恢复前备份="
                        + (preRestoreBackup?.BackupPath ?? "无"),
                    Restore = result
                }
            }, JsonOptions),
            BeforeSnapshot = JsonSerializer.Serialize(preview, JsonOptions),
            AfterSnapshot = JsonSerializer.Serialize(result, JsonOptions),
            Diff = preview.DiffSummary
        }, cancellationToken).ConfigureAwait(false);

        return result;
    }

    public async ValueTask<AdminConfigRestoreBatchPreviewDto> PreviewBatchAsync(
        AdminConfigRestoreBatchPreviewRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var files = request.Files ?? Array.Empty<AdminConfigRestorePreviewRequestDto>();
        if (files.Count == 0)
        {
            throw new ArgumentException("批次恢复文件不能为空。", nameof(request));
        }

        if (files.Count > MaxBatchRestoreFileCount)
        {
            throw new InvalidOperationException($"单次最多恢复 {MaxBatchRestoreFileCount} 个配置文件。");
        }

        var previews = new List<AdminConfigRestorePreviewDto>(files.Count);
        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            previews.Add(await PreviewAsync(file, cancellationToken).ConfigureAwait(false));
        }

        var moduleNames = previews
            .Select(preview => preview.ModuleName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var duplicateTargets = previews
            .GroupBy(preview => preview.SourcePath, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();
        var moduleName = BuildBatchModuleName(moduleNames, request.ModuleName);
        var blockReason = BuildBatchBlockReason(previews, duplicateTargets);

        return new AdminConfigRestoreBatchPreviewDto
        {
            PreviewedAtUtc = DateTimeOffset.UtcNow,
            BatchName = string.IsNullOrWhiteSpace(request.BatchName) ? "未命名批次" : request.BatchName.Trim(),
            ModuleName = moduleName,
            RequestedFileCount = previews.Count,
            RestorableFileCount = previews.Count(preview => preview.CanRestore),
            BlockedFileCount = previews.Count(preview => !preview.CanRestore),
            CurrentSizeBytes = previews.Sum(preview => preview.CurrentSizeBytes),
            BackupSizeBytes = previews.Sum(preview => preview.BackupSizeBytes),
            Impact = BuildBatchImpact(moduleName, previews),
            CanRestore = blockReason is null,
            BlockReason = blockReason,
            Files = previews
        };
    }

    public async ValueTask<AdminConfigRestoreBatchResultDto> RestoreBatchAsync(
        string actor,
        string? clientIp,
        AdminConfigRestoreBatchApplyRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var files = request.Files ?? Array.Empty<AdminConfigRestoreApplyRequestDto>();
        var preview = await PreviewBatchAsync(new AdminConfigRestoreBatchPreviewRequestDto
        {
            BatchName = request.BatchName,
            ModuleName = request.ModuleName,
            Files = files
                .Select(file => new AdminConfigRestorePreviewRequestDto
                {
                    BackupPath = file.BackupPath,
                    SourcePath = file.SourcePath
                })
                .ToArray()
        }, cancellationToken).ConfigureAwait(false);
        if (!preview.CanRestore)
        {
            throw new InvalidOperationException(preview.BlockReason ?? "当前批次不能恢复。");
        }

        var results = new List<AdminConfigRestoreResultDto>(files.Count);
        var snapshot = await snapshotService.CreateSnapshotAsync(
            actor,
            clientIp,
            "BackupRestore",
            "ConfigBatchRestore",
            BuildSnapshotTarget(preview.ModuleName, preview.BatchName),
            "RestoreConfigurationBatchFromBackup",
            new
            {
                Request = new
                {
                    request.BatchName,
                    request.ModuleName,
                    FileCount = files.Count,
                    Files = files.Select(static file => new
                    {
                        file.BackupPath,
                        file.SourcePath,
                        file.ExpectedBackupSha256
                    }).ToArray()
                },
                Preview = preview
            },
            cancellationToken).ConfigureAwait(false);
        try
        {
            foreach (var file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                results.Add(await RestoreAsync(actor, clientIp, file, cancellationToken).ConfigureAwait(false));
            }

            var result = new AdminConfigRestoreBatchResultDto
            {
                RestoredAtUtc = DateTimeOffset.UtcNow,
                BatchName = preview.BatchName,
                ModuleName = preview.ModuleName,
                RequestedFileCount = preview.RequestedFileCount,
                RestoredFileCount = results.Count,
                Summary = BuildBatchResultSummary(preview.ModuleName, results.Count),
                Files = results
            };
            await auditSink.AppendAsync(new AdminAuditRecordDto
            {
                OccurredAtUtc = result.RestoredAtUtc,
                Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
                ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
                Action = "RestoreConfigurationBatchFromBackup",
                Target = preview.ModuleName + ":" + preview.BatchName,
                Result = "Success",
                Detail = JsonSerializer.Serialize(new
                {
                    Summary = result.Summary,
                    Request = new
                    {
                        request.BatchName,
                        request.ModuleName,
                        FileCount = files.Count
                    },
                    Snapshot = snapshot,
                    Result = new
                    {
                        result.Summary,
                        Restore = result
                    }
                }, JsonOptions),
                BeforeSnapshot = JsonSerializer.Serialize(preview, JsonOptions),
                AfterSnapshot = JsonSerializer.Serialize(result, JsonOptions),
                Diff = preview.Impact
            }, cancellationToken).ConfigureAwait(false);

            return result;
        }
        catch (Exception ex)
        {
            await auditSink.AppendAsync(new AdminAuditRecordDto
            {
                OccurredAtUtc = DateTimeOffset.UtcNow,
                Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
                ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
                Action = "RestoreConfigurationBatchFromBackup",
                Target = preview.ModuleName + ":" + preview.BatchName,
                Result = "Failed",
                Detail = JsonSerializer.Serialize(new
                {
                    Summary = $"配置批次恢复失败，已完成 {results.Count} / {preview.RequestedFileCount} 个文件。",
                    Request = new
                    {
                        request.BatchName,
                        request.ModuleName,
                        FileCount = files.Count
                    },
                    Snapshot = snapshot,
                    CompletedFileCount = results.Count
                }, JsonOptions),
                BeforeSnapshot = JsonSerializer.Serialize(preview, JsonOptions),
                AfterSnapshot = results.Count == 0 ? null : JsonSerializer.Serialize(results, JsonOptions),
                Exception = ex.ToString()
            }, cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    private static string? BuildBatchBlockReason(
        IReadOnlyList<AdminConfigRestorePreviewDto> previews,
        IReadOnlyList<string> duplicateTargets)
    {
        if (duplicateTargets.Count > 0)
        {
            return "批次内存在重复恢复目标，不能执行。";
        }

        var blocked = previews.Where(preview => !preview.CanRestore).ToArray();
        if (blocked.Length > 0)
        {
            return "批次内存在不可恢复文件：" + string.Join("；", blocked.Take(3).Select(preview => preview.BlockReason ?? preview.SourcePath));
        }

        return null;
    }

    private static string BuildSnapshotTarget(string moduleName, string path)
    {
        var name = Path.GetFileName(path);
        if (string.IsNullOrWhiteSpace(name))
        {
            name = string.IsNullOrWhiteSpace(path) ? "config-restore" : path.Trim();
        }

        return (string.IsNullOrWhiteSpace(moduleName) ? "配置恢复" : moduleName.Trim()) + ":" + name;
    }

    private static string BuildBatchModuleName(IReadOnlyList<string> moduleNames, string requestedModuleName)
    {
        if (moduleNames.Count == 0)
        {
            return string.IsNullOrWhiteSpace(requestedModuleName) ? "配置文件" : requestedModuleName.Trim();
        }

        if (moduleNames.Count == 1)
        {
            return moduleNames[0];
        }

        return "跨模块配置（" + string.Join("、", moduleNames.OrderBy(item => item, StringComparer.OrdinalIgnoreCase)) + "）";
    }

    private static string BuildBatchImpact(string moduleName, IReadOnlyList<AdminConfigRestorePreviewDto> previews)
    {
        var fileCount = previews.Count;
        var moduleNames = previews
            .Select(preview => preview.ModuleName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var databaseConnectionFileCount = previews.Count(static preview => IsDatabaseConnectionModule(preview.ModuleName));
        if (databaseConnectionFileCount == fileCount)
        {
            return $"会按同一备份批次覆盖 {fileCount} 个数据库连接运行配置文件，涉及 Provider 和连接串；恢复前会逐文件备份当前内容，恢复后需要校验数据库连接可用性，并重启或重载对应服务。";
        }

        if (moduleNames.Length > 1)
        {
            var databaseConnectionImpact = databaseConnectionFileCount > 0
                ? $"其中 {databaseConnectionFileCount} 个会覆盖数据库 Provider 和连接串；"
                : string.Empty;
            return $"会按同一备份批次跨模块覆盖 {fileCount} 个配置文件，涉及 {string.Join("、", moduleNames)}；{databaseConnectionImpact}恢复前会逐文件备份当前内容，恢复后需要按受影响模块分别评估是否重载或重启。";
        }

        return moduleName switch
        {
            "安全配置" => $"会按同一备份批次覆盖 {fileCount} 个后台安全配置文件，可能影响后台管理密钥、AI Key、GameSvr 管理 Token 或部署期引导账号；恢复后需要重启 AdminWeb 才会让运行中后台服务使用恢复值。",
            "假人配置" => $"会按同一备份批次覆盖 {fileCount} 个假人配置文件，可能影响假人上线、行为策略、限制名单或模板属性；恢复后通常需要重载假人配置。",
            "数据库连接运行配置" => $"会按同一备份批次覆盖 {fileCount} 个数据库连接运行配置文件，涉及 Provider 和连接串；恢复前会逐文件备份当前内容，恢复后需要校验数据库连接可用性，并重启或重载对应服务。",
            "服务端运行配置" => $"会按同一备份批次覆盖 {fileCount} 个服务端运行配置文件，通常需要对应服务重启或重载后才会完全生效。",
            "Envir 基础配置" => $"会按同一备份批次覆盖 {fileCount} 个 Envir 基础配置文件，可能影响地图、刷怪、NPC、出生点或商人配置。",
            "Envir 文本配置" => $"会按同一备份批次覆盖 {fileCount} 个受管 Envir 文本配置文件，恢复前会逐文件备份当前内容，恢复后需要按配置类型评估是否重载或发布。",
            "Envir C# 运行脚本" => $"会按同一备份批次覆盖 {fileCount} 个受管 C# 运行脚本，恢复前会逐文件备份当前内容，恢复后需要重新调试验证并执行脚本热更发布。",
            "Envir 删除资源恢复" => $"会按同一备份批次恢复 {fileCount} 个删除前的 Envir 受管资源；若目标路径已被重新创建会覆盖当前内容，恢复前会逐文件备份当前内容。",
            "Envir C# 运行脚本删除恢复" => $"会按同一备份批次恢复 {fileCount} 个删除前的受管 C# 运行脚本；恢复前会逐文件备份当前内容，恢复后需要重新调试验证并执行脚本热更发布。",
            "Envir 导入覆盖回滚" => $"会按同一备份批次回滚 {fileCount} 个导入覆盖前的 Envir 受管资源；恢复前会逐文件备份当前内容，恢复后需要按配置类型评估是否重载或发布。",
            "Envir C# 运行脚本覆盖回滚" => $"会按同一备份批次回滚 {fileCount} 个导入覆盖前的受管 C# 运行脚本；恢复前会逐文件备份当前内容，恢复后需要重新调试验证并执行脚本热更发布。",
            _ => $"会按同一备份批次覆盖 {fileCount} 个配置文件，请先确认模块影响。"
        };
    }

    private static string BuildBatchResultSummary(string moduleName, int fileCount)
    {
        if (moduleName.StartsWith("跨模块配置", StringComparison.OrdinalIgnoreCase))
        {
            return $"已跨模块恢复配置文件 {fileCount} 个。";
        }

        return $"已恢复 {moduleName} 配置文件 {fileCount} 个。";
    }

    private RestorePaths ResolvePaths(string backupPath, string sourcePath)
    {
        if (string.IsNullOrWhiteSpace(backupPath))
        {
            throw new ArgumentException("备份文件不能为空。", nameof(backupPath));
        }

        if (string.IsNullOrWhiteSpace(sourcePath))
        {
            throw new ArgumentException("恢复目标不能为空。", nameof(sourcePath));
        }

        var safeBackupPath = AdminPathGuard.RequirePathUnderRoot(options.BackupRoot, backupPath);
        var safeSourcePath = AdminPathGuard.RequirePathUnderRoot(options.BuildRoot, sourcePath);
        var backupReason = GetBackupReason(safeBackupPath);
        return new RestorePaths(
            safeBackupPath,
            safeSourcePath,
            backupReason,
            ClassifyModule(safeSourcePath, backupReason));
    }

    private string? BuildBlockReason(RestorePaths paths, bool backupExists)
    {
        if (!backupExists)
        {
            return "备份文件不存在，无法恢复。";
        }

        if (IsForbiddenSourcePath(paths.SourcePath))
        {
            return "当前目录被标记为禁止后台修改。";
        }

        if (!IsAllowedRestoreTarget(paths))
        {
            return "当前只支持已接入清单内的 .txt、.ini、.conf 配置文件恢复；运行配置 JSON 仅允许恢复受管 MiniResSrv/Config.json；后台安全配置恢复仅允许恢复 AdminWeb/appsettings.json；Envir 保存前备份仅允许恢复受管文本配置，.cs 只允许恢复 CSharpScripts 下的运行脚本。";
        }

        if (!IsSupportedBackupReason(paths.BackupReason))
        {
            return "当前备份批次不属于已接入的配置恢复范围。";
        }

        if (!IsReasonSourceCompatible(paths.BackupReason, paths.SourcePath))
        {
            return "备份类别与恢复目标不匹配。";
        }

        return null;
    }

    private bool IsReasonSourceCompatible(string backupReason, string sourcePath)
    {
        if (IsAdminSecurityConfigBackupReason(backupReason))
        {
            return IsAdminAppSettingsPath(sourcePath);
        }

        if (backupReason.Equals("runtime-database-connection-save", StringComparison.OrdinalIgnoreCase))
        {
            return IsDatabaseRuntimeConfigPath(sourcePath);
        }

        if (IsManagedEnvirRestoreBackupReason(backupReason))
        {
            return IsManagedEnvirTextRestorePath(sourcePath);
        }

        if (backupReason.Equals("runtime-config-manual", StringComparison.OrdinalIgnoreCase)
            || backupReason.Equals("runtime-config-save", StringComparison.OrdinalIgnoreCase))
        {
            return IsRuntimeConfigRestorePath(sourcePath);
        }

        if (backupReason.Equals("envir-config-manual", StringComparison.OrdinalIgnoreCase))
        {
            return IsPathUnderRoot(options.BuildRoot, sourcePath);
        }

        if (backupReason.Equals("robot-module-save", StringComparison.OrdinalIgnoreCase)
            || backupReason.Equals("robot-config-manual", StringComparison.OrdinalIgnoreCase))
        {
            return IsPathUnderRoot(options.BuildRoot, sourcePath);
        }

        return false;
    }

    private static bool IsSupportedBackupReason(string backupReason)
    {
        return backupReason.Equals("robot-module-save", StringComparison.OrdinalIgnoreCase)
            || backupReason.Equals("robot-config-manual", StringComparison.OrdinalIgnoreCase)
            || IsAdminSecurityConfigBackupReason(backupReason)
            || backupReason.Equals("runtime-config-manual", StringComparison.OrdinalIgnoreCase)
            || backupReason.Equals("runtime-config-save", StringComparison.OrdinalIgnoreCase)
            || backupReason.Equals("runtime-database-connection-save", StringComparison.OrdinalIgnoreCase)
            || backupReason.Equals("envir-text-save", StringComparison.OrdinalIgnoreCase)
            || backupReason.Equals("envir-resource-delete", StringComparison.OrdinalIgnoreCase)
            || backupReason.Equals("envir-resource-import-overwrite", StringComparison.OrdinalIgnoreCase)
            || backupReason.Equals("envir-config-manual", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsForbiddenSourcePath(string sourcePath)
    {
        var normalized = sourcePath.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
        return normalized.Contains(
            Path.DirectorySeparatorChar + "00LyoCrystalServer本目录禁止修改" + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase);
    }

    private string GetBackupReason(string backupPath)
    {
        var relative = Path.GetRelativePath(options.BackupRoot, backupPath);
        var parts = relative.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries);
        var batchName = parts.Length > 0 ? parts[0] : string.Empty;
        var dashIndex = batchName.IndexOf('-', StringComparison.Ordinal);
        return dashIndex >= 0 && dashIndex + 1 < batchName.Length ? batchName[(dashIndex + 1)..] : batchName;
    }

    private string ClassifyModule(string sourcePath, string backupReason)
    {
        if (IsAdminSecurityConfigBackupReason(backupReason))
        {
            return "安全配置";
        }

        if (backupReason.Equals("robot-module-save", StringComparison.OrdinalIgnoreCase)
            || backupReason.Equals("robot-config-manual", StringComparison.OrdinalIgnoreCase))
        {
            return "假人配置";
        }

        if (backupReason.Equals("runtime-database-connection-save", StringComparison.OrdinalIgnoreCase))
        {
            return "数据库连接运行配置";
        }

        if (backupReason.Equals("runtime-config-manual", StringComparison.OrdinalIgnoreCase)
            || backupReason.Equals("runtime-config-save", StringComparison.OrdinalIgnoreCase))
        {
            return "服务端运行配置";
        }

        if (backupReason.Equals("envir-config-manual", StringComparison.OrdinalIgnoreCase))
        {
            return "Envir 基础配置";
        }

        if (backupReason.Equals("envir-text-save", StringComparison.OrdinalIgnoreCase))
        {
            return IsManagedEnvirCSharpScriptPath(sourcePath) ? "Envir C# 运行脚本" : "Envir 文本配置";
        }

        if (backupReason.Equals("envir-resource-delete", StringComparison.OrdinalIgnoreCase))
        {
            return IsManagedEnvirCSharpScriptPath(sourcePath) ? "Envir C# 运行脚本删除恢复" : "Envir 删除资源恢复";
        }

        if (backupReason.Equals("envir-resource-import-overwrite", StringComparison.OrdinalIgnoreCase))
        {
            return IsManagedEnvirCSharpScriptPath(sourcePath) ? "Envir C# 运行脚本覆盖回滚" : "Envir 导入覆盖回滚";
        }

        if (IsPathUnderRoot(options.BuildRoot, sourcePath))
        {
            var relative = Path.GetRelativePath(options.BuildRoot, sourcePath);
            if (relative.StartsWith(Path.Combine("Mir200", "Envir"), StringComparison.OrdinalIgnoreCase))
            {
                return "Envir 基础配置";
            }

            return "服务端运行配置";
        }

        if (sourcePath.Contains(Path.DirectorySeparatorChar + "RobotIni" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            || sourcePath.EndsWith(Path.Combine("Envir", "Robot.txt"), StringComparison.OrdinalIgnoreCase)
            || sourcePath.EndsWith(Path.Combine("Envir", "AutoLogin.txt"), StringComparison.OrdinalIgnoreCase)
            || sourcePath.EndsWith(Path.Combine("Envir", "BotNoAttackList.txt"), StringComparison.OrdinalIgnoreCase))
        {
            return "假人配置";
        }

        return "配置文件";
    }

    private static string BuildImpact(RestorePaths paths)
    {
        return paths.ModuleName switch
        {
            "安全配置" => "会覆盖后台 appsettings.json 中的敏感配置，可能影响后台管理密钥、AI Key、GameSvr 管理 Token 或部署期引导账号；恢复前会再次备份当前文件，恢复后需要重启 AdminWeb 才会让运行中后台服务使用恢复值。",
            "假人配置" => "会覆盖对应假人配置文件，影响假人上线、行为策略或限制名单；需要随后按业务需要重载假人配置。",
            "数据库连接运行配置" => "会覆盖数据库 Provider 和连接串等敏感运行配置；恢复前会再次备份当前文件，恢复后需要校验数据库连接可用性，并重启或重载对应服务。",
            "服务端运行配置" => "会覆盖服务端运行配置文件，通常需要对应服务重启或重载后才会完全生效。",
            "Envir 基础配置" => "会覆盖地图、刷怪、NPC 或出生点等基础配置，可能影响后续刷怪、NPC 和地图进入规则。",
            "Envir 文本配置" => "会覆盖受管 Envir 文本配置文件；恢复前会再次备份当前文件，恢复后需要按配置类型评估是否重载或发布。",
            "Envir C# 运行脚本" => "会覆盖受管 C# 运行脚本；恢复前会再次备份当前文件，恢复后需要重新调试验证并执行脚本热更发布才会影响运行态。",
            "Envir 删除资源恢复" => "会把删除前备份恢复到原 Envir 路径；若目标路径已被重新创建会覆盖当前内容，恢复前会再次备份当前文件。",
            "Envir C# 运行脚本删除恢复" => "会把删除前的受管 C# 运行脚本恢复到原路径；若目标路径已被重新创建会覆盖当前内容，恢复后需要重新调试验证并执行脚本热更发布。",
            "Envir 导入覆盖回滚" => "会把批量导入覆盖前的 Envir 受管资源恢复到目标路径；恢复前会再次备份当前文件，恢复后需要按配置类型评估是否重载或发布。",
            "Envir C# 运行脚本覆盖回滚" => "会把批量导入覆盖前的受管 C# 运行脚本恢复到目标路径；恢复前会再次备份当前文件，恢复后需要重新调试验证并执行脚本热更发布。",
            _ => "会覆盖目标配置文件，请先确认该文件所属模块和当前业务影响。"
        };
    }

    private static bool IsDatabaseConnectionModule(string moduleName)
    {
        return moduleName.Equals("数据库连接运行配置", StringComparison.OrdinalIgnoreCase);
    }

    private bool IsDatabaseRuntimeConfigPath(string sourcePath)
    {
        if (!IsPathUnderRoot(options.BuildRoot, sourcePath))
        {
            return false;
        }

        var relative = Path.GetRelativePath(options.BuildRoot, sourcePath);
        return relative.Equals(Path.Combine("Mir200", "Server.conf"), StringComparison.OrdinalIgnoreCase)
            || relative.Equals(Path.Combine("DBServer", "dbsvr.conf"), StringComparison.OrdinalIgnoreCase)
            || relative.Equals(Path.Combine("LoginSrv", "Logsrv.conf"), StringComparison.OrdinalIgnoreCase);
    }

    private bool IsRuntimeConfigRestorePath(string sourcePath)
    {
        if (!IsPathUnderRoot(options.BuildRoot, sourcePath))
        {
            return false;
        }

        var relative = Path.GetRelativePath(options.BuildRoot, sourcePath);
        return RuntimeConfigRestoreRelativePaths.Any(path => relative.Equals(path, StringComparison.OrdinalIgnoreCase));
    }

    private bool IsRuntimeJsonConfigRestorePath(string sourcePath)
    {
        if (!IsPathUnderRoot(options.BuildRoot, sourcePath))
        {
            return false;
        }

        var relative = Path.GetRelativePath(options.BuildRoot, sourcePath);
        return RuntimeJsonConfigRestoreRelativePaths.Any(path => relative.Equals(path, StringComparison.OrdinalIgnoreCase));
    }

    private bool IsAdminAppSettingsPath(string sourcePath)
    {
        if (!IsPathUnderRoot(options.BuildRoot, sourcePath))
        {
            return false;
        }

        var relative = Path.GetRelativePath(options.BuildRoot, sourcePath);
        return relative.Equals(Path.Combine("AdminWeb", "appsettings.json"), StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsAdminSecurityConfigBackupReason(string backupReason)
    {
        return backupReason.Equals("reset-management-key", StringComparison.OrdinalIgnoreCase)
            || backupReason.Equals("admin-security-config-manual", StringComparison.OrdinalIgnoreCase)
            || backupReason.StartsWith("admin-secret-save-", StringComparison.OrdinalIgnoreCase);
    }

    private bool IsAllowedRestoreTarget(RestorePaths paths)
    {
        var extension = Path.GetExtension(paths.SourcePath);
        if (IsAdminSecurityConfigBackupReason(paths.BackupReason))
        {
            return extension.Equals(".json", StringComparison.OrdinalIgnoreCase)
                && IsAdminAppSettingsPath(paths.SourcePath);
        }

        if (extension.Equals(".json", StringComparison.OrdinalIgnoreCase)
            && paths.BackupReason.Equals("runtime-config-manual", StringComparison.OrdinalIgnoreCase))
        {
            return IsRuntimeJsonConfigRestorePath(paths.SourcePath);
        }

        if (AllowedConfigExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            return true;
        }

        return IsManagedEnvirRestoreBackupReason(paths.BackupReason)
            && IsManagedEnvirTextRestorePath(paths.SourcePath);
    }

    private static bool IsManagedEnvirRestoreBackupReason(string backupReason)
    {
        return backupReason.Equals("envir-text-save", StringComparison.OrdinalIgnoreCase)
            || backupReason.Equals("envir-resource-delete", StringComparison.OrdinalIgnoreCase)
            || backupReason.Equals("envir-resource-import-overwrite", StringComparison.OrdinalIgnoreCase);
    }

    private bool IsManagedEnvirTextRestorePath(string sourcePath)
    {
        if (!TryGetEnvirPathParts(sourcePath, out var envirParts))
        {
            return false;
        }

        var topDirectory = envirParts.Length > 1 ? envirParts[0] : string.Empty;
        if (IsReadOnlyEnvirTopDirectory(topDirectory))
        {
            return false;
        }

        var extension = Path.GetExtension(sourcePath);
        if (!EnvirTextSaveExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        return !extension.Equals(".cs", StringComparison.OrdinalIgnoreCase)
            || topDirectory.Equals("CSharpScripts", StringComparison.OrdinalIgnoreCase);
    }

    private bool IsManagedEnvirCSharpScriptPath(string sourcePath)
    {
        if (!TryGetEnvirPathParts(sourcePath, out var envirParts))
        {
            return false;
        }

        var topDirectory = envirParts.Length > 1 ? envirParts[0] : string.Empty;
        return topDirectory.Equals("CSharpScripts", StringComparison.OrdinalIgnoreCase)
            && Path.GetExtension(sourcePath).Equals(".cs", StringComparison.OrdinalIgnoreCase);
    }

    private bool TryGetEnvirPathParts(string sourcePath, out string[] envirParts)
    {
        envirParts = Array.Empty<string>();
        if (!IsPathUnderRoot(options.BuildRoot, sourcePath))
        {
            return false;
        }

        var relative = Path.GetRelativePath(options.BuildRoot, sourcePath);
        var parts = relative.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 3
            || !parts[0].Equals("Mir200", StringComparison.OrdinalIgnoreCase)
            || !parts[1].Equals("Envir", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        envirParts = parts[2..];
        return envirParts.Length > 0;
    }

    private static bool IsReadOnlyEnvirTopDirectory(string topDirectory)
    {
        return topDirectory.Equals("_LegacyTxtBackup", StringComparison.OrdinalIgnoreCase)
            || topDirectory.Equals("CSharpRuntimeState", StringComparison.OrdinalIgnoreCase)
            || topDirectory.Equals("PendingSaveJournal", StringComparison.OrdinalIgnoreCase)
            || topDirectory.Equals("PendingSellOffSnapshotJournal", StringComparison.OrdinalIgnoreCase)
            || topDirectory.Equals("UserData", StringComparison.OrdinalIgnoreCase);
    }

    private static string BuildDiffSummary(bool sourceExists, FileMetadata current, FileMetadata backup)
    {
        if (!sourceExists)
        {
            return $"当前文件不存在，将从备份恢复 {backup.LineCount} 行、{FormatSize(backup.SizeBytes)}。";
        }

        if (string.Equals(current.Sha256, backup.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            return "当前文件与备份内容一致，恢复不会改变文件内容。";
        }

        return "当前文件与备份不一致：当前 "
            + current.LineCount.ToString(CultureInfo.InvariantCulture)
            + " 行/"
            + FormatSize(current.SizeBytes)
            + "，备份 "
            + backup.LineCount.ToString(CultureInfo.InvariantCulture)
            + " 行/"
            + FormatSize(backup.SizeBytes)
            + "。";
    }

    private static async ValueTask<FileMetadata> ReadMetadataAsync(string path, CancellationToken cancellationToken)
    {
        var info = new FileInfo(path);
        var sha256 = await ComputeSha256Async(path, cancellationToken).ConfigureAwait(false);
        var lineCount = await CountLinesAsync(path, cancellationToken).ConfigureAwait(false);
        return new FileMetadata(info.Length, sha256, lineCount);
    }

    private static async ValueTask<string> ComputeSha256Async(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static async ValueTask<int> CountLinesAsync(string path, CancellationToken cancellationToken)
    {
        var count = 0;
        await using var stream = File.OpenRead(path);
        using var reader = new StreamReader(stream);
        while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is not null)
        {
            count++;
        }

        return count;
    }

    private static bool IsPathUnderRoot(string rootPath, string targetPath)
    {
        var fullRoot = Path.GetFullPath(rootPath);
        var fullTarget = Path.GetFullPath(targetPath);
        var normalizedRoot = fullRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        return fullTarget.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase)
            || string.Equals(fullTarget, fullRoot, StringComparison.OrdinalIgnoreCase);
    }

    private static string FormatSize(long sizeBytes)
    {
        if (sizeBytes >= 1024 * 1024)
        {
            return (sizeBytes / 1024d / 1024d).ToString("0.##", CultureInfo.InvariantCulture) + " MB";
        }

        if (sizeBytes >= 1024)
        {
            return (sizeBytes / 1024d).ToString("0.##", CultureInfo.InvariantCulture) + " KB";
        }

        return sizeBytes.ToString(CultureInfo.InvariantCulture) + " B";
    }

    private sealed record RestorePaths(string BackupPath, string SourcePath, string BackupReason, string ModuleName);

    private sealed record FileMetadata(long SizeBytes, string Sha256, int LineCount)
    {
        public static FileMetadata Empty { get; } = new(0, string.Empty, 0);
    }
}
