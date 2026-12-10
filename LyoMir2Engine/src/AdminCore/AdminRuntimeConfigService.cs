using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AdminContracts;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using SystemModule.Common;

namespace AdminCore;

public sealed class AdminRuntimeConfigService : IAdminRuntimeConfigService
{
    private const int MaxUpdateItemCount = 300;
    private const int MaxEditableValueLength = 1000;
    private const int MaxConnectionStringLength = 2000;
    private const int MySqlPreviewConnectionTimeoutSeconds = 5;
    private const string DatabaseSectionName = "DataBase";
    private static readonly Encoding ConfigEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly string[] DatabaseEditableModuleKeys = ["gamesvr", "dbsvr", "loginsvr"];
    private static readonly string[] MySqlConnectionKeys = ["ConnctionString", "ConnectionString"];
    private static readonly string[] SqliteConnectionKeys = ["SqliteConnctionString", "SqliteConnectionString"];
    private const string GameSvrDefaultSource = "GameSvrConfig 程序默认值";
    private const string DatabaseDefaultSource = "DatabaseConfig 程序默认值";
    private const string LoginGateDefaultSource = "LoginGate GateConfig 程序默认值";
    private const string SelGateDefaultSource = "SelGate GateConfig 程序默认值";
    private const string RuntimeTemplateDefaultSource = "运行配置模板基线";
    private const string MissingDefaultSource = "未建立默认值基线";
    private static readonly IReadOnlyDictionary<string, RuntimeConfigDefault> RuntimeDefaults = new Dictionary<string, RuntimeConfigDefault>(StringComparer.OrdinalIgnoreCase)
    {
        [BuildDefaultKey("gamesvr", "DataBase", "DbType")] = new(DatabaseConfig.DefaultProviderName, DatabaseDefaultSource),
        [BuildDefaultKey("gamesvr", "DataBase", "ConnctionString")] = new(DatabaseConfig.DefaultMySqlConnectionString, DatabaseDefaultSource),
        [BuildDefaultKey("gamesvr", "DataBase", "ConnectionString")] = new(DatabaseConfig.DefaultMySqlConnectionString, DatabaseDefaultSource),
        [BuildDefaultKey("gamesvr", "DataBase", "SqliteConnctionString")] = new(DatabaseConfig.DefaultSqliteConnectionString, DatabaseDefaultSource),
        [BuildDefaultKey("gamesvr", "DataBase", "SqliteConnectionString")] = new(DatabaseConfig.DefaultSqliteConnectionString, DatabaseDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "ServerIndex")] = new("0", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "ServerName")] = new("SKY引擎", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "ServerNumber")] = new("0", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "VentureServer")] = new("FALSE", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "TestServer")] = new("TRUE", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "TestLevel")] = new("1", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "TestGold")] = new("0", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "TestServerUserLimit")] = new("1000", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "ServiceMode")] = new("FALSE", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "NonPKServer")] = new("FALSE", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "GateAddr")] = new("127.0.0.1", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "GatePort")] = new("5000", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "DBAddr")] = new("127.0.0.1", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "DBPort")] = new("6000", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "IDSAddr")] = new("127.0.0.1", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "IDSPort")] = new("5600", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "MsgSrvAddr")] = new("127.0.0.1", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "MsgSrvPort")] = new("4900", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "LogServerAddr")] = new("127.0.0.1", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "LogServerPort")] = new("10000", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "ViewHackMessage")] = new("FALSE", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "ViewAdmissionFailure")] = new("FALSE", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "DiscountForNightTime")] = new("FALSE", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "HalfFeeStart")] = new("2", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "HalfFeeEnd")] = new("10", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "SendBlock")] = new("1024", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "CheckBlock")] = new("4069", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "AvailableBlock")] = new("8000", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "GateLoad")] = new("0", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "UserFull")] = new("1000", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Server", "ZenFastStep")] = new("300", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Share", "BaseDir")] = new(".\\Share\\", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Share", "GuildDir")] = new(".\\GuildBase\\Guilds\\", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Share", "GuildFile")] = new(".\\GuildBase\\GuildList.txt", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Share", "VentureDir")] = new(".\\ShareV\\", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Share", "ConLogDir")] = new(".\\ConLog\\", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Share", "CastleDir")] = new(".\\Envir\\Castle\\", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Share", "CastleFile")] = new(".\\Envir\\Castle\\List.txt", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Share", "EnvirDir")] = new(".\\Envir\\", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Share", "MapDir")] = new(".\\Map\\", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Share", "NoticeDir")] = new(".\\Notice\\", GameSvrDefaultSource),
        [BuildDefaultKey("gamesvr", "Share", "LogDir")] = new(".\\Log\\", GameSvrDefaultSource),

        [BuildDefaultKey("dbsvr", "DataBase", "DbType")] = new(DatabaseConfig.DefaultProviderName, DatabaseDefaultSource),
        [BuildDefaultKey("dbsvr", "DataBase", "ConnctionString")] = new(DatabaseConfig.DefaultMySqlConnectionString, DatabaseDefaultSource),
        [BuildDefaultKey("dbsvr", "DataBase", "ConnectionString")] = new(DatabaseConfig.DefaultMySqlConnectionString, DatabaseDefaultSource),
        [BuildDefaultKey("dbsvr", "DataBase", "SqliteConnctionString")] = new(DatabaseConfig.DefaultSqliteConnectionString, DatabaseDefaultSource),
        [BuildDefaultKey("dbsvr", "DataBase", "SqliteConnectionString")] = new(DatabaseConfig.DefaultSqliteConnectionString, DatabaseDefaultSource),
        [BuildDefaultKey("dbsvr", "Setup", "ServerName")] = new("热血传奇", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("dbsvr", "Setup", "ServerAddr")] = new("127.0.0.1", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("dbsvr", "Setup", "ServerPort")] = new("6000", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("dbsvr", "Setup", "GateAddr")] = new("127.0.0.1", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("dbsvr", "Setup", "GatePort")] = new("5100", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("dbsvr", "Backup", "BackupTime")] = new("7200000", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("dbsvr", "Backup", "AutoBackup")] = new("0", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("dbsvr", "Option", "CanCreateHuman")] = new("1", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("dbsvr", "Option", "FindDelHuman")] = new("1", RuntimeTemplateDefaultSource),

        [BuildDefaultKey("loginsvr", "DataBase", "DbType")] = new(DatabaseConfig.DefaultProviderName, DatabaseDefaultSource),
        [BuildDefaultKey("loginsvr", "DataBase", "ConnctionString")] = new(DatabaseConfig.DefaultMySqlConnectionString, DatabaseDefaultSource),
        [BuildDefaultKey("loginsvr", "DataBase", "ConnectionString")] = new(DatabaseConfig.DefaultMySqlConnectionString, DatabaseDefaultSource),
        [BuildDefaultKey("loginsvr", "DataBase", "SqliteConnctionString")] = new(DatabaseConfig.DefaultSqliteConnectionString, DatabaseDefaultSource),
        [BuildDefaultKey("loginsvr", "DataBase", "SqliteConnectionString")] = new(DatabaseConfig.DefaultSqliteConnectionString, DatabaseDefaultSource),
        [BuildDefaultKey("loginsvr", "Server", "ReadyServers")] = new("0", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("loginsvr", "Server", "EnableMakingID")] = new("1", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("loginsvr", "Server", "EnableTrial")] = new("FALSE", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("loginsvr", "Server", "TestServer")] = new("1", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("loginsvr", "Server", "GateAddr")] = new("127.0.0.1", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("loginsvr", "Server", "GatePort")] = new("5500", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("loginsvr", "Server", "ServerAddr")] = new("127.0.0.1", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("loginsvr", "Server", "ServerPort")] = new("5600", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("loginsvr", "Server", "DynamicIPMode")] = new("0", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("loginsvr", "Server", "EnableGetbackPassword")] = new("1", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("loginsvr", "Server", "AutoClear")] = new("0", RuntimeTemplateDefaultSource),

        [BuildDefaultKey("gamegate", "GameGate", "Count")] = new("3", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Integer", "MaxUser")] = new("500", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Integer", "ShowLogLevel")] = new("3", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Integer", "ShowDebugLog")] = new("1", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Integer", "MaxConnectOfIP")] = new("50", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Integer", "MaxClientCount")] = new("50", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Integer", "ClientTimeOutTime")] = new("15000", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Integer", "ChatInterval")] = new("800", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Integer", "MoveInterval")] = new("366", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Integer", "AttackInterval")] = new("500", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Strings", "Title")] = new("游戏网关", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Switch", "CheckNullSession")] = new("1", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Switch", "OverSpeedSendBack")] = new("0", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Switch", "DefenceCCPacket")] = new("0", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Switch", "KickOverSpeed")] = new("0", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Switch", "KickOverPacketSize")] = new("1", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Switch", "ChatFilter")] = new("1", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Switch", "OpenClientSpeedRate")] = new("1", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Method", "OverSpeedPunishMethod")] = new("3", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Method", "BlockIPMethod")] = new("0", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Method", "ChatFilterMethod")] = new("0", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("gamegate", "Float", "PunishIntervalRate")] = new("1", RuntimeTemplateDefaultSource),

        [BuildDefaultKey("logingate", "LoginGate", "Count")] = new("1", LoginGateDefaultSource),
        [BuildDefaultKey("logingate", "LoginGate", "ShowLogLevel")] = new("5", LoginGateDefaultSource),
        [BuildDefaultKey("logingate", "LoginGate", "ShowDebugLog")] = new("FALSE", LoginGateDefaultSource),
        [BuildDefaultKey("logingate", "LoginGate", "KeepConnectTimeOut")] = new("60000", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("logingate", "LoginGate", "MaxConnOfIPaddr")] = new("20", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("logingate", "LoginGate", "BlockMethod")] = new("0", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("logingate", "LoginGate", "ServerAddr0")] = new("127.0.0.1", LoginGateDefaultSource),
        [BuildDefaultKey("logingate", "LoginGate", "ServerPort0")] = new("5500", LoginGateDefaultSource),
        [BuildDefaultKey("logingate", "LoginGate", "GatePort0")] = new("7000", LoginGateDefaultSource),

        [BuildDefaultKey("selgate", "SelGate", "Count")] = new("1", SelGateDefaultSource),
        [BuildDefaultKey("selgate", "SelGate", "ShowLogLevel")] = new("3", SelGateDefaultSource),
        [BuildDefaultKey("selgate", "SelGate", "ShowDebugLog")] = new("FALSE", SelGateDefaultSource),
        [BuildDefaultKey("selgate", "SelGate", "ServerAddr0")] = new("127.0.0.1", SelGateDefaultSource),
        [BuildDefaultKey("selgate", "SelGate", "ServerPort0")] = new("5100", SelGateDefaultSource),
        [BuildDefaultKey("selgate", "SelGate", "GatePort0")] = new("7100", SelGateDefaultSource),
        [BuildDefaultKey("selgate", "SelGate", "KeepConnectTimeOut")] = new("60000", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("selgate", "SelGate", "MaxConnOfIPaddr")] = new("20", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("selgate", "SelGate", "BlockMethod")] = new("0", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("selgate", "SelGate", "AttackLevel")] = new("49", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("selgate", "SelGate", "OpenAttack")] = new("0", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("selgate", "SelGate", "CCAttackLevel")] = new("10", RuntimeTemplateDefaultSource),
        [BuildDefaultKey("selgate", "SelGate", "MaxConnOfKick")] = new("100", RuntimeTemplateDefaultSource)
    };
    private static readonly ConfigModuleDefinition[] ModuleDefinitions =
    [
        new(
            "gamesvr",
            "游戏服务",
            Path.Combine("Mir200", "Server.conf"),
            "维护游戏主服务的运行模式、数据库类型、网关地址、人数容量和基础名称。",
            "保存后会影响游戏主服务的连接、容量、运行模式和资源目录；通常需要重启或重载对应服务后完全生效。"),
        new(
            "dbsvr",
            "角色数据库服务",
            Path.Combine("DBServer", "dbsvr.conf"),
            "维护角色数据库服务的连接、角色创建、清理策略、备份周期和目录配置。",
            "保存后会影响角色创建、清理、数据库备份和角色数据读写；建议在低峰期执行并确认已生成保存前备份。"),
        new(
            "loginsvr",
            "登录服务",
            Path.Combine("LoginSrv", "Logsrv.conf"),
            "维护登录服务、账号库、找回密码、自动清理和网关连接参数。",
            "保存后会影响账号登录、注册、找回密码和登录网关连接；通常需要重启或重载登录服务后完全生效。"),
        new(
            "gamegate",
            "游戏网关",
            Path.Combine("RunGate", "config.conf"),
            "维护游戏网关端口、连接数量、发包限制、聊天限制和反加速策略。",
            "保存后会影响玩家连接、移动攻击间隔、聊天限制和客户端异常处理；建议结合在线人数低峰操作。"),
        new(
            "logingate",
            "登录网关",
            Path.Combine("LoginGate", "config.conf"),
            "维护登录网关连接数、端口、封禁处理方式和连接超时。",
            "保存后会影响账号登录入口、IP 连接限制和登录网关转发；通常需要重启或重载登录网关后完全生效。"),
        new(
            "selgate",
            "选服网关",
            Path.Combine("SelGate", "config.conf"),
            "维护选服网关端口、连接限制、防攻击阈值和登录服务连接。",
            "保存后会影响选服入口、防攻击策略和登录服务连接；通常需要重启或重载选服网关后完全生效。")
    ];
    private static readonly IReadOnlyDictionary<string, string> SectionDisplayNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["DataBase"] = "数据库",
        ["Server"] = "服务连接",
        ["Setup"] = "基础设置",
        ["GameGate"] = "网关监听",
        ["LoginGate"] = "登录网关",
        ["SelGate"] = "选服网关",
        ["Share"] = "共享目录",
        ["Names"] = "名称显示",
        ["Integer"] = "数量与间隔",
        ["Strings"] = "提示文案",
        ["Switch"] = "功能开关",
        ["Method"] = "处理策略",
        ["Float"] = "比例参数",
        ["MagicInterval"] = "技能间隔",
        ["Backup"] = "备份策略",
        ["DBClear"] = "角色清理",
        ["DB"] = "数据目录",
        ["Option"] = "账号角色规则"
    };
    private static readonly IReadOnlyDictionary<string, string> KeyDisplayNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["DbType"] = "数据库类型",
        ["ConnctionString"] = "MySQL 连接串",
        ["ConnectionString"] = "数据库连接串",
        ["SqliteConnctionString"] = "SQLite 连接串",
        ["ServerName"] = "服务器名称",
        ["ServerAddr"] = "服务地址",
        ["ServerPort"] = "服务端口",
        ["ServerIndex"] = "服务器序号",
        ["ServerNumber"] = "服务器编号",
        ["TestServer"] = "测试服模式",
        ["TestLevel"] = "测试等级",
        ["TestGold"] = "测试金币",
        ["ServiceMode"] = "服务模式",
        ["NonPKServer"] = "非 PK 模式",
        ["DBAddr"] = "数据库服务地址",
        ["DBPort"] = "数据库服务端口",
        ["IDSAddr"] = "登录服务地址",
        ["IDSPort"] = "登录服务端口",
        ["MsgSrvAddr"] = "消息服务地址",
        ["MsgSrvPort"] = "消息服务端口",
        ["GateAddr"] = "网关地址",
        ["GatePort"] = "网关端口",
        ["Count"] = "监听数量",
        ["MaxUser"] = "最大用户数",
        ["MaxConnOfIPaddr"] = "单 IP 最大连接数",
        ["MaxConnectOfIP"] = "单 IP 最大连接数",
        ["MaxClientCount"] = "最大客户端数",
        ["ClientTimeOutTime"] = "客户端超时",
        ["ShowLogLevel"] = "日志级别",
        ["ShowDebugLog"] = "详细日志",
        ["Title"] = "窗口标题",
        ["ChatInterval"] = "聊天间隔",
        ["MoveInterval"] = "移动间隔",
        ["AttackInterval"] = "攻击间隔",
        ["SpellNextInterval"] = "技能间隔",
        ["AutoBackup"] = "自动备份",
        ["BackupTime"] = "备份间隔",
        ["CanCreateHuman"] = "允许创建角色",
        ["FindDelHuman"] = "允许查找已删角色",
        ["ReadyServers"] = "服务器列表",
        ["EnableMakingID"] = "允许注册账号",
        ["EnableTrial"] = "允许试玩",
        ["EnableGetbackPassword"] = "允许找回密码",
        ["DynamicIPMode"] = "动态地址模式",
        ["KeepConnectTimeOut"] = "连接超时",
        ["BlockMethod"] = "封禁处理方式",
        ["OpenAttack"] = "防攻击开关",
        ["AttackLevel"] = "防攻击等级",
        ["CCAttackLevel"] = "CC 防护等级"
    };

    private readonly AdminProjectOptions options;
    private readonly IAdminBackupService backupService;
    private readonly IAdminAuditSink auditSink;

    public AdminRuntimeConfigService(
        AdminProjectOptions options,
        IAdminBackupService backupService,
        IAdminAuditSink auditSink)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.backupService = backupService ?? throw new ArgumentNullException(nameof(backupService));
        this.auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
    }

    public async ValueTask<AdminRuntimeConfigOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        var modules = new List<AdminRuntimeConfigModuleDto>(ModuleDefinitions.Length);
        foreach (var definition in ModuleDefinitions)
        {
            cancellationToken.ThrowIfCancellationRequested();
            modules.Add(await BuildModuleDtoAsync(definition, maskSensitiveValues: true, cancellationToken).ConfigureAwait(false));
        }

        return new AdminRuntimeConfigOverviewDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Summary = new AdminRuntimeConfigSummaryDto
            {
                ModuleCount = modules.Count,
                ExistingModuleCount = modules.Count(module => module.Exists),
                MissingModuleCount = modules.Count(module => !module.Exists),
                SectionCount = modules.Sum(module => module.Sections.Count),
                ItemCount = modules.Sum(module => module.Sections.Sum(section => section.Items.Count)),
                EditableItemCount = modules.Sum(module => module.Sections.Sum(section => section.Items.Count(item => item.IsEditable))),
                SensitiveItemCount = modules.Sum(module => module.Sections.Sum(section => section.Items.Count(item => item.IsSensitive))),
                KnownDefaultItemCount = modules.Sum(module => module.Sections.Sum(section => section.Items.Count(item => item.HasKnownDefaultValue))),
                BusinessSwitchItemCount = modules.Sum(module => module.Sections.Sum(section => section.Items.Count(item => item.IsBusinessSwitch)))
            },
            Modules = modules
        };
    }

    public async ValueTask<AdminRuntimeConfigPreviewDto> PreviewAsync(
        AdminRuntimeConfigPreviewRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var (_, preview) = await BuildPreviewAsync(request, cancellationToken).ConfigureAwait(false);
        return preview;
    }

    public async ValueTask<AdminRuntimeDatabaseConnectionPreviewDto> PreviewDatabaseConnectionAsync(
        AdminRuntimeDatabaseConnectionPreviewRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var plan = await BuildDatabaseConnectionPlanAsync(request, cancellationToken).ConfigureAwait(false);
        return plan.Preview;
    }

    public async ValueTask<AdminRuntimeConfigSaveResultDto> SaveAsync(
        string actor,
        string? clientIp,
        AdminRuntimeConfigPreviewRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var (state, preview) = await BuildPreviewAsync(request, cancellationToken).ConfigureAwait(false);
        if (!preview.CanSave)
        {
            throw new InvalidOperationException(preview.BlockReason ?? "当前配置变更不能保存。");
        }

        var backup = await backupService.BackupFileAsync(state.Path, "runtime-config-save", cancellationToken).ConfigureAwait(false);
        var updatedLines = state.Lines.ToArray();
        var changes = preview.Changes.ToDictionary(
            change => BuildItemId(change.Section, change.Key),
            change => change,
            StringComparer.OrdinalIgnoreCase);

        foreach (var line in state.Items)
        {
            var itemId = BuildItemId(line.Section, line.Key);
            if (changes.TryGetValue(itemId, out var change))
            {
                updatedLines[line.LineIndex] = line.Prefix + change.AfterValue;
            }
        }

        await File.WriteAllLinesAsync(state.Path, updatedLines, ConfigEncoding, cancellationToken).ConfigureAwait(false);
        var afterSha256 = await ComputeSha256Async(state.Path, cancellationToken).ConfigureAwait(false);
        var result = new AdminRuntimeConfigSaveResultDto
        {
            SavedAtUtc = DateTimeOffset.UtcNow,
            ModuleKey = preview.ModuleKey,
            ModuleName = preview.ModuleName,
            ChangeCount = preview.ChangeCount,
            Impact = preview.Impact,
            PreSaveBackup = backup,
            BeforeSha256 = preview.CurrentSha256,
            AfterSha256 = afterSha256,
            Changes = preview.Changes
        };

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.SavedAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "SaveRuntimeConfiguration",
            Target = "RuntimeConfig:" + result.ModuleKey,
            Result = "Success",
            Detail = $"已保存 {result.ModuleName} 配置 {result.ChangeCount} 项，保存前备份已生成。",
            BeforeSnapshot = JsonSerializer.Serialize(preview, JsonOptions),
            AfterSnapshot = JsonSerializer.Serialize(result, JsonOptions),
            Diff = BuildDiffSummary(result.Changes)
        }, cancellationToken).ConfigureAwait(false);

        return result;
    }

    public async ValueTask<AdminRuntimeDatabaseConnectionSaveResultDto> SaveDatabaseConnectionAsync(
        string actor,
        string? clientIp,
        AdminRuntimeDatabaseConnectionPreviewRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var plan = await BuildDatabaseConnectionPlanAsync(request, cancellationToken).ConfigureAwait(false);
        if (!plan.Preview.CanSave)
        {
            throw new InvalidOperationException(plan.Preview.BlockReason ?? "当前数据库连接变更不能保存。");
        }

        var backup = await backupService.BackupFileAsync(plan.State.Path, "runtime-database-connection-save", cancellationToken).ConfigureAwait(false);
        var updatedLines = plan.State.Lines.ToArray();
        var changes = plan.WriteChanges.ToDictionary(
            change => BuildItemId(change.Section, change.Key),
            change => change,
            StringComparer.OrdinalIgnoreCase);

        foreach (var line in plan.State.Items)
        {
            var itemId = BuildItemId(line.Section, line.Key);
            if (changes.TryGetValue(itemId, out var change))
            {
                updatedLines[line.LineIndex] = line.Prefix + change.AfterValue;
            }
        }

        await File.WriteAllLinesAsync(plan.State.Path, updatedLines, ConfigEncoding, cancellationToken).ConfigureAwait(false);
        var afterSha256 = await ComputeSha256Async(plan.State.Path, cancellationToken).ConfigureAwait(false);
        var result = new AdminRuntimeDatabaseConnectionSaveResultDto
        {
            SavedAtUtc = DateTimeOffset.UtcNow,
            ModuleKey = plan.Preview.ModuleKey,
            ModuleName = plan.Preview.ModuleName,
            Provider = plan.Preview.Provider,
            ActiveConnectionSummary = plan.Preview.ActiveConnectionSummary,
            ValidationSummary = plan.Preview.ValidationSummary,
            ChangeCount = plan.Preview.ChangeCount,
            Impact = plan.Preview.Impact,
            PreSaveBackup = backup,
            BeforeSha256 = plan.Preview.CurrentSha256,
            AfterSha256 = afterSha256,
            Changes = plan.Preview.Changes
        };

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.SavedAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "SaveRuntimeDatabaseConnection",
            Target = "RuntimeConfig:" + result.ModuleKey + ":DatabaseConnection",
            Result = "Success",
            Detail = $"已保存 {result.ModuleName} 数据库连接配置 {result.ChangeCount} 项，保存前备份已生成，记录只记录脱敏摘要。",
            BeforeSnapshot = JsonSerializer.Serialize(plan.Preview, JsonOptions),
            AfterSnapshot = JsonSerializer.Serialize(result, JsonOptions),
            Diff = BuildDiffSummary(result.Changes)
        }, cancellationToken).ConfigureAwait(false);

        return result;
    }

    private async ValueTask<(RuntimeConfigState State, AdminRuntimeConfigPreviewDto Preview)> BuildPreviewAsync(
        AdminRuntimeConfigPreviewRequestDto request,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var definition = FindDefinition(request.ModuleKey);
        var state = await ReadStateAsync(definition, cancellationToken).ConfigureAwait(false);
        var requestedItems = NormalizeUpdateItems(request.Items);
        var expectedSha256 = (request.ExpectedSha256 ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(expectedSha256))
        {
            return BuildBlockedPreview(definition, state.Sha256, expectedSha256, requestedItems.Count, "缺少配置版本，请刷新页面后再预览。");
        }

        if (!string.Equals(expectedSha256, state.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            return BuildBlockedPreview(definition, state.Sha256, expectedSha256, requestedItems.Count, "配置文件已被其他操作修改，请刷新后重新确认。");
        }

        var itemLookup = state.Items.ToDictionary(
            item => BuildItemId(item.Section, item.Key),
            item => item,
            StringComparer.OrdinalIgnoreCase);
        var duplicateItemIds = FindDuplicateItemIds(state.Items);
        var errors = new List<string>();
        var changes = new List<AdminRuntimeConfigChangeDto>();

        foreach (var requestItem in requestedItems)
        {
            var itemId = BuildItemId(requestItem.Section, requestItem.Key);
            if (!itemLookup.TryGetValue(itemId, out var current))
            {
                errors.Add($"{requestItem.Section}/{requestItem.Key} 不存在。");
                continue;
            }

            if (duplicateItemIds.Contains(itemId))
            {
                errors.Add($"{current.Section}/{current.Key} 在同一分组内重复，暂不开放网页保存。");
                continue;
            }

            if (IsSensitiveItem(current.Key, current.Value))
            {
                errors.Add($"{current.Section}/{current.Key} 是敏感配置项，暂不在网页直接保存。");
                continue;
            }

            var valueKind = InferValueKind(current.Section, current.Key, current.Value);
            var validationError = ValidateValue(valueKind, requestItem.Value);
            if (!string.IsNullOrWhiteSpace(validationError))
            {
                errors.Add($"{current.Section}/{current.Key}：{validationError}");
                continue;
            }

            var normalizedValue = NormalizeValue(valueKind, current.Value, requestItem.Value);
            if (string.Equals(current.Value, normalizedValue, StringComparison.Ordinal))
            {
                continue;
            }

            changes.Add(new AdminRuntimeConfigChangeDto
            {
                Section = current.Section,
                Key = current.Key,
                DisplayName = GetKeyDisplayName(current.Key),
                BeforeValue = current.Value,
                AfterValue = normalizedValue,
                ValueKind = valueKind
            });
        }

        if (errors.Count > 0)
        {
            return BuildBlockedPreview(definition, state.Sha256, expectedSha256, requestedItems.Count, string.Join("；", errors));
        }

        if (changes.Count == 0)
        {
            return BuildBlockedPreview(definition, state.Sha256, expectedSha256, requestedItems.Count, "没有需要保存的配置变更。");
        }

        return (state, new AdminRuntimeConfigPreviewDto
        {
            PreviewedAtUtc = DateTimeOffset.UtcNow,
            ModuleKey = definition.ModuleKey,
            ModuleName = definition.DisplayName,
            ExpectedSha256 = expectedSha256,
            CurrentSha256 = state.Sha256,
            RequestedChangeCount = requestedItems.Count,
            ChangeCount = changes.Count,
            Impact = definition.Impact,
            CanSave = true,
            Changes = changes
        });
    }

    private static (RuntimeConfigState State, AdminRuntimeConfigPreviewDto Preview) BuildBlockedPreview(
        ConfigModuleDefinition definition,
        string currentSha256,
        string expectedSha256,
        int requestedChangeCount,
        string reason)
    {
        var state = new RuntimeConfigState(definition, string.Empty, Array.Empty<string>(), Array.Empty<ParsedConfigItem>(), currentSha256);
        return (state, new AdminRuntimeConfigPreviewDto
        {
            PreviewedAtUtc = DateTimeOffset.UtcNow,
            ModuleKey = definition.ModuleKey,
            ModuleName = definition.DisplayName,
            ExpectedSha256 = expectedSha256,
            CurrentSha256 = currentSha256,
            RequestedChangeCount = requestedChangeCount,
            ChangeCount = 0,
            Impact = definition.Impact,
            CanSave = false,
            BlockReason = reason
        });
    }

    private async ValueTask<DatabaseConnectionPlan> BuildDatabaseConnectionPlanAsync(
        AdminRuntimeDatabaseConnectionPreviewRequestDto request,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var definition = FindDefinition(request.ModuleKey);
        var state = await ReadStateAsync(definition, cancellationToken).ConfigureAwait(false);
        var expectedSha256 = (request.ExpectedSha256 ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(expectedSha256))
        {
            return BuildBlockedDatabaseConnectionPlan(definition, state, expectedSha256, "缺少配置版本，请刷新页面后再预览。");
        }

        if (!string.Equals(expectedSha256, state.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            return BuildBlockedDatabaseConnectionPlan(definition, state, expectedSha256, "配置文件已被其他操作修改，请刷新后重新确认。");
        }

        if (!DatabaseEditableModuleKeys.Contains(definition.ModuleKey, StringComparer.OrdinalIgnoreCase))
        {
            return BuildBlockedDatabaseConnectionPlan(definition, state, expectedSha256, "当前模块不属于可维护数据库连接的服务。");
        }

        var moduleDirectory = Path.GetDirectoryName(state.Path) ?? options.BuildRoot;
        var databaseItems = state.Items
            .Where(static item => string.Equals(item.Section, DatabaseSectionName, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        if (databaseItems.Length == 0)
        {
            return BuildBlockedDatabaseConnectionPlan(definition, state, expectedSha256, "当前配置文件没有 DataBase 分组。");
        }

        var duplicateItemIds = FindDuplicateItemIds(state.Items);
        var duplicateDatabaseKeys = databaseItems
            .Where(item => IsDatabaseConnectionKey(item.Key) && duplicateItemIds.Contains(BuildItemId(item.Section, item.Key)))
            .Select(item => item.Key)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (duplicateDatabaseKeys.Length > 0)
        {
            return BuildBlockedDatabaseConnectionPlan(
                definition,
                state,
                expectedSha256,
                "数据库连接配置存在重复键，暂不开放网页保存：" + string.Join("、", duplicateDatabaseKeys));
        }

        var errors = new List<string>();
        var currentProviderValue = GetDatabaseValue(databaseItems, "DbType") ?? DatabaseConfig.DefaultProviderName;
        var currentMySqlConnectionString = GetFirstDatabaseValue(databaseItems, MySqlConnectionKeys) ?? DatabaseConfig.DefaultMySqlConnectionString;
        var currentSqliteConnectionString = GetFirstDatabaseValue(databaseItems, SqliteConnectionKeys) ?? DatabaseConfig.DefaultSqliteConnectionString;
        var requestedProviderValue = string.IsNullOrWhiteSpace(request.Provider) ? currentProviderValue : request.Provider.Trim();

        DatabaseProviderKind providerKind = DatabaseProviderKind.Sqlite;
        string normalizedProvider = string.Empty;
        try
        {
            providerKind = DatabaseConfig.ParseProvider(requestedProviderValue);
            normalizedProvider = DatabaseConfig.NormalizeProviderName(requestedProviderValue);
            if (!HasDatabaseKey(databaseItems, "DbType"))
            {
                errors.Add("DataBase/DbType 不存在，不能保存数据库类型。");
            }

            if (providerKind == DatabaseProviderKind.MySql && !HasAnyDatabaseKey(databaseItems, MySqlConnectionKeys))
            {
                errors.Add("DataBase 分组中没有 MySQL 连接串配置键。");
            }

            if (providerKind == DatabaseProviderKind.Sqlite && !HasAnyDatabaseKey(databaseItems, SqliteConnectionKeys))
            {
                errors.Add("DataBase 分组中没有 SQLite 连接串配置键。");
            }
        }
        catch (InvalidOperationException ex)
        {
            errors.Add(ex.Message);
            normalizedProvider = requestedProviderValue;
        }

        var requestedMySqlConnectionString = (request.MySqlConnectionString ?? string.Empty).Trim();
        var requestedSqliteConnectionString = (request.SqliteConnectionString ?? string.Empty).Trim();
        ValidateConnectionStringInput("MySQL 连接串", requestedMySqlConnectionString, errors);
        ValidateConnectionStringInput("SQLite 连接串", requestedSqliteConnectionString, errors);

        var effectiveMySqlConnectionString = currentMySqlConnectionString;
        var mySqlConnectionStringToSave = currentMySqlConnectionString;
        if (!string.IsNullOrWhiteSpace(requestedMySqlConnectionString))
        {
            try
            {
                effectiveMySqlConnectionString = DatabaseConfig.NormalizeMySqlConnectionString(requestedMySqlConnectionString);
                mySqlConnectionStringToSave = effectiveMySqlConnectionString;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FormatException)
            {
                errors.Add("MySQL 连接串解析失败：" + ex.Message);
            }
        }

        var effectiveSqliteConnectionString = string.IsNullOrWhiteSpace(requestedSqliteConnectionString)
            ? currentSqliteConnectionString
            : requestedSqliteConnectionString;
        var sqliteConnectionStringToSave = effectiveSqliteConnectionString;

        DatabaseConnectionSettings? settings = null;
        if (errors.Count == 0)
        {
            try
            {
                settings = DatabaseConfig.CreateSettings(
                    normalizedProvider,
                    effectiveMySqlConnectionString,
                    effectiveSqliteConnectionString,
                    moduleDirectory);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FormatException)
            {
                errors.Add("数据库连接配置解析失败：" + ex.Message);
            }
        }

        var validationSummary = string.Empty;
        if (settings is not null)
        {
            try
            {
                validationSummary = await ValidateActiveDatabaseConnectionAsync(settings, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException or TimeoutException or SqliteException or MySqlException)
            {
                errors.Add("连接可用性校验失败：" + ex.Message);
            }
        }

        var changes = new List<AdminRuntimeConfigChangeDto>();
        var writeChanges = new List<RuntimeConfigWriteChange>();
        BuildDatabaseProviderChanges(databaseItems, normalizedProvider, providerKind, errors, changes, writeChanges);
        BuildDatabaseConnectionStringChanges(
            databaseItems,
            MySqlConnectionKeys,
            "MySQL 连接串",
            requestedMySqlConnectionString,
            mySqlConnectionStringToSave,
            errors,
            changes,
            writeChanges);
        BuildDatabaseConnectionStringChanges(
            databaseItems,
            SqliteConnectionKeys,
            "SQLite 连接串",
            requestedSqliteConnectionString,
            sqliteConnectionStringToSave,
            errors,
            changes,
            writeChanges);

        var activeSummary = settings is null
            ? string.Empty
            : BuildActiveDatabaseConnectionSummary(settings);
        if (errors.Count > 0)
        {
            return BuildBlockedDatabaseConnectionPlan(
                definition,
                state,
                expectedSha256,
                string.Join("；", errors),
                normalizedProvider,
                activeSummary,
                validationSummary,
                changes);
        }

        if (changes.Count == 0)
        {
            return BuildBlockedDatabaseConnectionPlan(
                definition,
                state,
                expectedSha256,
                "没有需要保存的数据库连接变更。",
                normalizedProvider,
                activeSummary,
                validationSummary);
        }

        return new DatabaseConnectionPlan(
            state,
            new AdminRuntimeDatabaseConnectionPreviewDto
            {
                PreviewedAtUtc = DateTimeOffset.UtcNow,
                ModuleKey = definition.ModuleKey,
                ModuleName = definition.DisplayName,
                ExpectedSha256 = expectedSha256,
                CurrentSha256 = state.Sha256,
                Provider = normalizedProvider,
                ActiveConnectionSummary = activeSummary,
                ValidationSummary = validationSummary,
                ChangeCount = changes.Count,
                Impact = definition.Impact,
                CanSave = true,
                Changes = changes
            },
            writeChanges);
    }

    private static DatabaseConnectionPlan BuildBlockedDatabaseConnectionPlan(
        ConfigModuleDefinition definition,
        RuntimeConfigState state,
        string expectedSha256,
        string reason,
        string provider = "",
        string activeConnectionSummary = "",
        string validationSummary = "",
        IReadOnlyList<AdminRuntimeConfigChangeDto>? changes = null)
    {
        return new DatabaseConnectionPlan(
            state,
            new AdminRuntimeDatabaseConnectionPreviewDto
            {
                PreviewedAtUtc = DateTimeOffset.UtcNow,
                ModuleKey = definition.ModuleKey,
                ModuleName = definition.DisplayName,
                ExpectedSha256 = expectedSha256,
                CurrentSha256 = state.Sha256,
                Provider = provider,
                ActiveConnectionSummary = activeConnectionSummary,
                ValidationSummary = validationSummary,
                ChangeCount = changes?.Count ?? 0,
                Impact = definition.Impact,
                CanSave = false,
                BlockReason = reason,
                Changes = changes ?? Array.Empty<AdminRuntimeConfigChangeDto>()
            },
            Array.Empty<RuntimeConfigWriteChange>());
    }

    private async ValueTask<AdminRuntimeConfigModuleDto> BuildModuleDtoAsync(
        ConfigModuleDefinition definition,
        bool maskSensitiveValues,
        CancellationToken cancellationToken)
    {
        var path = GetModulePath(definition);
        if (!File.Exists(path))
        {
            return new AdminRuntimeConfigModuleDto
            {
                ModuleKey = definition.ModuleKey,
                DisplayName = definition.DisplayName,
                SourcePath = path,
                Description = definition.Description,
                Impact = definition.Impact,
                Exists = false,
                MissingReason = "当前运行目录中没有找到该服务配置文件。"
            };
        }

        var state = await ReadStateAsync(definition, cancellationToken).ConfigureAwait(false);
        var duplicateIds = FindDuplicateItemIds(state.Items);
        var sections = state.Items
            .GroupBy(item => item.Section, StringComparer.OrdinalIgnoreCase)
            .Select(group => new AdminRuntimeConfigSectionDto
            {
                Name = group.Key,
                DisplayName = GetSectionDisplayName(group.Key),
                Items = group.Select(item =>
                {
                    var valueKind = InferValueKind(item.Section, item.Key, item.Value);
                    var sensitive = IsSensitiveItem(item.Key, item.Value);
                    var itemId = BuildItemId(item.Section, item.Key);
                    var duplicate = duplicateIds.Contains(itemId);
                    var metadata = BuildItemMetadata(definition.ModuleKey, item.Section, item.Key, item.Value, valueKind, sensitive, duplicate);
                    return new AdminRuntimeConfigItemDto
                    {
                        Section = item.Section,
                        Key = item.Key,
                        DisplayName = GetKeyDisplayName(item.Key),
                        Description = BuildItemDescription(item.Section, item.Key, valueKind, metadata.IsBusinessSwitch, sensitive, duplicate),
                        Value = sensitive && maskSensitiveValues ? "******" : item.Value,
                        ValueKind = valueKind,
                        DefaultValue = metadata.DefaultValue,
                        DefaultValueSource = metadata.DefaultValueSource,
                        HasKnownDefaultValue = metadata.HasKnownDefaultValue,
                        CurrentDiffersFromDefault = metadata.CurrentDiffersFromDefault,
                        OperationalCategory = metadata.OperationalCategory,
                        IsSensitive = sensitive,
                        IsBusinessSwitch = metadata.IsBusinessSwitch,
                        IsEditable = !sensitive && !duplicate,
                        ReadOnlyReason = metadata.ReadOnlyReason,
                        ValidationHint = BuildValidationHint(valueKind, sensitive, duplicate)
                    };
                }).ToArray()
            })
            .ToArray();

        var info = new FileInfo(path);
        return new AdminRuntimeConfigModuleDto
        {
            ModuleKey = definition.ModuleKey,
            DisplayName = definition.DisplayName,
            SourcePath = path,
            Description = definition.Description,
            Impact = definition.Impact,
            Exists = true,
            LastModifiedUtc = info.LastWriteTimeUtc,
            SizeBytes = info.Length,
            Sha256 = state.Sha256,
            DatabaseConnection = BuildDatabaseConnectionDto(definition, state),
            Sections = sections
        };
    }

    private AdminRuntimeDatabaseConnectionDto? BuildDatabaseConnectionDto(
        ConfigModuleDefinition definition,
        RuntimeConfigState state)
    {
        if (!DatabaseEditableModuleKeys.Contains(definition.ModuleKey, StringComparer.OrdinalIgnoreCase))
        {
            return null;
        }

        var databaseItems = state.Items
            .Where(static item => string.Equals(item.Section, DatabaseSectionName, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        if (databaseItems.Length == 0)
        {
            return null;
        }

        var editableKeys = databaseItems
            .Where(static item => IsDatabaseConnectionKey(item.Key))
            .Select(static item => item.Key)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(static key => key, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var duplicateItemIds = FindDuplicateItemIds(state.Items);
        var duplicateKeys = databaseItems
            .Where(item => IsDatabaseConnectionKey(item.Key) && duplicateItemIds.Contains(BuildItemId(item.Section, item.Key)))
            .Select(static item => item.Key)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (duplicateKeys.Length > 0)
        {
            return new AdminRuntimeDatabaseConnectionDto
            {
                Provider = GetDatabaseValue(databaseItems, "DbType") ?? string.Empty,
                ActiveConnectionSummary = "数据库连接配置存在重复键。",
                MySqlConnectionSummary = "已隐藏",
                SqliteConnectionSummary = "已隐藏",
                CanEdit = false,
                BlockReason = "重复键：" + string.Join("、", duplicateKeys),
                EditableKeys = editableKeys
            };
        }

        var moduleDirectory = Path.GetDirectoryName(state.Path) ?? options.BuildRoot;
        var provider = GetDatabaseValue(databaseItems, "DbType") ?? DatabaseConfig.DefaultProviderName;
        var mySqlConnectionString = GetFirstDatabaseValue(databaseItems, MySqlConnectionKeys) ?? DatabaseConfig.DefaultMySqlConnectionString;
        var sqliteConnectionString = GetFirstDatabaseValue(databaseItems, SqliteConnectionKeys) ?? DatabaseConfig.DefaultSqliteConnectionString;

        try
        {
            var settings = DatabaseConfig.CreateSettings(provider, mySqlConnectionString, sqliteConnectionString, moduleDirectory);
            return new AdminRuntimeDatabaseConnectionDto
            {
                Provider = settings.ProviderName,
                ActiveConnectionSummary = BuildActiveDatabaseConnectionSummary(settings),
                MySqlConnectionSummary = BuildMySqlConnectionSummary(mySqlConnectionString),
                SqliteConnectionSummary = BuildSqliteConnectionSummary(sqliteConnectionString, moduleDirectory),
                CanEdit = editableKeys.Length > 0,
                EditableKeys = editableKeys
            };
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FormatException)
        {
            return new AdminRuntimeDatabaseConnectionDto
            {
                Provider = provider,
                ActiveConnectionSummary = "当前数据库连接配置解析失败。",
                MySqlConnectionSummary = SafeBuildMySqlConnectionSummary(mySqlConnectionString),
                SqliteConnectionSummary = SafeBuildSqliteConnectionSummary(sqliteConnectionString, moduleDirectory),
                CanEdit = editableKeys.Length > 0,
                BlockReason = ex.Message,
                EditableKeys = editableKeys
            };
        }
    }

    private async ValueTask<string> ValidateActiveDatabaseConnectionAsync(
        DatabaseConnectionSettings settings,
        CancellationToken cancellationToken)
    {
        if (settings.Provider == DatabaseProviderKind.Sqlite)
        {
            var sqlitePath = settings.SqliteFilePath;
            if (string.IsNullOrWhiteSpace(sqlitePath) || string.Equals(sqlitePath, ":memory:", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("SQLite 数据源必须是 Build 目录内的数据库文件。");
            }

            var safePath = AdminPathGuard.RequirePathUnderRoot(options.BuildRoot, sqlitePath);
            if (!File.Exists(safePath))
            {
                throw new FileNotFoundException("SQLite 数据库文件不存在。", safePath);
            }

            var builder = new SqliteConnectionStringBuilder(settings.ActiveConnectionString)
            {
                DataSource = safePath,
                Mode = SqliteOpenMode.ReadOnly
            };
            await using var connection = new SqliteConnection(builder.ConnectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA quick_check;";
            var result = Convert.ToString(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
            if (!string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("SQLite quick_check 返回：" + (string.IsNullOrWhiteSpace(result) ? "空结果" : result));
            }

            return "SQLite 已通过只读打开和 quick_check 校验。";
        }

        var mySqlBuilder = new MySqlConnectionStringBuilder(settings.ActiveConnectionString)
        {
            Pooling = false,
            ConnectionTimeout = MySqlPreviewConnectionTimeoutSeconds,
            DefaultCommandTimeout = MySqlPreviewConnectionTimeoutSeconds
        };
        await using var mySqlConnection = new MySqlConnection(mySqlBuilder.ConnectionString);
        await mySqlConnection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var mySqlCommand = mySqlConnection.CreateCommand();
        mySqlCommand.CommandText = "SELECT 1;";
        _ = await mySqlCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return "MySQL 已通过连接和 SELECT 1 校验。";
    }

    private static void ValidateConnectionStringInput(
        string displayName,
        string value,
        List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        if (value.Length > MaxConnectionStringLength)
        {
            errors.Add($"{displayName}不能超过 {MaxConnectionStringLength} 个字符。");
        }

        if (value.Any(static ch => char.IsControl(ch)))
        {
            errors.Add($"{displayName}不能包含换行或控制字符。");
        }
    }

    private static void BuildDatabaseProviderChanges(
        IReadOnlyList<ParsedConfigItem> databaseItems,
        string normalizedProvider,
        DatabaseProviderKind providerKind,
        List<string> errors,
        List<AdminRuntimeConfigChangeDto> changes,
        List<RuntimeConfigWriteChange> writeChanges)
    {
        var item = GetDatabaseItem(databaseItems, "DbType");
        if (item is null)
        {
            errors.Add("DataBase/DbType 不存在，不能保存数据库类型。");
            return;
        }

        if (!ProviderValueDiffers(item.Value, providerKind, normalizedProvider))
        {
            return;
        }

        changes.Add(new AdminRuntimeConfigChangeDto
        {
            Section = item.Section,
            Key = item.Key,
            DisplayName = GetKeyDisplayName(item.Key),
            BeforeValue = item.Value,
            AfterValue = normalizedProvider,
            ValueKind = "文本"
        });
        writeChanges.Add(new RuntimeConfigWriteChange(item.Section, item.Key, normalizedProvider));
    }

    private static void BuildDatabaseConnectionStringChanges(
        IReadOnlyList<ParsedConfigItem> databaseItems,
        IReadOnlyList<string> keys,
        string displayName,
        string requestedConnectionString,
        string targetValue,
        List<string> errors,
        List<AdminRuntimeConfigChangeDto> changes,
        List<RuntimeConfigWriteChange> writeChanges)
    {
        if (string.IsNullOrWhiteSpace(requestedConnectionString))
        {
            return;
        }

        var items = GetDatabaseItems(databaseItems, keys).ToArray();
        if (items.Length == 0)
        {
            errors.Add($"DataBase 分组中没有 {displayName} 配置键。");
            return;
        }

        foreach (var item in items)
        {
            if (string.Equals(item.Value, targetValue, StringComparison.Ordinal))
            {
                continue;
            }

            changes.Add(new AdminRuntimeConfigChangeDto
            {
                Section = item.Section,
                Key = item.Key,
                DisplayName = GetKeyDisplayName(item.Key),
                BeforeValue = MaskConnectionStringForDiff(item.Value),
                AfterValue = MaskConnectionStringForDiff(targetValue),
                ValueKind = "敏感文本"
            });
            writeChanges.Add(new RuntimeConfigWriteChange(item.Section, item.Key, targetValue));
        }
    }

    private string BuildActiveDatabaseConnectionSummary(DatabaseConnectionSettings settings)
    {
        return settings.Provider == DatabaseProviderKind.Sqlite
            ? BuildSqliteConnectionSummaryFromResolved(settings.ActiveConnectionString, settings.SqliteFilePath)
            : BuildMySqlConnectionSummary(settings.ActiveConnectionString);
    }

    private string SafeBuildMySqlConnectionSummary(string connectionString)
    {
        try
        {
            return BuildMySqlConnectionSummary(connectionString);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FormatException)
        {
            return "MySQL 连接串解析失败：" + ex.Message;
        }
    }

    private string SafeBuildSqliteConnectionSummary(string connectionString, string moduleDirectory)
    {
        try
        {
            return BuildSqliteConnectionSummary(connectionString, moduleDirectory);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FormatException)
        {
            return "SQLite 连接串解析失败：" + ex.Message;
        }
    }

    private string BuildMySqlConnectionSummary(string connectionString)
    {
        var builder = new MySqlConnectionStringBuilder(DatabaseConfig.NormalizeMySqlConnectionString(connectionString));
        return "Provider=MySql; Server=" + builder.Server
            + "; Port=" + builder.Port.ToString(CultureInfo.InvariantCulture)
            + "; Database=" + builder.Database
            + "; User=" + builder.UserID
            + "; Password=******";
    }

    private string BuildSqliteConnectionSummary(string connectionString, string moduleDirectory)
    {
        var settings = DatabaseConfig.CreateSettings(
            "Sqlite",
            DatabaseConfig.DefaultMySqlConnectionString,
            connectionString,
            moduleDirectory);
        return BuildSqliteConnectionSummaryFromResolved(settings.ActiveConnectionString, settings.SqliteFilePath);
    }

    private string BuildSqliteConnectionSummaryFromResolved(string connectionString, string sqliteFilePath)
    {
        var builder = new SqliteConnectionStringBuilder(connectionString);
        var dataSource = string.IsNullOrWhiteSpace(sqliteFilePath) ? builder.DataSource : sqliteFilePath;
        return "Provider=Sqlite; Data Source=" + FormatPathForSummary(dataSource)
            + "; Mode=" + builder.Mode
            + "; Cache=" + builder.Cache;
    }

    private string FormatPathForSummary(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        try
        {
            var fullPath = Path.GetFullPath(path);
            var fullRoot = Path.GetFullPath(options.BuildRoot);
            var normalizedRoot = fullRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (fullPath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase)
                || string.Equals(fullPath, fullRoot, StringComparison.OrdinalIgnoreCase))
            {
                return Path.GetRelativePath(fullRoot, fullPath).Replace('\\', '/');
            }
        }
        catch (ArgumentException)
        {
        }
        catch (NotSupportedException)
        {
        }

        return path;
    }

    private static bool ProviderValueDiffers(string currentValue, DatabaseProviderKind providerKind, string normalizedProvider)
    {
        try
        {
            return DatabaseConfig.ParseProvider(currentValue) != providerKind;
        }
        catch (InvalidOperationException)
        {
            return !string.Equals((currentValue ?? string.Empty).Trim(), normalizedProvider, StringComparison.Ordinal);
        }
    }

    private static string MaskConnectionStringForDiff(string value)
    {
        var length = (value ?? string.Empty).Length;
        return length == 0 ? "空连接串" : $"已隐藏（{length.ToString(CultureInfo.InvariantCulture)} 字符）";
    }

    private static bool IsDatabaseConnectionKey(string key)
    {
        return string.Equals(key, "DbType", StringComparison.OrdinalIgnoreCase)
            || MySqlConnectionKeys.Contains(key, StringComparer.OrdinalIgnoreCase)
            || SqliteConnectionKeys.Contains(key, StringComparer.OrdinalIgnoreCase);
    }

    private static string? GetDatabaseValue(IReadOnlyList<ParsedConfigItem> databaseItems, string key)
    {
        return GetDatabaseItem(databaseItems, key)?.Value;
    }

    private static string? GetFirstDatabaseValue(IReadOnlyList<ParsedConfigItem> databaseItems, IReadOnlyList<string> keys)
    {
        return keys
            .Select(key => GetDatabaseValue(databaseItems, key))
            .FirstOrDefault(static value => !string.IsNullOrWhiteSpace(value));
    }

    private static ParsedConfigItem? GetDatabaseItem(IReadOnlyList<ParsedConfigItem> databaseItems, string key)
    {
        return databaseItems.FirstOrDefault(item => string.Equals(item.Key, key, StringComparison.OrdinalIgnoreCase));
    }

    private static IEnumerable<ParsedConfigItem> GetDatabaseItems(IReadOnlyList<ParsedConfigItem> databaseItems, IReadOnlyList<string> keys)
    {
        return databaseItems.Where(item => keys.Contains(item.Key, StringComparer.OrdinalIgnoreCase));
    }

    private static bool HasDatabaseKey(IReadOnlyList<ParsedConfigItem> databaseItems, string key)
    {
        return GetDatabaseItem(databaseItems, key) is not null;
    }

    private static bool HasAnyDatabaseKey(IReadOnlyList<ParsedConfigItem> databaseItems, IReadOnlyList<string> keys)
    {
        return databaseItems.Any(item => keys.Contains(item.Key, StringComparer.OrdinalIgnoreCase));
    }

    private async ValueTask<RuntimeConfigState> ReadStateAsync(
        ConfigModuleDefinition definition,
        CancellationToken cancellationToken)
    {
        var path = GetModulePath(definition);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("运行配置文件不存在。", definition.DisplayName);
        }

        AdminPathGuard.RequirePathUnderRoot(options.BuildRoot, path);
        var lines = await File.ReadAllLinesAsync(path, ConfigEncoding, cancellationToken).ConfigureAwait(false);
        return new RuntimeConfigState(
            definition,
            path,
            lines,
            ParseConfigItems(lines),
            await ComputeSha256Async(path, cancellationToken).ConfigureAwait(false));
    }

    private string GetModulePath(ConfigModuleDefinition definition)
    {
        return Path.Combine(options.BuildRoot, definition.RelativePath);
    }

    private static IReadOnlyList<ParsedConfigItem> ParseConfigItems(IReadOnlyList<string> lines)
    {
        var section = "默认";
        var items = new List<ParsedConfigItem>();
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith(";", StringComparison.Ordinal) || trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            if (trimmed.StartsWith("[", StringComparison.Ordinal) && trimmed.EndsWith("]", StringComparison.Ordinal) && trimmed.Length > 2)
            {
                section = trimmed[1..^1].Trim();
                continue;
            }

            var equalsIndex = line.IndexOf('=');
            if (equalsIndex <= 0)
            {
                continue;
            }

            var key = line[..equalsIndex].Trim();
            if (key.Length == 0)
            {
                continue;
            }

            items.Add(new ParsedConfigItem(
                i,
                section,
                key,
                line[..(equalsIndex + 1)],
                line[(equalsIndex + 1)..].Trim()));
        }

        return items;
    }

    private static IReadOnlyList<AdminRuntimeConfigUpdateItemDto> NormalizeUpdateItems(
        IReadOnlyList<AdminRuntimeConfigUpdateItemDto>? items)
    {
        var source = items ?? Array.Empty<AdminRuntimeConfigUpdateItemDto>();
        if (source.Count > MaxUpdateItemCount)
        {
            throw new InvalidOperationException($"单次最多提交 {MaxUpdateItemCount} 个配置项。");
        }

        var normalized = new List<AdminRuntimeConfigUpdateItemDto>(source.Count);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in source)
        {
            var section = (item.Section ?? string.Empty).Trim();
            var key = (item.Key ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(section) || string.IsNullOrWhiteSpace(key))
            {
                throw new InvalidOperationException("配置项分组和名称不能为空。");
            }

            var itemId = BuildItemId(section, key);
            if (!seen.Add(itemId))
            {
                throw new InvalidOperationException($"配置项重复提交：{section}/{key}。");
            }

            normalized.Add(new AdminRuntimeConfigUpdateItemDto
            {
                Section = section,
                Key = key,
                Value = (item.Value ?? string.Empty).Trim()
            });
        }

        return normalized;
    }

    private static HashSet<string> FindDuplicateItemIds(IReadOnlyList<ParsedConfigItem> items)
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            var itemId = BuildItemId(item.Section, item.Key);
            counts[itemId] = counts.TryGetValue(itemId, out var count) ? count + 1 : 1;
        }

        return counts
            .Where(pair => pair.Value > 1)
            .Select(pair => pair.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static ConfigModuleDefinition FindDefinition(string moduleKey)
    {
        var normalized = (moduleKey ?? string.Empty).Trim();
        var definition = ModuleDefinitions.FirstOrDefault(item => string.Equals(item.ModuleKey, normalized, StringComparison.OrdinalIgnoreCase));
        if (definition is null)
        {
            throw new InvalidOperationException("未知的运行配置模块。");
        }

        return definition;
    }

    private static string InferValueKind(string section, string key, string value)
    {
        if (IsBooleanValue(value) || (IsBooleanLikeKey(section, key) && (value == "0" || value == "1")))
        {
            return "布尔";
        }

        if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
        {
            return "整数";
        }

        if (decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
        {
            return "小数";
        }

        return "文本";
    }

    private static string? ValidateValue(string valueKind, string value)
    {
        if (value.Length > MaxEditableValueLength)
        {
            return $"内容不能超过 {MaxEditableValueLength} 个字符。";
        }

        if (value.Any(static ch => char.IsControl(ch)))
        {
            return "内容不能包含换行或控制字符。";
        }

        return valueKind switch
        {
            "布尔" when !TryParseBoolean(value, out _) => "只能填写 TRUE/FALSE 或 1/0。",
            "整数" when !long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _) => "必须是整数。",
            "小数" when !decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _) => "必须是数字。",
            _ => null
        };
    }

    private static string NormalizeValue(string valueKind, string currentValue, string requestedValue)
    {
        if (valueKind != "布尔")
        {
            return requestedValue.Trim();
        }

        _ = TryParseBoolean(requestedValue, out var parsed);
        if (currentValue == "0" || currentValue == "1")
        {
            return parsed ? "1" : "0";
        }

        return parsed ? "TRUE" : "FALSE";
    }

    private static bool IsBooleanValue(string value)
    {
        return string.Equals(value, "TRUE", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "FALSE", StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryParseBoolean(string value, out bool parsed)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.Equals(normalized, "TRUE", StringComparison.OrdinalIgnoreCase) || normalized == "1")
        {
            parsed = true;
            return true;
        }

        if (string.Equals(normalized, "FALSE", StringComparison.OrdinalIgnoreCase) || normalized == "0")
        {
            parsed = false;
            return true;
        }

        parsed = false;
        return false;
    }

    private static bool IsBooleanLikeKey(string section, string key)
    {
        if (string.Equals(section, "Switch", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return key.StartsWith("Enable", StringComparison.OrdinalIgnoreCase)
            || key.StartsWith("Disable", StringComparison.OrdinalIgnoreCase)
            || key.StartsWith("Auto", StringComparison.OrdinalIgnoreCase)
            || key.StartsWith("Can", StringComparison.OrdinalIgnoreCase)
            || key.StartsWith("No", StringComparison.OrdinalIgnoreCase)
            || key.StartsWith("Not", StringComparison.OrdinalIgnoreCase)
            || key.StartsWith("Open", StringComparison.OrdinalIgnoreCase)
            || key.StartsWith("Kick", StringComparison.OrdinalIgnoreCase)
            || key.StartsWith("Check", StringComparison.OrdinalIgnoreCase)
            || key.StartsWith("Show", StringComparison.OrdinalIgnoreCase)
            || key.EndsWith("Mode", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsSensitiveItem(string key, string value)
    {
        if (key.Contains("ConnctionString", StringComparison.OrdinalIgnoreCase)
            || key.Contains("ConnectionString", StringComparison.OrdinalIgnoreCase)
            || key.Contains("Secret", StringComparison.OrdinalIgnoreCase)
            || key.Contains("Token", StringComparison.OrdinalIgnoreCase)
            || key.Contains("ApiKey", StringComparison.OrdinalIgnoreCase)
            || key.Contains("Pwd", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return key.Contains("Password", StringComparison.OrdinalIgnoreCase)
            && !IsBooleanValue(value)
            && value != "0"
            && value != "1";
    }

    private static string GetSectionDisplayName(string section)
    {
        return SectionDisplayNames.TryGetValue(section, out var displayName) ? displayName : section;
    }

    private static string GetKeyDisplayName(string key)
    {
        return KeyDisplayNames.TryGetValue(key, out var displayName) ? displayName : key;
    }

    private static RuntimeConfigItemMetadata BuildItemMetadata(
        string moduleKey,
        string section,
        string key,
        string currentValue,
        string valueKind,
        bool sensitive,
        bool duplicate)
    {
        var hasDefault = RuntimeDefaults.TryGetValue(BuildDefaultKey(moduleKey, section, key), out var knownDefault);
        var rawDefaultValue = hasDefault && knownDefault is not null ? knownDefault.Value : string.Empty;
        var isBusinessSwitch = IsBusinessSwitch(section, key, valueKind);
        return new RuntimeConfigItemMetadata(
            DefaultValue: sensitive && hasDefault ? "已隐藏" : rawDefaultValue,
            DefaultValueSource: hasDefault && knownDefault is not null ? knownDefault.Source : MissingDefaultSource,
            HasKnownDefaultValue: hasDefault,
            CurrentDiffersFromDefault: hasDefault && !sensitive && !ValuesEquivalent(valueKind, currentValue, rawDefaultValue),
            OperationalCategory: BuildOperationalCategory(section, key, valueKind, isBusinessSwitch),
            IsBusinessSwitch: isBusinessSwitch,
            ReadOnlyReason: sensitive
                ? "敏感配置项只读"
                : duplicate
                    ? "同一分组存在重复键，暂不开放网页保存"
                    : string.Empty);
    }

    private static bool IsBusinessSwitch(string section, string key, string valueKind)
    {
        return string.Equals(valueKind, "布尔", StringComparison.OrdinalIgnoreCase)
            || IsBooleanLikeKey(section, key);
    }

    private static string BuildOperationalCategory(string section, string key, string valueKind, bool isBusinessSwitch)
    {
        if (string.Equals(section, "DataBase", StringComparison.OrdinalIgnoreCase)
            || key.Contains("ConnectionString", StringComparison.OrdinalIgnoreCase)
            || key.Contains("ConnctionString", StringComparison.OrdinalIgnoreCase)
            || string.Equals(key, "DbType", StringComparison.OrdinalIgnoreCase))
        {
            return "数据库连接配置";
        }

        if (isBusinessSwitch || string.Equals(section, "Switch", StringComparison.OrdinalIgnoreCase))
        {
            return "业务开关";
        }

        if (string.Equals(section, "Server", StringComparison.OrdinalIgnoreCase)
            || string.Equals(section, "GameGate", StringComparison.OrdinalIgnoreCase)
            || string.Equals(section, "LoginGate", StringComparison.OrdinalIgnoreCase)
            || string.Equals(section, "SelGate", StringComparison.OrdinalIgnoreCase))
        {
            if (key.Contains("Addr", StringComparison.OrdinalIgnoreCase)
                || key.Contains("Port", StringComparison.OrdinalIgnoreCase)
                || key.Contains("Count", StringComparison.OrdinalIgnoreCase)
                || key.EndsWith("IP", StringComparison.OrdinalIgnoreCase))
            {
                return "服务连接配置";
            }

            return "服务运行配置";
        }

        if (string.Equals(section, "Share", StringComparison.OrdinalIgnoreCase)
            || string.Equals(section, "DB", StringComparison.OrdinalIgnoreCase))
        {
            return "运行目录配置";
        }

        if (string.Equals(section, "Names", StringComparison.OrdinalIgnoreCase)
            || string.Equals(section, "Strings", StringComparison.OrdinalIgnoreCase))
        {
            return "运营文案";
        }

        if (string.Equals(section, "Backup", StringComparison.OrdinalIgnoreCase))
        {
            return "备份策略";
        }

        if (string.Equals(section, "DBClear", StringComparison.OrdinalIgnoreCase))
        {
            return "角色清理策略";
        }

        if (string.Equals(section, "Option", StringComparison.OrdinalIgnoreCase))
        {
            return "账号角色规则";
        }

        if (string.Equals(section, "Method", StringComparison.OrdinalIgnoreCase))
        {
            return "处理策略";
        }

        if (string.Equals(section, "Integer", StringComparison.OrdinalIgnoreCase)
            || string.Equals(section, "Float", StringComparison.OrdinalIgnoreCase)
            || string.Equals(section, "MagicInterval", StringComparison.OrdinalIgnoreCase)
            || string.Equals(valueKind, "整数", StringComparison.OrdinalIgnoreCase)
            || string.Equals(valueKind, "小数", StringComparison.OrdinalIgnoreCase))
        {
            return "容量与频率";
        }

        return "运行参数";
    }

    private static bool ValuesEquivalent(string valueKind, string currentValue, string defaultValue)
    {
        var current = (currentValue ?? string.Empty).Trim();
        var baseline = (defaultValue ?? string.Empty).Trim();
        if (string.Equals(valueKind, "布尔", StringComparison.OrdinalIgnoreCase)
            && TryParseBoolean(current, out var currentBool)
            && TryParseBoolean(baseline, out var defaultBool))
        {
            return currentBool == defaultBool;
        }

        if (string.Equals(valueKind, "整数", StringComparison.OrdinalIgnoreCase)
            && long.TryParse(current, NumberStyles.Integer, CultureInfo.InvariantCulture, out var currentLong)
            && long.TryParse(baseline, NumberStyles.Integer, CultureInfo.InvariantCulture, out var defaultLong))
        {
            return currentLong == defaultLong;
        }

        if (string.Equals(valueKind, "小数", StringComparison.OrdinalIgnoreCase)
            && decimal.TryParse(current, NumberStyles.Float, CultureInfo.InvariantCulture, out var currentDecimal)
            && decimal.TryParse(baseline, NumberStyles.Float, CultureInfo.InvariantCulture, out var defaultDecimal))
        {
            return currentDecimal == defaultDecimal;
        }

        return string.Equals(current, baseline, StringComparison.Ordinal);
    }

    private static string BuildItemDescription(string section, string key, string valueKind, bool isBusinessSwitch, bool sensitive, bool duplicate)
    {
        if (sensitive)
        {
            return "敏感配置项已隐藏完整值，可通过受控维护流程调整。";
        }

        if (duplicate)
        {
            return "同一分组存在重复键，为避免误写暂不开放网页保存。";
        }

        if (string.Equals(section, "DataBase", StringComparison.OrdinalIgnoreCase))
        {
            return $"用于调整数据库连接配置中的“{GetKeyDisplayName(key)}”。";
        }

        if (isBusinessSwitch)
        {
            return $"用于开关{GetSectionDisplayName(section)}中的“{GetKeyDisplayName(key)}”，保存前请确认影响范围。";
        }

        if (string.Equals(valueKind, "整数", StringComparison.OrdinalIgnoreCase)
            || string.Equals(valueKind, "小数", StringComparison.OrdinalIgnoreCase))
        {
            return $"用于调整{GetSectionDisplayName(section)}中的“{GetKeyDisplayName(key)}”数值。";
        }

        if (KeyDisplayNames.ContainsKey(key))
        {
            return $"用于调整{GetSectionDisplayName(section)}中的“{GetKeyDisplayName(key)}”。";
        }

        return $"用于调整{GetSectionDisplayName(section)}中的运行参数。";
    }

    private static string BuildValidationHint(string valueKind, bool sensitive, bool duplicate)
    {
        if (sensitive)
        {
            return "敏感项只读";
        }

        if (duplicate)
        {
            return "重复键只读";
        }

        return valueKind switch
        {
            "布尔" => "TRUE/FALSE 或 1/0",
            "整数" => "整数",
            "小数" => "数字",
            _ => "单行文本"
        };
    }

    private static string BuildItemId(string section, string key)
    {
        return section.Trim() + "\u001f" + key.Trim();
    }

    private static string BuildDefaultKey(string moduleKey, string section, string key)
    {
        return moduleKey.Trim() + "\u001f" + section.Trim() + "\u001f" + key.Trim();
    }

    private static string BuildDiffSummary(IReadOnlyList<AdminRuntimeConfigChangeDto> changes)
    {
        return string.Join(
            Environment.NewLine,
            changes.Select(change => $"{change.Section}/{change.Key}: {change.BeforeValue} -> {change.AfterValue}"));
    }

    private static async ValueTask<string> ComputeSha256Async(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private sealed record ConfigModuleDefinition(
        string ModuleKey,
        string DisplayName,
        string RelativePath,
        string Description,
        string Impact);

    private sealed record RuntimeConfigDefault(
        string Value,
        string Source);

    private sealed record RuntimeConfigItemMetadata(
        string DefaultValue,
        string DefaultValueSource,
        bool HasKnownDefaultValue,
        bool CurrentDiffersFromDefault,
        string OperationalCategory,
        bool IsBusinessSwitch,
        string ReadOnlyReason);

    private sealed record RuntimeConfigState(
        ConfigModuleDefinition Definition,
        string Path,
        IReadOnlyList<string> Lines,
        IReadOnlyList<ParsedConfigItem> Items,
        string Sha256);

    private sealed record ParsedConfigItem(
        int LineIndex,
        string Section,
        string Key,
        string Prefix,
        string Value);

    private sealed record RuntimeConfigWriteChange(
        string Section,
        string Key,
        string AfterValue);

    private sealed record DatabaseConnectionPlan(
        RuntimeConfigState State,
        AdminRuntimeDatabaseConnectionPreviewDto Preview,
        IReadOnlyList<RuntimeConfigWriteChange> WriteChanges);
}
