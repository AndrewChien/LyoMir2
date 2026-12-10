using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DBSvr;
using DBSvr.DB.Schema;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using SystemModule.Common;

namespace DBMigrator
{
    internal static class Program
    {
        private const string DefaultMud2DbRelativePath = @".\Mud2\DB";
        private const string DefaultSqliteConnectionString = "Data Source=Mir2.db;Cache=Shared;Mode=ReadWriteCreate;";

        private static readonly ImportTableSpec[] ImportTables =
        {
            new ImportTableSpec(
                "Magic.DB",
                "tbl_magics",
                new[]
                {
                    "Idx", "MagID", "MagName", "EffectType", "Effect", "Spell", "Power", "MaxPower", "DefSpell", "DefPower",
                    "DefMaxPower", "Job", "NeedL1", "L1Train", "NeedL2", "L2Train", "NeedL3", "L3Train", "Delay", "Descr"
                },
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Idx"] = "MagID"
                }),
            new ImportTableSpec(
                "Monster.DB",
                "tbl_monsters",
                new[]
                {
                    "Idx", "Name", "Race", "RaceImg", "Appr", "Lvl", "Undead", "CoolEye", "Exp", "HP", "MP", "AC", "MAC",
                    "DC", "DCMAX", "MC", "SC", "SPEED", "HIT", "WALK_SPD", "WalkStep", "WalkWait", "ATTACK_SPD"
                },
                includeRowIndex: true),
            new ImportTableSpec(
                "StdItems.DB",
                "tbl_stditems",
                new[]
                {
                    "Idx", "Name", "StdMode", "Shape", "Weight", "AniCount", "Source", "Reserved", "Looks", "DuraMax",
                    "AC", "AC2", "MAC", "MAC2", "DC", "DC2", "MC", "MC2", "SC", "SC2", "Need", "NeedLevel", "Price",
                    "Stock", "HP", "MP"
                },
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["StdMode"] = "Stdmode",
                    ["AniCount"] = "Anicount",
                    ["AC"] = "Ac",
                    ["AC2"] = "Ac2",
                    ["MAC"] = "Mac",
                    ["MAC2"] = "Mac2",
                    ["DC"] = "Dc",
                    ["DC2"] = "Dc2",
                    ["MC"] = "Mc",
                    ["MC2"] = "Mc2",
                    ["SC"] = "Sc",
                    ["SC2"] = "Sc2"
                })
        };

        private static async System.Threading.Tasks.Task<int> Main(string[] args)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

            try
            {
                if (HasArgument(args, "--mud2-db-import") || HasArgument(args, "--import-mud2-db"))
                {
                    Mud2DbImporter.Import(args, WriteLog);
                    return 0;
                }

                if (DbsDatabaseToolCommands.IsCommand(args))
                {
                    return await DbsDatabaseToolCommands.ExecuteAsync(args, WriteLog);
                }

                PrintUsage();
                Console.ReadKey();
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("[错误] " + ex.Message);
                Console.Error.WriteLine(ex);
                return 1;
            }
        }

        private static void PrintUsage()
        {
            Console.WriteLine("DBMigrator 用法:");
            Console.WriteLine("  DBMigrator.exe --mud2-db-import");
            Console.WriteLine("  DBMigrator.exe --mud2-db-import --runtime-dir G:\\DotnetGames\\LyoMir2\\Build");
            Console.WriteLine("  DBMigrator.exe --mud2-db-import --sqlite-connection \"Data Source=Mir2.db;\" --mysql-connection \"server=127.0.0.1;uid=root;pwd=root;database=Mir2;\"");
            Console.WriteLine("  DBMigrator.exe --migrate-mysql-to-sqlite --runtime-dir G:\\DotnetGames\\LyoMir2\\Build");
            Console.WriteLine("  DBMigrator.exe --migrate-sqlite-to-mysql --runtime-dir G:\\DotnetGames\\LyoMir2\\Build");
            Console.WriteLine("  DBMigrator.exe --apply-schema-and-exit --runtime-dir G:\\DotnetGames\\LyoMir2\\Build --db-type Sqlite");
            Console.WriteLine("  DBMigrator.exe --validate-db-and-exit --runtime-dir G:\\DotnetGames\\LyoMir2\\Build --require-basic-data");
            Console.WriteLine("  DBMigrator.exe --validate-empty-schema-and-exit --db-type Sqlite --sqlite-connection \"Data Source=temp.db;Cache=Shared;Mode=ReadWriteCreate;\"");
            Console.WriteLine("  DBMigrator.exe --validate-db-resilience-and-exit");
            Console.WriteLine("  DBMigrator.exe --validate-mysql-connection-options-and-exit");
            Console.WriteLine("  DBMigrator.exe --validate-startup-and-exit --runtime-dir G:\\DotnetGames\\LyoMir2\\Build --timeout-seconds 30");
            Console.WriteLine();
            Console.WriteLine("说明:");
            Console.WriteLine("  - Mud2 导入固定读取运行目录下 .\\Mud2\\DB\\Magic.DB、Monster.DB、StdItems.DB，并覆盖 SQLite/MySQL 的 tbl_magics、tbl_monsters、tbl_stditems。");
            Console.WriteLine("  - DBSvr 数据库迁移、Schema 应用和验证命令已统一由 DBMigrator 执行；默认读取运行目录下 .\\DBServer\\dbsvr.conf。");
        }

        private static void WriteLog(string str)
        {
            Console.WriteLine(str);
        }

        private static string ResolveRuntimeDirectory(string[] args)
        {
            var runtimeDirectory = GetOptionValue(args, "--runtime-dir", "--runtime-directory", "--base-dir", "--base-directory");
            return string.IsNullOrWhiteSpace(runtimeDirectory)
                ? Directory.GetCurrentDirectory()
                : Path.GetFullPath(runtimeDirectory);
        }

        private static bool HasArgument(string[] args, string name)
        {
            return args != null && args.Any(arg => string.Equals(arg, name, StringComparison.OrdinalIgnoreCase));
        }

        private static string? GetOptionValue(string[] args, params string[] names)
        {
            if (args == null || names == null || names.Length == 0)
            {
                return null;
            }

            for (var i = 0; i < args.Length; i++)
            {
                foreach (var name in names)
                {
                    if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    {
                        return i + 1 < args.Length ? args[i + 1] : null;
                    }

                    var prefix = name + "=";
                    if (args[i].StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        return args[i].Substring(prefix.Length);
                    }
                }
            }

            return null;
        }

        private static class Mud2DbImporter
        {
            public static void Import(string[] args, Action<string> log)
            {
                var runtimeDirectory = ResolveRuntimeDirectory(args);
                var mud2DbDirectory = ResolveMud2DbDirectory(args, runtimeDirectory);
                var defaults = ImportConnectionDefaults.Load(runtimeDirectory);

                var sqliteConnectionOverride = GetOptionValue(args, "--sqlite-connection", "--sqlite-connection-string");
                var sqliteConnectionString = sqliteConnectionOverride ?? defaults.SqliteConnectionString;
                var sqliteConnectionBaseDirectory = sqliteConnectionOverride == null
                    ? defaults.SqliteConnectionBaseDirectory
                    : runtimeDirectory;
                var mySqlConnectionString = GetOptionValue(args, "--mysql-connection", "--mysql-connection-string")
                                            ?? defaults.MySqlConnectionString;

                sqliteConnectionString = DatabaseConfig.ResolveSqliteConnectionString(
                    sqliteConnectionString,
                    sqliteConnectionBaseDirectory,
                    out var sqliteFilePath);
                mySqlConnectionString = DatabaseConfig.NormalizeMySqlConnectionString(mySqlConnectionString);

                log("[Mud2DB导入] 运行目录: " + runtimeDirectory);
                log("[Mud2DB导入] 旧库目录: " + mud2DbDirectory);
                log("[Mud2DB导入] SQLite: " + sqliteFilePath);
                log("[Mud2DB导入] MySQL: " + MaskMySqlConnection(mySqlConnectionString));

                var tables = LoadSourceTables(mud2DbDirectory, log);

                using var sqliteConnection = new SqliteConnection(sqliteConnectionString);
                sqliteConnection.Open();
                ApplySqlitePragmas(sqliteConnection);
                ApplySchemaMigration(sqliteConnection, DatabaseProviderKind.Sqlite, log);

                using var mySqlConnection = new MySqlConnection(mySqlConnectionString);
                mySqlConnection.Open();
                ApplyMySqlSessionOptions(mySqlConnection);
                ApplySchemaMigration(mySqlConnection, DatabaseProviderKind.MySql, log);

                using var sqliteTransaction = sqliteConnection.BeginTransaction();
                using var mySqlTransaction = mySqlConnection.BeginTransaction();
                try
                {
                    ImportToDatabase(sqliteConnection, sqliteTransaction, DatabaseProviderKind.Sqlite, tables, log);
                    ImportToDatabase(mySqlConnection, mySqlTransaction, DatabaseProviderKind.MySql, tables, log);

                    sqliteTransaction.Commit();
                    mySqlTransaction.Commit();
                }
                catch
                {
                    RollbackQuietly(sqliteTransaction);
                    RollbackQuietly(mySqlTransaction);
                    throw;
                }

                VerifyImportedCounts(sqliteConnection, DatabaseProviderKind.Sqlite, tables, log);
                VerifyImportedCounts(mySqlConnection, DatabaseProviderKind.MySql, tables, log);
                log("[Mud2DB导入] 覆盖导入完成。");
            }

            private static void ApplySchemaMigration(DbConnection connection, DatabaseProviderKind provider, Action<string> log)
            {
                var dialect = SqlDialectFactory.Create(provider);
                var migrator = new SchemaMigrator(SchemaMigrator.CreateDefaultMigrations(dialect));
                migrator.ApplyPendingMigrations(connection, dialect);
                log("[Mud2DB] " + provider + " schema ready.");
            }

            private static IReadOnlyDictionary<ImportTableSpec, IReadOnlyList<Dictionary<string, object>>> LoadSourceTables(
                string mud2DbDirectory,
                Action<string> log)
            {
                var result = new Dictionary<ImportTableSpec, IReadOnlyList<Dictionary<string, object>>>();

                foreach (var spec in ImportTables)
                {
                    var filePath = Path.Combine(mud2DbDirectory, spec.FileName);
                    if (!File.Exists(filePath))
                    {
                        throw new FileNotFoundException("找不到固定旧库文件: " + filePath, filePath);
                    }

                    var table = ParadoxTableReader.Read(filePath);
                    var rows = MapRows(spec, table).ToList();
                    result.Add(spec, rows);
                    log("[Mud2DB导入] 已读取 " + spec.FileName + ": " + rows.Count.ToString(CultureInfo.InvariantCulture) + " 行。");
                }

                return result;
            }

            private static IEnumerable<Dictionary<string, object>> MapRows(ImportTableSpec spec, ParadoxTable table)
            {
                var index = 1;
                foreach (var sourceRow in table.Rows)
                {
                    var row = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                    if (spec.IncludeRowIndex)
                    {
                        row["Idx"] = index;
                    }

                    foreach (var targetColumn in spec.TargetColumns)
                    {
                        if (row.ContainsKey(targetColumn))
                        {
                            continue;
                        }

                        var sourceColumn = spec.GetSourceColumn(targetColumn);
                        row[targetColumn] = sourceRow.TryGetValue(sourceColumn, out var value) ? value : GetDefaultValue(targetColumn);
                    }

                    index++;
                    yield return row;
                }
            }

            private static object GetDefaultValue(string columnName)
            {
                return columnName.EndsWith("Name", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(columnName, "Name", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(columnName, "Descr", StringComparison.OrdinalIgnoreCase)
                    ? string.Empty
                    : 0;
            }

            private static void ImportToDatabase(
                DbConnection connection,
                DbTransaction transaction,
                DatabaseProviderKind provider,
                IReadOnlyDictionary<ImportTableSpec, IReadOnlyList<Dictionary<string, object>>> tables,
                Action<string> log)
            {
                var dialect = SqlDialect.For(provider);

                foreach (var pair in tables)
                {
                    var spec = pair.Key;
                    var rows = pair.Value;
                    var tableName = ResolveExistingTableName(connection, transaction, provider, spec.TargetTableName);
                    var availableColumns = LoadColumns(connection, transaction, provider, tableName);
                    var insertColumns = spec.GetInsertColumns(availableColumns);

                    if (insertColumns.Count == 0)
                    {
                        throw new InvalidOperationException("目标表没有可导入字段: " + tableName);
                    }

                    ExecuteNonQuery(connection, transaction, "DELETE FROM " + dialect.QuoteIdentifier(tableName));
                    InsertRows(connection, transaction, dialect, tableName, insertColumns, rows);
                    log("[Mud2DB导入] " + provider + "." + tableName + " 已覆盖导入 " + rows.Count.ToString(CultureInfo.InvariantCulture) + " 行。");
                }
            }

            private static void RollbackQuietly(DbTransaction transaction)
            {
                try
                {
                    transaction.Rollback();
                }
                catch
                {
                }
            }

            private static void VerifyImportedCounts(
                DbConnection connection,
                DatabaseProviderKind provider,
                IReadOnlyDictionary<ImportTableSpec, IReadOnlyList<Dictionary<string, object>>> tables,
                Action<string> log)
            {
                var dialect = SqlDialect.For(provider);

                foreach (var pair in tables)
                {
                    var spec = pair.Key;
                    var expected = pair.Value.Count;
                    var tableName = ResolveExistingTableName(connection, null, provider, spec.TargetTableName);
                    var actual = ReadTableCount(connection, dialect, tableName);
                    if (actual != expected)
                    {
                        throw new InvalidOperationException(
                            provider + "." + tableName + " 导入行数校验失败，expected="
                            + expected.ToString(CultureInfo.InvariantCulture)
                            + ", actual="
                            + actual.ToString(CultureInfo.InvariantCulture));
                    }

                    log("[Mud2DB导入] " + provider + "." + tableName + " 行数校验通过: " + actual.ToString(CultureInfo.InvariantCulture));
                }
            }

            private static int ReadTableCount(DbConnection connection, SqlDialect dialect, string tableName)
            {
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM " + dialect.QuoteIdentifier(tableName);
                return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
            }

            private static string ResolveExistingTableName(
                DbConnection connection,
                DbTransaction? transaction,
                DatabaseProviderKind provider,
                string requestedTableName)
            {
                var candidates = new[]
                {
                    requestedTableName,
                    ToProjectTableName(requestedTableName)
                }.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

                if (provider == DatabaseProviderKind.Sqlite)
                {
                    using var command = connection.CreateCommand();
                    command.Transaction = transaction;
                    command.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND lower(name)=lower(@tableName) LIMIT 1;";
                    var parameter = command.CreateParameter();
                    parameter.ParameterName = "@tableName";
                    command.Parameters.Add(parameter);

                    foreach (var candidate in candidates)
                    {
                        parameter.Value = candidate;
                        var value = command.ExecuteScalar();
                        if (value != null && value is not DBNull)
                        {
                            return Convert.ToString(value, CultureInfo.InvariantCulture)
                                   ?? throw new InvalidOperationException("目标表名为空: " + requestedTableName);
                        }
                    }
                }
                else
                {
                    using var command = connection.CreateCommand();
                    command.Transaction = transaction;
                    command.CommandText = "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = DATABASE() AND lower(TABLE_NAME)=lower(@tableName) LIMIT 1;";
                    var parameter = command.CreateParameter();
                    parameter.ParameterName = "@tableName";
                    command.Parameters.Add(parameter);

                    foreach (var candidate in candidates)
                    {
                        parameter.Value = candidate;
                        var value = command.ExecuteScalar();
                        if (value != null && value is not DBNull)
                        {
                            return Convert.ToString(value, CultureInfo.InvariantCulture)
                                   ?? throw new InvalidOperationException("目标表名为空: " + requestedTableName);
                        }
                    }
                }

                throw new InvalidOperationException("目标数据库缺少表: " + requestedTableName + "。请先执行数据库 schema 初始化。");
            }

            private static string ToProjectTableName(string lowerTableName)
            {
                if (string.Equals(lowerTableName, "tbl_magics", StringComparison.OrdinalIgnoreCase))
                {
                    return "TBL_Magics";
                }

                if (string.Equals(lowerTableName, "tbl_monsters", StringComparison.OrdinalIgnoreCase))
                {
                    return "TBL_Monsters";
                }

                if (string.Equals(lowerTableName, "tbl_stditems", StringComparison.OrdinalIgnoreCase))
                {
                    return "TBL_StdItems";
                }

                return lowerTableName;
            }

            private static HashSet<string> LoadColumns(
                DbConnection connection,
                DbTransaction transaction,
                DatabaseProviderKind provider,
                string tableName)
            {
                var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (provider == DatabaseProviderKind.Sqlite)
                {
                    using var command = connection.CreateCommand();
                    command.Transaction = transaction;
                    command.CommandText = "PRAGMA table_info(" + SqlDialect.For(provider).QuoteIdentifier(tableName) + ");";
                    using var reader = command.ExecuteReader();
                    while (reader.Read())
                    {
                        var columnName = Convert.ToString(reader["name"], CultureInfo.InvariantCulture);
                        if (!string.IsNullOrWhiteSpace(columnName))
                        {
                            columns.Add(columnName);
                        }
                    }
                }
                else
                {
                    using var command = connection.CreateCommand();
                    command.Transaction = transaction;
                    command.CommandText = "SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @tableName;";
                    var parameter = command.CreateParameter();
                    parameter.ParameterName = "@tableName";
                    parameter.Value = tableName;
                    command.Parameters.Add(parameter);
                    using var reader = command.ExecuteReader();
                    while (reader.Read())
                    {
                        var columnName = Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture);
                        if (!string.IsNullOrWhiteSpace(columnName))
                        {
                            columns.Add(columnName);
                        }
                    }
                }

                return columns;
            }

            private static void InsertRows(
                DbConnection connection,
                DbTransaction transaction,
                SqlDialect dialect,
                string tableName,
                IReadOnlyList<string> columns,
                IReadOnlyList<Dictionary<string, object>> rows)
            {
                if (rows.Count == 0)
                {
                    return;
                }

                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = "INSERT INTO " + dialect.QuoteIdentifier(tableName) +
                                      " (" + string.Join(", ", columns.Select(dialect.QuoteIdentifier)) + ") VALUES (" +
                                      string.Join(", ", columns.Select(column => dialect.ParameterPrefix + column)) + ");";

                foreach (var column in columns)
                {
                    var parameter = command.CreateParameter();
                    parameter.ParameterName = dialect.ParameterPrefix + column;
                    command.Parameters.Add(parameter);
                }

                foreach (var row in rows)
                {
                    foreach (DbParameter parameter in command.Parameters)
                    {
                        var column = parameter.ParameterName.Substring(dialect.ParameterPrefix.Length);
                        parameter.Value = row.TryGetValue(column, out var value) ? value ?? DBNull.Value : GetDefaultValue(column);
                    }

                    command.ExecuteNonQuery();
                }
            }

            private static void ExecuteNonQuery(DbConnection connection, DbTransaction transaction, string sql)
            {
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = sql;
                command.ExecuteNonQuery();
            }

            private static void ApplySqlitePragmas(SqliteConnection connection)
            {
                using var command = connection.CreateCommand();
                command.CommandText = DatabaseConfig.SqlitePragmas;
                command.ExecuteNonQuery();
            }

            private static void ApplyMySqlSessionOptions(MySqlConnection connection)
            {
                using var command = connection.CreateCommand();
                command.CommandText =
                    "SET SESSION sql_mode = IF(FIND_IN_SET('NO_AUTO_VALUE_ON_ZERO', @@SESSION.sql_mode), " +
                    "@@SESSION.sql_mode, CONCAT(@@SESSION.sql_mode, IF(@@SESSION.sql_mode = '', '', ','), 'NO_AUTO_VALUE_ON_ZERO'));";
                command.ExecuteNonQuery();
            }

            private static string ResolveMud2DbDirectory(string[] args, string runtimeDirectory)
            {
                var dbDirectory = GetOptionValue(args, "--mud2-db-dir", "--mud2-db-directory", "--source-dir", "--source-directory");
                if (string.IsNullOrWhiteSpace(dbDirectory))
                {
                    dbDirectory = DefaultMud2DbRelativePath;
                }

                return Path.GetFullPath(Path.Combine(runtimeDirectory, dbDirectory));
            }

            private static string MaskMySqlConnection(string connectionString)
            {
                try
                {
                    var builder = new MySqlConnectionStringBuilder(connectionString);
                    var password = builder.Password;
                    if (!string.IsNullOrEmpty(password))
                    {
                        builder.Password = "***";
                    }

                    return builder.ConnectionString;
                }
                catch
                {
                    return connectionString;
                }
            }
        }

        private sealed class ImportConnectionDefaults
        {
            private ImportConnectionDefaults(
                string mySqlConnectionString,
                string sqliteConnectionString,
                string sqliteConnectionBaseDirectory)
            {
                MySqlConnectionString = mySqlConnectionString;
                SqliteConnectionString = sqliteConnectionString;
                SqliteConnectionBaseDirectory = sqliteConnectionBaseDirectory;
            }

            public string MySqlConnectionString { get; }

            public string SqliteConnectionString { get; }

            public string SqliteConnectionBaseDirectory { get; }

            public static ImportConnectionDefaults Load(string runtimeDirectory)
            {
                var mySqlConnectionString = DatabaseConfig.DefaultMySqlConnectionString;
                var sqliteConnectionString = DefaultSqliteConnectionString;
                var sqliteConnectionBaseDirectory = runtimeDirectory;
                var configPath = Path.Combine(runtimeDirectory, "DBServer", "dbsvr.conf");

                if (File.Exists(configPath))
                {
                    var config = new ConfFile(configPath);
                    if (config.Load())
                    {
                        mySqlConnectionString = FirstNonEmpty(
                            config.ReadString("DataBase", "ConnctionString", string.Empty),
                            config.ReadString("DataBase", "ConnectionString", string.Empty),
                            mySqlConnectionString);
                        sqliteConnectionString = FirstNonEmpty(
                            config.ReadString("DataBase", "SqliteConnctionString", string.Empty),
                            config.ReadString("DataBase", "SqliteConnectionString", string.Empty),
                            sqliteConnectionString);
                        sqliteConnectionBaseDirectory = Path.GetDirectoryName(configPath) ?? runtimeDirectory;
                    }
                }

                return new ImportConnectionDefaults(mySqlConnectionString, sqliteConnectionString, sqliteConnectionBaseDirectory);
            }

            private static string FirstNonEmpty(params string[] values)
            {
                foreach (var value in values)
                {
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        return value;
                    }
                }

                return string.Empty;
            }
        }

        private sealed class ImportTableSpec
        {
            private readonly IReadOnlyDictionary<string, string> _sourceColumnAliases;

            public ImportTableSpec(
                string fileName,
                string targetTableName,
                IReadOnlyList<string> targetColumns,
                IReadOnlyDictionary<string, string>? sourceColumnAliases = null,
                bool includeRowIndex = false)
            {
                FileName = fileName;
                TargetTableName = targetTableName;
                TargetColumns = targetColumns;
                _sourceColumnAliases = sourceColumnAliases ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                IncludeRowIndex = includeRowIndex;
            }

            public string FileName { get; }

            public string TargetTableName { get; }

            public IReadOnlyList<string> TargetColumns { get; }

            public bool IncludeRowIndex { get; }

            public string GetSourceColumn(string targetColumn)
            {
                return _sourceColumnAliases.TryGetValue(targetColumn, out var sourceColumn)
                    ? sourceColumn
                    : targetColumn;
            }

            public IReadOnlyList<string> GetInsertColumns(ISet<string> availableColumns)
            {
                return TargetColumns
                    .Where(column => availableColumns.Contains(column))
                    .ToArray();
            }
        }

        private sealed class ParadoxTable
        {
            public ParadoxTable(IReadOnlyList<ParadoxField> fields, IReadOnlyList<Dictionary<string, object>> rows)
            {
                Fields = fields;
                Rows = rows;
            }

            public IReadOnlyList<ParadoxField> Fields { get; }

            public IReadOnlyList<Dictionary<string, object>> Rows { get; }
        }

        private sealed class ParadoxField
        {
            public ParadoxField(string name, byte type, int size)
            {
                Name = name;
                Type = type;
                Size = size;
            }

            public string Name { get; }

            public byte Type { get; }

            public int Size { get; }
        }

        private static class ParadoxTableReader
        {
            private const int HeaderSizeOffset = 0x02;
            private const int RecordCountOffset = 0x06;
            private const int FirstBlockOffset = 0x0E;
            private const int FieldCountOffset = 0x21;
            private const int FieldDescriptorOffset = 0x78;
            private const int FieldNameAreaPadding = 265;
            private const int DataBlockHeaderSize = 6;
            private const int DataBlockSize = 2048;

            public static ParadoxTable Read(string path)
            {
                var bytes = File.ReadAllBytes(path);
                if (bytes.Length < DataBlockSize)
                {
                    throw new InvalidDataException("Paradox DB 文件过小: " + path);
                }

                var recordSize = ReadUInt16Little(bytes, 0);
                var headerSize = ReadUInt16Little(bytes, HeaderSizeOffset);
                var recordCount = ReadInt32Little(bytes, RecordCountOffset);
                var firstBlock = ReadUInt16Little(bytes, FirstBlockOffset);
                var fieldCount = ReadUInt16Little(bytes, FieldCountOffset);

                if (recordSize <= 0 || headerSize <= 0 || recordCount < 0 || firstBlock <= 0 || fieldCount <= 0)
                {
                    throw new InvalidDataException("Paradox DB 文件头无效: " + path);
                }

                var fields = ReadFields(bytes, fieldCount);
                var expectedRecordSize = fields.Sum(field => field.Size);
                if (expectedRecordSize != recordSize)
                {
                    throw new InvalidDataException(
                        "Paradox DB 字段长度与记录长度不一致: " + path +
                        " fields=" + expectedRecordSize.ToString(CultureInfo.InvariantCulture) +
                        " record=" + recordSize.ToString(CultureInfo.InvariantCulture));
                }

                var rows = ReadRows(bytes, headerSize, recordSize, recordCount, firstBlock, fields);
                return new ParadoxTable(fields, rows);
            }

            private static IReadOnlyList<ParadoxField> ReadFields(byte[] bytes, int fieldCount)
            {
                var fields = new List<ParadoxField>(fieldCount);
                var names = ReadFieldNames(bytes, fieldCount);

                for (var i = 0; i < fieldCount; i++)
                {
                    var descriptorOffset = FieldDescriptorOffset + i * 2;
                    if (descriptorOffset + 1 >= bytes.Length)
                    {
                        throw new InvalidDataException("Paradox DB 字段描述越界。");
                    }

                    fields.Add(new ParadoxField(names[i], bytes[descriptorOffset], bytes[descriptorOffset + 1]));
                }

                return fields;
            }

            private static IReadOnlyList<string> ReadFieldNames(byte[] bytes, int fieldCount)
            {
                var names = new List<string>(fieldCount);
                var offset = FieldDescriptorOffset + fieldCount * 6 + FieldNameAreaPadding;

                for (var i = 0; i < fieldCount; i++)
                {
                    if (offset >= bytes.Length)
                    {
                        throw new InvalidDataException("Paradox DB 字段名越界。");
                    }

                    var end = offset;
                    while (end < bytes.Length && bytes[end] != 0)
                    {
                        end++;
                    }

                    if (end >= bytes.Length)
                    {
                        throw new InvalidDataException("Paradox DB 字段名缺少结尾。");
                    }

                    var name = Encoding.ASCII.GetString(bytes, offset, end - offset);
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        throw new InvalidDataException("Paradox DB 字段名为空。");
                    }

                    names.Add(name);
                    offset = end + 1;
                }

                return names;
            }

            private static IReadOnlyList<Dictionary<string, object>> ReadRows(
                byte[] bytes,
                int headerSize,
                int recordSize,
                int recordCount,
                int firstBlock,
                IReadOnlyList<ParadoxField> fields)
            {
                var rows = new List<Dictionary<string, object>>(recordCount);
                var recordsPerBlock = (DataBlockSize - DataBlockHeaderSize) / recordSize;
                var visitedBlocks = new HashSet<int>();
                var block = firstBlock;

                while (block > 0 && rows.Count < recordCount)
                {
                    if (!visitedBlocks.Add(block))
                    {
                        throw new InvalidDataException("Paradox DB 数据页链出现循环，block=" + block.ToString(CultureInfo.InvariantCulture));
                    }

                    var blockOffset = headerSize + (block - 1) * DataBlockSize;
                    if (blockOffset < 0 || blockOffset + DataBlockHeaderSize > bytes.Length)
                    {
                        throw new InvalidDataException("Paradox DB 数据页越界，block=" + block.ToString(CultureInfo.InvariantCulture));
                    }

                    var nextBlock = ReadUInt16Little(bytes, blockOffset);
                    for (var recordIndex = 0; recordIndex < recordsPerBlock && rows.Count < recordCount; recordIndex++)
                    {
                        var recordOffset = blockOffset + DataBlockHeaderSize + recordIndex * recordSize;
                        if (recordOffset + recordSize > bytes.Length)
                        {
                            throw new InvalidDataException("Paradox DB 记录越界。");
                        }

                        rows.Add(ReadRow(bytes, recordOffset, fields));
                    }

                    block = nextBlock;
                }

                if (rows.Count != recordCount)
                {
                    throw new InvalidDataException(
                        "Paradox DB 读取记录数不一致，expected=" + recordCount.ToString(CultureInfo.InvariantCulture) +
                        ", actual=" + rows.Count.ToString(CultureInfo.InvariantCulture));
                }

                return rows;
            }

            private static Dictionary<string, object> ReadRow(byte[] bytes, int offset, IReadOnlyList<ParadoxField> fields)
            {
                var row = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                foreach (var field in fields)
                {
                    row[field.Name] = ReadValue(bytes, offset, field);
                    offset += field.Size;
                }

                return row;
            }

            private static object ReadValue(byte[] bytes, int offset, ParadoxField field)
            {
                return field.Type == 1
                    ? ReadString(bytes, offset, field.Size)
                    : DecodeParadoxNumber(bytes, offset, field.Size);
            }

            private static string ReadString(byte[] bytes, int offset, int size)
            {
                var length = 0;
                while (length < size && bytes[offset + length] != 0)
                {
                    length++;
                }

                return length == 0
                    ? string.Empty
                    : SystemModule.LegacyProtocolEncoding.Gb2312.GetString(bytes, offset, length).TrimEnd('\0');
            }

            private static long DecodeParadoxNumber(byte[] bytes, int offset, int size)
            {
                if (size <= 0)
                {
                    return 0;
                }

                var buffer = new byte[size];
                Array.Copy(bytes, offset, buffer, 0, size);
                if (buffer.All(value => value == 0))
                {
                    return 0;
                }

                buffer[0] ^= 0x80;

                long value = 0;
                for (var i = 0; i < buffer.Length; i++)
                {
                    value = (value << 8) | buffer[i];
                }

                var signBit = 1L << (size * 8 - 1);
                if ((value & signBit) != 0)
                {
                    value -= 1L << (size * 8);
                }

                return value;
            }

            private static int ReadUInt16Little(byte[] bytes, int offset)
            {
                return bytes[offset] | (bytes[offset + 1] << 8);
            }

            private static int ReadInt32Little(byte[] bytes, int offset)
            {
                return bytes[offset] |
                       (bytes[offset + 1] << 8) |
                       (bytes[offset + 2] << 16) |
                       (bytes[offset + 3] << 24);
            }
        }

        private sealed class SqlDialect
        {
            private SqlDialect(DatabaseProviderKind provider)
            {
                Provider = provider;
                ParameterPrefix = "@";
            }

            public DatabaseProviderKind Provider { get; }

            public string ParameterPrefix { get; }

            public static SqlDialect For(DatabaseProviderKind provider)
            {
                return new SqlDialect(provider);
            }

            public string QuoteIdentifier(string identifier)
            {
                return Provider == DatabaseProviderKind.MySql
                    ? "`" + identifier.Replace("`", "``") + "`"
                    : "\"" + identifier.Replace("\"", "\"\"") + "\"";
            }
        }
    }
}
