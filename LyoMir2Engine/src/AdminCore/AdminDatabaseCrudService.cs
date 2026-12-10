using System.Data.Common;
using System.Globalization;
using System.Text;
using System.Text.Json;
using AdminContracts;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using SystemModule.Common;

namespace AdminCore;

public sealed class AdminDatabaseCrudService : IAdminDatabaseCrudService
{
    private const int MaxRowsTake = 200;
    private const string SqliteRowIdKey = "__rowid";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    private static readonly Dictionary<string, string> KnownDatabaseDomains = new(StringComparer.OrdinalIgnoreCase)
    {
        ["TBL_ACCOUNT"] = "账号",
        ["TBL_ADMIN"] = "账号",
        ["TBL_CHARACTER"] = "角色",
        ["TBL_HUMRECORD"] = "角色",
        ["TBL_CHARACTER_ABLITY"] = "角色",
        ["TBL_CHARACTER_MAGIC"] = "角色",
        ["TBL_ITEM"] = "物品",
        ["TBL_STORAGES"] = "仓库",
        ["TBL_QUEST"] = "任务",
        ["TBL_GUILD"] = "行会",
        ["TBL_MARKET"] = "商城",
        ["CommonDB"] = "数据库",
        ["LocalDB"] = "本地数据库"
    };

    private static readonly (string Name, string RelativePath)[] MySqlConfigCandidates =
    {
        ("DBSvr", Path.Combine("DBServer", "dbsvr.conf")),
        ("GameSvr", Path.Combine("Mir200", "Server.conf")),
        ("LoginSvr", Path.Combine("LoginSrv", "Logsrv.conf"))
    };

    private readonly AdminProjectOptions options;
    private readonly IAdminDatabaseBackupService backupService;
    private readonly IAdminAuditSink auditSink;

    public AdminDatabaseCrudService(
        AdminProjectOptions options,
        IAdminDatabaseBackupService backupService,
        IAdminAuditSink auditSink)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.backupService = backupService ?? throw new ArgumentNullException(nameof(backupService));
        this.auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
    }

    public async ValueTask<AdminDatabaseCrudOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        var providers = new List<AdminDatabaseProviderStatusDto>();
        var tables = new List<AdminDatabaseTableSchemaDto>();
        var warnings = new List<string>();

        foreach (var source in ResolveSources(includeUnavailable: true))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!source.Available)
            {
                providers.Add(source.ToStatus(0));
                if (!string.IsNullOrWhiteSpace(source.Message))
                {
                    warnings.Add(source.Message);
                }

                continue;
            }

            try
            {
                await using var connection = CreateConnection(source);
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                var sourceTables = await LoadTableSchemasAsync(source, connection, includeRowCounts: true, cancellationToken).ConfigureAwait(false);
                tables.AddRange(sourceTables);
                providers.Add(source.ToStatus(sourceTables.Count));
            }
            catch (Exception ex) when (ex is DbException or IOException or InvalidOperationException)
            {
                providers.Add((source with
                {
                    Available = false,
                    Message = source.DisplayName + " 不可用：" + ex.Message
                }).ToStatus(0));
                warnings.Add(source.DisplayName + " 不可用：" + ex.Message);
            }
        }

        return new AdminDatabaseCrudOverviewDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Providers = providers,
            Tables = tables
                .OrderBy(item => item.Provider, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.TableName, StringComparer.OrdinalIgnoreCase)
                .ToArray(),
            Warnings = warnings.Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
        };
    }

    public async ValueTask<AdminDatabaseTableRowsDto> GetRowsAsync(
        AdminDatabaseTableRowsRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var source = ResolveSource(request.Provider);
        await using var connection = CreateConnection(source);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        var schema = await LoadTableSchemaAsync(source, connection, request.TableName, includeRowCount: true, cancellationToken).ConfigureAwait(false);
        var rows = await ReadRowsAsync(source, connection, schema, request, cancellationToken).ConfigureAwait(false);
        return new AdminDatabaseTableRowsDto
        {
            Provider = source.Provider,
            DatabaseName = source.DatabaseName,
            TableName = schema.TableName,
            Offset = Math.Max(0, request.Offset),
            Take = Math.Clamp(request.Take, 1, MaxRowsTake),
            ReturnedCount = rows.Count,
            Schema = schema,
            Rows = rows,
            Warnings = BuildRowsWarnings(schema)
        };
    }

    public async ValueTask<AdminDatabaseRowMutationResultDto> InsertRowAsync(
        string actor,
        string? clientIp,
        AdminDatabaseRowMutationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var source = ResolveSource(request.Provider);
        await using var connection = CreateConnection(source);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        var schema = await LoadTableSchemaAsync(source, connection, request.TableName, includeRowCount: false, cancellationToken).ConfigureAwait(false);
        if (!schema.SupportsInsert)
        {
            throw new InvalidOperationException("当前表不支持新增。");
        }

        var values = NormalizeMutationValues(schema, request.Values, includeKeyColumns: true, skipEmptyAutoIncrement: true, skipEmptyOptional: true);

        var backupSummary = await BackupSingleTableAsync(actor, clientIp, source, schema.TableName, cancellationToken).ConfigureAwait(false);
        await ExecuteInsertAsync(source, connection, schema, values, cancellationToken).ConfigureAwait(false);
        var after = await TryReadInsertedRowAsync(source, connection, schema, values, cancellationToken).ConfigureAwait(false);
        var result = BuildMutationResult(source, schema.TableName, "Insert", true, "数据库行已新增。", backupSummary, null, after);
        await AppendAuditAsync(actor, clientIp, result, request, cancellationToken).ConfigureAwait(false);
        return result;
    }

    public async ValueTask<AdminDatabaseRowMutationResultDto> UpdateRowAsync(
        string actor,
        string? clientIp,
        AdminDatabaseRowMutationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var source = ResolveSource(request.Provider);
        await using var connection = CreateConnection(source);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        var schema = await LoadTableSchemaAsync(source, connection, request.TableName, includeRowCount: false, cancellationToken).ConfigureAwait(false);
        if (!schema.SupportsUpdate)
        {
            throw new InvalidOperationException("当前表缺少可定位行的主键或 SQLite rowid，暂不能通用更新。");
        }

        var key = NormalizeKey(schema, request.Key);
        var before = await ReadSingleRowAsync(source, connection, schema, key, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("未找到要更新的数据库行。");
        var values = NormalizeMutationValues(schema, request.Values, includeKeyColumns: false, skipEmptyAutoIncrement: true, skipEmptyOptional: false);
        if (values.Count == 0)
        {
            throw new InvalidOperationException("更新行至少需要填写一个非主键字段。");
        }

        var backupSummary = await BackupSingleTableAsync(actor, clientIp, source, schema.TableName, cancellationToken).ConfigureAwait(false);
        await ExecuteUpdateAsync(source, connection, schema, key, values, cancellationToken).ConfigureAwait(false);
        var after = await ReadSingleRowAsync(source, connection, schema, key, cancellationToken).ConfigureAwait(false);
        var result = BuildMutationResult(source, schema.TableName, "Update", true, "数据库行已更新。", backupSummary, before, after);
        await AppendAuditAsync(actor, clientIp, result, request, cancellationToken).ConfigureAwait(false);
        return result;
    }

    public async ValueTask<AdminDatabaseRowMutationResultDto> DeleteRowAsync(
        string actor,
        string? clientIp,
        AdminDatabaseRowDeleteRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var source = ResolveSource(request.Provider);
        await using var connection = CreateConnection(source);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        var schema = await LoadTableSchemaAsync(source, connection, request.TableName, includeRowCount: false, cancellationToken).ConfigureAwait(false);
        if (!schema.SupportsDelete)
        {
            throw new InvalidOperationException("当前表缺少可定位行的主键或 SQLite rowid，暂不能通用删除。");
        }

        var key = NormalizeKey(schema, request.Key);
        var before = await ReadSingleRowAsync(source, connection, schema, key, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("未找到要删除的数据库行。");
        var backupSummary = await BackupSingleTableAsync(actor, clientIp, source, schema.TableName, cancellationToken).ConfigureAwait(false);
        await ExecuteDeleteAsync(source, connection, schema, key, cancellationToken).ConfigureAwait(false);
        var result = BuildMutationResult(source, schema.TableName, "Delete", true, "数据库行已删除。", backupSummary, before, null);
        await AppendAuditAsync(actor, clientIp, result, request, cancellationToken).ConfigureAwait(false);
        return result;
    }

    private IReadOnlyList<DatabaseSource> ResolveSources(bool includeUnavailable)
    {
        var sources = new List<DatabaseSource>();
        var sqliteSource = ResolveSqliteSource(includeUnavailable);
        if (sqliteSource.Available || includeUnavailable)
        {
            sources.Add(sqliteSource);
        }

        var mySqlSource = ResolveMySqlSource();
        if (mySqlSource.Available || includeUnavailable)
        {
            sources.Add(mySqlSource);
        }

        return sources;
    }

    private DatabaseSource ResolveSqliteSource(bool includeUnavailable)
    {
        DatabaseSource? firstUnavailable = null;
        foreach (var candidate in MySqlConfigCandidates)
        {
            var path = Path.Combine(options.BuildRoot, candidate.RelativePath);
            if (!File.Exists(path))
            {
                continue;
            }

            var text = File.ReadAllText(path, Encoding.UTF8);
            var configuredConnectionString = ReadIniValue(text, "DataBase", "SqliteConnctionString", "SqliteConnectionString");
            var baseDirectory = Path.GetDirectoryName(path) ?? options.BuildRoot;
            var connectionString = ResolveSqliteConnectionString(configuredConnectionString, baseDirectory, out var sqlitePath);
            var sourcePath = candidate.Name + ":" + candidate.RelativePath;
            if (File.Exists(sqlitePath))
            {
                return new DatabaseSource(DatabaseProviderKind.Sqlite, "SQLite", Path.GetFileName(sqlitePath), connectionString, sourcePath, true, "SQLite 连接配置来自 " + candidate.Name + "。");
            }

            firstUnavailable ??= new DatabaseSource(DatabaseProviderKind.Sqlite, "SQLite", Path.GetFileName(sqlitePath), connectionString, sourcePath, false, candidate.Name + " 指向的 SQLite 文件不存在：" + sqlitePath);
        }

        var fallbackPath = Path.Combine(options.BuildRoot, "Mir2.db");
        if (File.Exists(fallbackPath))
        {
            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = fallbackPath,
                Mode = SqliteOpenMode.ReadWrite
            };
            return new DatabaseSource(DatabaseProviderKind.Sqlite, "SQLite", "Mir2.db", builder.ToString(), "Build/Mir2.db", true, "SQLite 主库已连接。");
        }

        if (includeUnavailable && firstUnavailable is not null)
        {
            return firstUnavailable;
        }

        return new DatabaseSource(DatabaseProviderKind.Sqlite, "SQLite", "Mir2.db", string.Empty, "Build/Mir2.db", false, "未发现 Build/Mir2.db，SQLite 通用 CRUD 暂不可用。");
    }

    private DatabaseSource ResolveSource(string? provider)
    {
        var normalizedProvider = NormalizeProvider(provider);
        var source = ResolveSources(includeUnavailable: false)
            .FirstOrDefault(item => item.Provider.Equals(normalizedProvider, StringComparison.OrdinalIgnoreCase));
        if (source is null || !source.Available)
        {
            throw new InvalidOperationException(normalizedProvider + " 数据库当前不可用，请先在配置中心确认数据库连接。");
        }

        return source;
    }

    private DatabaseSource ResolveMySqlSource()
    {
        foreach (var candidate in MySqlConfigCandidates)
        {
            var path = Path.Combine(options.BuildRoot, candidate.RelativePath);
            if (!File.Exists(path))
            {
                continue;
            }

            var text = File.ReadAllText(path, Encoding.UTF8);
            var provider = ReadIniValue(text, "DataBase", "DbType");
            if (!provider.Equals("mysql", StringComparison.OrdinalIgnoreCase)
                && !provider.Equals("mariadb", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var connectionString = ReadIniValue(text, "DataBase", "ConnectionString", "ConnctionString");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return new DatabaseSource(DatabaseProviderKind.MySql, "MySQL", "MySQL", string.Empty, candidate.Name + ":" + candidate.RelativePath, false, candidate.Name + " 已声明 MySQL，但连接串为空。");
            }

            var builder = new MySqlConnectionStringBuilder(connectionString);
            return new DatabaseSource(
                DatabaseProviderKind.MySql,
                "MySQL",
                string.IsNullOrWhiteSpace(builder.Database) ? "MySQL" : builder.Database,
                builder.ConnectionString,
                candidate.Name + ":" + candidate.RelativePath,
                true,
                "MySQL 连接配置来自 " + candidate.Name + "。");
        }

        return new DatabaseSource(DatabaseProviderKind.MySql, "MySQL", "MySQL", string.Empty, "DataBase:ConnectionString", false, "未发现已启用的 MySQL 连接配置。");
    }

    private static string ResolveSqliteConnectionString(string connectionString, string baseDirectory, out string sqliteFilePath)
    {
        var builder = new DbConnectionStringBuilder
        {
            ConnectionString = string.IsNullOrWhiteSpace(connectionString)
                ? DatabaseConfig.DefaultSqliteConnectionString
                : connectionString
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

    private static DbConnection CreateConnection(DatabaseSource source)
    {
        return source.Kind == DatabaseProviderKind.Sqlite
            ? new SqliteConnection(source.ConnectionString)
            : new MySqlConnection(source.ConnectionString);
    }

    private async Task<IReadOnlyList<AdminDatabaseTableSchemaDto>> LoadTableSchemasAsync(
        DatabaseSource source,
        DbConnection connection,
        bool includeRowCounts,
        CancellationToken cancellationToken)
    {
        var tableNames = await LoadTableNamesAsync(source, connection, cancellationToken).ConfigureAwait(false);
        var result = new List<AdminDatabaseTableSchemaDto>(tableNames.Count);
        foreach (var tableName in tableNames)
        {
            result.Add(await LoadTableSchemaAsync(source, connection, tableName, includeRowCounts, cancellationToken).ConfigureAwait(false));
        }

        return result;
    }

    private static async Task<IReadOnlyList<string>> LoadTableNamesAsync(
        DatabaseSource source,
        DbConnection connection,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        if (source.Kind == DatabaseProviderKind.Sqlite)
        {
            command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name";
        }
        else
        {
            command.CommandText = "SELECT TABLE_NAME FROM information_schema.TABLES WHERE TABLE_SCHEMA = DATABASE() AND TABLE_TYPE = 'BASE TABLE' ORDER BY TABLE_NAME";
        }

        var result = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            result.Add(reader.GetString(0));
        }

        return result;
    }

    private async Task<AdminDatabaseTableSchemaDto> LoadTableSchemaAsync(
        DatabaseSource source,
        DbConnection connection,
        string? tableName,
        bool includeRowCount,
        CancellationToken cancellationToken)
    {
        var normalizedTable = NormalizeIdentifier(tableName, "表名");
        var columns = source.Kind == DatabaseProviderKind.Sqlite
            ? await LoadSqliteColumnsAsync(connection, normalizedTable, cancellationToken).ConfigureAwait(false)
            : await LoadMySqlColumnsAsync(connection, normalizedTable, cancellationToken).ConfigureAwait(false);
        if (columns.Count == 0)
        {
            throw new InvalidOperationException("数据库表不存在或没有可读取字段：" + normalizedTable);
        }

        var keyColumns = columns
            .Where(static item => item.IsPrimaryKey)
            .OrderBy(static item => item.Ordinal)
            .Select(static item => item.Name)
            .ToArray();
        var hasRowId = source.Kind == DatabaseProviderKind.Sqlite
            && keyColumns.Length == 0
            && await SupportsSqliteRowIdAsync(connection, normalizedTable, cancellationToken).ConfigureAwait(false);
        long? rowCount = includeRowCount
            ? await TryCountRowsAsync(source, connection, normalizedTable, cancellationToken).ConfigureAwait(false)
            : null;

        return new AdminDatabaseTableSchemaDto
        {
            Provider = source.Provider,
            DatabaseName = source.DatabaseName,
            TableName = normalizedTable,
            Domain = ResolveDomain(normalizedTable),
            ColumnCount = columns.Count,
            RowCount = rowCount,
            SupportsInsert = true,
            SupportsUpdate = keyColumns.Length > 0 || hasRowId,
            SupportsDelete = keyColumns.Length > 0 || hasRowId,
            KeyKind = keyColumns.Length > 0 ? "PrimaryKey" : hasRowId ? "SQLiteRowId" : "None",
            KeyColumns = keyColumns.Length > 0 ? keyColumns : hasRowId ? new[] { SqliteRowIdKey } : Array.Empty<string>(),
            Columns = columns
        };
    }

    private static async Task<IReadOnlyList<AdminDatabaseColumnDto>> LoadSqliteColumnsAsync(
        DbConnection connection,
        string tableName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA table_info(" + QuoteSqliteIdentifier(tableName) + ")";
        var columns = new List<AdminDatabaseColumnDto>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var pkOrder = Convert.ToInt32(reader["pk"], CultureInfo.InvariantCulture);
            columns.Add(new AdminDatabaseColumnDto
            {
                Ordinal = Convert.ToInt32(reader["cid"], CultureInfo.InvariantCulture),
                Name = Convert.ToString(reader["name"], CultureInfo.InvariantCulture) ?? string.Empty,
                DataType = Convert.ToString(reader["type"], CultureInfo.InvariantCulture) ?? string.Empty,
                IsNullable = Convert.ToInt32(reader["notnull"], CultureInfo.InvariantCulture) == 0,
                IsPrimaryKey = pkOrder > 0,
                IsAutoIncrement = pkOrder > 0 && IsIntegerType(Convert.ToString(reader["type"], CultureInfo.InvariantCulture)),
                DefaultValue = Convert.ToString(reader["dflt_value"], CultureInfo.InvariantCulture) ?? string.Empty
            });
        }

        return columns.OrderBy(static item => item.Ordinal).ToArray();
    }

    private static async Task<IReadOnlyList<AdminDatabaseColumnDto>> LoadMySqlColumnsAsync(
        DbConnection connection,
        string tableName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT ORDINAL_POSITION, COLUMN_NAME, DATA_TYPE, IS_NULLABLE, COLUMN_KEY, EXTRA, COLUMN_DEFAULT
            FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @tableName
            ORDER BY ORDINAL_POSITION
            """;
        AddParameter(command, "@tableName", tableName);
        var columns = new List<AdminDatabaseColumnDto>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var extra = Convert.ToString(reader["EXTRA"], CultureInfo.InvariantCulture) ?? string.Empty;
            columns.Add(new AdminDatabaseColumnDto
            {
                Ordinal = Convert.ToInt32(reader["ORDINAL_POSITION"], CultureInfo.InvariantCulture),
                Name = Convert.ToString(reader["COLUMN_NAME"], CultureInfo.InvariantCulture) ?? string.Empty,
                DataType = Convert.ToString(reader["DATA_TYPE"], CultureInfo.InvariantCulture) ?? string.Empty,
                IsNullable = string.Equals(Convert.ToString(reader["IS_NULLABLE"], CultureInfo.InvariantCulture), "YES", StringComparison.OrdinalIgnoreCase),
                IsPrimaryKey = string.Equals(Convert.ToString(reader["COLUMN_KEY"], CultureInfo.InvariantCulture), "PRI", StringComparison.OrdinalIgnoreCase),
                IsAutoIncrement = extra.Contains("auto_increment", StringComparison.OrdinalIgnoreCase),
                DefaultValue = reader["COLUMN_DEFAULT"] is DBNull ? string.Empty : Convert.ToString(reader["COLUMN_DEFAULT"], CultureInfo.InvariantCulture) ?? string.Empty
            });
        }

        return columns.ToArray();
    }

    private static async Task<bool> SupportsSqliteRowIdAsync(DbConnection connection, string tableName, CancellationToken cancellationToken)
    {
        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT rowid FROM " + QuoteSqliteIdentifier(tableName) + " LIMIT 0";
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (DbException)
        {
            return false;
        }
    }

    private static async Task<long?> TryCountRowsAsync(
        DatabaseSource source,
        DbConnection connection,
        string tableName,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM " + QuoteIdentifier(source, tableName);
            var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            return value is null or DBNull ? null : Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (DbException)
        {
            return null;
        }
    }

    private static async Task<IReadOnlyList<AdminDatabaseRowDto>> ReadRowsAsync(
        DatabaseSource source,
        DbConnection connection,
        AdminDatabaseTableSchemaDto schema,
        AdminDatabaseTableRowsRequestDto request,
        CancellationToken cancellationToken)
    {
        var take = Math.Clamp(request.Take, 1, MaxRowsTake);
        var offset = Math.Max(0, request.Offset);
        var filterColumn = (request.FilterColumn ?? string.Empty).Trim();
        var filterValue = (request.FilterValue ?? string.Empty).Trim();
        var orderColumns = schema.KeyColumns.Count > 0 && schema.KeyKind == "PrimaryKey"
            ? schema.KeyColumns
            : schema.Columns.Count > 0
                ? new[] { schema.Columns[0].Name }
                : Array.Empty<string>();

        await using var command = connection.CreateCommand();
        var selectPrefix = schema.KeyKind == "SQLiteRowId" ? "rowid AS " + QuoteSqliteIdentifier(SqliteRowIdKey) + ", " : string.Empty;
        command.CommandText = "SELECT " + selectPrefix + "* FROM " + QuoteIdentifier(source, schema.TableName);
        if (!string.IsNullOrWhiteSpace(filterColumn) && !string.IsNullOrWhiteSpace(filterValue))
        {
            var column = schema.Columns.FirstOrDefault(item => item.Name.Equals(filterColumn, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException("筛选字段不存在：" + filterColumn);
            command.CommandText += source.Kind == DatabaseProviderKind.Sqlite
                ? " WHERE CAST(" + QuoteIdentifier(source, column.Name) + " AS TEXT) LIKE @filter"
                : " WHERE CAST(" + QuoteIdentifier(source, column.Name) + " AS CHAR) LIKE @filter";
            AddParameter(command, "@filter", "%" + filterValue + "%");
        }

        if (orderColumns.Count > 0)
        {
            command.CommandText += " ORDER BY " + string.Join(", ", orderColumns.Select(item => QuoteIdentifier(source, item)));
        }

        command.CommandText += " LIMIT @take OFFSET @offset";
        AddParameter(command, "@take", take);
        AddParameter(command, "@offset", offset);

        var result = new List<AdminDatabaseRowDto>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            result.Add(BuildRow(schema, reader));
        }

        return result;
    }

    private static async Task<AdminDatabaseRowDto?> ReadSingleRowAsync(
        DatabaseSource source,
        DbConnection connection,
        AdminDatabaseTableSchemaDto schema,
        IReadOnlyDictionary<string, string?> key,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        var selectPrefix = schema.KeyKind == "SQLiteRowId" ? "rowid AS " + QuoteSqliteIdentifier(SqliteRowIdKey) + ", " : string.Empty;
        command.CommandText = "SELECT " + selectPrefix + "* FROM " + QuoteIdentifier(source, schema.TableName)
            + " WHERE " + BuildWhereClause(source, schema, command, key)
            + " LIMIT 1";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false)
            ? BuildRow(schema, reader)
            : null;
    }

    private static async Task ExecuteInsertAsync(
        DatabaseSource source,
        DbConnection connection,
        AdminDatabaseTableSchemaDto schema,
        IReadOnlyDictionary<string, string?> values,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        var columns = values.Keys.ToArray();
        if (columns.Length == 0)
        {
            command.CommandText = source.Kind == DatabaseProviderKind.Sqlite
                ? "INSERT INTO " + QuoteIdentifier(source, schema.TableName) + " DEFAULT VALUES"
                : "INSERT INTO " + QuoteIdentifier(source, schema.TableName) + " () VALUES ()";
        }
        else
        {
            command.CommandText = "INSERT INTO " + QuoteIdentifier(source, schema.TableName)
                + " (" + string.Join(", ", columns.Select(item => QuoteIdentifier(source, item))) + ") VALUES ("
                + string.Join(", ", columns.Select((_, index) => "@p" + index.ToString(CultureInfo.InvariantCulture))) + ")";
        }

        for (var index = 0; index < columns.Length; index++)
        {
            AddParameter(command, "@p" + index.ToString(CultureInfo.InvariantCulture), values[columns[index]]);
        }

        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task ExecuteUpdateAsync(
        DatabaseSource source,
        DbConnection connection,
        AdminDatabaseTableSchemaDto schema,
        IReadOnlyDictionary<string, string?> key,
        IReadOnlyDictionary<string, string?> values,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        var columns = values.Keys.ToArray();
        command.CommandText = "UPDATE " + QuoteIdentifier(source, schema.TableName)
            + " SET " + string.Join(", ", columns.Select((item, index) => QuoteIdentifier(source, item) + " = @v" + index.ToString(CultureInfo.InvariantCulture)))
            + " WHERE " + BuildWhereClause(source, schema, command, key);
        for (var index = 0; index < columns.Length; index++)
        {
            AddParameter(command, "@v" + index.ToString(CultureInfo.InvariantCulture), values[columns[index]]);
        }

        var affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        if (affected == 0)
        {
            throw new InvalidOperationException("没有数据库行被更新。");
        }
    }

    private static async Task ExecuteDeleteAsync(
        DatabaseSource source,
        DbConnection connection,
        AdminDatabaseTableSchemaDto schema,
        IReadOnlyDictionary<string, string?> key,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM " + QuoteIdentifier(source, schema.TableName)
            + " WHERE " + BuildWhereClause(source, schema, command, key);
        var affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        if (affected == 0)
        {
            throw new InvalidOperationException("没有数据库行被删除。");
        }
    }

    private static async Task<AdminDatabaseRowDto?> TryReadInsertedRowAsync(
        DatabaseSource source,
        DbConnection connection,
        AdminDatabaseTableSchemaDto schema,
        IReadOnlyDictionary<string, string?> values,
        CancellationToken cancellationToken)
    {
        var explicitKey = TryBuildExplicitKey(schema, values);
        if (explicitKey.Count > 0)
        {
            return await ReadSingleRowAsync(source, connection, schema, explicitKey, cancellationToken).ConfigureAwait(false);
        }

        if (source.Kind == DatabaseProviderKind.Sqlite && schema.KeyKind == "SQLiteRowId")
        {
            var rowId = await ExecuteScalarStringAsync(connection, "SELECT last_insert_rowid()", cancellationToken).ConfigureAwait(false);
            return string.IsNullOrWhiteSpace(rowId)
                ? null
                : await ReadSingleRowAsync(source, connection, schema, new Dictionary<string, string?> { [SqliteRowIdKey] = rowId }, cancellationToken).ConfigureAwait(false);
        }

        var autoKey = schema.Columns.FirstOrDefault(static item => item.IsPrimaryKey && item.IsAutoIncrement);
        if (source.Kind == DatabaseProviderKind.MySql && autoKey is not null && schema.KeyColumns.Count == 1)
        {
            var id = await ExecuteScalarStringAsync(connection, "SELECT LAST_INSERT_ID()", cancellationToken).ConfigureAwait(false);
            return string.IsNullOrWhiteSpace(id)
                ? null
                : await ReadSingleRowAsync(source, connection, schema, new Dictionary<string, string?> { [autoKey.Name] = id }, cancellationToken).ConfigureAwait(false);
        }

        return null;
    }

    private static async Task<string?> ExecuteScalarStringAsync(
        DbConnection connection,
        string commandText,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is null or DBNull ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
    }

    private async Task<string> BackupSingleTableAsync(
        string actor,
        string? clientIp,
        DatabaseSource source,
        string tableName,
        CancellationToken cancellationToken)
    {
        var backup = await backupService.BackupDatabaseTablesAsync(
            actor,
            clientIp,
            new AdminDatabaseTableBackupRequestDto
            {
                Provider = source.Provider,
                TableNames = [tableName]
            },
            cancellationToken).ConfigureAwait(false);
        return backup.Provider + " 单表备份 " + backup.BackedUpFileCount.ToString(CultureInfo.InvariantCulture)
            + " 个文件，批次时间 " + backup.CreatedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }

    private async Task AppendAuditAsync(
        string actor,
        string? clientIp,
        AdminDatabaseRowMutationResultDto result,
        object request,
        CancellationToken cancellationToken)
    {
        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.OccurredAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "DatabaseTable" + result.Operation,
            Target = "Database:" + result.Provider + ":" + result.TableName,
            Result = result.Success ? "Success" : "Failed",
            Detail = JsonSerializer.Serialize(new
            {
                Request = MaskRequest(request),
                result.Message,
                result.BackupSummary
            }, JsonOptions),
            BeforeSnapshot = result.Before is null ? null : JsonSerializer.Serialize(MaskRow(result.Before), JsonOptions),
            AfterSnapshot = result.After is null ? null : JsonSerializer.Serialize(MaskRow(result.After), JsonOptions),
            Diff = JsonSerializer.Serialize(new
            {
                Operation = result.Operation,
                Before = result.Before is null ? null : MaskRow(result.Before),
                After = result.After is null ? null : MaskRow(result.After)
            }, JsonOptions)
        }, cancellationToken).ConfigureAwait(false);
    }

    private static AdminDatabaseRowMutationResultDto BuildMutationResult(
        DatabaseSource source,
        string tableName,
        string operation,
        bool success,
        string message,
        string backupSummary,
        AdminDatabaseRowDto? before,
        AdminDatabaseRowDto? after)
    {
        return new AdminDatabaseRowMutationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Provider = source.Provider,
            DatabaseName = source.DatabaseName,
            TableName = tableName,
            Operation = operation,
            Success = success,
            Message = message,
            BackupSummary = backupSummary,
            Before = before,
            After = after
        };
    }

    private static AdminDatabaseRowDto BuildRow(AdminDatabaseTableSchemaDto schema, DbDataReader reader)
    {
        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var column in schema.Columns)
        {
            values[column.Name] = ReadField(reader, column.Name);
        }

        var key = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        if (schema.KeyKind == "SQLiteRowId")
        {
            key[SqliteRowIdKey] = ReadField(reader, SqliteRowIdKey);
        }
        else
        {
            foreach (var keyColumn in schema.KeyColumns)
            {
                key[keyColumn] = values.TryGetValue(keyColumn, out var value) ? value : null;
            }
        }

        return new AdminDatabaseRowDto
        {
            Key = key,
            Values = values
        };
    }

    private static string? ReadField(DbDataReader reader, string name)
    {
        try
        {
            var ordinal = reader.GetOrdinal(name);
            if (reader.IsDBNull(ordinal))
            {
                return null;
            }

            var value = reader.GetValue(ordinal);
            return FormatValue(value);
        }
        catch (IndexOutOfRangeException)
        {
            return null;
        }
    }

    private static string? FormatValue(object? value)
    {
        return value switch
        {
            null or DBNull => null,
            byte[] bytes => Convert.ToBase64String(bytes),
            DateTime dateTime => dateTime.ToString("O", CultureInfo.InvariantCulture),
            DateTimeOffset dateTimeOffset => dateTimeOffset.ToString("O", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString()
        };
    }

    private static IReadOnlyDictionary<string, string?> NormalizeKey(
        AdminDatabaseTableSchemaDto schema,
        IReadOnlyDictionary<string, string?> rawKey)
    {
        var requiredKeys = schema.KeyColumns;
        if (requiredKeys.Count == 0)
        {
            throw new InvalidOperationException("当前表缺少可定位行的键。");
        }

        var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var keyColumn in requiredKeys)
        {
            if (!rawKey.TryGetValue(keyColumn, out var value) || string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException("缺少行定位键：" + keyColumn);
            }

            result[keyColumn] = value;
        }

        return result;
    }

    private static IReadOnlyDictionary<string, string?> NormalizeMutationValues(
        AdminDatabaseTableSchemaDto schema,
        IReadOnlyDictionary<string, string?> rawValues,
        bool includeKeyColumns,
        bool skipEmptyAutoIncrement,
        bool skipEmptyOptional)
    {
        var columns = schema.Columns.ToDictionary(static item => item.Name, StringComparer.OrdinalIgnoreCase);
        var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in rawValues)
        {
            if (!columns.TryGetValue((pair.Key ?? string.Empty).Trim(), out var column))
            {
                continue;
            }

            if (!includeKeyColumns && column.IsPrimaryKey)
            {
                continue;
            }

            if (skipEmptyAutoIncrement && column.IsAutoIncrement && string.IsNullOrWhiteSpace(pair.Value))
            {
                continue;
            }

            if (skipEmptyOptional
                && string.IsNullOrWhiteSpace(pair.Value)
                && (column.IsNullable || !string.IsNullOrWhiteSpace(column.DefaultValue)))
            {
                continue;
            }

            result[column.Name] = pair.Value;
        }

        return result;
    }

    private static IReadOnlyDictionary<string, string?> TryBuildExplicitKey(
        AdminDatabaseTableSchemaDto schema,
        IReadOnlyDictionary<string, string?> values)
    {
        if (schema.KeyKind != "PrimaryKey" || schema.KeyColumns.Count == 0)
        {
            return new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        }

        var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var keyColumn in schema.KeyColumns)
        {
            if (!values.TryGetValue(keyColumn, out var value) || string.IsNullOrWhiteSpace(value))
            {
                return new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            }

            result[keyColumn] = value;
        }

        return result;
    }

    private static string BuildWhereClause(
        DatabaseSource source,
        AdminDatabaseTableSchemaDto schema,
        DbCommand command,
        IReadOnlyDictionary<string, string?> key)
    {
        var clauses = new List<string>();
        var keyColumns = schema.KeyColumns.Count > 0 ? schema.KeyColumns : Array.Empty<string>();
        for (var index = 0; index < keyColumns.Count; index++)
        {
            var keyColumn = keyColumns[index];
            if (!key.TryGetValue(keyColumn, out var value))
            {
                throw new InvalidOperationException("缺少行定位键：" + keyColumn);
            }

            var parameterName = "@k" + index.ToString(CultureInfo.InvariantCulture);
            clauses.Add(schema.KeyKind == "SQLiteRowId" && keyColumn == SqliteRowIdKey
                ? "rowid = " + parameterName
                : QuoteIdentifier(source, keyColumn) + " = " + parameterName);
            AddParameter(command, parameterName, value);
        }

        if (clauses.Count == 0)
        {
            throw new InvalidOperationException("缺少行定位键。");
        }

        return string.Join(" AND ", clauses);
    }

    private static void AddParameter(DbCommand command, string name, object? value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value is null ? DBNull.Value : value;
        command.Parameters.Add(parameter);
    }

    private static string NormalizeProvider(string? provider)
    {
        return string.Equals((provider ?? string.Empty).Trim(), "MySQL", StringComparison.OrdinalIgnoreCase)
            || string.Equals((provider ?? string.Empty).Trim(), "MySql", StringComparison.OrdinalIgnoreCase)
                ? "MySQL"
                : "SQLite";
    }

    private static string NormalizeIdentifier(string? value, string displayName)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException(displayName + "不能为空。");
        }

        return normalized;
    }

    private static string QuoteIdentifier(DatabaseSource source, string identifier)
    {
        return source.Kind == DatabaseProviderKind.Sqlite
            ? QuoteSqliteIdentifier(identifier)
            : QuoteMySqlIdentifier(identifier);
    }

    private static string QuoteSqliteIdentifier(string identifier)
    {
        return "\"" + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }

    private static string QuoteMySqlIdentifier(string identifier)
    {
        return "`" + identifier.Replace("`", "``", StringComparison.Ordinal) + "`";
    }

    private static bool IsIntegerType(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        return normalized.Equals("INTEGER", StringComparison.OrdinalIgnoreCase)
            || normalized.Equals("INT", StringComparison.OrdinalIgnoreCase)
            || normalized.Equals("BIGINT", StringComparison.OrdinalIgnoreCase);
    }

    private static string ResolveDomain(string tableName)
    {
        return KnownDatabaseDomains.TryGetValue(tableName, out var domain) ? domain : "未分类";
    }

    private static IReadOnlyList<string> BuildRowsWarnings(AdminDatabaseTableSchemaDto schema)
    {
        if (schema.SupportsUpdate && schema.SupportsDelete)
        {
            return Array.Empty<string>();
        }

        return ["当前表没有主键，也没有可用 SQLite rowid，页面仅开放浏览和新增。"];
    }

    private static object MaskRequest(object request)
    {
        return request switch
        {
            AdminDatabaseRowMutationRequestDto mutation => new
            {
                mutation.Provider,
                mutation.TableName,
                Key = MaskValues(mutation.Key),
                Values = MaskValues(mutation.Values),
                mutation.Reason
            },
            AdminDatabaseRowDeleteRequestDto delete => new
            {
                delete.Provider,
                delete.TableName,
                Key = MaskValues(delete.Key),
                delete.Reason
            },
            _ => request
        };
    }

    private static AdminDatabaseRowDto MaskRow(AdminDatabaseRowDto row)
    {
        return new AdminDatabaseRowDto
        {
            Key = MaskValues(row.Key),
            Values = MaskValues(row.Values)
        };
    }

    private static IReadOnlyDictionary<string, string?> MaskValues(IReadOnlyDictionary<string, string?> values)
    {
        return values.ToDictionary(
            static item => item.Key,
            static item => IsSensitiveColumn(item.Key) && !string.IsNullOrEmpty(item.Value) ? "***" : item.Value,
            StringComparer.OrdinalIgnoreCase);
    }

    private static bool IsSensitiveColumn(string columnName)
    {
        return columnName.Contains("password", StringComparison.OrdinalIgnoreCase)
            || columnName.Contains("pwd", StringComparison.OrdinalIgnoreCase)
            || columnName.Contains("token", StringComparison.OrdinalIgnoreCase)
            || columnName.Contains("secret", StringComparison.OrdinalIgnoreCase)
            || columnName.Contains("key", StringComparison.OrdinalIgnoreCase);
    }

    private static string ReadIniValue(string text, string section, params string[] keys)
    {
        var inSection = false;
        foreach (var rawLine in text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith(';') || line.StartsWith('#'))
            {
                continue;
            }

            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                inSection = line[1..^1].Trim().Equals(section, StringComparison.OrdinalIgnoreCase);
                continue;
            }

            if (!inSection)
            {
                continue;
            }

            var separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0)
            {
                continue;
            }

            var key = line[..separatorIndex].Trim();
            if (!keys.Any(candidate => key.Equals(candidate, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            return line[(separatorIndex + 1)..].Trim();
        }

        return string.Empty;
    }

    private enum DatabaseProviderKind
    {
        Sqlite,
        MySql
    }

    private sealed record DatabaseSource(
        DatabaseProviderKind Kind,
        string Provider,
        string DatabaseName,
        string ConnectionString,
        string Source,
        bool Available,
        string Message)
    {
        public string DisplayName => Provider + " / " + DatabaseName;

        public AdminDatabaseProviderStatusDto ToStatus(int tableCount)
        {
            return new AdminDatabaseProviderStatusDto
            {
                Provider = Provider,
                DisplayName = DisplayName,
                DatabaseName = DatabaseName,
                Source = Source,
                Available = Available,
                Message = Message,
                TableCount = tableCount
            };
        }
    }
}
