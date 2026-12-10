using System;
using System.Collections.Generic;
using System.Linq;
using SystemModule.Common;

namespace DBSvr.DB.Schema
{
    internal sealed class SqliteDialect : ISqlDialect
    {
        public DatabaseProviderKind Provider => DatabaseProviderKind.Sqlite;

        public string AutoIncrementPrimaryKey => "INTEGER PRIMARY KEY AUTOINCREMENT";

        public string IntegerType => "INTEGER";

        public string TextType => "TEXT";

        public string DateTimeType => "TEXT";

        public string BooleanType => "INTEGER";

        public string BlobType => "BLOB";

        public string RealType => "REAL";

        public string CurrentTimestamp => "CURRENT_TIMESTAMP";

        public string LastInsertIdSql => "SELECT last_insert_rowid();";

        public string ParameterPrefix => "@";

        public string QuoteIdentifier(string identifier)
        {
            return "\"" + identifier.Replace("\"", "\"\"") + "\"";
        }

        public string ParameterName(string name)
        {
            return ParameterPrefix + name.TrimStart('@', '?');
        }

        public string LimitOffsetClause(int limit, int offset)
        {
            if (limit < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(limit));
            }

            if (offset < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(offset));
            }

            return "LIMIT " + limit + " OFFSET " + offset;
        }

        public string BuildUpsertStatement(
            string tableName,
            IReadOnlyList<string> insertColumns,
            IReadOnlyList<string> conflictColumns,
            IReadOnlyList<string> updateColumns)
        {
            ValidateUpsertArguments(insertColumns, conflictColumns, updateColumns);
            return "INSERT INTO " + QuoteIdentifier(tableName) +
                   " (" + string.Join(", ", insertColumns.Select(QuoteIdentifier)) + ") VALUES " +
                   "(" + string.Join(", ", insertColumns.Select(ParameterName)) + ") " +
                   "ON CONFLICT (" + string.Join(", ", conflictColumns.Select(QuoteIdentifier)) + ") DO UPDATE SET " +
                   string.Join(", ", updateColumns.Select(column => QuoteIdentifier(column) + " = excluded." + QuoteIdentifier(column)));
        }

        private static void ValidateUpsertArguments(
            IReadOnlyList<string> insertColumns,
            IReadOnlyList<string> conflictColumns,
            IReadOnlyList<string> updateColumns)
        {
            if (insertColumns == null || insertColumns.Count == 0)
            {
                throw new ArgumentException("Upsert 必须提供插入字段。", nameof(insertColumns));
            }

            if (conflictColumns == null || conflictColumns.Count == 0)
            {
                throw new ArgumentException("Upsert 必须提供冲突字段。", nameof(conflictColumns));
            }

            if (updateColumns == null || updateColumns.Count == 0)
            {
                throw new ArgumentException("Upsert 必须提供更新字段。", nameof(updateColumns));
            }
        }
    }
}
