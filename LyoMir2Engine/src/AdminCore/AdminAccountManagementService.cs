using System.Data.Common;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AdminContracts;
using Microsoft.Data.Sqlite;
using MySqlConnector;

namespace AdminCore;

public sealed class AdminAccountManagementService : IAdminAccountManagementService
{
    private const int DefaultTake = 50;
    private const int MaxTake = 200;
    private const string AccountTableName = "TBL_ACCOUNT";
    private const string CharacterTableName = "TBL_CHARACTER";
    private const string DefaultSqliteConnectionString = "Data Source=..\\Mir2.db;Cache=Shared;Mode=ReadWriteCreate;";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly string[] LoginConfigCandidates =
    [
        Path.Combine("LoginSrv", "Logsrv.conf"),
        Path.Combine("LoginSvr", "Logsrv.conf")
    ];

    private readonly AdminProjectOptions options;
    private readonly IAdminAuditSink auditSink;

    public AdminAccountManagementService(AdminProjectOptions options, IAdminAuditSink auditSink)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
    }

    public async ValueTask<AdminAccountSearchResultDto> SearchAccountsAsync(
        string? keyword,
        string? status,
        int? take,
        CancellationToken cancellationToken = default)
    {
        var source = ResolveAccountDatabaseSource();
        var normalizedTake = NormalizeTake(take);
        var normalizedKeyword = NormalizeKeyword(keyword);
        var normalizedStatus = NormalizeStatus(status);

        if (source.Provider == AccountDatabaseProvider.Sqlite
            && !string.IsNullOrWhiteSpace(source.SqliteFilePath)
            && !File.Exists(source.SqliteFilePath))
        {
            return new AdminAccountSearchResultDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Provider = source.DisplayProvider,
                SourceName = source.SourceName,
                SourceStatus = "未发现账号库",
                Keyword = normalizedKeyword,
                Status = normalizedStatus,
                Take = normalizedTake
            };
        }

        await using var connection = CreateConnection(source);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        if (!await TableExistsAsync(connection, source, AccountTableName, cancellationToken).ConfigureAwait(false))
        {
            return new AdminAccountSearchResultDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Provider = source.DisplayProvider,
                SourceName = source.SourceName,
                SourceStatus = "未发现账号表",
                Keyword = normalizedKeyword,
                Status = normalizedStatus,
                Take = normalizedTake
            };
        }

        var stats = await ReadAccountStatsAsync(connection, normalizedKeyword, cancellationToken).ConfigureAwait(false);
        var items = await ReadAccountItemsAsync(connection, normalizedKeyword, normalizedStatus, normalizedTake, cancellationToken).ConfigureAwait(false);
        var characterCountAvailable = await FillCharacterCountsAsync(connection, source, items, cancellationToken).ConfigureAwait(false);

        return new AdminAccountSearchResultDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Provider = source.DisplayProvider,
            SourceName = source.SourceName,
            SourceStatus = "可用",
            Keyword = normalizedKeyword,
            Status = normalizedStatus,
            Take = normalizedTake,
            TotalMatchedCount = normalizedStatus switch
            {
                "Active" => stats.ActiveCount,
                "Disabled" => stats.DisabledCount,
                _ => stats.TotalCount
            },
            ActiveCount = stats.ActiveCount,
            DisabledCount = stats.DisabledCount,
            ReturnedCount = items.Count,
            CharacterCountAvailable = characterCountAvailable,
            Items = items
        };
    }

    public async ValueTask<AdminAccountDetailDto> GetAccountAsync(
        string account,
        CancellationToken cancellationToken = default)
    {
        var normalizedAccount = NormalizeAccount(account);
        var source = ResolveAccountDatabaseSource();
        await using var connection = await OpenExistingAccountDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var item = await ReadAccountByLoginIdAsync(connection, normalizedAccount, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("未找到指定账号。");
        var detailItems = new List<AdminAccountListItemDto> { item };
        var characterCountAvailable = await FillCharacterCountsAsync(connection, source, detailItems, cancellationToken).ConfigureAwait(false);
        item = detailItems[0];
        var detail = await ReadAccountDetailFieldsAsync(connection, normalizedAccount, item, characterCountAvailable, cancellationToken).ConfigureAwait(false);
        return detail;
    }

    public async ValueTask<AdminAccountOperationResultDto> ChangeStatusAsync(
        string actor,
        string? clientIp,
        string account,
        AdminAccountStatusChangeRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedAccount = NormalizeAccount(account);
        var reason = NormalizeReason(request.Reason, "封禁或解封原因不能为空。");
        var source = ResolveAccountDatabaseSource();
        await using var connection = await OpenExistingAccountDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var before = await ReadAccountByLoginIdAsync(connection, normalizedAccount, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("未找到指定账号。");
        var backup = await BackupAccountRowsAsync(connection, source, normalizedAccount, cancellationToken).ConfigureAwait(false);
        var updatedRows = await ExecuteAccountUpdateAsync(
            connection,
            "UPDATE " + QuoteIdentifier(source, AccountTableName)
                + " SET " + QuoteIdentifier(source, "FLD_DELETED") + "=@deleted, "
                + QuoteIdentifier(source, "FLD_LASTUPDATE") + "=@lastUpdate WHERE LOWER("
                + QuoteIdentifier(source, "FLD_LOGINID") + ")=LOWER(@loginId);",
            command =>
            {
                AddParameter(command, "@deleted", request.IsDisabled ? 1 : 0);
                AddParameter(command, "@lastUpdate", DateTime.Now);
                AddParameter(command, "@loginId", normalizedAccount);
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("账号状态更新失败。");
        }

        var after = await ReadAccountByLoginIdAsync(connection, normalizedAccount, cancellationToken).ConfigureAwait(false);
        var operation = request.IsDisabled ? "封禁账号" : "解封账号";
        var message = operation + "已完成：" + normalizedAccount;
        await WriteOperationAuditAsync(
            actor,
            clientIp,
            operation,
            normalizedAccount,
            "Success",
            reason,
            before,
            after,
            backup,
            cancellationToken).ConfigureAwait(false);

        return BuildOperationResult(normalizedAccount, operation, message, backup);
    }

    public async ValueTask<AdminAccountOperationResultDto> ChangePasswordAsync(
        string actor,
        string? clientIp,
        string account,
        AdminAccountPasswordChangeRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedAccount = NormalizeAccount(account);
        var newPassword = NormalizePassword(request.NewPassword);
        var reason = NormalizeReason(request.Reason, "改密原因不能为空。");
        var source = ResolveAccountDatabaseSource();
        await using var connection = await OpenExistingAccountDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var before = await ReadAccountByLoginIdAsync(connection, normalizedAccount, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("未找到指定账号。");
        var backup = await BackupAccountRowsAsync(connection, source, normalizedAccount, cancellationToken).ConfigureAwait(false);
        var updatedRows = await ExecuteAccountUpdateAsync(
            connection,
            "UPDATE " + QuoteIdentifier(source, AccountTableName)
                + " SET " + QuoteIdentifier(source, "FLD_PASSWORD") + "=@password, "
                + QuoteIdentifier(source, "FLD_LASTUPDATE") + "=@lastUpdate WHERE LOWER("
                + QuoteIdentifier(source, "FLD_LOGINID") + ")=LOWER(@loginId);",
            command =>
            {
                AddParameter(command, "@password", newPassword);
                AddParameter(command, "@lastUpdate", DateTime.Now);
                AddParameter(command, "@loginId", normalizedAccount);
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("账号密码更新失败。");
        }

        var after = await ReadAccountByLoginIdAsync(connection, normalizedAccount, cancellationToken).ConfigureAwait(false);
        const string operation = "修改账号密码";
        var message = "账号密码已更新：" + normalizedAccount;
        await WriteOperationAuditAsync(
            actor,
            clientIp,
            operation,
            normalizedAccount,
            "Success",
            reason + "；记录已隐藏新密码明文。",
            before,
            after,
            backup,
            cancellationToken).ConfigureAwait(false);

        return BuildOperationResult(normalizedAccount, operation, message, backup);
    }

    public async ValueTask<AdminAccountOperationResultDto> AddRemarkAsync(
        string actor,
        string? clientIp,
        string account,
        AdminAccountRemarkRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedAccount = NormalizeAccount(account);
        var remark = NormalizeRemark(request.Remark);
        var source = ResolveAccountDatabaseSource();
        await using var connection = await OpenExistingAccountDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var before = await ReadAccountByLoginIdAsync(connection, normalizedAccount, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("未找到指定账号。");

        const string operation = "记录账号备注";
        await WriteOperationAuditAsync(
            actor,
            clientIp,
            operation,
            normalizedAccount,
            "Success",
            remark,
            before,
            before,
            null,
            cancellationToken).ConfigureAwait(false);

        return new AdminAccountOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Account = normalizedAccount,
            Operation = operation,
            Result = "Success",
            Message = "账号备注已写入记录列表：" + normalizedAccount,
            BackupFileCount = 0
        };
    }

    private AccountDatabaseSource ResolveAccountDatabaseSource()
    {
        foreach (var relativePath in LoginConfigCandidates)
        {
            var configPath = Path.Combine(options.BuildRoot, relativePath);
            if (!File.Exists(configPath))
            {
                continue;
            }

            var text = File.ReadAllText(configPath, Encoding.UTF8);
            var provider = ReadIniValue(text, "DataBase", "DbType");
            if (string.Equals(provider, "MySql", StringComparison.OrdinalIgnoreCase)
                || string.Equals(provider, "MySQL", StringComparison.OrdinalIgnoreCase))
            {
                var connectionString = ReadIniValue(text, "DataBase", "ConnectionString", "ConnctionString");
                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    throw new InvalidOperationException("登录服务账号库已声明 MySQL，但连接配置为空。");
                }

                var builder = new MySqlConnectionStringBuilder(connectionString);
                return new AccountDatabaseSource(
                    AccountDatabaseProvider.MySql,
                    builder.ConnectionString,
                    string.IsNullOrWhiteSpace(builder.Database) ? "MySQL 账号库" : builder.Database,
                    "登录服务账号库");
            }

            var sqliteConnectionString = ReadIniValue(text, "DataBase", "SqliteConnctionString", "SqliteConnectionString")
                ?? DefaultSqliteConnectionString;
            var resolved = ResolveSqliteConnectionString(
                sqliteConnectionString,
                Path.GetDirectoryName(configPath) ?? options.BuildRoot,
                out var sqlitePath);
            return new AccountDatabaseSource(
                AccountDatabaseProvider.Sqlite,
                resolved,
                "SQLite 账号库",
                "登录服务账号库",
                sqlitePath);
        }

        var fallbackBase = Path.Combine(options.BuildRoot, "LoginSrv");
        var fallback = ResolveSqliteConnectionString(DefaultSqliteConnectionString, fallbackBase, out var fallbackPath);
        return new AccountDatabaseSource(
            AccountDatabaseProvider.Sqlite,
            fallback,
            "SQLite 账号库",
            "默认账号库",
            fallbackPath);
    }

    private static DbConnection CreateConnection(AccountDatabaseSource source)
    {
        return source.Provider == AccountDatabaseProvider.Sqlite
            ? new SqliteConnection(source.ConnectionString)
            : new MySqlConnection(source.ConnectionString);
    }

    private static async ValueTask<DbConnection> OpenExistingAccountDatabaseAsync(
        AccountDatabaseSource source,
        CancellationToken cancellationToken)
    {
        if (source.Provider == AccountDatabaseProvider.Sqlite
            && !string.IsNullOrWhiteSpace(source.SqliteFilePath)
            && !File.Exists(source.SqliteFilePath))
        {
            throw new FileNotFoundException("SQLite 账号库文件不存在。", source.SqliteFilePath);
        }

        var connection = CreateConnection(source);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            if (!await TableExistsAsync(connection, source, AccountTableName, cancellationToken).ConfigureAwait(false))
            {
                throw new InvalidOperationException("账号表尚未初始化，无法执行账号管理。");
            }

            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private static async ValueTask<AccountStats> ReadAccountStatsAsync(
        DbConnection connection,
        string keyword,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        var where = BuildKeywordWhere(command, keyword);
        command.CommandText = "SELECT COUNT(*) AS TotalCount, "
            + "SUM(CASE WHEN IFNULL(FLD_DELETED,0)=0 THEN 1 ELSE 0 END) AS ActiveCount, "
            + "SUM(CASE WHEN IFNULL(FLD_DELETED,0)<>0 THEN 1 ELSE 0 END) AS DisabledCount "
            + "FROM TBL_ACCOUNT " + where + ";";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return new AccountStats(0, 0, 0);
        }

        return new AccountStats(
            ReadInt32(reader, "TotalCount"),
            ReadInt32(reader, "ActiveCount"),
            ReadInt32(reader, "DisabledCount"));
    }

    private static async ValueTask<List<AdminAccountListItemDto>> ReadAccountItemsAsync(
        DbConnection connection,
        string keyword,
        string status,
        int take,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        var where = BuildKeywordWhere(command, keyword);
        var statusSql = status switch
        {
            "Active" => " AND IFNULL(FLD_DELETED,0)=0",
            "Disabled" => " AND IFNULL(FLD_DELETED,0)<>0",
            _ => string.Empty
        };
        if (where.Length == 0)
        {
            where = "WHERE 1=1";
        }

        AddParameter(command, "@take", take);
        command.CommandText = "SELECT Id, FLD_LOGINID, FLD_USERNAME, FLD_CREATEDATE, FLD_LASTUPDATE, "
            + "FLD_DELETED, FLD_ERRORCOUNT, FLD_PHONE, FLD_MOBILEPHONE, FLD_EMAIL "
            + "FROM TBL_ACCOUNT "
            + where
            + statusSql
            + " ORDER BY FLD_LASTUPDATE DESC, Id DESC LIMIT @take;";
        var items = new List<AdminAccountListItemDto>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            items.Add(ReadAccountListItem(reader));
        }

        return items;
    }

    private static async ValueTask<AdminAccountListItemDto?> ReadAccountByLoginIdAsync(
        DbConnection connection,
        string account,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, FLD_LOGINID, FLD_USERNAME, FLD_CREATEDATE, FLD_LASTUPDATE, "
            + "FLD_DELETED, FLD_ERRORCOUNT, FLD_PHONE, FLD_MOBILEPHONE, FLD_EMAIL "
            + "FROM TBL_ACCOUNT WHERE LOWER(FLD_LOGINID)=LOWER(@loginId) LIMIT 1;";
        AddParameter(command, "@loginId", account);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false)
            ? ReadAccountListItem(reader)
            : null;
    }

    private static async ValueTask<AdminAccountDetailDto> ReadAccountDetailFieldsAsync(
        DbConnection connection,
        string account,
        AdminAccountListItemDto item,
        bool characterCountAvailable,
        CancellationToken cancellationToken)
    {
        var quiz1 = string.Empty;
        var quiz2 = string.Empty;
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT FLD_PHONE, FLD_MOBILEPHONE, FLD_EMAIL, FLD_QUIZ1, FLD_QUIZ2 "
                + "FROM TBL_ACCOUNT WHERE LOWER(FLD_LOGINID)=LOWER(@loginId) LIMIT 1;";
            AddParameter(command, "@loginId", account);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                quiz1 = MaskText(ReadString(reader, "FLD_QUIZ1"));
                quiz2 = MaskText(ReadString(reader, "FLD_QUIZ2"));
            }
        }

        var characters = characterCountAvailable
            ? await ReadCharacterSummariesAsync(connection, account, cancellationToken).ConfigureAwait(false)
            : Array.Empty<AdminAccountCharacterSummaryDto>();

        return new AdminAccountDetailDto
        {
            Account = item with { CharacterCount = Math.Max(item.CharacterCount, characters.Count) },
            PhoneMasked = item.MaskedPhone,
            MobilePhoneMasked = item.MaskedMobilePhone,
            EmailMasked = item.MaskedEmail,
            Quiz1Masked = quiz1,
            Quiz2Masked = quiz2,
            CharacterCount = Math.Max(item.CharacterCount, characters.Count),
            Characters = characters
        };
    }

    private static async ValueTask<bool> FillCharacterCountsAsync(
        DbConnection connection,
        AccountDatabaseSource source,
        List<AdminAccountListItemDto> items,
        CancellationToken cancellationToken)
    {
        if (items.Count == 0)
        {
            return await TableExistsAsync(connection, source, CharacterTableName, cancellationToken).ConfigureAwait(false);
        }

        if (!await TableExistsAsync(connection, source, CharacterTableName, cancellationToken).ConfigureAwait(false))
        {
            return false;
        }

        await using var command = connection.CreateCommand();
        var parameterNames = new List<string>(items.Count);
        for (var index = 0; index < items.Count; index++)
        {
            var parameterName = "@account" + index.ToString(CultureInfo.InvariantCulture);
            AddParameter(command, parameterName, items[index].LoginId.ToLowerInvariant());
            parameterNames.Add(parameterName);
        }

        command.CommandText = "SELECT LOWER(FLD_LoginID) AS AccountKey, COUNT(*) AS CharacterCount "
            + "FROM TBL_CHARACTER WHERE IFNULL(FLD_Deleted,0)=0 AND LOWER(FLD_LoginID) IN ("
            + string.Join(",", parameterNames)
            + ") GROUP BY LOWER(FLD_LoginID);";
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            counts[ReadString(reader, "AccountKey")] = ReadInt32(reader, "CharacterCount");
        }

        for (var index = 0; index < items.Count; index++)
        {
            var key = items[index].LoginId.ToLowerInvariant();
            items[index] = items[index] with { CharacterCount = counts.TryGetValue(key, out var count) ? count : 0 };
        }

        return true;
    }

    private static async ValueTask<bool> FillCharacterCountsAsync(
        DbConnection connection,
        AccountDatabaseSource source,
        AdminAccountListItemDto[] items,
        CancellationToken cancellationToken)
    {
        var list = items.ToList();
        var available = await FillCharacterCountsAsync(connection, source, list, cancellationToken).ConfigureAwait(false);
        if (list.Count == items.Length)
        {
            for (var index = 0; index < items.Length; index++)
            {
                items[index] = list[index];
            }
        }

        return available;
    }

    private static async ValueTask<IReadOnlyList<AdminAccountCharacterSummaryDto>> ReadCharacterSummariesAsync(
        DbConnection connection,
        string account,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, FLD_CharName, FLD_Level, FLD_MapName, FLD_CX, FLD_CY, FLD_Deleted "
            + "FROM TBL_CHARACTER WHERE LOWER(FLD_LoginID)=LOWER(@loginId) "
            + "ORDER BY IFNULL(FLD_Deleted,0), Id LIMIT 12;";
        AddParameter(command, "@loginId", account);
        var items = new List<AdminAccountCharacterSummaryDto>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            items.Add(new AdminAccountCharacterSummaryDto
            {
                Id = ReadInt64(reader, "Id"),
                CharacterName = ReadString(reader, "FLD_CharName"),
                Level = ReadInt32(reader, "FLD_Level"),
                MapName = ReadString(reader, "FLD_MapName"),
                X = ReadInt32(reader, "FLD_CX"),
                Y = ReadInt32(reader, "FLD_CY"),
                IsDeleted = ReadBoolean(reader, "FLD_Deleted")
            });
        }

        return items;
    }

    private static AdminAccountListItemDto ReadAccountListItem(DbDataReader reader)
    {
        return new AdminAccountListItemDto
        {
            Id = ReadInt64(reader, "Id"),
            LoginId = ReadString(reader, "FLD_LOGINID"),
            UserName = ReadString(reader, "FLD_USERNAME"),
            IsDisabled = ReadBoolean(reader, "FLD_DELETED"),
            ErrorCount = ReadInt32(reader, "FLD_ERRORCOUNT"),
            CreatedAtUtc = ReadDateTimeOffset(reader, "FLD_CREATEDATE"),
            LastUpdatedAtUtc = ReadDateTimeOffset(reader, "FLD_LASTUPDATE"),
            MaskedPhone = MaskPhone(ReadString(reader, "FLD_PHONE")),
            MaskedMobilePhone = MaskPhone(ReadString(reader, "FLD_MOBILEPHONE")),
            MaskedEmail = MaskEmail(ReadString(reader, "FLD_EMAIL"))
        };
    }

    private async ValueTask<AdminBackupRecordDto?> BackupAccountRowsAsync(
        DbConnection connection,
        AccountDatabaseSource source,
        string account,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM " + QuoteIdentifier(source, AccountTableName)
            + " WHERE LOWER(" + QuoteIdentifier(source, "FLD_LOGINID") + ")=LOWER(@loginId);";
        AddParameter(command, "@loginId", account);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        var backupDirectory = Path.Combine(options.BackupRoot, timestamp + "-account-management-presave");
        Directory.CreateDirectory(backupDirectory);
        var backupPath = Path.Combine(backupDirectory, "account-" + MakeSafeFileName(account) + ".sql");
        var rowCount = 0;
        await using (var stream = File.Create(backupPath))
        await using (var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
        {
            await writer.WriteLineAsync("-- LyoMir2 AdminWeb account recovery package").ConfigureAwait(false);
            await writer.WriteLineAsync("-- Provider: " + source.DisplayProvider).ConfigureAwait(false);
            await writer.WriteLineAsync("-- Account: " + account).ConfigureAwait(false);
            await writer.WriteLineAsync("-- CreatedUtc: " + DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture)).ConfigureAwait(false);
            await writer.WriteLineAsync().ConfigureAwait(false);
            await writer.WriteLineAsync("DELETE FROM " + QuoteIdentifier(source, AccountTableName)
                + " WHERE LOWER(" + QuoteIdentifier(source, "FLD_LOGINID") + ")=LOWER("
                + FormatSqlLiteral(source, account) + ");").ConfigureAwait(false);

            var columns = Enumerable.Range(0, reader.FieldCount)
                .Select(reader.GetName)
                .ToArray();
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var values = new string[reader.FieldCount];
                for (var index = 0; index < reader.FieldCount; index++)
                {
                    values[index] = FormatSqlLiteral(source, reader.GetValue(index));
                }

                await writer.WriteLineAsync("INSERT INTO "
                    + QuoteIdentifier(source, AccountTableName)
                    + " ("
                    + string.Join(", ", columns.Select(column => QuoteIdentifier(source, column)))
                    + ") VALUES ("
                    + string.Join(", ", values)
                    + ");").ConfigureAwait(false);
                rowCount++;
            }
        }

        if (rowCount == 0)
        {
            TryDeleteFile(backupPath);
            return null;
        }

        var info = new FileInfo(backupPath);
        return new AdminBackupRecordDto
        {
            CreatedAtUtc = DateTimeOffset.UtcNow,
            SourcePath = source.SourceName + ":账号:" + account,
            BackupPath = backupPath,
            Sha256 = await ComputeSha256Async(backupPath, cancellationToken).ConfigureAwait(false),
            SizeBytes = info.Length
        };
    }

    private static async ValueTask<int> ExecuteAccountUpdateAsync(
        DbConnection connection,
        string sql,
        Action<DbCommand> configure,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        configure(command);
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask WriteOperationAuditAsync(
        string actor,
        string? clientIp,
        string operation,
        string account,
        string result,
        string detail,
        AdminAccountListItemDto? before,
        AdminAccountListItemDto? after,
        AdminBackupRecordDto? backup,
        CancellationToken cancellationToken)
    {
        var beforeSnapshot = before is null
            ? null
            : JsonSerializer.Serialize(new
            {
                before.LoginId,
                before.UserName,
                before.IsDisabled,
                before.ErrorCount,
                before.CreatedAtUtc,
                before.LastUpdatedAtUtc,
                before.CharacterCount
            }, JsonOptions);
        var afterSnapshot = JsonSerializer.Serialize(new
        {
            Account = after is null
                ? null
                : new
                {
                    after.LoginId,
                    after.UserName,
                    after.IsDisabled,
                    after.ErrorCount,
                    after.CreatedAtUtc,
                    after.LastUpdatedAtUtc,
                    after.CharacterCount
                },
            Backup = backup is null
                ? null
                : new
                {
                    backup.CreatedAtUtc,
                    backup.SourcePath,
                    backup.BackupPath,
                    backup.Sha256,
                    backup.SizeBytes
                }
        }, JsonOptions);

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = operation,
            Target = "账号:" + account,
            Result = result,
            Detail = detail,
            BeforeSnapshot = beforeSnapshot,
            AfterSnapshot = afterSnapshot
        }, cancellationToken).ConfigureAwait(false);
    }

    private static AdminAccountOperationResultDto BuildOperationResult(
        string account,
        string operation,
        string message,
        AdminBackupRecordDto? backup)
    {
        return new AdminAccountOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Account = account,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    private static async ValueTask<bool> TableExistsAsync(
        DbConnection connection,
        AccountDatabaseSource source,
        string tableName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        if (source.Provider == AccountDatabaseProvider.Sqlite)
        {
            command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND lower(name)=lower(@tableName);";
            AddParameter(command, "@tableName", tableName);
        }
        else
        {
            command.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME=@tableName;";
            AddParameter(command, "@tableName", tableName);
        }

        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is not null && value is not DBNull && Convert.ToInt32(value, CultureInfo.InvariantCulture) > 0;
    }

    private static string BuildKeywordWhere(DbCommand command, string keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return string.Empty;
        }

        AddParameter(command, "@keyword", "%" + keyword.ToLowerInvariant() + "%");
        return "WHERE (LOWER(IFNULL(FLD_LOGINID,'')) LIKE @keyword OR LOWER(IFNULL(FLD_USERNAME,'')) LIKE @keyword)";
    }

    private static void AddParameter(DbCommand command, string name, object? value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value ?? DBNull.Value;
        command.Parameters.Add(parameter);
    }

    private static string NormalizeAccount(string value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("账号不能为空。");
        }

        if (normalized.Length > 128 || normalized.Any(char.IsControl))
        {
            throw new ArgumentException("账号长度或字符不符合要求。");
        }

        return normalized;
    }

    private static string NormalizeKeyword(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (normalized.Length > 128 || normalized.Any(char.IsControl))
        {
            throw new ArgumentException("查询关键字长度或字符不符合要求。");
        }

        return normalized;
    }

    private static int NormalizeTake(int? value)
    {
        return Math.Clamp(value.GetValueOrDefault(DefaultTake), 1, MaxTake);
    }

    private static string NormalizeStatus(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.Equals(normalized, "Active", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "正常", StringComparison.OrdinalIgnoreCase))
        {
            return "Active";
        }

        if (string.Equals(normalized, "Disabled", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "封禁", StringComparison.OrdinalIgnoreCase))
        {
            return "Disabled";
        }

        return "All";
    }

    private static string NormalizeReason(string? value, string emptyMessage)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException(emptyMessage);
        }

        if (normalized.Length > 500 || normalized.Any(char.IsControl))
        {
            throw new ArgumentException("原因长度或字符不符合要求。");
        }

        return normalized;
    }

    private static string NormalizeRemark(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("备注内容不能为空。");
        }

        if (normalized.Length > 1000 || normalized.Any(ch => char.IsControl(ch) && ch is not '\r' and not '\n' and not '\t'))
        {
            throw new ArgumentException("备注长度或字符不符合要求。");
        }

        return normalized;
    }

    private static string NormalizePassword(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (normalized.Length < 3)
        {
            throw new ArgumentException("新密码长度至少 3 位。");
        }

        if (normalized.Length > 128 || normalized.Any(char.IsControl))
        {
            throw new ArgumentException("新密码长度或字符不符合要求。");
        }

        return normalized;
    }

    private static string ResolveSqliteConnectionString(string connectionString, string baseDirectory, out string sqliteFilePath)
    {
        var builder = new DbConnectionStringBuilder
        {
            ConnectionString = string.IsNullOrWhiteSpace(connectionString) ? DefaultSqliteConnectionString : connectionString
        };
        var dataSourceKey = builder.Keys.Cast<string>().FirstOrDefault(static key =>
            string.Equals(key, "Data Source", StringComparison.OrdinalIgnoreCase)
            || string.Equals(key, "DataSource", StringComparison.OrdinalIgnoreCase));
        if (string.IsNullOrWhiteSpace(dataSourceKey))
        {
            dataSourceKey = "Data Source";
            builder[dataSourceKey] = "..\\Mir2.db";
        }

        var dataSource = Convert.ToString(builder[dataSourceKey], CultureInfo.InvariantCulture) ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(dataSource)
            && !string.Equals(dataSource, ":memory:", StringComparison.OrdinalIgnoreCase)
            && !Path.IsPathRooted(dataSource))
        {
            dataSource = Path.GetFullPath(Path.Combine(baseDirectory, dataSource));
            builder[dataSourceKey] = dataSource;
        }

        sqliteFilePath = dataSource;
        return builder.ConnectionString;
    }

    private static string? ReadIniValue(string text, string section, params string[] keys)
    {
        foreach (var key in keys)
        {
            var value = ReadIniValue(text, section, key);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return null;
    }

    private static string? ReadIniValue(string text, string section, string key)
    {
        var inSection = false;
        using var reader = new StringReader(text);
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith(";", StringComparison.Ordinal))
            {
                continue;
            }

            if (trimmed.StartsWith("[", StringComparison.Ordinal) && trimmed.EndsWith("]", StringComparison.Ordinal))
            {
                inSection = trimmed[1..^1].Equals(section, StringComparison.OrdinalIgnoreCase);
                continue;
            }

            if (!inSection)
            {
                continue;
            }

            var equals = trimmed.IndexOf('=');
            if (equals <= 0)
            {
                continue;
            }

            if (trimmed[..equals].Trim().Equals(key, StringComparison.OrdinalIgnoreCase))
            {
                return trimmed[(equals + 1)..].Trim();
            }
        }

        return null;
    }

    private static int ReadInt32(DbDataReader reader, string columnName)
    {
        var value = ReadValue(reader, columnName);
        return value is null || value is DBNull ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
    }

    private static long ReadInt64(DbDataReader reader, string columnName)
    {
        var value = ReadValue(reader, columnName);
        return value is null || value is DBNull ? 0 : Convert.ToInt64(value, CultureInfo.InvariantCulture);
    }

    private static bool ReadBoolean(DbDataReader reader, string columnName)
    {
        return ReadInt32(reader, columnName) != 0;
    }

    private static string ReadString(DbDataReader reader, string columnName)
    {
        var value = ReadValue(reader, columnName);
        return value is null || value is DBNull ? string.Empty : Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static DateTimeOffset? ReadDateTimeOffset(DbDataReader reader, string columnName)
    {
        var value = ReadValue(reader, columnName);
        if (value is null || value is DBNull)
        {
            return null;
        }

        if (value is DateTime dateTime)
        {
            return new DateTimeOffset(DateTime.SpecifyKind(dateTime, DateTimeKind.Local)).ToUniversalTime();
        }

        var text = Convert.ToString(value, CultureInfo.InvariantCulture);
        if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var offset))
        {
            return offset.ToUniversalTime();
        }

        return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var parsed)
            ? new DateTimeOffset(DateTime.SpecifyKind(parsed, DateTimeKind.Local)).ToUniversalTime()
            : null;
    }

    private static object? ReadValue(DbDataReader reader, string columnName)
    {
        var ordinal = reader.GetOrdinal(columnName);
        return reader.IsDBNull(ordinal) ? null : reader.GetValue(ordinal);
    }

    private static string MaskPhone(string value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (normalized.Length <= 4)
        {
            return string.IsNullOrWhiteSpace(normalized) ? "-" : "****";
        }

        return normalized[..Math.Min(3, normalized.Length)] + "****" + normalized[^Math.Min(4, normalized.Length)..];
    }

    private static string MaskEmail(string value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return "-";
        }

        var at = normalized.IndexOf('@');
        if (at <= 1)
        {
            return "***";
        }

        return normalized[0] + "***" + normalized[at..];
    }

    private static string MaskText(string value)
    {
        var normalized = (value ?? string.Empty).Trim();
        return string.IsNullOrWhiteSpace(normalized) ? "-" : "已设置";
    }

    private static string QuoteIdentifier(AccountDatabaseSource source, string identifier)
    {
        return source.Provider == AccountDatabaseProvider.Sqlite
            ? "\"" + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""
            : "`" + identifier.Replace("`", "``", StringComparison.Ordinal) + "`";
    }

    private static string FormatSqlLiteral(AccountDatabaseSource source, object? value)
    {
        if (value is null || value is DBNull)
        {
            return "NULL";
        }

        return value switch
        {
            byte[] bytes => "X'" + Convert.ToHexString(bytes) + "'",
            bool boolean => boolean ? "1" : "0",
            sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal
                => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "NULL",
            DateTime dateTime => "'" + dateTime.ToString("yyyy-MM-dd HH:mm:ss.ffffff", CultureInfo.InvariantCulture) + "'",
            DateTimeOffset dateTimeOffset => "'" + dateTimeOffset.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss.ffffff", CultureInfo.InvariantCulture) + "'",
            _ => "'" + EscapeSqlString(source, Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty) + "'"
        };
    }

    private static string EscapeSqlString(AccountDatabaseSource source, string value)
    {
        return source.Provider == AccountDatabaseProvider.Sqlite
            ? value.Replace("'", "''", StringComparison.Ordinal)
            : value
                .Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("'", "\\'", StringComparison.Ordinal)
                .Replace("\0", "\\0", StringComparison.Ordinal)
                .Replace("\r", "\\r", StringComparison.Ordinal)
                .Replace("\n", "\\n", StringComparison.Ordinal)
                .Replace("\t", "\\t", StringComparison.Ordinal);
    }

    private static async ValueTask<string> ComputeSha256Async(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string MakeSafeFileName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = value.Select(ch => invalid.Contains(ch) ? '-' : ch).ToArray();
        return string.IsNullOrWhiteSpace(value) ? "account" : new string(chars);
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private enum AccountDatabaseProvider
    {
        Sqlite,
        MySql
    }

    private sealed record AccountDatabaseSource(
        AccountDatabaseProvider Provider,
        string ConnectionString,
        string DatabaseName,
        string SourceName,
        string? SqliteFilePath = null)
    {
        public string DisplayProvider => Provider == AccountDatabaseProvider.Sqlite ? "SQLite" : "MySQL";
    }

    private sealed record AccountStats(int TotalCount, int ActiveCount, int DisabledCount);
}
