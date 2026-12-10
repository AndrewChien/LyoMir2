using System.Text.Json;
using AdminContracts;

namespace AdminCore;

public sealed class AdminConfigBackupService : IAdminConfigBackupService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly (string Name, string RelativePath)[] RuntimeConfigFiles =
    {
        ("GameSvr Server.conf", Path.Combine("Mir200", "Server.conf")),
        ("GameSvr Server1.conf", Path.Combine("Mir200", "Server1.conf")),
        ("GameSvr Command.conf", Path.Combine("Mir200", "Command.conf")),
        ("GameSvr Exps.conf", Path.Combine("Mir200", "Exps.conf")),
        ("GameSvr Global.conf", Path.Combine("Mir200", "Global.conf")),
        ("GameSvr QuestParams.ini", Path.Combine("Mir200", "QuestParams.ini")),
        ("GameSvr String.conf", Path.Combine("Mir200", "String.conf")),
        ("DBSvr dbsvr.conf", Path.Combine("DBServer", "dbsvr.conf")),
        ("LoginSvr Logsrv.conf", Path.Combine("LoginSrv", "Logsrv.conf")),
        ("LoginSvr config.conf", Path.Combine("LoginSrv", "config.conf")),
        ("LoginSvr LogSrv.ini", Path.Combine("LoginSrv", "LogSrv.ini")),
        ("GameGate config.conf", Path.Combine("RunGate", "config.conf")),
        ("LoginGate config.conf", Path.Combine("LoginGate", "config.conf")),
        ("SelGate config.conf", Path.Combine("SelGate", "config.conf")),
        ("SelGate Config.ini", Path.Combine("SelGate", "Config.ini")),
        ("CloudGate config.conf", Path.Combine("CloudGate", "config.conf")),
        ("MiniResSrv Config.json", Path.Combine("MiniResSrv", "Config.json"))
    };
    private static readonly (string Name, string RelativePath)[] EnvirConfigFiles =
    {
        ("地图配置", Path.Combine("Mir200", "Envir", "MapInfo.txt")),
        ("小地图配置", Path.Combine("Mir200", "Envir", "MiniMap.txt")),
        ("刷怪配置", Path.Combine("Mir200", "Envir", "MonGen.txt")),
        ("NPC 索引", Path.Combine("Mir200", "Envir", "Npcs.txt")),
        ("出生点配置", Path.Combine("Mir200", "Envir", "StartPoint.txt")),
        ("守卫配置", Path.Combine("Mir200", "Envir", "GuardList.txt")),
        ("免清怪名单", Path.Combine("Mir200", "Envir", "NoClearMonList.txt")),
        ("怪物攻击触发名单", Path.Combine("Mir200", "Envir", "MonAttackTrigger.txt")),
        ("怪物特殊能力", Path.Combine("Mir200", "Envir", "MonSpAbilList.txt")),
        ("商人配置", Path.Combine("Mir200", "Envir", "Merchant.txt"))
    };

    private readonly AdminProjectOptions options;
    private readonly IAdminRobotModuleService robotModuleService;
    private readonly IAdminBackupService backupService;
    private readonly IAdminAuditSink auditSink;

    public AdminConfigBackupService(
        AdminProjectOptions options,
        IAdminRobotModuleService robotModuleService,
        IAdminBackupService backupService,
        IAdminAuditSink auditSink)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.robotModuleService = robotModuleService ?? throw new ArgumentNullException(nameof(robotModuleService));
        this.backupService = backupService ?? throw new ArgumentNullException(nameof(backupService));
        this.auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
    }

    public async ValueTask<AdminConfigBackupResultDto> BackupRobotConfigsAsync(
        string actor,
        string? clientIp,
        CancellationToken cancellationToken = default)
    {
        var overview = await robotModuleService.GetOverviewAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        var candidates = overview.ManagedConfigFiles
            .Concat(overview.RobotIniFiles)
            .Where(file => file.Exists && !string.IsNullOrWhiteSpace(file.FullPath))
            .GroupBy(file => file.FullPath, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToArray();

        var backups = new List<AdminBackupRecordDto>(candidates.Length);
        foreach (var file in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            backups.Add(await backupService.BackupFileAsync(file.FullPath, "robot-config-manual", cancellationToken).ConfigureAwait(false));
        }

        var result = new AdminConfigBackupResultDto
        {
            CreatedAtUtc = DateTimeOffset.UtcNow,
            ModuleName = "假人配置",
            RequestedFileCount = overview.ManagedConfigFiles.Count + overview.RobotIniFiles.Count,
            BackedUpFileCount = backups.Count,
            SkippedFileCount = Math.Max(0, overview.ManagedConfigFiles.Count + overview.RobotIniFiles.Count - backups.Count),
            Files = backups
        };

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.CreatedAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "BackupRobotConfigurationFiles",
            Target = "Robots:Configuration",
            Result = "Success",
            Detail = $"已备份假人配置文件 {result.BackedUpFileCount} 个，跳过 {result.SkippedFileCount} 个。",
            AfterSnapshot = JsonSerializer.Serialize(result, JsonOptions)
        }, cancellationToken).ConfigureAwait(false);

        return result;
    }

    public async ValueTask<AdminConfigBackupResultDto> BackupRuntimeConfigsAsync(
        string actor,
        string? clientIp,
        CancellationToken cancellationToken = default)
    {
        var existingFiles = RuntimeConfigFiles
            .Select(item => Path.Combine(options.BuildRoot, item.RelativePath))
            .Where(File.Exists)
            .ToArray();

        var backups = new List<AdminBackupRecordDto>(existingFiles.Length);
        foreach (var path in existingFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            backups.Add(await backupService.BackupFileAsync(path, "runtime-config-manual", cancellationToken).ConfigureAwait(false));
        }

        var result = new AdminConfigBackupResultDto
        {
            CreatedAtUtc = DateTimeOffset.UtcNow,
            ModuleName = "服务端运行配置",
            RequestedFileCount = RuntimeConfigFiles.Length,
            BackedUpFileCount = backups.Count,
            SkippedFileCount = Math.Max(0, RuntimeConfigFiles.Length - backups.Count),
            Files = backups
        };

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.CreatedAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "BackupRuntimeConfigurationFiles",
            Target = "Runtime:Configuration",
            Result = "Success",
            Detail = $"已备份服务端运行配置文件 {result.BackedUpFileCount} 个，跳过 {result.SkippedFileCount} 个。",
            AfterSnapshot = JsonSerializer.Serialize(result, JsonOptions)
        }, cancellationToken).ConfigureAwait(false);

        return result;
    }

    public async ValueTask<AdminConfigBackupResultDto> BackupAdminSecurityConfigAsync(
        string actor,
        string? clientIp,
        CancellationToken cancellationToken = default)
    {
        var appSettingsPath = Path.Combine(options.BuildRoot, "AdminWeb", "appsettings.json");
        var backups = new List<AdminBackupRecordDto>(1);
        if (File.Exists(appSettingsPath))
        {
            backups.Add(await backupService.BackupFileAsync(
                appSettingsPath,
                "admin-security-config-manual",
                cancellationToken).ConfigureAwait(false));
        }

        var result = new AdminConfigBackupResultDto
        {
            CreatedAtUtc = DateTimeOffset.UtcNow,
            ModuleName = "安全配置",
            RequestedFileCount = 1,
            BackedUpFileCount = backups.Count,
            SkippedFileCount = backups.Count == 0 ? 1 : 0,
            Files = backups
        };

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.CreatedAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "BackupAdminSecurityConfigurationFile",
            Target = "AdminWeb:appsettings.json",
            Result = backups.Count == 0 ? "Skipped" : "Success",
            Detail = backups.Count == 0
                ? "未找到后台安全配置文件，未生成备份。"
                : "已备份后台安全配置 appsettings.json；记录不记录配置内容。",
            AfterSnapshot = JsonSerializer.Serialize(result, JsonOptions)
        }, cancellationToken).ConfigureAwait(false);

        return result;
    }

    public async ValueTask<AdminConfigBackupResultDto> BackupEnvirConfigsAsync(
        string actor,
        string? clientIp,
        CancellationToken cancellationToken = default)
    {
        var existingFiles = EnvirConfigFiles
            .Select(item => Path.Combine(options.BuildRoot, item.RelativePath))
            .Where(File.Exists)
            .ToArray();

        var backups = new List<AdminBackupRecordDto>(existingFiles.Length);
        foreach (var path in existingFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            backups.Add(await backupService.BackupFileAsync(path, "envir-config-manual", cancellationToken).ConfigureAwait(false));
        }

        var result = new AdminConfigBackupResultDto
        {
            CreatedAtUtc = DateTimeOffset.UtcNow,
            ModuleName = "Envir 基础配置",
            RequestedFileCount = EnvirConfigFiles.Length,
            BackedUpFileCount = backups.Count,
            SkippedFileCount = Math.Max(0, EnvirConfigFiles.Length - backups.Count),
            Files = backups
        };

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.CreatedAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "BackupEnvirConfigurationFiles",
            Target = "Envir:Configuration",
            Result = "Success",
            Detail = $"已备份 Envir 基础配置文件 {result.BackedUpFileCount} 个，跳过 {result.SkippedFileCount} 个。",
            AfterSnapshot = JsonSerializer.Serialize(result, JsonOptions)
        }, cancellationToken).ConfigureAwait(false);

        return result;
    }
}
