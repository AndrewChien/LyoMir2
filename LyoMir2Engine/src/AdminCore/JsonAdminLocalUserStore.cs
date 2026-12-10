using System.Data.Common;
using System.Globalization;
using System.Text;
using System.Text.Json;
using AdminContracts;
using Microsoft.Data.Sqlite;
using MySqlConnector;

namespace AdminCore;

public sealed class JsonAdminLocalUserStore : IAdminLocalUserStore
{
    private const string AccountTableName = "TBL_ACCOUNT";
    private const string DefaultSqliteConnectionString = "Data Source=..\\Mir2.db;Cache=Shared;Mode=ReadWriteCreate;";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private static readonly string[] LoginConfigCandidates =
    [
        Path.Combine("LoginSrv", "Logsrv.conf"),
        Path.Combine("LoginSvr", "Logsrv.conf")
    ];

    private readonly AdminProjectOptions options;
    private readonly SemaphoreSlim gate = new(1, 1);

    public JsonAdminLocalUserStore(AdminProjectOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public async ValueTask<bool> HasUsersAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var store = await ReadStoreAsync(cancellationToken).ConfigureAwait(false);
        return store.Users.Count > 0;
    }

    public async ValueTask<AdminAuthenticatedUserDto?> AuthenticateAsync(string userName, string password, CancellationToken cancellationToken = default)
    {
        var normalizedUserName = NormalizeUserName(userName);
        if (string.IsNullOrWhiteSpace(normalizedUserName))
        {
            return null;
        }

        var store = await ReadStoreAsync(cancellationToken).ConfigureAwait(false);
        var user = store.Users.FirstOrDefault(item => item.UserName.Equals(normalizedUserName, StringComparison.OrdinalIgnoreCase));
        if (user is not null)
        {
            if (user.IsDisabled)
            {
                return null;
            }

            if (!AdminPasswordHasher.Verify(password ?? string.Empty, user.PasswordHash))
            {
                return null;
            }

            return new AdminAuthenticatedUserDto
            {
                UserName = user.UserName,
                Source = AdminUserSourceNames.Local,
                Roles = [AdminRoleNames.Gm],
                Permissions = AdminRoleCatalog.ResolvePermissions([AdminRoleNames.Gm])
            };
        }

        return TryAuthenticateBootstrapAdmin(normalizedUserName, password);
    }

    public async ValueTask<AdminUserDto> CreateInitialAdminAsync(string userName, string password, CancellationToken cancellationToken = default)
    {
        ValidateUserName(userName);
        ValidatePassword(password);
        var normalizedUserName = NormalizeUserName(userName);

        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var store = await ReadStoreUnlockedAsync(cancellationToken).ConfigureAwait(false);
            if (store.Users.Count > 0 || store.GameAccountAdmins.Count > 0)
            {
                throw new InvalidOperationException("后台管理员已初始化。");
            }

            var now = DateTimeOffset.UtcNow;
            var record = new AdminUserRecord
            {
                UserName = normalizedUserName,
                PasswordHash = AdminPasswordHasher.Hash(password),
                Roles = [AdminRoleNames.Gm],
                CreatedAtUtc = now,
                LastPasswordChangedAtUtc = now
            };
            store.Users.Add(record);
            await WriteStoreUnlockedAsync(store, cancellationToken).ConfigureAwait(false);
            return ToDto(record);
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask<bool> ChangePasswordAsync(string userName, string currentPassword, string newPassword, CancellationToken cancellationToken = default)
    {
        ValidatePassword(newPassword);
        var normalizedUserName = NormalizeUserName(userName);
        if (string.IsNullOrWhiteSpace(normalizedUserName))
        {
            return false;
        }

        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var store = await ReadStoreUnlockedAsync(cancellationToken).ConfigureAwait(false);
            var user = store.Users.FirstOrDefault(item => item.UserName.Equals(normalizedUserName, StringComparison.OrdinalIgnoreCase));
            if (user is null || user.IsDisabled || !AdminPasswordHasher.Verify(currentPassword, user.PasswordHash))
            {
                return false;
            }

            user.PasswordHash = AdminPasswordHasher.Hash(newPassword);
            user.LastPasswordChangedAtUtc = DateTimeOffset.UtcNow;
            await WriteStoreUnlockedAsync(store, cancellationToken).ConfigureAwait(false);
            return true;
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask<AdminSecurityOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        var store = await ReadStoreAsync(cancellationToken).ConfigureAwait(false);
        var users = store.Users.Select(ToDto).ToList();
        if (IsBootstrapAdminEnabled()
            && users.All(user => !string.Equals(user.UserName, options.BootstrapAdminUserName, StringComparison.OrdinalIgnoreCase)))
        {
            users.Add(new AdminUserDto
            {
                UserName = options.BootstrapAdminUserName ?? string.Empty,
                Source = AdminUserSourceNames.Bootstrap,
                Roles = [AdminRoleNames.Gm],
                IsDisabled = false,
                CreatedAtUtc = DateTimeOffset.UnixEpoch,
                LastPasswordChangedAtUtc = DateTimeOffset.UnixEpoch
            });
        }

        return new AdminSecurityOverviewDto
        {
            HasUsers = users.Count > 0,
            HasLocalUsers = store.Users.Count > 0,
            BootstrapAdminConfigured = IsBootstrapAdminEnabled(),
            BootstrapAdminUserName = options.BootstrapAdminUserName ?? string.Empty,
            GameAccountAdminCount = 0,
            GameAccountProvider = "未使用",
            GameAccountSourceStatus = "GM 单一后台",
            Users = users.OrderBy(user => user.UserName, StringComparer.OrdinalIgnoreCase).ToArray(),
            Roles = AdminRoleCatalog.Roles,
            Permissions = AdminRoleCatalog.Permissions
        };
    }

    public async ValueTask<AdminUserDto> AuthorizeGameAccountAdminAsync(string loginId, IReadOnlyList<string> roles, CancellationToken cancellationToken = default)
    {
        var normalizedLoginId = NormalizeGameAccountLoginId(loginId);
        var normalizedRoles = NormalizeRoles(roles);
        var gameAccount = await EnsureUsableGameAccountAsync(normalizedLoginId, cancellationToken).ConfigureAwait(false);
        var now = DateTimeOffset.UtcNow;

        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var store = await ReadStoreUnlockedAsync(cancellationToken).ConfigureAwait(false);
            var record = store.GameAccountAdmins.FirstOrDefault(item => item.LoginId.Equals(gameAccount.LoginId, StringComparison.OrdinalIgnoreCase));
            if (record is null)
            {
                record = new AdminGameAccountAdminRecord
                {
                    LoginId = gameAccount.LoginId,
                    CreatedAtUtc = now
                };
                store.GameAccountAdmins.Add(record);
            }

            record.LoginId = gameAccount.LoginId;
            record.Roles = normalizedRoles.ToList();
            record.IsDisabled = false;
            record.LastAuthorizedAtUtc = now;
            await WriteStoreUnlockedAsync(store, cancellationToken).ConfigureAwait(false);
            return ToDto(record);
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask<AdminUserDto> SetGameAccountAdminStatusAsync(string loginId, bool isDisabled, CancellationToken cancellationToken = default)
    {
        var normalizedLoginId = NormalizeGameAccountLoginId(loginId);
        if (!isDisabled)
        {
            await EnsureUsableGameAccountAsync(normalizedLoginId, cancellationToken).ConfigureAwait(false);
        }

        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var store = await ReadStoreUnlockedAsync(cancellationToken).ConfigureAwait(false);
            var record = store.GameAccountAdmins.FirstOrDefault(item => item.LoginId.Equals(normalizedLoginId, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException("未找到指定游戏账号的后台入口记录。");
            record.IsDisabled = isDisabled;
            await WriteStoreUnlockedAsync(store, cancellationToken).ConfigureAwait(false);
            return ToDto(record);
        }
        finally
        {
            gate.Release();
        }
    }

    private async ValueTask<AdminUserStoreDocument> ReadStoreAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ReadStoreUnlockedAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    private async ValueTask<AdminUserStoreDocument> ReadStoreUnlockedAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(options.UserStorePath))
        {
            return new AdminUserStoreDocument();
        }

        var storePath = AdminPathGuard.RequirePathUnderRoot(options.BuildRoot, options.UserStorePath);
        await using var stream = File.OpenRead(storePath);
        var store = await JsonSerializer.DeserializeAsync<AdminUserStoreDocument>(stream, JsonOptions, cancellationToken).ConfigureAwait(false);
        return NormalizeStore(store ?? new AdminUserStoreDocument());
    }

    private async ValueTask WriteStoreUnlockedAsync(AdminUserStoreDocument store, CancellationToken cancellationToken)
    {
        var storePath = AdminPathGuard.RequirePathUnderRoot(options.BuildRoot, options.UserStorePath);
        Directory.CreateDirectory(Path.GetDirectoryName(storePath) ?? ".");
        var tempPath = storePath + ".tmp";
        await using (var stream = File.Create(tempPath))
        {
            await JsonSerializer.SerializeAsync(stream, NormalizeStore(store), JsonOptions, cancellationToken).ConfigureAwait(false);
        }

        if (File.Exists(storePath))
        {
            File.Replace(tempPath, storePath, null);
        }
        else
        {
            File.Move(tempPath, storePath);
        }
    }

    private async ValueTask<GameAccountRecord?> ReadGameAccountAsync(string loginId, CancellationToken cancellationToken)
    {
        var source = ResolveAccountDatabaseSource();
        await using var connection = await OpenExistingAccountDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT "
            + QuoteIdentifier(source, "FLD_LOGINID") + ", "
            + QuoteIdentifier(source, "FLD_PASSWORD") + ", "
            + QuoteIdentifier(source, "FLD_DELETED")
            + " FROM " + QuoteIdentifier(source, AccountTableName)
            + " WHERE LOWER(" + QuoteIdentifier(source, "FLD_LOGINID") + ")=LOWER(@loginId) LIMIT 1;";
        AddParameter(command, "@loginId", loginId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        return new GameAccountRecord(
            ReadString(reader, "FLD_LOGINID"),
            ReadString(reader, "FLD_PASSWORD"),
            ReadBoolean(reader, "FLD_DELETED"));
    }

    private async ValueTask<GameAccountRecord> EnsureUsableGameAccountAsync(string loginId, CancellationToken cancellationToken)
    {
        GameAccountRecord? account;
        try
        {
            account = await ReadGameAccountAsync(loginId, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not ArgumentException and not InvalidOperationException and not FileNotFoundException and not OperationCanceledException)
        {
            throw new InvalidOperationException("无法读取登录服务账号库：" + ex.Message, ex);
        }

        if (account is null)
        {
            throw new InvalidOperationException("登录服务账号库中未找到该游戏账号。");
        }

        if (account.IsDisabled)
        {
            throw new InvalidOperationException("该游戏账号已封禁，不能授予或启用后台能力。");
        }

        return account;
    }

    private async ValueTask<GameAccountSourceStatus> InspectGameAccountSourceAsync(CancellationToken cancellationToken)
    {
        try
        {
            var source = ResolveAccountDatabaseSource();
            if (source.Provider == AccountDatabaseProvider.Sqlite
                && !string.IsNullOrWhiteSpace(source.SqliteFilePath)
                && !File.Exists(source.SqliteFilePath))
            {
                return new GameAccountSourceStatus(source.DisplayProvider, "未发现账号库");
            }

            await using var connection = CreateConnection(source);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            var status = await TableExistsAsync(connection, source, AccountTableName, cancellationToken).ConfigureAwait(false)
                ? "可用"
                : "未发现账号表";
            return new GameAccountSourceStatus(source.DisplayProvider, status);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new GameAccountSourceStatus("未知", "不可用：" + ex.Message);
        }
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
                throw new InvalidOperationException("账号表尚未初始化，无法验证游戏账号。");
            }

            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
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

    private static AdminUserStoreDocument NormalizeStore(AdminUserStoreDocument store)
    {
        store.Users ??= new List<AdminUserRecord>();
        store.GameAccountAdmins ??= new List<AdminGameAccountAdminRecord>();
        return store;
    }

    private static AdminUserDto ToDto(AdminUserRecord record)
    {
        return new AdminUserDto
        {
            UserName = record.UserName,
            Source = AdminUserSourceNames.Local,
            Roles = [AdminRoleNames.Gm],
            IsDisabled = record.IsDisabled,
            CreatedAtUtc = record.CreatedAtUtc,
            LastPasswordChangedAtUtc = record.LastPasswordChangedAtUtc
        };
    }

    private static AdminUserDto ToDto(AdminGameAccountAdminRecord record)
    {
        return new AdminUserDto
        {
            UserName = record.LoginId,
            Source = AdminUserSourceNames.GameAccount,
            Roles = [AdminRoleNames.Gm],
            IsDisabled = record.IsDisabled,
            CreatedAtUtc = record.CreatedAtUtc,
            LastPasswordChangedAtUtc = record.LastAuthorizedAtUtc
        };
    }

    private static void ValidateUserName(string userName)
    {
        var normalized = NormalizeUserName(userName);
        if (normalized.Length is < 3 or > 32 || normalized.Any(ch => !char.IsLetterOrDigit(ch) && ch is not '_' and not '-' and not '.'))
        {
            throw new ArgumentException("用户名需为 3-32 位字母、数字、点、横线或下划线。", nameof(userName));
        }
    }

    private static void ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 10)
        {
            throw new ArgumentException("密码长度至少 10 位。", nameof(password));
        }
    }

    private static string NormalizeUserName(string userName)
    {
        return (userName ?? string.Empty).Trim();
    }

    private static string NormalizeGameAccountLoginId(string value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("游戏账号不能为空。");
        }

        if (normalized.Length > 128 || normalized.Any(char.IsControl))
        {
            throw new ArgumentException("游戏账号长度或字符不符合要求。");
        }

        return normalized;
    }

    private static IReadOnlyList<string> NormalizeRoles(IReadOnlyList<string> roles)
    {
        return [AdminRoleNames.Gm];
    }

    private bool IsBootstrapAdminEnabled()
    {
        return !string.IsNullOrWhiteSpace(options.BootstrapAdminUserName)
            && !string.IsNullOrWhiteSpace(options.BootstrapAdminPassword);
    }

    private AdminAuthenticatedUserDto? TryAuthenticateBootstrapAdmin(string normalizedUserName, string password)
    {
        if (!IsBootstrapAdminEnabled()
            || !string.Equals(normalizedUserName, options.BootstrapAdminUserName, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(password ?? string.Empty, options.BootstrapAdminPassword, StringComparison.Ordinal))
        {
            return null;
        }

        return new AdminAuthenticatedUserDto
        {
            UserName = options.BootstrapAdminUserName ?? normalizedUserName,
            Source = AdminUserSourceNames.Bootstrap,
            Roles = [AdminRoleNames.Gm],
            Permissions = AdminRoleCatalog.ResolvePermissions([AdminRoleNames.Gm])
        };
    }

    private static void AddParameter(DbCommand command, string name, object? value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value ?? DBNull.Value;
        command.Parameters.Add(parameter);
    }

    private static string ReadString(DbDataReader reader, string columnName)
    {
        var value = ReadValue(reader, columnName);
        return value is null || value is DBNull ? string.Empty : Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static bool ReadBoolean(DbDataReader reader, string columnName)
    {
        var value = ReadValue(reader, columnName);
        return value is not null && value is not DBNull && Convert.ToInt32(value, CultureInfo.InvariantCulture) != 0;
    }

    private static object? ReadValue(DbDataReader reader, string columnName)
    {
        for (var i = 0; i < reader.FieldCount; i++)
        {
            if (reader.GetName(i).Equals(columnName, StringComparison.OrdinalIgnoreCase))
            {
                return reader.GetValue(i);
            }
        }

        return null;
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

    private static string QuoteIdentifier(AccountDatabaseSource source, string identifier)
    {
        return source.Provider == AccountDatabaseProvider.Sqlite
            ? "\"" + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""
            : "`" + identifier.Replace("`", "``", StringComparison.Ordinal) + "`";
    }

    private enum AccountDatabaseProvider
    {
        Sqlite,
        MySql
    }

    private sealed class AdminUserStoreDocument
    {
        public string SchemaVersion { get; set; } = "1.0";

        public List<AdminUserRecord> Users { get; set; } = new();

        public List<AdminGameAccountAdminRecord> GameAccountAdmins { get; set; } = new();
    }

    private sealed class AdminUserRecord
    {
        public string UserName { get; set; } = string.Empty;

        public string PasswordHash { get; set; } = string.Empty;

        public List<string> Roles { get; set; } = new();

        public bool IsDisabled { get; set; }

        public DateTimeOffset CreatedAtUtc { get; set; }

        public DateTimeOffset LastPasswordChangedAtUtc { get; set; }
    }

    private sealed class AdminGameAccountAdminRecord
    {
        public string LoginId { get; set; } = string.Empty;

        public List<string> Roles { get; set; } = new();

        public bool IsDisabled { get; set; }

        public DateTimeOffset CreatedAtUtc { get; set; }

        public DateTimeOffset LastAuthorizedAtUtc { get; set; }
    }

    private sealed record GameAccountRecord(string LoginId, string Password, bool IsDisabled);

    private sealed record GameAccountSourceStatus(string Provider, string Status);

    private sealed record AccountDatabaseSource(
        AccountDatabaseProvider Provider,
        string ConnectionString,
        string DatabaseName,
        string SourceName,
        string? SqliteFilePath = null)
    {
        public string DisplayProvider => Provider == AccountDatabaseProvider.Sqlite ? "SQLite" : "MySQL";
    }
}
