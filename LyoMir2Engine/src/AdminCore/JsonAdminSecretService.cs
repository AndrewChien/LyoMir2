using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AdminContracts;

namespace AdminCore;

public sealed class JsonAdminSecretService : IAdminSecretService
{
    private static readonly string[] BootstrapAdminUserNameJsonPath = ["Admin", "BootstrapAdmin", "UserName"];
    private static readonly string[] BootstrapAdminPasswordJsonPath = ["Admin", "BootstrapAdmin", "Password"];

    private static readonly JsonSerializerOptions AppSettingsJsonOptions = new()
    {
        WriteIndented = true
    };

    private static readonly AdminSecretDefinition[] AppSettingsSecretDefinitions =
    [
        new(
            "Admin.ManagementKey",
            "后台管理密钥",
            ["Admin", "ManagementKey"],
            "AdminWeb/appsettings.json:Admin:ManagementKey",
            CanReset: true,
            CanEdit: false,
            CanClear: false,
            AcceptsManualValue: false,
            MinimumLength: 32,
            RequiresRestart: true,
            "自动生成 48 位十六进制值",
            "仅显示掩码，支持后台重置。"),
        new(
            "Admin.BootstrapAdmin",
            "部署期引导账号",
            ["Admin", "BootstrapAdmin", "Password"],
            "AdminWeb/appsettings.json:Admin:BootstrapAdmin:UserName/Password",
            CanReset: false,
            CanEdit: true,
            CanClear: true,
            AcceptsManualValue: false,
            MinimumLength: 0,
            RequiresRestart: true,
            "仅支持清空，不允许后台设置新的引导账号",
            "正式管理员初始化后可在后台清空部署期引导用户名和口令；新引导账号只能通过部署配置显式启用。"),
        new(
            "Admin.AiApiKey",
            "AI API Key",
            ["Admin", "AiApiKey"],
            "AdminWeb/appsettings.json:Admin:AiApiKey",
            CanReset: false,
            CanEdit: true,
            CanClear: true,
            AcceptsManualValue: true,
            MinimumLength: 20,
            RequiresRestart: true,
            "离线格式校验，不联网探测",
            "保存前只做长度、空白字符和配置文件解析校验；实际可用性以后续 AI 功能调用结果为准。"),
        new(
            "Admin.GameServerRuntime.AdminApiToken",
            "GameSvr 管理 Token",
            ["Admin", "GameServerRuntime", "AdminApiToken"],
            "Build/Mir200/admin-api-token.txt",
            CanReset: false,
            CanEdit: false,
            CanClear: false,
            AcceptsManualValue: false,
            MinimumLength: 16,
            RequiresRestart: true,
            "自动读取共享文件",
            "由 GameSvr、运行态代理和日志流共享的自动生成令牌文件；需重启 GameSvr 后生效。"),
        new(
            "Admin.GameServerLogStream.AdminApiToken",
            "GameSvr 日志 Token",
            ["Admin", "GameServerLogStream", "AdminApiToken"],
            "Build/Mir200/admin-api-token.txt",
            CanReset: false,
            CanEdit: false,
            CanClear: false,
            AcceptsManualValue: false,
            MinimumLength: 16,
            RequiresRestart: true,
            "自动读取共享文件",
            "由 GameSvr、运行态代理和日志流共享的自动生成令牌文件；需重启 GameSvr 后生效。")
    ];

    private readonly AdminProjectOptions options;
    private readonly IAdminSensitiveActionService sensitiveActionService;
    private readonly IAdminAuditSink auditSink;
    private readonly IAdminBackupService backupService;
    private readonly SemaphoreSlim gate = new(1, 1);

    public JsonAdminSecretService(
        AdminProjectOptions options,
        IAdminSensitiveActionService sensitiveActionService,
        IAdminAuditSink auditSink,
        IAdminBackupService backupService)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.sensitiveActionService = sensitiveActionService ?? throw new ArgumentNullException(nameof(sensitiveActionService));
        this.auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
        this.backupService = backupService ?? throw new ArgumentNullException(nameof(backupService));
    }

    public ValueTask<AdminSecretOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var items = AppSettingsSecretDefinitions
            .Select(ToSecretEntry)
            .ToList();

        foreach (var dbSecret in ReadDatabaseConnectionEntries())
        {
            items.Add(dbSecret);
        }

        return ValueTask.FromResult(new AdminSecretOverviewDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Items = items
        });
    }

    public ValueTask<AdminSecretUpdatePreviewDto> PreviewSecretUpdateAsync(
        AdminSecretUpdatePreviewRequestDto request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var definition = GetEditableDefinition(request.SecretName);
        var currentSnapshot = ReadAdminSecretSnapshotFromAppSettings(definition);
        var normalizedValue = NormalizeSecretUpdateValue(definition, request.NewValue, request.ClearValue);
        var warnings = BuildUpdateWarnings(definition, normalizedValue);
        var hasChanged = HasSecretValueChanged(currentSnapshot, normalizedValue, request.ClearValue);
        var configuredAfterSave = !request.ClearValue && !string.IsNullOrWhiteSpace(normalizedValue);

        return ValueTask.FromResult(new AdminSecretUpdatePreviewDto
        {
            SecretName = definition.Name,
            CurrentDisplayValue = currentSnapshot.DisplayValue,
            NewDisplayValue = request.ClearValue ? GetClearedDisplayValue(definition) : MaskSecret(normalizedValue),
            IsConfiguredAfterSave = configuredAfterSave,
            RequiresRestart = definition.RequiresRestart,
            CanSave = hasChanged,
            Summary = hasChanged
                ? (request.ClearValue
                    ? "将清空 " + definition.Category + "，保存前会备份 appsettings.json。"
                    : "将更新 " + definition.Category + "，保存前会备份 appsettings.json。")
                : "输入值与当前配置一致，无需保存。",
            ValidationSummary = request.ClearValue
                ? BuildClearValidationSummary(definition)
                : "已通过 " + definition.ValidationMode + "。",
            Warnings = warnings
        });
    }

    public async ValueTask<AdminSecretUpdateResultDto> UpdateSecretAsync(
        string actor,
        string? clientIp,
        AdminSecretUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var definition = GetEditableDefinition(request.SecretName);
        var challengeValid = await sensitiveActionService.ValidateChallengeAsync(
            actor,
            request.ChallengeId,
            AdminSensitiveActionNames.SecuritySecretReset,
            definition.Name,
            cancellationToken).ConfigureAwait(false);
        if (!challengeValid)
        {
            throw new InvalidOperationException("敏感配置保存确认已失效，请重新确认。");
        }

        var normalizedValue = NormalizeSecretUpdateValue(definition, request.NewValue, request.ClearValue);
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var appSettingsPath = GetAppSettingsPath();
            if (!File.Exists(appSettingsPath))
            {
                throw new FileNotFoundException("未找到后台配置文件。", appSettingsPath);
            }

            var jsonText = await File.ReadAllTextAsync(appSettingsPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
            var currentSnapshot = ReadSecretSnapshotFromJson(jsonText, definition);
            if (!HasSecretValueChanged(currentSnapshot, normalizedValue, request.ClearValue))
            {
                throw new InvalidOperationException("输入值与当前配置一致，无需保存。");
            }

            var backup = await backupService.BackupFileAsync(
                appSettingsPath,
                "admin-secret-save-" + MakeSafeReasonName(definition.Name),
                cancellationToken).ConfigureAwait(false);
            var updatedJson = request.ClearValue
                ? UpdateSecretValues(jsonText, GetClearJsonPaths(definition), string.Empty)
                : UpdateSecretValue(jsonText, definition.JsonPath, normalizedValue ?? string.Empty);
            await File.WriteAllTextAsync(appSettingsPath, updatedJson, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);

            var afterMaskedValue = request.ClearValue ? GetClearedDisplayValue(definition) : MaskSecret(normalizedValue);
            await auditSink.AppendAsync(new AdminAuditRecordDto
            {
                OccurredAtUtc = DateTimeOffset.UtcNow,
                Actor = actor,
                ClientIp = clientIp,
                Action = "UpdateAdminSecret",
                Target = definition.Name,
                Result = "Success",
                Detail = "已保存敏感配置并生成写前备份；记录仅记录脱敏值。",
                BeforeSnapshot = currentSnapshot.DisplayValue,
                AfterSnapshot = afterMaskedValue,
                Diff = "Backup=" + backup.BackupPath
                    + "; RequiresRestart=" + definition.RequiresRestart.ToString()
                    + "; Validation=" + definition.ValidationMode
            }, cancellationToken).ConfigureAwait(false);

            return new AdminSecretUpdateResultDto
            {
                SecretName = definition.Name,
                DisplayValue = afterMaskedValue,
                UpdatedAtUtc = DateTimeOffset.UtcNow,
                BackupPath = backup.BackupPath,
                RequiresRestart = definition.RequiresRestart,
                Message = definition.RequiresRestart
                    ? "已保存，重启 AdminWeb 后生效。"
                    : "已保存。"
            };
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask<AdminSecretResetResultDto> ResetManagementKeyAsync(string actor, string? clientIp, string challengeId, CancellationToken cancellationToken = default)
    {
        var definition = AppSettingsSecretDefinitions.First(static item => item.Name == "Admin.ManagementKey");
        var challengeValid = await sensitiveActionService.ValidateChallengeAsync(
            actor,
            challengeId,
            AdminSensitiveActionNames.SecuritySecretReset,
            definition.Name,
            cancellationToken).ConfigureAwait(false);
        if (!challengeValid)
        {
            throw new InvalidOperationException("敏感操作确认已失效，请重新确认。");
        }

        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var appSettingsPath = GetAppSettingsPath();
            if (!File.Exists(appSettingsPath))
            {
                throw new FileNotFoundException("未找到后台配置文件。", appSettingsPath);
            }

            var backup = await backupService.BackupFileAsync(appSettingsPath, "reset-management-key", cancellationToken).ConfigureAwait(false);
            var jsonText = await File.ReadAllTextAsync(appSettingsPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
            var newValue = GenerateSecretValue();
            var oldMaskedValue = MaskSecret(ReadSecretValueFromJson(jsonText, definition.JsonPath));
            var updatedJson = UpdateSecretValue(jsonText, definition.JsonPath, newValue);
            await File.WriteAllTextAsync(appSettingsPath, updatedJson, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);

            await auditSink.AppendAsync(new AdminAuditRecordDto
            {
                OccurredAtUtc = DateTimeOffset.UtcNow,
                Actor = actor,
                ClientIp = clientIp,
                Action = "ResetManagementKey",
                Target = definition.Name,
                Result = "Success",
                Detail = "已更新后台管理密钥并生成配置备份。",
                BeforeSnapshot = oldMaskedValue,
                AfterSnapshot = MaskSecret(newValue),
                Diff = "Backup=" + backup.BackupPath + "; RequiresRestart=True"
            }, cancellationToken).ConfigureAwait(false);

            return new AdminSecretResetResultDto
            {
                SecretName = definition.Name,
                NewValue = newValue,
                ResetAtUtc = DateTimeOffset.UtcNow
            };
        }
        finally
        {
            gate.Release();
        }
    }

    private IEnumerable<AdminSecretEntryDto> ReadDatabaseConnectionEntries()
    {
        var runtimeFiles = new[]
        {
            ("GameSvr", Path.Combine(options.BuildRoot, "Mir200", "Server.conf")),
            ("DBSvr", Path.Combine(options.BuildRoot, "DBServer", "dbsvr.conf")),
            ("LoginSvr", Path.Combine(options.BuildRoot, "LoginSrv", "Logsrv.conf"))
        };

        foreach (var runtimeFile in runtimeFiles)
        {
            if (!File.Exists(runtimeFile.Item2))
            {
                continue;
            }

            var text = File.ReadAllText(runtimeFile.Item2, Encoding.UTF8);
            var sqlite = AdminStartupCheckService.ReadMaskedIniValue(text, "DataBase", "SqliteConnectionString", "SqliteConnctionString");
            var mysql = AdminStartupCheckService.ReadMaskedIniValue(text, "DataBase", "ConnectionString", "ConnctionString");

            if (!string.IsNullOrWhiteSpace(sqlite))
            {
                yield return new AdminSecretEntryDto
                {
                    Name = runtimeFile.Item1 + ".SqliteConnectionString",
                    Category = "数据库凭据",
                    Source = Path.GetRelativePath(options.BuildRoot, runtimeFile.Item2),
                    DisplayValue = sqlite,
                    CanReset = false,
                    CanEdit = false,
                    CanClear = false,
                    AcceptsManualValue = false,
                    IsConfigured = true,
                    RequiresRestart = true,
                    ValidationMode = "配置中心数据库连接校验",
                    Notes = "只显示脱敏连接串，由配置中心数据库连接维护闭环统一保存。"
                };
            }

            if (!string.IsNullOrWhiteSpace(mysql))
            {
                yield return new AdminSecretEntryDto
                {
                    Name = runtimeFile.Item1 + ".MySqlConnectionString",
                    Category = "数据库凭据",
                    Source = Path.GetRelativePath(options.BuildRoot, runtimeFile.Item2),
                    DisplayValue = mysql,
                    CanReset = false,
                    CanEdit = false,
                    CanClear = false,
                    AcceptsManualValue = false,
                    IsConfigured = true,
                    RequiresRestart = true,
                    ValidationMode = "配置中心数据库连接校验",
                    Notes = "只显示脱敏连接串，由配置中心数据库连接维护闭环统一保存。"
                };
            }
        }
    }

    private AdminSecretEntryDto ToSecretEntry(AdminSecretDefinition definition)
    {
        var snapshot = ReadAdminSecretSnapshotFromAppSettings(definition);
        return new AdminSecretEntryDto
        {
            Name = definition.Name,
            Category = definition.Category,
            Source = definition.Source,
            DisplayValue = snapshot.DisplayValue,
            CanReset = definition.CanReset,
            CanEdit = definition.CanEdit,
            CanClear = definition.CanClear,
            AcceptsManualValue = definition.AcceptsManualValue,
            IsConfigured = snapshot.IsConfigured,
            RequiresRestart = definition.RequiresRestart,
            ValidationMode = definition.ValidationMode,
            Notes = definition.Notes
        };
    }

    private static AdminSecretDefinition GetEditableDefinition(string? secretName)
    {
        var definition = AppSettingsSecretDefinitions.FirstOrDefault(item =>
            string.Equals(item.Name, (secretName ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase));
        if (definition is null)
        {
            throw new ArgumentException("未知敏感配置项。", nameof(secretName));
        }

        if (!definition.CanEdit)
        {
            throw new InvalidOperationException("该敏感配置项不支持后台手动保存。");
        }

        return definition;
    }

    private static string? NormalizeSecretUpdateValue(AdminSecretDefinition definition, string? value, bool clearValue)
    {
        if (clearValue)
        {
            if (!definition.CanClear)
            {
                throw new InvalidOperationException("该敏感配置项不允许清空。");
            }

            return null;
        }

        if (!definition.AcceptsManualValue)
        {
            throw new InvalidOperationException("该敏感配置项仅支持清空，不能在后台设置新值。");
        }

        var normalized = (value ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("新密钥值不能为空。", nameof(value));
        }

        if (normalized.Length < definition.MinimumLength)
        {
            throw new ArgumentException("新密钥值长度不足，至少需要 " + definition.MinimumLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + " 个字符。", nameof(value));
        }

        if (normalized.Length > 4096)
        {
            throw new ArgumentException("新密钥值过长。", nameof(value));
        }

        if (normalized.Any(char.IsWhiteSpace))
        {
            throw new ArgumentException("密钥值不能包含空白字符。", nameof(value));
        }

        return normalized;
    }

    private AdminSecretSnapshot ReadAdminSecretSnapshotFromAppSettings(AdminSecretDefinition definition)
    {
        if (IsGameServerTokenDefinition(definition))
        {
            var token = ReadGameServerAdminApiToken();
            return new AdminSecretSnapshot(token, MaskSecret(token), !string.IsNullOrWhiteSpace(token));
        }

        var appSettingsPath = GetAppSettingsPath();
        if (!File.Exists(appSettingsPath))
        {
            return new AdminSecretSnapshot(null, "未配置", false);
        }

        return ReadSecretSnapshotFromJson(File.ReadAllText(appSettingsPath, Encoding.UTF8), definition);
    }

    private static AdminSecretSnapshot ReadSecretSnapshotFromJson(string jsonText, AdminSecretDefinition definition)
    {
        if (IsBootstrapAdminDefinition(definition))
        {
            var userName = ReadSecretValueFromJson(jsonText, BootstrapAdminUserNameJsonPath);
            var password = ReadSecretValueFromJson(jsonText, BootstrapAdminPasswordJsonPath);
            return new AdminSecretSnapshot(
                password,
                FormatBootstrapAdminDisplay(userName, password),
                !string.IsNullOrWhiteSpace(userName) || !string.IsNullOrWhiteSpace(password));
        }

        var value = ReadSecretValueFromJson(jsonText, definition.JsonPath);
        return new AdminSecretSnapshot(value, MaskSecret(value), !string.IsNullOrWhiteSpace(value));
    }

    private static bool HasSecretValueChanged(AdminSecretSnapshot currentSnapshot, string? normalizedValue, bool clearValue)
    {
        return clearValue
            ? currentSnapshot.IsConfigured
            : !string.Equals(currentSnapshot.PrimaryValue ?? string.Empty, normalizedValue ?? string.Empty, StringComparison.Ordinal);
    }

    private static string GetClearedDisplayValue(AdminSecretDefinition definition)
    {
        return IsBootstrapAdminDefinition(definition) ? "未配置" : MaskSecret(null);
    }

    private static string BuildClearValidationSummary(AdminSecretDefinition definition)
    {
        return IsBootstrapAdminDefinition(definition)
            ? "已确认将清空部署期引导用户名和口令。"
            : "已确认将清空该密钥值。";
    }

    private static string FormatBootstrapAdminDisplay(string? userName, string? password)
    {
        if (string.IsNullOrWhiteSpace(userName) && string.IsNullOrWhiteSpace(password))
        {
            return "未配置";
        }

        var userNameDisplay = string.IsNullOrWhiteSpace(userName) ? "未配置" : userName.Trim();
        return "用户名：" + userNameDisplay + " / 口令：" + MaskSecret(password);
    }

    private static bool IsBootstrapAdminDefinition(AdminSecretDefinition definition)
    {
        return string.Equals(definition.Name, "Admin.BootstrapAdmin", StringComparison.Ordinal);
    }

    private IReadOnlyList<string> BuildUpdateWarnings(AdminSecretDefinition definition, string? normalizedValue)
    {
        var warnings = new List<string>();
        if (string.IsNullOrWhiteSpace(normalizedValue))
        {
            warnings.Add("保存后该配置项将变为未配置，依赖它的后台能力会暂停或报黄色可用性提示。");
        }

        if (definition.RequiresRestart)
        {
            warnings.Add("当前后台服务启动时已读取配置，保存后需要重启 AdminWeb 才会让运行中代理和后台服务使用新值。");
        }

        return warnings;
    }

    private static string MaskSecret(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "未配置";
        }

        if (value.Length <= 6)
        {
            return "***";
        }

        return value[..3] + "***" + value[^3..];
    }

    private static string GenerateSecretValue()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
    }

    private string? ReadAdminSecretFromAppSettings(AdminSecretDefinition definition)
    {
        return ReadAdminSecretFromAppSettings(definition.Name);
    }

    private string? ReadAdminSecretFromAppSettings(string secretName)
    {
        var definition = AppSettingsSecretDefinitions.FirstOrDefault(item =>
            string.Equals(item.Name, secretName, StringComparison.OrdinalIgnoreCase));
        if (definition is null)
        {
            return null;
        }

        if (IsGameServerTokenDefinition(definition))
        {
            return ReadGameServerAdminApiToken();
        }

        var appSettingsPath = GetAppSettingsPath();
        if (!File.Exists(appSettingsPath))
        {
            return null;
        }

        return ReadSecretValueFromJson(File.ReadAllText(appSettingsPath, Encoding.UTF8), definition.JsonPath);
    }

    private string ReadGameServerAdminApiToken()
    {
        var tokenFilePath = GameServerAdminApiTokenFile.ResolveBuildRootTokenFilePath(options.BuildRoot);
        return GameServerAdminApiTokenFile.ResolveToken(null, tokenFilePath);
    }

    private static bool IsGameServerTokenDefinition(AdminSecretDefinition definition)
    {
        return definition.Name is "Admin.GameServerRuntime.AdminApiToken" or "Admin.GameServerLogStream.AdminApiToken";
    }

    private static string? ReadSecretValueFromJson(string jsonText, IReadOnlyList<string> path)
    {
        using var document = JsonDocument.Parse(jsonText);
        var current = document.RootElement;
        foreach (var segment in path)
        {
            if (current.ValueKind != JsonValueKind.Object
                || !current.TryGetProperty(segment, out current))
            {
                return null;
            }
        }

        if (current.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var value = current.GetString();
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private string GetAppSettingsPath()
    {
        return AdminPathGuard.RequirePathUnderRoot(
            options.BuildRoot,
            Path.Combine(options.BuildRoot, "AdminWeb", "appsettings.json"));
    }

    private static string UpdateSecretValue(string jsonText, IReadOnlyList<string> path, string value)
    {
        return UpdateSecretValues(jsonText, [path], value);
    }

    private static string UpdateSecretValues(string jsonText, IEnumerable<IReadOnlyList<string>> paths, string value)
    {
        var root = JsonNode.Parse(jsonText)?.AsObject()
            ?? throw new InvalidOperationException("后台配置文件不是有效 JSON 对象。");
        foreach (var path in paths)
        {
            SetSecretValue(root, path, value);
        }

        return root.ToJsonString(AppSettingsJsonOptions) + Environment.NewLine;
    }

    private static void SetSecretValue(JsonObject root, IReadOnlyList<string> path, string value)
    {
        var current = root;
        for (var i = 0; i < path.Count - 1; i++)
        {
            var segment = path[i];
            if (current[segment] is not JsonObject next)
            {
                next = new JsonObject();
                current[segment] = next;
            }

            current = next;
        }

        current[path[^1]] = value;
    }

    private static IReadOnlyList<IReadOnlyList<string>> GetClearJsonPaths(AdminSecretDefinition definition)
    {
        return IsBootstrapAdminDefinition(definition)
            ? [BootstrapAdminUserNameJsonPath, BootstrapAdminPasswordJsonPath]
            : [definition.JsonPath];
    }

    private static string MakeSafeReasonName(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            builder.Append(char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : '-');
        }

        return builder.ToString().Trim('-');
    }

    private sealed record AdminSecretDefinition(
        string Name,
        string Category,
        string[] JsonPath,
        string Source,
        bool CanReset,
        bool CanEdit,
        bool CanClear,
        bool AcceptsManualValue,
        int MinimumLength,
        bool RequiresRestart,
        string ValidationMode,
        string Notes);

    private sealed record AdminSecretSnapshot(
        string? PrimaryValue,
        string DisplayValue,
        bool IsConfigured);
}
