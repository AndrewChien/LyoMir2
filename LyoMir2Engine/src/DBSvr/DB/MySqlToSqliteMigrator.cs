using Microsoft.Data.Sqlite;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using DBSvr.DB.Schema;
using SystemModule.Common;

namespace DBSvr
{
    public static class MySqlToSqliteMigrator
    {
        private sealed class ColumnInfo
        {
            public string Name { get; init; }
            public string DataType { get; init; }
            public string ColumnType { get; init; }
            public long? CharacterMaximumLength { get; init; }
            public long? NumericPrecision { get; init; }
            public long? NumericScale { get; init; }
            public bool IsNullable { get; init; }
            public string DefaultValue { get; init; }
            public bool IsAutoIncrement { get; init; }
        }

        private sealed class IndexInfo
        {
            public bool IsUnique { get; set; }
            public List<string> Columns { get; } = new();
        }

        private sealed class SqliteColumnInfo
        {
            public string Name { get; init; }
            public string Type { get; init; }
            public bool NotNull { get; init; }
            public string DefaultValue { get; init; }
            public int PrimaryKeyOrdinal { get; init; }
            public bool IsAutoIncrement { get; init; }
        }

        /// <summary>
        /// 完整迁移整个数据库：MySql -> Sqlite
        /// </summary>
        /// <param name="mySqlConnectionString"></param>
        /// <param name="sqliteConnectionString"></param>
        /// <param name="log"></param>
        /// <param name="overwriteSqliteFile"></param>
        public static void MigrateAllTables(string mySqlConnectionString, string sqliteConnectionString, Action<string> log, bool overwriteSqliteFile)
        {
            log ??= _ => { };

            using var my = new MySqlConnection(mySqlConnectionString);
            my.Open();

            var resolvedSqliteConnectionString = DatabaseConfig.ResolveSqliteConnectionString(sqliteConnectionString, AppContext.BaseDirectory, out var sqliteFilePath);
            if (!string.IsNullOrWhiteSpace(sqliteFilePath) && sqliteFilePath != ":memory:")
            {
                var dir = Path.GetDirectoryName(sqliteFilePath);
                if (!string.IsNullOrWhiteSpace(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                if (File.Exists(sqliteFilePath) && overwriteSqliteFile)
                {
                    var backup = sqliteFilePath + ".bak_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
                    File.Move(sqliteFilePath, backup, overwrite: true);
                    log($"[SQLite] 已备份旧库: {backup}");
                }
            }

            using var sqlite = new SqliteConnection(resolvedSqliteConnectionString);
            sqlite.Open();
            SqliteDbUtil.ApplyPragmas(sqlite);

            var tables = GetMySqlTables(my);
            if (tables.Count == 0)
            {
                log("[MySQL] 未发现任何表，跳过迁移。");
                return;
            }

            log($"[MySQL] 发现 {tables.Count} 张表，开始迁移到 SQLite…");

            foreach (var table in tables)
            {
                log($"[Migrate] {table}");
                var columns = GetMySqlColumns(my, table);
                var pkColumns = GetMySqlPrimaryKeyColumns(my, table);
                var indexes = GetMySqlIndexes(my, table);

                DropSqliteTable(sqlite, table);
                CreateSqliteTable(sqlite, table, columns, pkColumns);

                var copiedRows = CopyTableData(my, sqlite, table, columns);

                CreateSqliteIndexes(sqlite, table, indexes);
                log($"[Migrate] {table}: {copiedRows} 行");
            }

            VerifyMySqlToSqlite(my, sqlite, tables, log);
            log("[Migrate] 完成。");
        }

        /// <summary>
        /// 完整迁移整个数据库：SQLite -> MySQL。
        /// </summary>
        public static void MigrateSqliteToMySql(string sqliteConnectionString, string mySqlConnectionString, Action<string> log, bool overwriteMySqlTables)
        {
            log ??= _ => { };

            var resolvedSqliteConnectionString = DatabaseConfig.ResolveSqliteConnectionString(sqliteConnectionString, AppContext.BaseDirectory, out var sqliteFilePath);
            if (!string.IsNullOrWhiteSpace(sqliteFilePath) && sqliteFilePath != ":memory:" && !File.Exists(sqliteFilePath))
            {
                throw new FileNotFoundException("SQLite 源数据库不存在，无法迁移到 MySQL。", sqliteFilePath);
            }

            using var sqlite = new SqliteConnection(resolvedSqliteConnectionString);
            sqlite.Open();
            SqliteDbUtil.ApplyPragmas(sqlite);

            using var mysqlConnection = DatabaseConnectionFactory.CreateOpenConnection(DatabaseProviderKind.MySql, DatabaseConfig.NormalizeMySqlConnectionString(mySqlConnectionString));
            var my = (MySqlConnection)mysqlConnection;

            var tables = GetSqliteTables(sqlite);
            if (tables.Count == 0)
            {
                log("[SQLite] 未发现任何表，跳过迁移。");
                return;
            }

            if (overwriteMySqlTables)
            {
                BackupMySqlDatabase(my, mySqlConnectionString, log);
                DropMySqlTables(my, log);
            }

            log($"[SQLite] 发现 {tables.Count} 张表，开始迁移到 MySQL…");
            foreach (var table in tables)
            {
                log($"[Migrate] {table}");
                var columns = GetSqliteColumns(sqlite, table);
                var indexes = GetSqliteIndexes(sqlite, table);
                CreateMySqlTable(my, table, columns);
                var copiedRows = CopyTableData(sqlite, my, table, columns);
                CreateMySqlIndexes(my, table, columns, indexes);
                log($"[Migrate] {table}: {copiedRows} 行");
            }

            VerifySqliteToMySql(sqlite, my, tables, log);
            log("[Migrate] 完成。");
        }

        private static List<string> GetMySqlTables(MySqlConnection connection)
        {
            var result = new List<string>();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = DATABASE() AND TABLE_TYPE='BASE TABLE' ORDER BY TABLE_NAME;";
            using var dr = DatabaseCommandUtil.ExecuteReader(cmd);
            while (dr.Read())
            {
                result.Add(Convert.ToString(dr[0]) ?? string.Empty);
            }
            result.RemoveAll(string.IsNullOrWhiteSpace);
            return result;
        }

        private static List<ColumnInfo> GetMySqlColumns(MySqlConnection connection, string table)
        {
            var result = new List<ColumnInfo>();
            using var cmd = connection.CreateCommand();
            cmd.CommandText =
                "SELECT COLUMN_NAME, DATA_TYPE, COLUMN_TYPE, CHARACTER_MAXIMUM_LENGTH, NUMERIC_PRECISION, NUMERIC_SCALE, IS_NULLABLE, COLUMN_DEFAULT, EXTRA " +
                "FROM INFORMATION_SCHEMA.COLUMNS " +
                "WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @table " +
                "ORDER BY ORDINAL_POSITION;";
            DatabaseCommandUtil.AddParameter(cmd, "@table", table);
            using var dr = DatabaseCommandUtil.ExecuteReader(cmd);
            while (dr.Read())
            {
                var extra = Convert.ToString(dr["EXTRA"]) ?? string.Empty;
                result.Add(new ColumnInfo
                {
                    Name = Convert.ToString(dr["COLUMN_NAME"]) ?? string.Empty,
                    DataType = Convert.ToString(dr["DATA_TYPE"]) ?? string.Empty,
                    ColumnType = Convert.ToString(dr["COLUMN_TYPE"]) ?? string.Empty,
                    CharacterMaximumLength = ToNullableInt64(dr["CHARACTER_MAXIMUM_LENGTH"]),
                    NumericPrecision = ToNullableInt64(dr["NUMERIC_PRECISION"]),
                    NumericScale = ToNullableInt64(dr["NUMERIC_SCALE"]),
                    IsNullable = string.Equals(Convert.ToString(dr["IS_NULLABLE"]), "YES", StringComparison.OrdinalIgnoreCase),
                    DefaultValue = dr["COLUMN_DEFAULT"] is DBNull ? null : Convert.ToString(dr["COLUMN_DEFAULT"]),
                    IsAutoIncrement = extra.IndexOf("auto_increment", StringComparison.OrdinalIgnoreCase) >= 0
                });
            }
            return result;
        }

        private static List<string> GetMySqlPrimaryKeyColumns(MySqlConnection connection, string table)
        {
            var result = new List<string>();
            using var cmd = connection.CreateCommand();
            cmd.CommandText =
                "SELECT COLUMN_NAME " +
                "FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE " +
                "WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @table AND CONSTRAINT_NAME = 'PRIMARY' " +
                "ORDER BY ORDINAL_POSITION;";
            DatabaseCommandUtil.AddParameter(cmd, "@table", table);
            using var dr = DatabaseCommandUtil.ExecuteReader(cmd);
            while (dr.Read())
            {
                result.Add(Convert.ToString(dr[0]) ?? string.Empty);
            }
            result.RemoveAll(string.IsNullOrWhiteSpace);
            return result;
        }

        private static Dictionary<string, IndexInfo> GetMySqlIndexes(MySqlConnection connection, string table)
        {
            var result = new Dictionary<string, IndexInfo>(StringComparer.OrdinalIgnoreCase);
            using var cmd = connection.CreateCommand();
            cmd.CommandText =
                "SELECT INDEX_NAME, NON_UNIQUE, COLUMN_NAME, SEQ_IN_INDEX " +
                "FROM INFORMATION_SCHEMA.STATISTICS " +
                "WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @table " +
                "ORDER BY INDEX_NAME, SEQ_IN_INDEX;";
            DatabaseCommandUtil.AddParameter(cmd, "@table", table);
            using var dr = DatabaseCommandUtil.ExecuteReader(cmd);
            while (dr.Read())
            {
                var indexName = Convert.ToString(dr["INDEX_NAME"]) ?? string.Empty;
                if (string.IsNullOrWhiteSpace(indexName) || string.Equals(indexName, "PRIMARY", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var columnName = Convert.ToString(dr["COLUMN_NAME"]) ?? string.Empty;
                if (string.IsNullOrWhiteSpace(columnName))
                {
                    continue;
                }

                var nonUnique = Convert.ToInt32(dr["NON_UNIQUE"]);
                if (!result.TryGetValue(indexName, out var idx))
                {
                    idx = new IndexInfo();
                    result[indexName] = idx;
                }
                idx.IsUnique = nonUnique == 0;
                idx.Columns.Add(columnName);
            }
            return result;
        }

        private static List<string> GetSqliteTables(SqliteConnection connection)
        {
            var result = new List<string>();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name;";
            using var dr = DatabaseCommandUtil.ExecuteReader(cmd);
            while (dr.Read())
            {
                result.Add(Convert.ToString(dr[0]) ?? string.Empty);
            }

            result.RemoveAll(string.IsNullOrWhiteSpace);
            return result;
        }

        private static List<SqliteColumnInfo> GetSqliteColumns(SqliteConnection connection, string table)
        {
            var result = new List<SqliteColumnInfo>();
            var createSql = GetSqliteCreateTableSql(connection, table);
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "PRAGMA table_info(" + Quote(table) + ");";
            using var dr = DatabaseCommandUtil.ExecuteReader(cmd);
            while (dr.Read())
            {
                var columnName = Convert.ToString(dr["name"]) ?? string.Empty;
                result.Add(new SqliteColumnInfo
                {
                    Name = columnName,
                    Type = Convert.ToString(dr["type"]) ?? string.Empty,
                    NotNull = Convert.ToInt32(dr["notnull"], CultureInfo.InvariantCulture) != 0,
                    DefaultValue = dr["dflt_value"] is DBNull ? null : Convert.ToString(dr["dflt_value"]),
                    PrimaryKeyOrdinal = Convert.ToInt32(dr["pk"], CultureInfo.InvariantCulture),
                    IsAutoIncrement = Convert.ToInt32(dr["pk"], CultureInfo.InvariantCulture) > 0 &&
                                      IsSqliteAutoIncrementColumn(createSql, columnName)
                });
            }

            result.RemoveAll(c => string.IsNullOrWhiteSpace(c.Name));
            return result;
        }

        private static string GetSqliteCreateTableSql(SqliteConnection connection, string table)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT sql FROM sqlite_master WHERE type='table' AND name=@name;";
            DatabaseCommandUtil.AddParameter(cmd, "@name", table);
            return Convert.ToString(DatabaseCommandUtil.ExecuteScalar(cmd)) ?? string.Empty;
        }

        private static bool IsSqliteAutoIncrementColumn(string createSql, string columnName)
        {
            if (string.IsNullOrWhiteSpace(createSql) || string.IsNullOrWhiteSpace(columnName))
            {
                return false;
            }

            if (createSql.IndexOf("AUTOINCREMENT", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return false;
            }

            return createSql.IndexOf(Quote(columnName) + " INTEGER", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   createSql.IndexOf("`" + columnName.Replace("`", "``") + "` INTEGER", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   createSql.IndexOf("[" + columnName.Replace("]", "]]") + "] INTEGER", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   createSql.IndexOf(columnName + " INTEGER", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static Dictionary<string, IndexInfo> GetSqliteIndexes(SqliteConnection connection, string table)
        {
            var result = new Dictionary<string, IndexInfo>(StringComparer.OrdinalIgnoreCase);
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "PRAGMA index_list(" + Quote(table) + ");";
            using var dr = DatabaseCommandUtil.ExecuteReader(cmd);
            while (dr.Read())
            {
                var indexName = Convert.ToString(dr["name"]) ?? string.Empty;
                if (string.IsNullOrWhiteSpace(indexName) ||
                    indexName.StartsWith("sqlite_autoindex_", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                result[indexName] = new IndexInfo
                {
                    IsUnique = Convert.ToInt32(dr["unique"], CultureInfo.InvariantCulture) != 0
                };
            }

            foreach (var kvp in result.ToArray())
            {
                using var indexInfo = connection.CreateCommand();
                indexInfo.CommandText = "PRAGMA index_info(" + Quote(kvp.Key) + ");";
                using var indexReader = DatabaseCommandUtil.ExecuteReader(indexInfo);
                while (indexReader.Read())
                {
                    var columnName = Convert.ToString(indexReader["name"]) ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(columnName))
                    {
                        kvp.Value.Columns.Add(columnName);
                    }
                }

                if (kvp.Value.Columns.Count == 0)
                {
                    result.Remove(kvp.Key);
                }
            }

            return result;
        }

        private static void DropSqliteTable(SqliteConnection sqlite, string table)
        {
            using var cmd = sqlite.CreateCommand();
            cmd.CommandText = $"DROP TABLE IF EXISTS {Quote(table)};";
            DatabaseCommandUtil.ExecuteNonQuery(cmd);
        }

        private static void CreateSqliteTable(SqliteConnection sqlite, string table, List<ColumnInfo> columns, List<string> pkColumns)
        {
            var pk = new HashSet<string>(pkColumns ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
            var singlePk = pkColumns != null && pkColumns.Count == 1 ? pkColumns[0] : null;

            var sb = new StringBuilder();
            sb.Append($"CREATE TABLE IF NOT EXISTS {Quote(table)} (");

            var first = true;
            foreach (var col in columns)
            {
                if (string.IsNullOrWhiteSpace(col.Name))
                    continue;

                if (!first)
                    sb.Append(',');
                first = false;

                var isSingleAutoPk = col.IsAutoIncrement && singlePk != null && string.Equals(col.Name, singlePk, StringComparison.OrdinalIgnoreCase);
                if (isSingleAutoPk)
                {
                    sb.Append($"{Quote(col.Name)} INTEGER PRIMARY KEY AUTOINCREMENT");
                    continue;
                }

                var sqliteType = MapMySqlTypeToSqliteAffinity(col.DataType, col.ColumnType);
                sb.Append($"{Quote(col.Name)} {sqliteType}");

                if (!col.IsNullable)
                {
                    sb.Append(" NOT NULL");
                }

                if (!string.IsNullOrWhiteSpace(col.DefaultValue))
                {
                    var dv = col.DefaultValue.Trim();
                    if (string.Equals(dv, "CURRENT_TIMESTAMP", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(dv, "CURRENT_TIMESTAMP()", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(dv, "NOW()", StringComparison.OrdinalIgnoreCase))
                    {
                        sb.Append(" DEFAULT (CURRENT_TIMESTAMP)");
                    }
                    else if (string.Equals(dv, "NULL", StringComparison.OrdinalIgnoreCase))
                    {
                        // SQLite 默认 NULL，可省略
                    }
                    else if (dv.StartsWith("b'", StringComparison.OrdinalIgnoreCase) && dv.EndsWith("'", StringComparison.OrdinalIgnoreCase) && dv.Length >= 3)
                    {
                        // MySQL bit literal like b'0' / b'1'
                        var bitLiteral = dv.Substring(2, dv.Length - 3);
                        if (bitLiteral == "1")
                        {
                            sb.Append(" DEFAULT 1");
                        }
                        else if (bitLiteral == "0")
                        {
                            sb.Append(" DEFAULT 0");
                        }
                        else
                        {
                            sb.Append(" DEFAULT 0");
                        }
                    }
                    else if (long.TryParse(dv, NumberStyles.Integer, CultureInfo.InvariantCulture, out _) ||
                             double.TryParse(dv, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                    {
                        sb.Append(" DEFAULT ");
                        sb.Append(dv);
                    }
                    else
                    {
                        sb.Append(" DEFAULT ");
                        sb.Append('\'');
                        sb.Append(dv.Replace("'", "''"));
                        sb.Append('\'');
                    }
                }
            }

            var hasInlinePk = columns.Any(c => c.IsAutoIncrement && singlePk != null && string.Equals(c.Name, singlePk, StringComparison.OrdinalIgnoreCase));
            if (!hasInlinePk && pkColumns != null && pkColumns.Count > 0)
            {
                sb.Append(", PRIMARY KEY(");
                sb.Append(string.Join(", ", pkColumns.Select(Quote)));
                sb.Append(')');
            }

            sb.Append(");");

            using var cmd = sqlite.CreateCommand();
            cmd.CommandText = sb.ToString();
            DatabaseCommandUtil.ExecuteNonQuery(cmd);
        }

        private static int CopyTableData(MySqlConnection my, SqliteConnection sqlite, string table, List<ColumnInfo> columns)
        {
            using var tx = sqlite.BeginTransaction();

            using var select = my.CreateCommand();
            select.CommandText = $"SELECT * FROM `{table}`;";

            using var reader = DatabaseCommandUtil.ExecuteReader(select, CommandBehavior.SequentialAccess);

            using var insert = sqlite.CreateCommand();
            insert.Transaction = tx;

            var colNames = columns.Select(c => c.Name).Where(n => !string.IsNullOrWhiteSpace(n)).ToList();
            if (colNames.Count == 0)
                return 0;

            var paramNames = colNames.Select((_, i) => $"@p{i}").ToList();
            insert.CommandText =
                $"INSERT INTO {Quote(table)} ({string.Join(", ", colNames.Select(Quote))}) VALUES ({string.Join(", ", paramNames)});";

            insert.Parameters.Clear();
            for (var i = 0; i < colNames.Count; i++)
            {
                DatabaseCommandUtil.AddParameter(insert, paramNames[i], DBNull.Value);
            }

            var rowCount = 0;
            while (reader.Read())
            {
                for (var i = 0; i < colNames.Count; i++)
                {
                    var v = reader.GetValue(i);
                    DatabaseParameterUtil.SetParameterValue((IDbDataParameter)insert.Parameters[i], NormalizeValue(v));
                }
                DatabaseCommandUtil.ExecuteNonQuery(insert);
                rowCount++;
            }

            tx.Commit();
            return rowCount;
        }

        private static void CreateSqliteIndexes(SqliteConnection sqlite, string table, Dictionary<string, IndexInfo> indexes)
        {
            if (indexes == null || indexes.Count == 0)
                return;

            foreach (var kvp in indexes)
            {
                var indexName = kvp.Key;
                var idx = kvp.Value;
                if (idx.Columns.Count == 0)
                    continue;

                var sqliteIndexName = $"{table}_{indexName}";
                var unique = idx.IsUnique ? "UNIQUE " : string.Empty;
                using var cmd = sqlite.CreateCommand();
                cmd.CommandText =
                    $"CREATE {unique}INDEX IF NOT EXISTS {Quote(sqliteIndexName)} ON {Quote(table)} ({string.Join(", ", idx.Columns.Select(Quote))});";
                DatabaseCommandUtil.ExecuteNonQuery(cmd);
            }
        }

        private static void BackupMySqlDatabase(MySqlConnection my, string mySqlConnectionString, Action<string> log)
        {
            var sourceDatabase = new MySqlConnectionStringBuilder(mySqlConnectionString).Database;
            if (string.IsNullOrWhiteSpace(sourceDatabase))
            {
                throw new InvalidOperationException("MySQL 目标连接串未配置 database，无法备份。");
            }

            var backupDatabase = sourceDatabase + "_bak_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            using (var create = my.CreateCommand())
            {
                create.CommandText = "CREATE DATABASE " + QuoteMySql(backupDatabase) + " CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci";
                DatabaseCommandUtil.ExecuteNonQuery(create);
            }

            var sourceTables = GetMySqlTables(my);
            foreach (var table in sourceTables)
            {
                using (var createTable = my.CreateCommand())
                {
                    createTable.CommandText = "CREATE TABLE " + QuoteMySql(backupDatabase) + "." + QuoteMySql(table) +
                                              " LIKE " + QuoteMySql(sourceDatabase) + "." + QuoteMySql(table);
                    DatabaseCommandUtil.ExecuteNonQuery(createTable);
                }

                using (var copyData = my.CreateCommand())
                {
                    copyData.CommandText = "INSERT INTO " + QuoteMySql(backupDatabase) + "." + QuoteMySql(table) +
                                           " SELECT * FROM " + QuoteMySql(sourceDatabase) + "." + QuoteMySql(table);
                    DatabaseCommandUtil.ExecuteNonQuery(copyData);
                }
            }

            log($"[MySQL] 已备份目标库 {sourceDatabase} 到 {backupDatabase}");
        }

        private static void DropMySqlTables(MySqlConnection my, Action<string> log)
        {
            var tables = GetMySqlTables(my);
            if (tables.Count == 0)
            {
                return;
            }

            using (var disableChecks = my.CreateCommand())
            {
                disableChecks.CommandText = "SET FOREIGN_KEY_CHECKS=0;";
                DatabaseCommandUtil.ExecuteNonQuery(disableChecks);
            }

            try
            {
                foreach (var table in tables)
                {
                    using var cmd = my.CreateCommand();
                    cmd.CommandText = "DROP TABLE IF EXISTS " + QuoteMySql(table);
                    DatabaseCommandUtil.ExecuteNonQuery(cmd);
                }
            }
            finally
            {
                using var enableChecks = my.CreateCommand();
                enableChecks.CommandText = "SET FOREIGN_KEY_CHECKS=1;";
                DatabaseCommandUtil.ExecuteNonQuery(enableChecks);
            }

            log($"[MySQL] 已清空目标库表数量: {tables.Count}");
        }

        private static void CreateMySqlTable(MySqlConnection my, string table, List<SqliteColumnInfo> columns)
        {
            if (columns == null || columns.Count == 0)
            {
                throw new InvalidOperationException("SQLite 表没有字段，无法迁移: " + table);
            }

            var primaryKeys = columns
                .Where(c => c.PrimaryKeyOrdinal > 0)
                .OrderBy(c => c.PrimaryKeyOrdinal)
                .Select(c => c.Name)
                .ToList();

            var sb = new StringBuilder();
            sb.Append("CREATE TABLE IF NOT EXISTS ");
            sb.Append(QuoteMySql(table));
            sb.Append(" (");

            var first = true;
            foreach (var column in columns)
            {
                if (!first)
                {
                    sb.Append(", ");
                }

                first = false;
                sb.Append(QuoteMySql(column.Name));
                sb.Append(' ');
                var mySqlType = MapSqliteTypeToMySql(column);
                sb.Append(mySqlType);

                if (column.IsAutoIncrement && primaryKeys.Count == 1 && string.Equals(primaryKeys[0], column.Name, StringComparison.OrdinalIgnoreCase))
                {
                    sb.Append(" NOT NULL AUTO_INCREMENT");
                }
                else if (column.NotNull || column.PrimaryKeyOrdinal > 0)
                {
                    sb.Append(" NOT NULL");
                }

                var defaultSql = NormalizeSqliteDefaultForMySql(column.DefaultValue, mySqlType);
                if (!string.IsNullOrWhiteSpace(defaultSql) &&
                    !column.IsAutoIncrement &&
                    MySqlTypeAllowsDefault(mySqlType))
                {
                    sb.Append(" DEFAULT ");
                    sb.Append(defaultSql);
                }
            }

            if (primaryKeys.Count > 0)
            {
                sb.Append(", PRIMARY KEY (");
                sb.Append(string.Join(", ", primaryKeys.Select(QuoteMySql)));
                sb.Append(')');
            }

            sb.Append(") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;");

            using var cmd = my.CreateCommand();
            cmd.CommandText = sb.ToString();
            DatabaseCommandUtil.ExecuteNonQuery(cmd);
        }

        private static int CopyTableData(SqliteConnection sqlite, MySqlConnection my, string table, List<SqliteColumnInfo> columns)
        {
            using var select = sqlite.CreateCommand();
            select.CommandText = "SELECT " + string.Join(", ", columns.Select(c => Quote(c.Name))) + " FROM " + Quote(table) + ";";
            using var reader = DatabaseCommandUtil.ExecuteReader(select, CommandBehavior.SequentialAccess);

            using var transaction = my.BeginTransaction();
            using var insert = my.CreateCommand();
            insert.Transaction = transaction;

            var colNames = columns.Select(c => c.Name).Where(n => !string.IsNullOrWhiteSpace(n)).ToList();
            var paramNames = colNames.Select((_, i) => "@p" + i).ToList();
            insert.CommandText = "INSERT INTO " + QuoteMySql(table) +
                                 " (" + string.Join(", ", colNames.Select(QuoteMySql)) + ") VALUES (" +
                                 string.Join(", ", paramNames) + ");";
            insert.Parameters.Clear();
            for (var i = 0; i < colNames.Count; i++)
            {
                DatabaseCommandUtil.AddParameter(insert, paramNames[i], DBNull.Value);
            }

            var rowCount = 0;
            while (reader.Read())
            {
                for (var i = 0; i < colNames.Count; i++)
                {
                    DatabaseParameterUtil.SetParameterValue((IDbDataParameter)insert.Parameters[i], NormalizeValue(reader.GetValue(i)));
                }

                DatabaseCommandUtil.ExecuteNonQuery(insert);
                rowCount++;
            }

            transaction.Commit();
            return rowCount;
        }

        private static void CreateMySqlIndexes(MySqlConnection my, string table, List<SqliteColumnInfo> columns, Dictionary<string, IndexInfo> indexes)
        {
            if (indexes == null || indexes.Count == 0)
            {
                return;
            }

            var primaryKeys = new HashSet<string>(
                columns.Where(c => c.PrimaryKeyOrdinal > 0).Select(c => c.Name),
                StringComparer.OrdinalIgnoreCase);

            foreach (var kvp in indexes)
            {
                var index = kvp.Value;
                if (index.Columns.Count == 0 ||
                    index.Columns.All(c => primaryKeys.Contains(c)))
                {
                    continue;
                }

                using var cmd = my.CreateCommand();
                cmd.CommandText = "CREATE " + (index.IsUnique ? "UNIQUE " : string.Empty) +
                                  "INDEX " + QuoteMySql(NormalizeMySqlIndexName(table, kvp.Key)) +
                                  " ON " + QuoteMySql(table) +
                                  " (" + string.Join(", ", index.Columns.Select(column => BuildMySqlIndexColumn(column, columns))) + ")";
                DatabaseCommandUtil.ExecuteNonQuery(cmd);
            }
        }

        private static string BuildMySqlIndexColumn(string columnName, List<SqliteColumnInfo> columns)
        {
            var sql = QuoteMySql(columnName);
            var column = columns.FirstOrDefault(c => string.Equals(c.Name, columnName, StringComparison.OrdinalIgnoreCase));
            if (column == null)
            {
                return sql;
            }

            var type = MapSqliteTypeToMySql(column);
            if (type.IndexOf("TEXT", StringComparison.OrdinalIgnoreCase) >= 0 ||
                type.IndexOf("BLOB", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                sql += "(191)";
            }

            return sql;
        }

        private static void VerifyMySqlToSqlite(MySqlConnection my, SqliteConnection sqlite, List<string> tables, Action<string> log)
        {
            var totalRows = 0L;
            foreach (var table in tables)
            {
                if (!SqliteTableExists(sqlite, table))
                {
                    throw new InvalidOperationException("迁移校验失败，SQLite 缺少目标表: " + table);
                }

                var sourceRows = CountMySqlRows(my, table);
                var targetRows = CountSqliteRows(sqlite, table);
                if (sourceRows != targetRows)
                {
                    throw new InvalidOperationException($"迁移校验失败，表 {table} 行数不一致: MySQL={sourceRows}, SQLite={targetRows}");
                }

                totalRows += sourceRows;

                var columns = GetMySqlColumns(my, table).Select(c => c.Name).ToList();
                var verificationColumns = SelectVerificationColumns(table, columns, GetMySqlPrimaryKeyColumns(my, table));
                if (sourceRows > 0 && verificationColumns.Count > 0)
                {
                    var sourceDigest = BuildMySqlRowsDigest(my, table, verificationColumns);
                    var targetDigest = BuildSqliteRowsDigest(sqlite, table, verificationColumns);
                    if (!string.Equals(sourceDigest, targetDigest, StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException(
                            $"迁移校验失败，表 {table} 关键字段不一致: columns={string.Join(",", verificationColumns)}");
                    }
                }
            }

            log($"[Verify] MySQL -> SQLite 校验通过: tables={tables.Count}, rows={totalRows}");
        }

        private static void VerifySqliteToMySql(SqliteConnection sqlite, MySqlConnection my, List<string> tables, Action<string> log)
        {
            var totalRows = 0L;
            foreach (var table in tables)
            {
                if (!MySqlTableExists(my, table))
                {
                    throw new InvalidOperationException("迁移校验失败，MySQL 缺少目标表: " + table);
                }

                var sourceRows = CountSqliteRows(sqlite, table);
                var targetRows = CountMySqlRows(my, table);
                if (sourceRows != targetRows)
                {
                    throw new InvalidOperationException($"迁移校验失败，表 {table} 行数不一致: SQLite={sourceRows}, MySQL={targetRows}");
                }

                totalRows += sourceRows;

                var columns = GetSqliteColumns(sqlite, table);
                var verificationColumns = SelectVerificationColumns(
                    table,
                    columns.Select(c => c.Name).ToList(),
                    columns.Where(c => c.PrimaryKeyOrdinal > 0)
                        .OrderBy(c => c.PrimaryKeyOrdinal)
                        .Select(c => c.Name));

                if (sourceRows > 0 && verificationColumns.Count > 0)
                {
                    var sourceDigest = BuildSqliteRowsDigest(sqlite, table, verificationColumns);
                    var targetDigest = BuildMySqlRowsDigest(my, table, verificationColumns);
                    if (!string.Equals(sourceDigest, targetDigest, StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException(
                            $"迁移校验失败，表 {table} 关键字段不一致: columns={string.Join(",", verificationColumns)}");
                    }
                }
            }

            log($"[Verify] SQLite -> MySQL 校验通过: tables={tables.Count}, rows={totalRows}");
        }

        private static bool MySqlTableExists(MySqlConnection connection, string table)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @table AND TABLE_TYPE='BASE TABLE';";
            DatabaseCommandUtil.AddParameter(cmd, "@table", table);
            return Convert.ToInt64(DatabaseCommandUtil.ExecuteScalar(cmd), CultureInfo.InvariantCulture) > 0;
        }

        private static bool SqliteTableExists(SqliteConnection connection, string table)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name=@name;";
            DatabaseCommandUtil.AddParameter(cmd, "@name", table);
            return Convert.ToInt64(DatabaseCommandUtil.ExecuteScalar(cmd), CultureInfo.InvariantCulture) > 0;
        }

        private static long CountMySqlRows(MySqlConnection connection, string table)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM " + QuoteMySql(table) + ";";
            return Convert.ToInt64(DatabaseCommandUtil.ExecuteScalar(cmd), CultureInfo.InvariantCulture);
        }

        private static long CountSqliteRows(SqliteConnection connection, string table)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM " + Quote(table) + ";";
            return Convert.ToInt64(DatabaseCommandUtil.ExecuteScalar(cmd), CultureInfo.InvariantCulture);
        }

        private static List<string> SelectVerificationColumns(string table, IReadOnlyList<string> sourceColumns, IEnumerable<string> primaryKeyColumns)
        {
            var selected = new List<string>();
            foreach (var keyColumn in primaryKeyColumns ?? Enumerable.Empty<string>())
            {
                AddVerificationColumn(selected, sourceColumns, keyColumn);
            }

            foreach (var column in GetPreferredVerificationColumns(table))
            {
                AddVerificationColumn(selected, sourceColumns, column);
            }

            if (selected.Count == 0)
            {
                foreach (var column in sourceColumns.Take(3))
                {
                    AddVerificationColumn(selected, sourceColumns, column);
                }
            }

            return selected;
        }

        private static IEnumerable<string> GetPreferredVerificationColumns(string table)
        {
            var upperTable = (table ?? string.Empty).Trim().ToUpperInvariant();
            return upperTable switch
            {
                "TBL_ITEM" => new[] { "FLD_PLAYERID", "FLD_POSITION", "FLD_MAKEINDEX", "FLD_STDINDEX", "FLD_DURA", "FLD_DURAMAX" },
                "TBL_STORAGES" => new[] { "Id", "FLD_PLAYERID", "FLD_POSITION", "FLD_MAKEINDEX", "FLD_STDINDEX", "FLD_DURA", "FLD_DURAMAX" },
                "TBL_CHARACTER_MAGIC" => new[] { "FLD_PLAYERID", "FLD_MAGICID", "FLD_LEVEL", "FLD_USEKEY", "FLD_CURRTRAIN" },
                "TBL_CHARACTER_STATUS" => new[] { "Id", "FLD_PlayerId", "FLD_CharName", "FLD_Status" },
                "TBL_LIMITED_HERO" => new[] { "Id", "FLD_PLAYERID", "FLD_SLOT", "FLD_HERONAME", "FLD_SEALED", "FLD_JOB", "FLD_LEVEL" },
                "TBL_QUEST" => new[] { "Id", "FLD_PLAYERID", "FLD_QUESTOPENINDEX", "FLD_QUESTFININDEX", "FLD_QUEST" },
                "TBL_GOLDSALES" => new[] { "Id", "DealCharName", "BuyCharName", "State", "SellGold", "MoneyType" },
                "TBL_NPC_PARCEL" => new[] { "Id", "FLD_SENDERNAME", "FLD_RECEIVERNAME", "FLD_GOLD", "FLD_COST", "FLD_STAMPED" },
                "TBL_HUMRECORD" => new[] { "Id", "FLD_Account", "FLD_CharName", "FLD_SelectID", "FLD_IsDeleted" },
                "TBL_CHARACTER" => new[] { "Id", "FLD_LOGINID", "FLD_CHARNAME", "FLD_LEVEL", "FLD_MAPNAME", "FLD_CX", "FLD_CY", "FLD_Gold", "FLD_GameGold", "FLD_GamePoint" },
                "TBL_CHARACTER_ABLITY" => new[] { "Id", "FLD_PlayerId", "FLD_Level", "FLD_Exp", "FLD_Hp", "FLD_Mp" },
                "TBL_BONUSABILITY" => new[] { "Id", "FLD_PLAYERID", "FLD_AC", "FLD_MAC", "FLD_DC", "FLD_MC", "FLD_SC" },
                "TBL_STDITEMS" => new[] { "Idx", "Name", "StdMode", "Stdmode", "Shape", "Price" },
                "TBL_MAGICS" => new[] { "Idx", "MagID", "MagName", "Job", "NeedL1" },
                "TBL_MONSTERS" => new[] { "Idx", "Name", "Race", "Lvl", "Exp", "HP" },
                _ => new[] { "Id", "ID", "Idx", "IDX", "Name", "FLD_PlayerId", "FLD_PLAYERID", "FLD_CharName", "FLD_CHARNAME", "FLD_LoginID", "FLD_LOGINID" }
            };
        }

        private static void AddVerificationColumn(List<string> selected, IReadOnlyList<string> sourceColumns, string column)
        {
            if (string.IsNullOrWhiteSpace(column))
            {
                return;
            }

            var actual = sourceColumns.FirstOrDefault(c => string.Equals(c, column, StringComparison.OrdinalIgnoreCase));
            if (string.IsNullOrWhiteSpace(actual) ||
                selected.Any(c => string.Equals(c, actual, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            selected.Add(actual);
        }

        private static string BuildMySqlRowsDigest(MySqlConnection connection, string table, IReadOnlyList<string> columns)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT " + string.Join(", ", columns.Select(QuoteMySql)) + " FROM " + QuoteMySql(table) + ";";
            using var reader = DatabaseCommandUtil.ExecuteReader(cmd, CommandBehavior.SequentialAccess);
            return BuildRowsDigest(reader, columns.Count);
        }

        private static string BuildSqliteRowsDigest(SqliteConnection connection, string table, IReadOnlyList<string> columns)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT " + string.Join(", ", columns.Select(Quote)) + " FROM " + Quote(table) + ";";
            using var reader = DatabaseCommandUtil.ExecuteReader(cmd, CommandBehavior.SequentialAccess);
            return BuildRowsDigest(reader, columns.Count);
        }

        private static string BuildRowsDigest(IDataReader reader, int columnCount)
        {
            var rows = new List<string>();
            while (reader.Read())
            {
                var sb = new StringBuilder();
                for (var i = 0; i < columnCount; i++)
                {
                    var normalized = NormalizeForVerification(reader.GetValue(i));
                    sb.Append(normalized.Length.ToString(CultureInfo.InvariantCulture));
                    sb.Append(':');
                    sb.Append(normalized);
                    sb.Append('|');
                }

                rows.Add(sb.ToString());
            }

            rows.Sort(StringComparer.Ordinal);
            var text = string.Join("\n", rows);
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        }

        private static string Quote(string identifier)
        {
            if (identifier == null)
                return "\"\"";
            return "\"" + identifier.Replace("\"", "\"\"") + "\"";
        }

        private static string QuoteMySql(string identifier)
        {
            if (identifier == null)
            {
                return "``";
            }

            return "`" + identifier.Replace("`", "``") + "`";
        }

        private static string NormalizeMySqlIndexName(string table, string indexName)
        {
            var normalized = string.IsNullOrWhiteSpace(indexName)
                ? table + "_idx"
                : indexName;

            return normalized.Length <= 64 ? normalized : normalized.Substring(0, 64);
        }

        private static string MapMySqlTypeToSqliteAffinity(string dataType, string columnType)
        {
            var dt = (dataType ?? string.Empty).Trim().ToLowerInvariant();

            switch (dt)
            {
                case "tinyint":
                case "smallint":
                case "mediumint":
                case "int":
                case "integer":
                case "bigint":
                case "bit":
                case "bool":
                case "boolean":
                    return "INTEGER";
                case "float":
                case "double":
                case "real":
                case "decimal":
                case "numeric":
                    return "REAL";
                case "date":
                case "datetime":
                case "timestamp":
                case "time":
                case "year":
                    return "TEXT";
                case "binary":
                case "varbinary":
                case "blob":
                case "tinyblob":
                case "mediumblob":
                case "longblob":
                    return "BLOB";
                default:
                    if (!string.IsNullOrWhiteSpace(columnType) &&
                        columnType.IndexOf("blob", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return "BLOB";
                    }
                    return "TEXT";
            }
        }

        private static string MapSqliteTypeToMySql(SqliteColumnInfo column)
        {
            var type = (column.Type ?? string.Empty).Trim().ToUpperInvariant();
            if (column.IsAutoIncrement || column.PrimaryKeyOrdinal > 0 && type.Contains("INT"))
            {
                return "INT";
            }

            if (type.Contains("INT"))
            {
                return "INT";
            }

            if (type.Contains("REAL") || type.Contains("FLOA") || type.Contains("DOUB"))
            {
                return "DOUBLE";
            }

            if (type.Contains("BLOB"))
            {
                return "LONGBLOB";
            }

            if (type.Contains("CHAR") || type.Contains("CLOB") || type.Contains("TEXT") || string.IsNullOrWhiteSpace(type))
            {
                return "LONGTEXT";
            }

            if (type.Contains("NUM"))
            {
                return "DECIMAL(30,10)";
            }

            return "LONGTEXT";
        }

        private static string NormalizeSqliteDefaultForMySql(string defaultValue, string mySqlType)
        {
            if (string.IsNullOrWhiteSpace(defaultValue))
            {
                return null;
            }

            var value = defaultValue.Trim();
            if (string.Equals(value, "NULL", StringComparison.OrdinalIgnoreCase))
            {
                return "NULL";
            }

            if (string.Equals(value, "CURRENT_TIMESTAMP", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "(CURRENT_TIMESTAMP)", StringComparison.OrdinalIgnoreCase))
            {
                return IsMySqlDateTimeType(mySqlType) ? "CURRENT_TIMESTAMP" : null;
            }

            if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _) ||
                double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
            {
                return value;
            }

            if (value.Length >= 2 && value[0] == '\'' && value[^1] == '\'')
            {
                return value;
            }

            return "'" + value.Replace("'", "''") + "'";
        }

        private static bool IsMySqlDateTimeType(string mySqlType)
        {
            return !string.IsNullOrWhiteSpace(mySqlType) &&
                   (mySqlType.IndexOf("DATE", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    mySqlType.IndexOf("TIME", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static bool MySqlTypeAllowsDefault(string mySqlType)
        {
            if (string.IsNullOrWhiteSpace(mySqlType))
            {
                return true;
            }

            return mySqlType.IndexOf("TEXT", StringComparison.OrdinalIgnoreCase) < 0 &&
                   mySqlType.IndexOf("BLOB", StringComparison.OrdinalIgnoreCase) < 0 &&
                   mySqlType.IndexOf("JSON", StringComparison.OrdinalIgnoreCase) < 0 &&
                   mySqlType.IndexOf("GEOMETRY", StringComparison.OrdinalIgnoreCase) < 0;
        }

        private static string NormalizeForVerification(object value)
        {
            if (value == null || value is DBNull)
            {
                return "null";
            }

            if (value is byte[] bytes)
            {
                return "bytes:" + Convert.ToBase64String(bytes);
            }

            if (value is bool boolValue)
            {
                return boolValue ? "number:1" : "number:0";
            }

            if (IsIntegralValue(value))
            {
                return "number:" + Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
            }

            if (value is decimal decimalValue)
            {
                return "number:" + decimalValue.ToString("G29", CultureInfo.InvariantCulture);
            }

            if (value is float or double)
            {
                return "number:" + Convert.ToDouble(value, CultureInfo.InvariantCulture).ToString("G17", CultureInfo.InvariantCulture);
            }

            if (value is DateTime dateTime)
            {
                return "datetime:" + dateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            }

            var typeName = value.GetType().FullName;
            if (typeName == "MySql.Data.Types.MySqlDateTime" || typeName == "MySqlConnector.MySqlDateTime")
            {
                try
                {
                    var mySqlDateTime = Convert.ToDateTime(value, CultureInfo.InvariantCulture);
                    return "datetime:" + mySqlDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                }
                catch
                {
                    return "text:" + (Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty);
                }
            }

            var text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
            if (DateTime.TryParseExact(
                    text,
                    new[] { "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm:ss.fff", "yyyy-MM-ddTHH:mm:ss.fff" },
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var parsedDateTime))
            {
                return "datetime:" + parsedDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            }

            return "text:" + text;
        }

        private static bool IsIntegralValue(object value)
        {
            return value is sbyte or byte or short or ushort or int or uint or long or ulong;
        }

        private static long? ToNullableInt64(object value)
        {
            if (value == null || value is DBNull)
                return null;

            try
            {
                return Convert.ToInt64(value, CultureInfo.InvariantCulture);
            }
            catch
            {
                return null;
            }
        }

        private static object NormalizeValue(object value)
        {
            if (value == null || value is DBNull)
                return DBNull.Value;

            if (value is bool boolValue)
                return boolValue ? 1 : 0;

            if (value is DateTime dt)
                return dt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

            var typeName = value.GetType().FullName;
            if (typeName == "MySql.Data.Types.MySqlDateTime" || typeName == "MySqlConnector.MySqlDateTime")
            {
                try
                {
                    var asDateTime = Convert.ToDateTime(value, CultureInfo.InvariantCulture);
                    return asDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                }
                catch
                {
                    return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
                }
            }

            return value;
        }
    }
}
